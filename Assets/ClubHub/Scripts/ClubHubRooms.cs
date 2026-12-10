using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using Unity.Services.Vivox;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClubHub
{
    [RequireComponent(typeof(ClubHubPlayer))]
    public sealed class ClubHubRooms : MonoBehaviour
    {
        const string PoseMessage = "ClubHub.Pose.v1";
        const string PropMessage = "ClubHub.Prop.v1";
        const string HoldMessage = "ClubHub.Hold.v1";
        const int Capacity = 8;
        const ushort Port = 7777;

        sealed class Avatar
        {
            public GameObject Root;
            public Transform Head, Left, Right;
            public TextMesh Label;
            public float Seen;
        }

        readonly Dictionary<ulong, Avatar> avatars = new();
        readonly Dictionary<int, ClubHubProp> props = new();
        readonly HashSet<ulong> blocked = new();
        readonly Dictionary<int, ulong> holders = new();
        readonly List<int> abandonedProps = new();
        readonly List<ulong> expired = new();
        NetworkManager network;
        UnityTransport transport;
        CustomMessagingManager messages;
        ClubHubPlayer player;
        ISession session;
        bool busy, wasConnected, wasListening;
        float nextSnapshot;
        string username, code = "", address = "127.0.0.1", roomName = "ClubHub";
        string status = "Offline";
        string voiceChannel, voiceStatus;
        bool voiceBusy, microphoneMuted = true;
        bool privateRoom;
        IList<ISessionInfo> publicRooms = Array.Empty<ISessionInfo>();
        const string RoomProtocol = "ClubHub:ClubCenter:1";
        public bool Listening => busy || (network && network.IsListening) || session != null;

        void Start()
        {
            player = GetComponent<ClubHubPlayer>();
            username = PlayerPrefs.GetString("ClubHub.Username", "Guest");
            foreach (var prop in FindObjectsByType<ClubHubProp>())
                props.Add(prop.Id, prop);

#if UNITY_WEBGL && !UNITY_EDITOR
            return;
#else
            if (SceneManager.GetActiveScene().name != "ClubCenter") return;

            // The template's service managers and player prefabs remain in its original scenes.
            var root = new GameObject("ClubHub Network Manager");
            root.SetActive(false);
            transport = root.AddComponent<UnityTransport>();
            network = root.AddComponent<NetworkManager>();
            network.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,
                ConnectionApproval = true,
                ProtocolVersion = 19463
            };
            network.ConnectionApprovalCallback = Approve;
            root.SetActive(true);
#endif
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = network.ConnectedClientsIds.Count < Capacity;
            response.CreatePlayerObject = false;
            if (!response.Approved) response.Reason = "Room is full.";
        }

        void Update()
        {
            if (!network) return;
            bool connected = network.IsListening && (network.IsServer || network.IsConnectedClient);
            if (connected != wasConnected)
            {
                wasConnected = connected;
                player.DropHeldProp();
                if (connected)
                {
                    player.SetNetworkSpawn(network.LocalClientId);
                    if (status == "Joining LAN…") status = "Connected to LAN room.";
                }
                foreach (var prop in props.Values) prop.Body.isKinematic = connected && !network.IsServer;
                if (!connected)
                {
                    status = "Disconnected. Offline play is available.";
                    ClearAvatars();
                    if (session != null && !busy) _ = Leave();
                }
            }

            if (!network.IsListening)
            {
                if (wasListening && !wasConnected && status == "Joining LAN…")
                    status = string.IsNullOrEmpty(network.DisconnectReason)
                        ? "Could not connect to that LAN host." : network.DisconnectReason;
                wasListening = false;
                messages = null;
                return;
            }

            wasListening = true;
            if (messages != network.CustomMessagingManager)
            {
                messages = network.CustomMessagingManager;
                messages.RegisterNamedMessageHandler(PoseMessage, ReceivePose);
                messages.RegisterNamedMessageHandler(PropMessage, ReceiveProp);
                messages.RegisterNamedMessageHandler(HoldMessage, ReceiveHold);
            }
            if (!connected || Time.unscaledTime < nextSnapshot) return;

            nextSnapshot = Time.unscaledTime + .075f;
            using var pose = new FastBufferWriter(256, Allocator.Temp);
            pose.WriteValueSafe(network.LocalClientId);
            pose.WriteValueSafe(new FixedString64Bytes(SafeName()));
            WritePose(pose, player.View.transform);
            WritePose(pose, player.LeftHand);
            WritePose(pose, player.RightHand);
            if (!network.IsServer)
                messages.SendNamedMessage(PoseMessage, NetworkManager.ServerClientId, pose, NetworkDelivery.UnreliableSequenced);
            else
            {
                SendToClients(PoseMessage, pose, network.LocalClientId);
                foreach (var pair in props)
                {
                    using var state = new FastBufferWriter(64, Allocator.Temp);
                    state.WriteValueSafe(pair.Key);
                    WritePose(state, pair.Value.transform);
                    // Each prop has its own update. Unsequenced delivery prevents one prop
                    // from invalidating a different prop's packet.
                    SendToClients(PropMessage, state, network.LocalClientId, NetworkDelivery.Unreliable);
                }
            }

            expired.Clear();
            foreach (var pair in avatars)
                if (Time.unscaledTime - pair.Value.Seen > 3f) expired.Add(pair.Key);
            foreach (ulong id in expired)
            {
                Destroy(avatars[id].Root);
                avatars.Remove(id);
            }
        }

        static void WritePose(FastBufferWriter writer, Transform pose)
        {
            writer.WriteValueSafe(pose.position);
            writer.WriteValueSafe(pose.rotation);
        }

        void SendToClients(string message, FastBufferWriter writer, ulong except,
            NetworkDelivery delivery = NetworkDelivery.Unreliable)
        {
            foreach (ulong client in network.ConnectedClientsIds)
                if (client != network.LocalClientId && client != except)
                    messages.SendNamedMessage(message, client, writer, delivery);
        }

        void ReceivePose(ulong sender, FastBufferReader reader)
        {
            if (!network.IsServer && sender != NetworkManager.ServerClientId) return;
            try
            {
                reader.ReadValueSafe(out ulong id);
                if (network.IsServer) id = sender;
                reader.ReadValueSafe(out FixedString64Bytes label);
                var head = ReadPose(reader);
                var left = ReadPose(reader);
                var right = ReadPose(reader);
                if (network.IsServer)
                {
                    using var forwarded = new FastBufferWriter(256, Allocator.Temp);
                    forwarded.WriteValueSafe(id);
                    forwarded.WriteValueSafe(label);
                    WritePose(forwarded, head);
                    WritePose(forwarded, left);
                    WritePose(forwarded, right);
                    SendToClients(PoseMessage, forwarded, id);
                }
                if (id == network.LocalClientId) return;
                if (!avatars.TryGetValue(id, out var avatar))
                {
                    var root = new GameObject("ClubHub Avatar");
                    var labelRoot = new GameObject("Username");
                    labelRoot.transform.SetParent(root.transform, false);
                    var nameLabel = ClubHubSign.AddText(labelRoot, .032f);
                    avatar = new Avatar
                    {
                        Root = root, Label = nameLabel,
                        Head = MakePart(root.transform, .28f),
                        Left = MakePart(root.transform, .13f),
                        Right = MakePart(root.transform, .13f)
                    };
                    avatars.Add(id, avatar);
                }

                avatar.Seen = Time.unscaledTime;
                avatar.Root.SetActive(!blocked.Contains(id));
                Apply(avatar.Head, head);
                Apply(avatar.Left, left);
                Apply(avatar.Right, right);
                avatar.Label.text = label.ToString();
                avatar.Label.transform.position = head.position + Vector3.up * .32f;
                avatar.Label.transform.rotation = Quaternion.LookRotation(
                    player.View.transform.forward, Vector3.up);
            }
            catch (Exception exception) when (exception is OverflowException || exception is ArgumentException)
            {
                // Incomplete or invalid network messages are discarded.
            }
        }

        Transform MakePart(Transform parent, float size)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.transform.SetParent(parent, false);
            part.transform.localScale = Vector3.one * size;
            Destroy(part.GetComponent<Collider>());
            var finish = Resources.Load<Material>("ClubHubAvatar");
            if (finish) part.GetComponent<Renderer>().sharedMaterial = finish;
            return part.transform;
        }

        static void WritePose(FastBufferWriter writer, Pose pose)
        {
            writer.WriteValueSafe(pose.position);
            writer.WriteValueSafe(pose.rotation);
        }

        static Pose ReadPose(FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector3 position);
            reader.ReadValueSafe(out Quaternion rotation);
            if (!(position.sqrMagnitude < 10000) || !(Quaternion.Dot(rotation, rotation) > .9f) ||
                !(Quaternion.Dot(rotation, rotation) < 1.1f)) throw new ArgumentException("Invalid pose");
            return new Pose(position, rotation);
        }

        static void Apply(Transform target, Pose pose) => target.SetPositionAndRotation(pose.position, pose.rotation);

        void ReceiveProp(ulong sender, FastBufferReader reader)
        {
            if (network.IsServer || sender != NetworkManager.ServerClientId) return;
            try
            {
                reader.ReadValueSafe(out int id);
                var pose = ReadPose(reader);
                if (!props.TryGetValue(id, out var prop)) return;
                prop.Body.position = pose.position;
                prop.Body.rotation = pose.rotation;
            }
            catch (Exception exception) when (exception is OverflowException || exception is ArgumentException) { }
        }

        public bool TryGrab(ClubHubProp prop, out bool remote)
        {
            remote = network && network.IsListening && !network.IsServer;
            if (!network || !network.IsListening) return true;
            if (remote)
            {
                if (!network.IsConnectedClient || messages == null) return false;
                SendHold(prop.Id, false, Vector3.zero);
                return true;
            }

            return holders.TryAdd(prop.Id, network.LocalClientId);
        }

        public void Release(ClubHubProp prop, Vector3 velocity, bool remote)
        {
            if (!prop || !network || !network.IsListening) return;
            if (remote && network.IsConnectedClient && messages != null)
                SendHold(prop.Id, true, velocity);
            else if (network.IsServer && holders.TryGetValue(prop.Id, out ulong holder) && holder == network.LocalClientId)
                holders.Remove(prop.Id);
        }

        void SendHold(int id, bool release, Vector3 velocity)
        {
            using var writer = new FastBufferWriter(32, Allocator.Temp);
            writer.WriteValueSafe(id);
            writer.WriteValueSafe(release);
            writer.WriteValueSafe(velocity);
            messages.SendNamedMessage(HoldMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }

        void ReceiveHold(ulong sender, FastBufferReader reader)
        {
            if (!network.IsServer || !avatars.TryGetValue(sender, out var avatar)) return;
            try
            {
                reader.ReadValueSafe(out int id);
                reader.ReadValueSafe(out bool release);
                reader.ReadValueSafe(out Vector3 velocity);
                if (!props.TryGetValue(id, out var prop)) return;
                if (release)
                {
                    if (holders.TryGetValue(id, out ulong holder) && holder == sender)
                        ReleaseRemote(id, velocity.sqrMagnitude <= 144f ? velocity : Vector3.zero);
                    return;
                }

                if ((avatar.Head.position - prop.Body.position).sqrMagnitude > 12f ||
                    (avatar.Right.position - prop.Body.position).sqrMagnitude > 8f ||
                    holders.ContainsValue(sender) || !holders.TryAdd(id, sender)) return;
                prop.Body.useGravity = false;
            }
            catch (Exception exception) when (exception is OverflowException || exception is ArgumentException) { }
        }

        void FixedUpdate()
        {
            if (!network || !network.IsServer) return;
            abandonedProps.Clear();
            foreach (var pair in holders)
            {
                if (pair.Value == network.LocalClientId) continue;
                if (!avatars.TryGetValue(pair.Value, out var avatar) ||
                    Time.unscaledTime - avatar.Seen > .75f ||
                    !network.ConnectedClients.ContainsKey(pair.Value))
                {
                    abandonedProps.Add(pair.Key);
                    continue;
                }

                var body = props[pair.Key].Body;
                body.linearVelocity = Vector3.ClampMagnitude((avatar.Right.position - body.position) * 16f, 11f);
            }
            foreach (int id in abandonedProps) ReleaseRemote(id, Vector3.zero);
        }

        void ReleaseRemote(int id, Vector3 velocity)
        {
            holders.Remove(id);
            var body = props[id].Body;
            body.useGravity = true;
            body.linearVelocity = velocity;
        }

        string SafeName() => string.IsNullOrWhiteSpace(username) ? "Guest" : username.Trim();

        void SaveName()
        {
            PlayerPrefs.SetString("ClubHub.Username", SafeName());
            PlayerPrefs.Save();
        }

        async Task ConnectServices()
        {
            await UnityServices.InitializeAsync();
            if (this && !AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        async Task FindPublicRooms()
        {
            busy = true;
            status = "Looking for public rooms…";
            try
            {
                await ConnectServices();
                if (!this) return;
                var result = await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions
                {
                    Count = 5,
                    FilterOptions = new List<FilterOption>
                    {
                        new(FilterField.StringIndex1, RoomProtocol, FilterOperation.Equal),
                        new(FilterField.AvailableSlots, "0", FilterOperation.Greater)
                    }
                });
                publicRooms = result.Sessions;
                status = publicRooms.Count == 0 ? "No public rooms found." : "Choose a public room.";
            }
            catch (Exception exception)
            {
                status = "Public room search failed (" + exception.GetType().Name + ").";
            }
            finally
            {
                busy = false;
            }
        }

        async Task Online(bool host, string publicRoomId = null)
        {
            busy = true;
            SaveName();
            status = "Connecting to Unity Gaming Services…";
            try
            {
                await ConnectServices();
                if (!this) return;
                session = host
                    ? await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions
                    {
                        Name = roomName,
                        IsPrivate = privateRoom,
                        MaxPlayers = Capacity,
                        SessionProperties = new Dictionary<string, SessionProperty>
                        {
                            ["clubHubProtocol"] = new(RoomProtocol, VisibilityPropertyOptions.Public, PropertyIndex.String1)
                        }
                    }.WithRelayNetwork())
                    : publicRoomId != null
                        ? await MultiplayerService.Instance.JoinSessionByIdAsync(publicRoomId)
                        : await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim());
                if (this) status = "Room " + session.Name + " · Join code " + session.Code;
                else await session.LeaveAsync();
            }
            catch (Exception exception)
            {
                if (this) status = "Online connection failed. Check Unity Cloud configuration. (" +
                    exception.GetType().Name + ")";
            }
            finally
            {
                busy = false;
            }
        }

        async Task Leave()
        {
            busy = true;
            var leaving = session;
            session = null;
            try
            {
                await LeaveVoice();
                if (leaving != null) await leaving.LeaveAsync();
            }
            catch (Exception)
            {
                status = "The service could not confirm departure.";
            }
            finally
            {
                if (network && network.IsListening) network.Shutdown();
                busy = false;
            }
        }

        async Task JoinVoice()
        {
            if (session == null) return;
            voiceBusy = true;
            string channel = "ClubHub-" + session.Id;
            try
            {
                var voice = VivoxService.Instance;
                await voice.InitializeAsync();
                if (!voice.IsLoggedIn) await voice.LoginAsync(new LoginOptions { DisplayName = SafeName() });
                if (!this || session == null || channel != "ClubHub-" + session.Id) return;
                voice.MuteInputDevice();
                microphoneMuted = true;
                await voice.JoinGroupChannelAsync(channel, ChatCapability.AudioOnly);
                if (this && session != null && channel == "ClubHub-" + session.Id) voiceChannel = channel;
                else await voice.LeaveChannelAsync(channel);
                voiceStatus = null;
            }
            catch (Exception exception)
            {
                voiceStatus = "Voice unavailable (" + exception.GetType().Name + ").";
            }
            finally
            {
                voiceBusy = false;
            }
        }

        async Task LeaveVoice()
        {
            var channel = voiceChannel;
            voiceChannel = null;
            if (channel == null) return;
            try
            {
                VivoxService.Instance.MuteInputDevice();
                await VivoxService.Instance.LeaveChannelAsync(channel);
            }
            catch (Exception exception)
            {
                voiceStatus = "Voice disconnect failed (" + exception.GetType().Name + ").";
            }
        }

        void DrawVoice()
        {
            if (session == null) return;
            if (voiceStatus != null) GUILayout.Label(voiceStatus);
            if (voiceBusy) return;
            if (voiceChannel == null)
            {
                if (GUILayout.Button("Join voice with microphone muted")) _ = JoinVoice();
                return;
            }

            if (GUILayout.Button(microphoneMuted ? "Unmute microphone" : "Mute microphone"))
            {
                microphoneMuted = !microphoneMuted;
                if (microphoneMuted) VivoxService.Instance.MuteInputDevice();
                else VivoxService.Instance.UnmuteInputDevice();
            }
            if (VivoxService.Instance.ActiveChannels.TryGetValue(voiceChannel, out var participants))
            {
                foreach (var participant in participants)
                {
                    if (participant.IsSelf) continue;
                    if (GUILayout.Button((participant.IsMuted ? "Unmute " : "Mute ") + participant.DisplayName))
                    {
                        if (participant.IsMuted) participant.UnmutePlayerLocally();
                        else participant.MutePlayerLocally();
                    }
                }
            }
            if (GUILayout.Button("Leave voice")) _ = LeaveVoice();
        }

        void ClearAvatars()
        {
            foreach (var avatar in avatars.Values) Destroy(avatar.Root);
            avatars.Clear();
            blocked.Clear();
            foreach (var id in holders.Keys)
                if (props.TryGetValue(id, out var prop) && prop && prop.Body)
                    prop.Body.useGravity = true;
            holders.Clear();
        }

        public void DrawMenu()
        {
            if (!network)
            {
                GUILayout.Label("Enter ClubCenter to join a room.");
                return;
            }
            GUILayout.Label(status);
            if (busy) return;

            if (network.IsListening || session != null)
            {
                if (session != null && GUILayout.Button("Copy room code"))
                    GUIUtility.systemCopyBuffer = session.Code;
                foreach (var pair in avatars)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(pair.Value.Label.text);
                    if (GUILayout.Button(blocked.Contains(pair.Key) ? "Unblock" : "Block avatar"))
                    {
                        if (!blocked.Add(pair.Key)) blocked.Remove(pair.Key);
                        pair.Value.Root.SetActive(!blocked.Contains(pair.Key));
                    }
                    if (GUILayout.Button("Save report"))
                    {
                        var details = DateTime.UtcNow.ToString("O") + " | " +
                            (session?.Id ?? "LAN") + " | " + pair.Key + " | " + pair.Value.Label.text;
                        PlayerPrefs.SetString("ClubHub.LatestReport", details);
                        PlayerPrefs.Save();
                        status = "Report saved on this device. No report was sent.";
                    }
                    GUILayout.EndHorizontal();
                }
                DrawVoice();
                if (GUILayout.Button("Leave room")) _ = Leave();
                return;
            }

            GUILayout.Label("Username");
            username = GUILayout.TextField(username, 14);
            GUILayout.Label("Local network host address");
            address = GUILayout.TextField(address, 45);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Host LAN")) StartLocal(true);
            if (GUILayout.Button("Join LAN")) StartLocal(false);
            GUILayout.EndHorizontal();

            GUILayout.Label("Online rooms require Unity Cloud setup");
            roomName = GUILayout.TextField(roomName, 28);
            privateRoom = GUILayout.Toggle(privateRoom, "Private room");
            if (GUILayout.Button(privateRoom ? "Create private room" : "Create public room")) _ = Online(true);
            if (GUILayout.Button("Find public rooms")) _ = FindPublicRooms();
            foreach (var room in publicRooms)
                if (GUILayout.Button("Join " + room.Name)) _ = Online(false, room.Id);
            GUILayout.Label("Join code");
            code = GUILayout.TextField(code, 12);
            if (!string.IsNullOrWhiteSpace(code) && GUILayout.Button("Join by code")) _ = Online(false);
        }

        void StartLocal(bool host)
        {
            SaveName();
            transport.SetConnectionData(host ? "127.0.0.1" : address.Trim(), Port, "0.0.0.0");
            bool started = host ? network.StartHost() : network.StartClient();
            wasListening = started;
            status = started ? (host ? "Hosting LAN on port 7777." : "Joining LAN…") : "Could not start LAN.";
        }

        void OnDestroy()
        {
            _ = LeaveVoice();
            if (network)
            {
                if (network.IsListening) network.Shutdown();
                Destroy(network.gameObject);
            }
            ClearAvatars();
        }
    }
}
