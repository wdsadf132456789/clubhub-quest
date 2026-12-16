#if UNITY_ANDROID || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ClubHub
{
    // Same Cloudflare room and scene names as the browser bridge. The socket outlives scene players.
    public sealed class ClubHubGameHub : MonoBehaviour
    {
        public static string DisplayName
        {
            get => PlayerPrefs.GetString("ClubHub.Nameplate","PLAYER");
            set { PlayerPrefs.SetString("ClubHub.Nameplate",value); PlayerPrefs.Save(); }
        }

        ClubHubBoardwalk alley;
        // The range creates itself after scene load, so look it up instead of caching it on map change.
        ClubHubRange Range => ClubHubRange.Active && ClubHubRange.Active.gameObject.scene.name == Scene ? ClubHubRange.Active : null;
        ClubHubProp carried;
        readonly float[] motion=new float[11];
        readonly Dictionary<int,ClubHubProp> objects=new();

        internal bool Take(ClubHubProp prop)
        {
            if(prop.Body.isKinematic) return false;
            prop.Body.constraints=RigidbodyConstraints.None;
            if(Online && extras && prop.Id>0 && prop.Id<=5) carried=prop;
            return true;
        }

        float[] PropMotion()
        {
            if(!carried) return null;
            var body=carried.Body;
            var pos=body.position;
            var rot=body.rotation.eulerAngles;
            var v=body.linearVelocity;
            motion[0]=carried.Id;
            motion[1]=Round(pos.x); motion[2]=Round(pos.y); motion[3]=Round(pos.z);
            motion[4]=Round(rot.x); motion[5]=Round(rot.y); motion[6]=Round(rot.z);
            motion[7]=Round(v.x); motion[8]=Round(v.y); motion[9]=Round(v.z);
            motion[10]=body.useGravity ? 0 : 1;
            return motion;
        }

        const int Capacity = 8;
        const float Interval = .067f;
        const string Offline = "Create a room or enter a friend's code";
        static ClubHubGameHub instance;
        GameHubSocket link;
        readonly Dictionary<string, Guest> guests = new();
        string self, previousPose;
        Transform eyes, left, right;
        ClubHubLocalAvatar wearer;
        ClubHubVoice voice;
        float nextPose, lastSent;
        int voiceReceived;
        float nextVoiceLog;
        bool extras;
        readonly Motion outgoing = new() { type = "pose" };
        readonly float[] leftValues = new float[6], rightValues = new float[6];
        ulong lastLook = ulong.MaxValue;

        public bool Connecting => link != null && !Online;
        public bool Online => self != null;
        public string Code { get; private set; } = "";
        public string Status { get; private set; } = Offline;
        public int Count { get; private set; }
        public int Revision { get; private set; }
        public string Scene => outgoing.scene;
        public string VoiceLabel => voice ? voice.Label : "Voice: Off";
        public void CycleVoice() => voice?.Cycle();

        [Serializable] sealed class Motion
        {
            public string type, scene, look;
            public float x, y, z, yaw, pitch, roll;
            public float[] left, right, prop;
            public int[] best;
            public string label;
        }

        // GameHub assigns IDs. Never accept names, asset paths or object references from peers.
#pragma warning disable CS0649
        [Serializable] sealed class Remote
        {
            public string id, scene, look;
            public float x, y, z, yaw, pitch, roll;
            public float[] left, right, prop;
            public int[] best;
            public string label;
        }
        [Serializable] sealed class Packet
        {
            public string type, id;
            public int count;
            public bool avatarV1;
            public Remote[] players;
            public Remote pose;
        }
#pragma warning restore CS0649

        internal static ClubHubGameHub Attach(ClubHubPlayer player, ClubHubLocalAvatar avatar)
        {
            if (!instance)
            {
                instance = new GameObject("Quest GameHub").AddComponent<ClubHubGameHub>();
                DontDestroyOnLoad(instance.gameObject);
                instance.voice = instance.gameObject.AddComponent<ClubHubVoice>();
            }
            instance.Bind(player.View.transform,player.LeftHand,player.RightHand,avatar,player.gameObject.scene.name);
            return instance;
        }

        public void Bind(Transform view, Transform leftHand, Transform rightHand, ClubHubLocalAvatar avatar, string scene)
        {
            eyes = view;
            left = leftHand;
            right = rightHand;
            wearer = avatar;
            carried=null;
            objects.Clear();
            foreach(var item in FindObjectsByType<ClubHubProp>(FindObjectsSortMode.None))
                if(item.gameObject.scene.name==scene && item.Id>0) objects[item.Id]=item;
            alley=scene=="NeonLanes" ? FindFirstObjectByType<ClubHubBoardwalk>() : null;
            outgoing.scene = scene;
            previousPose = null;
            nextPose = 0;
            foreach (var guest in guests.Values) guest.Show(guest.Map == scene, true);
            Revision++;
        }

        public static bool IsCode(string value)
        {
            if (value == null || value.Length != 4) return false;
            foreach (char c in value) if (c < '0' || c > '9') return false;
            return true;
        }

        public void Create() => StartRoom(null);
        public void Join(string code)
        {
            if (IsCode(code)) StartRoom(code);
        }

        void StartRoom(string code)
        {
            if (link != null) return;
            Code = code ?? "";
            Status = code == null ? "Creating room..." : "Joining " + code + "...";
            Revision++;
            try { link = new GameHubSocket(code); }
            catch (Exception) { Leave("Could not start connection. Try again."); }
        }

        public void Leave() => Leave(Offline);

        void Leave(string message)
        {
            voice?.Disconnect();
            link?.Dispose();
            link = null;
            foreach (var guest in guests.Values) guest.Remove();
            guests.Clear();
            self = previousPose = null;
            Count = 0;
            carried=null;
            extras = false;
            lastLook = ulong.MaxValue;
            Status = message;
            Revision++;
        }

        public int InMap(string map)
        {
            int n = 0;
            foreach (var guest in guests.Values) if (guest.Map == map) n++;
            return n;
        }

        void Update()
        {
            if (link == null) return;
            // Do not draw the previous room's peers while a new scene is loading.
            if (!eyes)
            {
                foreach (var guest in guests.Values) guest.Show(false,false);
                return;
            }
            try
            {
                for (int i = 0; i < 24 && link.TryRead(out var message); ++i)
                {
                    if (message.Closed) { Leave("Connection closed. Choose rejoin to reconnect."); return; }
                    if (message.Voice != null) { ReceiveVoice(message.Voice); continue; }
                    Receive(JsonUtility.FromJson<Packet>(message.Text));
                }
                if (Online) voice?.Tick(link);
                float now = Time.realtimeSinceStartup;
                if (Online && now >= nextPose)
                {
                    nextPose = now + Interval;
                    // A voice frame may still be in flight; retry the pose next frame instead of skipping 67 ms.
                    if (!SendPose(now)) nextPose = now;
                }
                if (Online) link.FlushVoice();
            }
            catch (Exception ex) when (ex is System.Net.WebSockets.WebSocketException || ex is System.IO.IOException ||
                ex is System.Net.Http.HttpRequestException || ex is OperationCanceledException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is System.Net.Sockets.SocketException)
            {
                Leave(Online ? "Connection lost. Choose rejoin to reconnect." :
                    Code.Length == 4 ? "Check code or Wi-Fi. Room may be full or expired." : "Could not create room. Check Wi-Fi.");
            }
        }

        void LateUpdate()
        {
            if (!Online || !eyes) return;
            float smoothing = 1 - Mathf.Exp(-16 * Time.unscaledDeltaTime);
            foreach (var guest in guests.Values) guest.Animate(smoothing,eyes.position);
        }

        bool SendPose(float now)
        {
            var p = eyes.position;
            var a = eyes.eulerAngles;
            outgoing.x = Round(p.x); outgoing.y = Round(p.y); outgoing.z = Round(p.z);
            outgoing.yaw = Mathf.Round(a.y); outgoing.pitch = Mathf.Round(a.x); outgoing.roll = Mathf.Round(a.z);
            if (extras && wearer)
            {
                if (lastLook != wearer.Look.Bits)
                {
                    lastLook = wearer.Look.Bits;
                    outgoing.look = wearer.Look.Code;
                }
                outgoing.left = Hand(left,p,leftValues);
                outgoing.right = Hand(right,p,rightValues);
            }
            else
            {
                outgoing.look = null;
                outgoing.left = outgoing.right = null;
            }

            outgoing.label=extras ? DisplayName : null;
            outgoing.prop=extras ? PropMotion() : null;
            var range=Range;
            outgoing.best=!extras ? null : alley ? alley.Best : range ? range.Best : null;
            string json = JsonUtility.ToJson(outgoing);
            if (json == previousPose && now - lastSent < 2) return true;
            if (!link.Send(json)) return false;
            if(carried && carried.Body.useGravity) carried=null;
            previousPose = json;
            lastSent = now;
            return true;
        }

        static float Round(float v) => Mathf.Round(v*100) * .01f;

        static float[] Hand(Transform hand, Vector3 head, float[] values)
        {
            if (!hand || (hand.position-head).sqrMagnitude > 4f) return null;
            var pos = hand.position;
            var rot = hand.eulerAngles;
            values[0] = Round(pos.x); values[1] = Round(pos.y); values[2] = Round(pos.z);
            values[3] = Mathf.Round(rot.x); values[4] = Mathf.Round(rot.y); values[5] = Mathf.Round(rot.z);
            return values;
        }

        void Receive(Packet packet)
        {
            if (packet == null) return;
            switch (packet.type)
            {
                case "welcome":
                    if (Online || string.IsNullOrEmpty(packet.id)) return;
                    Code = link.Code;
                    self = packet.id;
                    extras = packet.avatarV1;
                    Status = "Room " + Code;
                    nextPose = 0;
                    if (packet.players != null)
                        foreach (var pose in packet.players) Apply(pose);
                    break;
                case "pose":
                    if (Online) Apply(packet.pose);
                    return;
                case "left":
                    if (packet.id != null && guests.Remove(packet.id,out var old)) old.Remove();
                    break;
                case "presence": break;
                default: return;
            }
            Count = Mathf.Clamp(packet.count,1,Capacity);
            Revision++;
        }

        void Apply(Remote pose)
        {
            if (pose == null || string.IsNullOrEmpty(pose.id) || pose.id == self ||
                pose.scene is not ("DormRoom" or "ClubCenter" or "PracticeRoom" or "LoungeRoom" or "LoftDorm" or "NeonLanes" or "CoralCove" or "ShootingRange")) return;
            if (!guests.TryGetValue(pose.id,out var guest))
            {
                if (guests.Count >= Capacity - 1) return;
                guests[pose.id] = guest = new Guest(transform);
            }
            bool changed = guest.Map != pose.scene;
            guest.Accept(pose);
            if(pose.scene==Scene && alley) alley.Merge(pose.best);
            else if(pose.scene==Scene && Range is { } range) range.Merge(pose.best);
            guest.SyncProp(pose.scene==Scene ? pose.prop : null,objects,carried);
            if (changed)
            {
                guest.Show(guest.Map == Scene,true);
                Revision++;
            }
        }

        void ReceiveVoice(byte[] data)
        {
            if (!voice || !voice.CanListen || data == null || data.Length <= 36) return;
            string id = Encoding.ASCII.GetString(data,0,36);
            if (id == self) return;
            if (guests.TryGetValue(id,out var guest))
            {
                guest.AcceptVoice(data,36,data.Length-36);
                voiceReceived++;
                if (voiceReceived == 1 || Time.unscaledTime >= nextVoiceLog)
                {
                    nextVoiceLog = Time.unscaledTime + 5f;
                    Debug.Log($"[ClubHubGameHub] received voice frames={voiceReceived} last={data.Length - 36} bytes from {id}");
                }
            }
        }

        void OnApplicationPause(bool paused)
        {
            // The microphone permission dialog pauses the app; stay in the room for it.
            if (paused && link != null && !(voice && voice.PermissionPending)) Leave("Room paused. Choose rejoin when ready.");
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            Leave();
        }

        sealed class Guest
        {
            Rigidbody shared;
            readonly TextMesh plate;
            readonly Transform root;
            ClubHubVoicePlayer voicePlayer;
            float voiceLevel, voiceUntil;
            string label;

            public void SyncProp(float[] state,Dictionary<int,ClubHubProp> objects,ClubHubProp mine)
            {
                ClubHubProp prop=null;
                if(state!=null && state.Length==11) objects.TryGetValue((int)state[0],out prop);
                if(shared && (!prop || prop.Body!=shared)) Drop();
                if(!prop || mine==prop) return;
                shared=prop.Body;
                shared.constraints=RigidbodyConstraints.None;
                shared.isKinematic=true;
                shared.position=new Vector3(state[1],state[2],state[3]);
                shared.rotation=Quaternion.Euler(state[4],state[5],state[6]);
                if(state[10]==0)
                {
                    var item=shared;
                    Drop();
                    item.linearVelocity=Vector3.ClampMagnitude(new Vector3(state[7],state[8],state[9]),12);
                }
            }

            void Drop()
            {
                if(shared) { shared.isKinematic=false; shared.useGravity=true; }
                shared=null;
            }

            readonly ClubHubLocalAvatar avatar;
            readonly Transform anchor;
            Transform l, r;
            Pose head, leftPose, rightPose;
            bool sameMap;
            string look;
            public string Map { get; private set; }

            public Guest(Transform parent)
            {
                root = parent;
                avatar = new GameObject("Room guest").AddComponent<ClubHubLocalAvatar>();
                avatar.transform.SetParent(parent,false);
                avatar.Initialize(default);
                var sign=new GameObject("Nameplate");
                sign.transform.SetParent(avatar.transform,false);
                plate=ClubHubSign.AddText(sign,.038f);
                plate.color=new Color(.68f,1f,.96f);
                anchor = new GameObject("Head target").transform;
                anchor.SetParent(avatar.transform,false);
            }

            public void Accept(Remote pose)
            {
                Map = pose.scene;
                string name=string.IsNullOrEmpty(pose.label) ? "PLAYER" : pose.label;
                if(label!=name)
                {
                    label=name;
                    ClubHubSign.SetFittedText(plate,label,.038f,.75f,.11f);
                }
                head = new Pose(new Vector3(pose.x,pose.y,pose.z),Quaternion.Euler(pose.pitch,pose.yaw,pose.roll));
                if (look != pose.look)
                {
                    look = pose.look;
                    AvatarLook.TryParse(look,out var outfit);
                    avatar.Equip(outfit);
                }
                SetHand(ref l,ref leftPose,pose.left,true);
                SetHand(ref r,ref rightPose,pose.right,false);
            }

            void SetHand(ref Transform hand, ref Pose target, float[] values, bool isLeft)
            {
                if (values == null || values.Length != 6)
                {
                    if (hand) hand.gameObject.SetActive(false);
                    return;
                }
                target = new Pose(new Vector3(values[0],values[1],values[2]),Quaternion.Euler(values[3],values[4],values[5]));
                if (!hand)
                {
                    string side = isLeft ? "Left" : "Right";
                    hand = new GameObject(side + " hand").transform;
                    hand.SetParent(avatar.transform,false);
#if UNITY_ANDROID
                    var model = Resources.Load<GameObject>("QuestHands/" + side + "Hand");
                    if (model) new ClubHubQuestHand(hand,model,isLeft).UpdatePose(null,true,out _);
#endif
                    hand.gameObject.SetActive(false);
                }
                if (!hand.gameObject.activeSelf)
                {
                    hand.SetPositionAndRotation(target.position,target.rotation);
                    hand.gameObject.SetActive(true);
                }
            }

            public void Show(bool here, bool snap)
            {
                sameMap = here;
                if (!here) avatar.gameObject.SetActive(false);
                else if (snap) Animate(1,Vector3.positiveInfinity);
            }

            public void AcceptVoice(byte[] data,int offset,int count)
            {
                if (voicePlayer == null) voicePlayer = new ClubHubVoicePlayer(root);
                float rms = voicePlayer.Enqueue(data,offset,count);
                voiceLevel = Mathf.Clamp01(rms * 9f);
                voiceUntil = Time.unscaledTime + count / (float)ClubHubVoiceCodec.Rate + .2f;
            }

            public void Animate(float t,Vector3 viewer)
            {
                if (!sameMap) return;
                // Joining at the same spawn must not put another face inside the local view.
                bool visible = (head.position - viewer).sqrMagnitude > .09f;
                if (avatar.gameObject.activeSelf != visible) avatar.gameObject.SetActive(visible);
                if (!visible) return;
                avatar.SetSpeaking(Time.unscaledTime < voiceUntil ? voiceLevel : 0f);
                if ((anchor.position - head.position).sqrMagnitude > 4f) t = 1;
                Move(anchor,head,t);
                avatar.Follow(anchor);
                plate.transform.position=anchor.position+Vector3.up*.39f;
                if(float.IsFinite(viewer.x))
                    plate.transform.rotation=Quaternion.LookRotation(plate.transform.position-viewer,Vector3.up);
                if (l) Move(l,leftPose,t);
                if (r) Move(r,rightPose,t);
            }

            static void Move(Transform target, Pose pose, float t) =>
                target.SetPositionAndRotation(Vector3.Lerp(target.position,pose.position,t),
                    Quaternion.Slerp(target.rotation,pose.rotation,t));

            public void Remove()
            {
                Drop();
                voicePlayer?.Dispose();
                voicePlayer = null;
                avatar.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(avatar.gameObject);
                else DestroyImmediate(avatar.gameObject);
            }
        }
    }
}
#endif
