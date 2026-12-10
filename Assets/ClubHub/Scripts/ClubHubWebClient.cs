#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClubHub
{
    internal sealed class ClubHubWebClient : MonoBehaviour
    {
        [DllImport("__Internal")] static extern int ClubHubReadMotion(out float x, out float y, out float z, out float w);
        [DllImport("__Internal")] static extern void ClubHubSendPose(float x, float y, float z, float yaw, float pitch, float roll, string scene);
        [DllImport("__Internal")] static extern void ClubHubUpdateGaze(string label, int percent);
        [DllImport("__Internal")] static extern void ClubHubLeaveRoom();
        [DllImport("__Internal")] static extern void ClubHubStartRoomTracker();
        [DllImport("__Internal")] static extern void ClubHubStopRoomTracker();
        [DllImport("__Internal")] static extern int ClubHubRoomTrackerActive();
        [DllImport("__Internal")] static extern int ClubHubReadRoomTracker(out float x, out float y);
        [DllImport("__Internal")] static extern void ClubHubJoinTrackedRoom(string code);

        [DllImport("__Internal")] static extern int ClubHubReadHandJoints(int index, [Out] float[] joints);

        [DllImport("__Internal")] static extern int ClubHubIsRecording();
        [DllImport("__Internal")] static extern void ClubHubToggleRecording();

        internal static bool IsRecording => ClubHubIsRecording() != 0;
        internal static void ToggleRecording() => ClubHubToggleRecording();

        internal sealed class HandDwell
        {
            Collider target;
            float elapsed;
            bool fired;

            internal float Progress => Mathf.Clamp01(elapsed);

            internal void Reset()
            {
                target = null;
                elapsed = 0f;
                fired = false;
            }

            internal bool Select(Collider next)
            {
                if (target != next)
                {
                    Reset();
                    target = next;
                    return false;
                }
                if (fired) return false;
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .1f);
                return fired = elapsed >= 1f;
            }
        }

        readonly HandDwell roomKeyDwell = new();

        [DllImport("__Internal")] static extern void ClubHubSetFloatingCamera(int available);
        [DllImport("__Internal")] static extern void ClubHubCopyFloatingFrame(IntPtr texture, int width, int height);

        internal static bool HasFloatingCamera => instance && instance.floatingCamera;
        internal static void StartFloatingCamera()
        {
            if (!instance) return;
            if (instance.floatingCamera) instance.RemoveFloatingCamera();
            else instance.SpawnFloatingCamera();
        }

        Camera floatingCamera;
        Renderer cameraShell;
        RenderTexture cameraImage;
        IntPtr cameraTexture;
        Avatar cameraAvatar;
        Vector3 cameraGrabOffset;
        bool cameraHeld, pinched, pinchReady;
        float nextCameraFrame;
        readonly Transform[] handPalms = new Transform[2];

        void SpawnFloatingCamera()
        {
            var view = player.View.transform;
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .5f) forward = player.transform.forward;
            var right = Vector3.Cross(Vector3.up, forward);
            var position = view.position + forward * .9f + right * .47f;
            if (Physics.Linecast(view.position, position, out var hit))
                position = hit.point - (position - view.position).normalized * .09f;
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = "Floating recording camera";
            root.transform.SetParent(transform);
            root.transform.SetPositionAndRotation(position, Quaternion.LookRotation(view.position - position));
            root.transform.localScale = new Vector3(.20f, .13f, .12f);
            cameraShell = root.GetComponent<Renderer>();
            cameraShell.sharedMaterial = Resources.Load<Material>("ClubHubAvatar");
            floatingCamera = root.AddComponent<Camera>();
            floatingCamera.enabled = false;
            floatingCamera.fieldOfView = 72;
            floatingCamera.nearClipPlane = .03f;
            floatingCamera.farClipPlane = player.View.farClipPlane;
            floatingCamera.GetUniversalAdditionalCameraData().renderShadows = false;
            ClubHubSetFloatingCamera(1);
        }

        void RemoveFloatingCamera()
        {
            if (!floatingCamera) return;
            ClubHubSetFloatingCamera(0);
            Destroy(floatingCamera.gameObject);
            floatingCamera = null;
            if (cameraImage)
            {
                cameraImage.Release();
                Destroy(cameraImage);
                cameraImage = null;
            }
            if (cameraAvatar != null)
            {
                Destroy(cameraAvatar.Object.gameObject);
                cameraAvatar = null;
            }
            cameraHeld = pinched = pinchReady = false;
        }

        internal static bool TryGetHandReach(out float reach)
        {
            reach = 0;
            if (!instance) return false;
            int mode = ClubHubReadHandJoints(0, instance.handLandmarks);
            if (mode == 0) return false;
            var data = instance.handLandmarks;
            // Wrist depth from the PC pose. For a phone camera, apparent palm size gives approximate reach.
            reach = mode == 2 ? data[2] : .12f / Mathf.Max(.045f,
                Vector2.Distance(new Vector2(data[15], data[16]), new Vector2(data[51], data[52])));
            return true;
        }

        internal static bool TryGetMenuPinch(out float gap)
        {
            gap = 0f;
            if (!instance || !HandTrackingActive || !instance.handRoots[0] ||
                !instance.handRoots[0].activeSelf) return false;
            var joints = instance.handJoints;
            gap = Vector3.Distance(joints[0, 8].position, joints[0, 4].position) /
                Mathf.Max(.025f, Vector3.Distance(joints[0, 5].position, joints[0, 17].position));
            return true;
        }

        bool UpdateCameraGrab()
        {
            if (!floatingCamera || !HandTrackingActive || !handRoots[0] || !handRoots[0].activeSelf)
            {
                cameraHeld = pinched = pinchReady = false;
                return false;
            }
            Vector3 pointer = handJoints[0, 8].position;
            float palmWidth = Vector3.Distance(handJoints[0, 5].position, handJoints[0, 17].position);
            float gap = Vector3.Distance(pointer, handJoints[0, 4].position) / Mathf.Max(.025f, palmWidth);
            bool closed = gap < (pinched ? .58f : .38f);
            if (closed && !pinched && pinchReady &&
                Vector3.Distance(pointer, floatingCamera.transform.position) < .24f)
            {
                cameraHeld = true;
                cameraGrabOffset = floatingCamera.transform.position - pointer;
            }
            if (!closed)
            {
                cameraHeld = false;
                pinchReady = true;
            }
            pinched = closed;
            if (!cameraHeld) return false;
            var cameraPosition = pointer + cameraGrabOffset;
            var origin = player.View.transform.position;
            if (Physics.Linecast(origin, cameraPosition, out var hit) &&
                hit.collider.gameObject != floatingCamera.gameObject)
                cameraPosition = hit.point - (cameraPosition - origin).normalized * .07f;
            Vector3 aim = origin - Vector3.up * .32f - cameraPosition;
            if (aim.sqrMagnitude > .025f)
                floatingCamera.transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(aim, Vector3.up));
            return true;
        }

        internal static bool IsHoldingCamera => instance && instance.cameraHeld;

        void CaptureFloatingCamera()
        {
            if (!floatingCamera || !IsRecording || Time.unscaledTime < nextCameraFrame) return;
            nextCameraFrame = Time.unscaledTime + 1f / 15f;
            if (!cameraImage)
            {
                cameraImage = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32);
                cameraImage.Create();
                cameraTexture = cameraImage.GetNativeTexturePtr();
            }
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = cameraImage };
            if (!RenderPipeline.SupportsRenderRequest(floatingCamera, request)) return;

            cameraAvatar ??= CreateAvatar("Recording avatar", player.View.transform.position);
            var view = player.View.transform;
            cameraAvatar.Object.SetPositionAndRotation(view.position, Quaternion.Euler(0, view.eulerAngles.y, 0));
            cameraAvatar.Head.rotation = view.rotation;
            cameraAvatar.Object.gameObject.SetActive(true);
            cameraShell.enabled = false;
            try
            {
                RenderPipeline.SubmitRenderRequest(floatingCamera, request);
                ClubHubCopyFloatingFrame(cameraTexture, cameraImage.width, cameraImage.height);
            }
            finally
            {
                cameraAvatar.Object.gameObject.SetActive(false);
                cameraShell.enabled = true;
            }
        }

        static readonly int[] JointParents =
            { -1, 0, 1, 2, 3, 0, 5, 6, 7, 5, 9, 10, 11, 9, 13, 14, 15, 13, 17, 18, 19 };
        readonly float[] handLandmarks = new float[63];
        readonly GameObject[] handRoots = new GameObject[2];
        readonly Transform[,] handJoints = new Transform[2, 21];
        readonly Transform[,] handBones = new Transform[2, 21];

        [Serializable] sealed class Pose
        {
            public string id, scene;
            public float x, y, z, yaw, pitch, roll;
        }

        [Serializable] sealed class Packet
        {
            public string type, id;
            public Pose pose;
            public Pose[] players;
        }

        sealed class Avatar
        {
            public Transform Object, Head;
            public Vector3 Target;
            public Quaternion Rotation, HeadRotation;
            public string Scene;
        }

        static ClubHubWebClient instance;
        ClubHubPhoneHost gaze;
        ClubHubPlayer player;
        Camera secondEye;
        float nextPose, nextHud;
        readonly Dictionary<string, Avatar> avatars = new();
        string rosterId;
        bool roomTrackerRequested;
        GameObject roomKeyboard;
        Transform handCursor;
        TextMesh roomCodeLabel;
        string trackedRoomCode = "";
        readonly Dictionary<Collider, string> roomKeys = new();

        public static bool GazeActive => instance && instance.secondEye;
        public static void LeaveRoom() => ClubHubLeaveRoom();

        public static void Attach(ClubHubPlayer target)
        {
            WebGLInput.captureAllKeyboardInput = true;
            target.View.GetUniversalAdditionalCameraData().renderShadows = false;
            if (UniversalRenderPipeline.asset) UniversalRenderPipeline.asset.shadowDistance = 0f;
            if (!instance)
            {
                var root = new GameObject("ClubHub Web Bridge");
                DontDestroyOnLoad(root);
                instance = root.AddComponent<ClubHubWebClient>();
            }
            instance.RemoveFloatingCamera();
            instance.player = target;
            instance.gaze = ClubHubPhoneHost.GetOrCreate();
            instance.gaze.Attach(target);
            instance.secondEye = null;
            instance.RefreshAvatars();
        }

        public static bool Drive(ClubHubPlayer target)
        {
            if (!instance || instance.player != target) return false;
            int state = ClubHubReadMotion(out float x, out float y, out float z, out float w);
            if (state == 0) return false;
            if (!instance.secondEye) instance.SetUpEyes(target.View);
            bool active = instance.gaze.DriveGaze(target, new Quaternion(x, y, z, w), state == 2);
            if (Time.unscaledTime >= instance.nextHud)
            {
                instance.nextHud = Time.unscaledTime + .075f;
                ClubHubUpdateGaze(instance.gaze.GazeHint, instance.gaze.GazeProgress);
            }
            return active;
        }

        internal static void OpenRoomKeyboard()
        {
            if (!instance || instance.roomTrackerRequested) return;
            instance.roomTrackerRequested = true;
            ClubHubStartRoomTracker();
        }

        internal static bool HandTrackingActive => ClubHubRoomTrackerActive() != 0;

        internal static void ToggleHandTracking()
        {
            if (HandTrackingActive) ClubHubStopRoomTracker();
            else ClubHubStartRoomTracker();
        }

        internal static bool TryReadHandRay(Camera view, out Ray ray)
        {
            int sample = ClubHubReadRoomTracker(out float x, out float y);
            ray = sample >= 3 ? view.ViewportPointToRay(new Vector3(x, 1f - y, 0)) : default;
            return sample >= 3;
        }

        internal static bool DriveRoomKeyboard(Camera view, out string hint)
        {
            hint = null;
            if (!instance || !instance.roomTrackerRequested) return false;
            return instance.UpdateRoomKeyboard(view, out hint);
        }

        bool UpdateRoomKeyboard(Camera view, out string hint)
        {
            int sample = ClubHubReadRoomTracker(out float x, out float y);
            hint = "Hold + on a key";
            if (sample < 0 && !roomKeyboard)
            {
                roomTrackerRequested = false;
                return false;
            }
            if (sample < 2 && !roomKeyboard)
            {
                hint = "Loading MediaPipe…";
                return true;
            }
            if (!roomKeyboard) SpawnRoomKeyboard(view);
            Ray ray = view.ViewportPointToRay(new Vector3(x, 1f - y, 0));
            handCursor.gameObject.SetActive(sample >= 3);
            if (sample < 3) { roomKeyDwell.Reset(); return true; }

            var plane = new Plane(roomKeyboard.transform.forward, roomKeyboard.transform.position);
            handCursor.gameObject.SetActive(plane.Raycast(ray, out float distance));
            if (!handCursor.gameObject.activeSelf) { roomKeyDwell.Reset(); return true; }
            handCursor.position = ray.GetPoint(distance) - roomKeyboard.transform.forward * .04f;
            if (!Physics.Raycast(ray, out var hit, 3f) || !roomKeys.TryGetValue(hit.collider, out string key))
            {
                roomKeyDwell.Reset();
                return true;
            }
            if (!roomKeyDwell.Select(hit.collider)) return true;

            if (key == "Enter")
            {
                if (trackedRoomCode.Length != 4)
                {
                    ClubHubSign.SetFittedText(roomCodeLabel, "Enter all 4 digits", .029f, .55f, .075f);
                    return true;
                }
                ClubHubJoinTrackedRoom(trackedRoomCode);
                roomTrackerRequested = false;
                roomKeyDwell.Reset();
                roomKeys.Clear();
                roomKeyboard.SetActive(false);
                Destroy(roomKeyboard);
                roomKeyboard = null;
            }
            else
            {
                if (key == "Del" && trackedRoomCode.Length > 0)
                    trackedRoomCode = trackedRoomCode.Substring(0, trackedRoomCode.Length - 1);
                else if (key != "Del" && trackedRoomCode.Length < 4)
                    trackedRoomCode += key;
                ClubHubSign.SetFittedText(roomCodeLabel, trackedRoomCode.PadRight(4, '_'), .029f, .55f, .075f);
            }
            return true;
        }

        void SpawnRoomKeyboard(Camera view)
        {
            var head = view.transform;
            roomKeyboard = new GameObject("Room keypad");
            roomKeyboard.transform.SetParent(transform);
            roomKeyboard.transform.SetPositionAndRotation(head.position + head.forward * 1.15f, head.rotation);
            ClubHubWorldUI.AddPanel(roomKeyboard.transform, new Vector3(0, .04f, .045f), .76f, .89f);
            trackedRoomCode = "";
            var display = new GameObject("Room code display");
            display.transform.SetParent(roomKeyboard.transform, false);
            display.transform.localPosition = new Vector3(0, .35f, -.03f);
            roomCodeLabel = ClubHubSign.AddText(display, .029f);
            ClubHubSign.SetFittedText(roomCodeLabel, "Room code  ____", .029f, .55f, .075f);

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "Del", "0", "Enter" };
            for (int i = 0; i < keys.Length; i++)
            {
                var location = new Vector3((i % 3 - 1) * .19f, .22f - i / 3 * .17f, 0);
                roomKeys.Add(ClubHubPhoneHost.MakeMenuButton(roomKeyboard.transform, keys[i], location, .175f), keys[i]);
            }

            var cursor = new GameObject("Hand pointer");
            cursor.transform.SetParent(roomKeyboard.transform, false);
            handCursor = cursor.transform;
            ClubHubSign.AddText(cursor, .035f).text = "+";
        }

        void SetUpEyes(Camera head)
        {
            secondEye = new GameObject("Phone right eye").AddComponent<Camera>();
            secondEye.CopyFrom(head);
            secondEye.transform.SetParent(head.transform, false);
            secondEye.transform.localPosition = Vector3.right * .032f;
            head.rect = new Rect(0, 0, .5f, 1);
            secondEye.rect = new Rect(.5f, 0, .5f, 1);
            head.GetUniversalAdditionalCameraData().renderShadows = false;
            secondEye.GetUniversalAdditionalCameraData().renderShadows = false;
            head.allowMSAA = secondEye.allowMSAA = false;
        }

        void UpdateVirtualHands()
        {
            for (int hand = 0; hand < handRoots.Length; hand++)
            {
                int trackingSpace = secondEye ? ClubHubReadHandJoints(hand, handLandmarks) : 0;
                if (trackingSpace == 0)
                {
                    if (handRoots[hand]) handRoots[hand].SetActive(false);
                    continue;
                }

                if (!handRoots[hand])
                {
                    var root = new GameObject("Tracked hand " + hand);
                    root.transform.SetParent(transform, false);
                    handRoots[hand] = root;
                    var material = Resources.Load<Material>("ClubHubAvatar");
                    for (int joint = 0; joint < 21; joint++)
                    {
                        handJoints[hand, joint] = new GameObject("Hand joint").transform;
                        handJoints[hand, joint].SetParent(root.transform, false);
                        if (joint > 0 && (joint <= 4 || joint % 4 != 1))
                            handBones[hand, joint] = MakeHandPart(root.transform, material, .03f);
                    }
                    handPalms[hand] = MakeHandPart(root.transform, material, .08f);
                }

                handRoots[hand].SetActive(true);
                for (int joint = 0; joint < 21; joint++)
                {
                    int offset = joint * 3;
                    // Camera landmarks give relative depth within the hand, not distance from the phone.
                    float depth = Mathf.Clamp(1.05f + handLandmarks[offset + 2] * .65f, .85f, 1.25f);
                    var point = new Vector3(handLandmarks[offset], 1f - handLandmarks[offset + 1], depth);
                    var position = trackingSpace == 2
                        ? player.View.transform.position - Vector3.up * .32f +
                          player.transform.rotation * new Vector3(handLandmarks[offset],
                              handLandmarks[offset + 1], handLandmarks[offset + 2])
                        : player.View.ViewportToWorldPoint(point);
                    handJoints[hand, joint].position = position;
                    if (!handBones[hand, joint]) continue;
                    var parent = handJoints[hand, JointParents[joint]].position;
                    var axis = position - parent;
                    var bone = handBones[hand, joint];
                    bone.position = (parent + position) * .5f;
                    if (axis.sqrMagnitude > .000001f) bone.up = axis.normalized;
                    float width = joint <= 4 ? .029f : .031f - .003f * ((joint - 1) % 4);
                    bone.localScale = new Vector3(width, axis.magnitude + width * .72f, width);
                }
                var wrist = handJoints[hand, 0].position;
                var index = handJoints[hand, 5].position;
                var pinky = handJoints[hand, 17].position;
                var knuckles = (index + pinky) * .5f;
                Vector3 up = knuckles - wrist;
                Vector3 across = pinky - index;
                Vector3 normal = Vector3.Cross(across, up);
                var palm = handPalms[hand];
                palm.position = Vector3.Lerp(wrist, knuckles, .57f);
                if (normal.sqrMagnitude > .00000001f)
                    palm.rotation = Quaternion.LookRotation(normal, up);
                palm.localScale = new Vector3(Mathf.Max(.065f, across.magnitude * 1.53f),
                    Mathf.Max(.07f, up.magnitude * 1.64f), .043f);
            }
        }

        static Transform MakeHandPart(Transform parent, Material material, float size)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            part.transform.SetParent(parent, false);
            part.transform.localScale = Vector3.one * size;
            var renderer = part.GetComponent<Renderer>();
            if (material) renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        void LateUpdate()
        {
            if (!player) return;
            UpdateVirtualHands();
            UpdateCameraGrab();
            CaptureFloatingCamera();
            foreach (var avatar in avatars.Values)
            {
                if (!avatar.Object.gameObject.activeSelf) continue;
                float interpolation = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
                avatar.Object.position = Vector3.Lerp(avatar.Object.position, avatar.Target, interpolation);
                avatar.Object.rotation = Quaternion.Slerp(avatar.Object.rotation, avatar.Rotation, interpolation);
                avatar.Head.rotation = Quaternion.Slerp(avatar.Head.rotation, avatar.HeadRotation, interpolation);
            }

            if (Time.unscaledTime < nextPose) return;
            nextPose = Time.unscaledTime + .067f;
            Vector3 position = player.View.transform.position;
            Vector3 angles = player.View.transform.eulerAngles;
            ClubHubSendPose(position.x, position.y, position.z, angles.y, angles.x, angles.z, player.gameObject.scene.name);
        }

        // Called by the Web template with Unity SendMessage.
        public void ReceiveGameHub(string json)
        {
            var packet = JsonUtility.FromJson<Packet>(json);
            if (packet == null) return;
            switch (packet.type)
            {
                case "welcome":
                    ClearRoster();
                    rosterId = packet.id;
                    if (packet.players != null)
                        foreach (var pose in packet.players) UpdatePose(pose);
                    break;
                case "pose":
                    UpdatePose(packet.pose);
                    break;
                case "left":
                    if (avatars.Remove(packet.id, out var avatar)) Destroy(avatar.Object.gameObject);
                    break;
                case "disconnected":
                    ClearRoster();
                    break;
            }
        }

        void ClearRoster()
        {
            foreach (var avatar in avatars.Values) Destroy(avatar.Object.gameObject);
            avatars.Clear();
            rosterId = null;
        }

        void UpdatePose(Pose pose)
        {
            if (pose == null || string.IsNullOrEmpty(pose.id) || pose.id == rosterId) return;
            var target = new Vector3(pose.x, pose.y, pose.z);
            if (!avatars.TryGetValue(pose.id, out var avatar))
            {
                avatar = CreateAvatar("Remote avatar", target);
                avatars.Add(pose.id, avatar);
            }

            avatar.Target = target;
            avatar.Rotation = Quaternion.Euler(0, pose.yaw, 0);
            avatar.HeadRotation = Quaternion.Euler(pose.pitch, pose.yaw, pose.roll);
            avatar.Scene = pose.scene;
            avatar.Object.gameObject.SetActive(player && pose.scene == player.gameObject.scene.name);
        }

        Avatar CreateAvatar(string name, Vector3 target)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, true);
            root.position = target;
            var material = Resources.Load<Material>("ClubHubAvatar");
            var head = new GameObject("Remote head").transform;
            head.SetParent(root, false);
            AddPart(head, PrimitiveType.Sphere, Vector3.zero, Vector3.one * .3f, material);
            AddPart(root, PrimitiveType.Capsule, Vector3.down * .36f,
                new Vector3(.34f, .22f, .22f), material);

            var face = new MaterialPropertyBlock();
            face.SetColor("_BaseColor", new Color(.05f, .07f, .12f));
            foreach (float x in new[] { -.045f, .045f })
                AddPart(head, PrimitiveType.Sphere, new Vector3(x, .028f, .142f),
                    Vector3.one * .031f, material).SetPropertyBlock(face);
            AddPart(head, PrimitiveType.Sphere, new Vector3(0, -.044f, .144f),
                new Vector3(.055f, .016f, .024f), material).SetPropertyBlock(face);
            return new Avatar { Object = root, Head = head };
        }

        static Renderer AddPart(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale,
            Material material)
        {
            var part = GameObject.CreatePrimitive(shape);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<Renderer>();
            if (material) renderer.sharedMaterial = material;
            return renderer;
        }

        void RefreshAvatars()
        {
            foreach (var avatar in avatars.Values)
                avatar.Object.gameObject.SetActive(avatar.Scene == player.gameObject.scene.name);
        }
    }
}
#endif
