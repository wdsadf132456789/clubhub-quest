using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using Device = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace ClubHub
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ClubHubPlayer : MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField] Transform leftHand;
        [SerializeField] Transform rightHand;
        CharacterController body;
        Rigidbody held;
        bool heldGravity, remoteHold;
        bool vr, smoothTurn, wasGrip, wasTrigger, turnLatched;
        float pitch, vertical;
        Vector3 lastHand;
        Vector3 handVelocity;
        Vector3 grabOffset;
        string boardKey, boardText;
        ClubHubInteractable activeBoard;
        Vector2 menuScroll;
        LineRenderer pointer;
        UniversalRenderPipelineAsset pipeline;
        float originalScale;
        int originalMipLimit;
        bool graphicsApplied;
        readonly Collider[] grabTargets = new Collider[12];
        bool menu, wasMenu;
        string status;
        ClubHubRooms rooms;
        public Camera View => view;
        public Transform LeftHand => leftHand;
        public Transform RightHand => rightHand;
        public void DropHeldProp() => Release(Vector3.zero);

        public void SetNetworkSpawn(ulong slot)
        {
            Release(Vector3.zero);
            body.enabled = false;
            transform.position = new Vector3(-2 + (int)(slot % 4) * 2, .08f, slot % 8 < 4 ? -8.7f : -10.1f);
            body.enabled = true;
            vertical = 0f;
        }

        IEnumerator Start()
        {
            body = GetComponent<CharacterController>();
            rooms = GetComponent<ClubHubRooms>();
            if (gameObject.scene.name == "DormRoom" || gameObject.scene.name == "LoftDorm")
            {
                ClubHubSpawnCatalog.AddDeskApple(gameObject.scene);
                ClubHubInteractable.AddDrawer(GameObject.Find("Wardrobe")?.transform);
#if !UNITY_ANDROID || UNITY_EDITOR
                var panel = GameObject.Find("Polished mirror panel");
                if (panel) panel.AddComponent<ClubHubMirror>().Initialize(view);
#endif
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            ClubHubWebClient.Attach(this);
#elif !UNITY_ANDROID
            if (ClubHubPhoneHost.Active) ClubHubPhoneHost.Active.Attach(this);
#endif
            Application.targetFrameRate = 60;
#if UNITY_ANDROID
            moveWithRightStick = PlayerPrefs.GetInt("ClubHub.MoveWithRightStick") == 1;
#endif
            smoothTurn = PlayerPrefs.GetInt("ClubHub.SmoothTurn") == 1;
#if CLUBHUB_PCVR || UNITY_ANDROID
            var manager = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
            if (manager != null)
            {
                if (!manager.isInitializationComplete || manager.activeLoader == null)
                    yield return manager.InitializeLoader();
                if (manager.activeLoader != null)
                {
                    var displays = new List<XRDisplaySubsystem>();
                    SubsystemManager.GetSubsystems(displays);
                    if (!displays.Exists(display => display.running)) manager.StartSubsystems();
                    vr = displays.Exists(display => display.running);
                    var inputs = new List<XRInputSubsystem>();
                    SubsystemManager.GetSubsystems(inputs);
                    foreach (var input in inputs) input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                    if (vr) AddVRVisuals();
                    Application.targetFrameRate = -1;
                }
            }
            if (!vr) status =
#if UNITY_ANDROID
                "Quest tracking did not start. Launch ClubHub from the headset.";
#else
                "OpenXR did not start. Desktop controls are active.";
#endif
#endif
            if (!vr) ApplyGraphics(PlayerPrefs.GetInt("ClubHub.LowGraphics", 1) == 1);
            SetMenu(false);
            yield break;
        }

        void Update()
        {
            if (!body) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (ClubHubWebClient.Drive(this))
#elif !UNITY_ANDROID
            var phone = ClubHubPhoneHost.Active;
            if (!vr && phone && phone.Drive(this))
#endif
#if !UNITY_ANDROID
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) SetMenu(!menu);
                if (held) Release(Vector3.zero);
                Move(Vector2.zero, transform.forward, false);
            }
            else
#endif
            if (vr) UpdateVR();
            else UpdateDesktop();
            if (transform.position.y < -8) transform.position = Vector3.up * .15f + Vector3.back * 2;
        }

        void UpdateDesktop()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) SetMenu(!menu);
            if (menu) return;

            Vector2 look = mouse.delta.ReadValue() * .11f;
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            Move(Vector2.ClampMagnitude(new Vector2(x, z), 1f), transform.forward, keyboard.spaceKey.wasPressedThisFrame);
            rightHand.SetPositionAndRotation(view.transform.TransformPoint(.23f, -.23f, 1.05f), view.transform.rotation);
            leftHand.SetPositionAndRotation(view.transform.TransformPoint(-.23f, -.28f, .52f), view.transform.rotation);
            var ray = new Ray(view.transform.position, view.transform.forward);
            if (keyboard.eKey.wasPressedThisFrame) Interact(ray);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (held) Release(view.transform.forward * 3);
                else Grab(ray, 3f);
            }
            if (mouse.rightButton.wasPressedThisFrame) Release(view.transform.forward * 8);
        }

#if UNITY_ANDROID
        ClubHubQuestHand questLeft, questRight;
        UnityEngine.XR.Hands.XRHandSubsystem questHands;
        float nextHandLookup, stretchStart;
        bool moveWithRightStick, settingsStickLatched;
        int settingsSelection;
        TextMesh questSettings;
        Transform questTorso;
        TextMesh sleepPrompt;
        Collider bedCollider;
        bool wasSleepPressed, sleeping;
        Material sleepMaterial;

        void UpdateQuestTorso()
        {
            Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
            if (forward.sqrMagnitude > .02f) questTorso.rotation = Quaternion.LookRotation(forward);
            questTorso.position = view.transform.position - Vector3.up * .52f - questTorso.forward * .075f;
        }

        bool UpdateQuestSleep(Device left)
        {
            bool pressed = Pressed(left, CommonUsages.primaryButton);
            bool start = pressed && !wasSleepPressed;
            wasSleepPressed = pressed;
            if (!sleepPrompt) return sleeping;

            Vector3 head = view.transform.position;
            Vector3 nearBed = bedCollider.ClosestPoint(head);
            bool nearby = Vector3.ProjectOnPlane(head - nearBed, Vector3.up).sqrMagnitude <= 1f
                && Mathf.Abs(head.y - nearBed.y) < 1.7f;
            sleepPrompt.gameObject.SetActive(nearby && !menu && !sleeping);
            if (sleepPrompt.gameObject.activeSelf)
            {
                Vector3 facing = Vector3.ProjectOnPlane(sleepPrompt.transform.position - head, Vector3.up);
                if (facing.sqrMagnitude > .001f) sleepPrompt.transform.rotation = Quaternion.LookRotation(facing);
                if (start) StartCoroutine(QuestSleep());
            }
            return sleeping;
        }

        IEnumerator QuestSleep()
        {
            var shader = Resources.Load<Shader>("ClubHubScenery");
            if (!shader) yield break;

            sleeping = true;
            Release(Vector3.zero);
            sleepPrompt.gameObject.SetActive(false);
            var blackout = GameObject.CreatePrimitive(PrimitiveType.Quad);
            blackout.name = "Sleep blackout";
            var collider = blackout.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            blackout.transform.SetParent(view.transform, false);
            float distance = view.nearClipPlane + .12f;
            blackout.transform.localPosition = Vector3.forward * distance;
            blackout.transform.localScale = Vector3.one * (distance * 6f);
            if (!sleepMaterial)
            {
                sleepMaterial = new Material(shader);
                sleepMaterial.SetColor("_BaseColor", Color.black);
            }
            blackout.GetComponent<MeshRenderer>().sharedMaterial = sleepMaterial;
            yield return new WaitForSecondsRealtime(1.5f);
            Destroy(blackout);
            sleeping = false;
        }


        void UpdateQuestSettings(Vector2 stick, bool confirm)
        {
            if (Mathf.Abs(stick.y) < .25f) settingsStickLatched = false;
            if (!settingsStickLatched && Mathf.Abs(stick.y) > .65f)
            {
                settingsSelection = 1 - settingsSelection;
                settingsStickLatched = true;
            }

            if (confirm)
            {
                switch (settingsSelection)
                {
                    case 0:
                        moveWithRightStick = !moveWithRightStick;
                        PlayerPrefs.SetInt("ClubHub.MoveWithRightStick", moveWithRightStick ? 1 : 0);
                        break;
                    case 1:
                        SetMenu(false);
                        return;
                }
                PlayerPrefs.Save();
            }

            var movement = moveWithRightStick ? "Right stick" : "Left stick";
            questSettings.text = $"ClubHub Settings\n\n{(settingsSelection == 0 ? "> " : "  ")}Move: {movement}\n" +
                $"{(settingsSelection == 1 ? "> " : "  ")}Return to game\n\nStick: Select   Trigger: Confirm";
        }
        Vector3 stretchScale;
        bool leftWasPinched, stretching;

        void UpdateQuestStretch(bool leftPinch, bool rightPinch)
        {
            if (!held || remoteHold || (rooms && rooms.Listening) || !rightPinch || !leftPinch)
            {
                if (stretching && held) grabOffset = rightHand.InverseTransformPoint(held.position);
                stretching = false;
                return;
            }

            var leftPoint = questLeft.PinchPoint;
            var rightPoint = questRight.PinchPoint;
            float distance = Vector3.Distance(leftPoint, rightPoint);
            if (!stretching && !leftWasPinched && distance >= .08f)
            {
                foreach (var collider in held.GetComponentsInChildren<Collider>())
                {
                    if ((collider.ClosestPoint(leftPoint) - leftPoint).sqrMagnitude > .018f) continue;
                    stretching = true;
                    stretchStart = distance;
                    stretchScale = held.transform.localScale;
                    break;
                }
            }
            if (stretching)
                held.transform.localScale = stretchScale * Mathf.Clamp(distance / stretchStart, .5f, 2.5f);
        }
#endif

        void AddVRVisuals()
        {
            var material = Resources.Load<Material>("ClubHubAvatar");
            foreach (var hand in new[] { leftHand, rightHand })
            {
#if UNITY_ANDROID
                string side = hand == leftHand ? "Left" : "Right";
                var prefab = Resources.Load<GameObject>("QuestHands/" + side + "Hand");
                if (prefab)
                {
                    var visual = new ClubHubQuestHand(hand, prefab, hand == leftHand);
                    if (hand == leftHand) questLeft = visual;
                    else questRight = visual;
                    continue;
                }
#endif
                var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(marker.GetComponent<Collider>());
                marker.transform.SetParent(hand, false);
                marker.transform.localScale = Vector3.one * .105f;
                if (material) marker.GetComponent<Renderer>().sharedMaterial = material;
            }
#if UNITY_ANDROID
            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "Local Quest torso";
            var torsoCollider = torso.GetComponent<Collider>();
            torsoCollider.enabled = false;
            Destroy(torsoCollider);
            questTorso = torso.transform;
            questTorso.SetParent(transform, false);
            questTorso.localScale = new Vector3(.43f, .29f, .27f);
            var torsoRenderer = torso.GetComponent<MeshRenderer>();
            if (material) torsoRenderer.sharedMaterial = material;
            torsoRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            torsoRenderer.receiveShadows = false;
            UpdateQuestTorso();

            var bed = GameObject.Find("Bed frame");
            if (bed && bed.TryGetComponent(out bedCollider))
            {
                var label = new GameObject("Bed controls");
                label.transform.SetParent(transform, true);
                label.transform.position = bedCollider.bounds.center + Vector3.up * .86f;
                sleepPrompt = label.AddComponent<TextMesh>();
                sleepPrompt.anchor = TextAnchor.MiddleCenter;
                sleepPrompt.fontSize = 48;
                sleepPrompt.characterSize = .015f;
                sleepPrompt.text = "X to sleep in bed";
                label.SetActive(false);
            }
#endif
            pointer = rightHand.gameObject.AddComponent<LineRenderer>();
            pointer.startWidth = .006f;
            pointer.endWidth = .003f;
            pointer.positionCount = 2;
            if (material) pointer.sharedMaterial = material;
        }

        void UpdateVR()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            Pose(head, view.transform);
            Pose(left, leftHand);
            Pose(right, rightHand);
#if UNITY_ANDROID
            if (UpdateQuestSleep(left))
            {
                pointer.enabled = false;
                Move(Vector2.zero, view.transform.forward, false);
                return;
            }
            if ((questHands == null || !questHands.running) && Time.unscaledTime >= nextHandLookup)
            {
                nextHandLookup = Time.unscaledTime + 1f;
                questHands = ClubHubQuestHand.FindRunningSubsystem();
            }
            bool leftPinch = false, rightPinch = false;
            bool leftTracked = questLeft != null && questLeft.UpdatePose(questHands, left.isValid, out leftPinch);
            bool rightTracked = questRight != null && questRight.UpdatePose(questHands, right.isValid, out rightPinch);
#endif
            bool pressedMenu = Pressed(left, CommonUsages.menuButton) ||
                Pressed(left, CommonUsages.secondaryButton);
            if ((pressedMenu && !wasMenu) || Keyboard.current?.escapeKey.wasPressedThisFrame == true) SetMenu(!menu);
#if !UNITY_ANDROID
            if (Keyboard.current?.tKey.wasPressedThisFrame == true) ToggleTurning();
#endif
            wasMenu = pressedMenu;

            left.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 walk);
            right.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 turn);
#if UNITY_ANDROID
            if (moveWithRightStick) (walk, turn) = (turn, walk);
            bool trigger = Pressed(right, CommonUsages.triggerButton);
            bool triggerPressed = trigger && !wasTrigger;
            wasTrigger = trigger;
            if (menu && questSettings && questSettings.gameObject.activeSelf)
            {
                pointer.enabled = false;
                Move(Vector2.zero, view.transform.forward, false);
                UpdateQuestSettings(walk.sqrMagnitude > turn.sqrMagnitude ? walk : turn, triggerPressed);
                return;
            }
#else
            if (Mathf.Abs(turn.x) < .25f) turnLatched = false;
            if (!menu && Mathf.Abs(turn.x) > .65f && (smoothTurn || !turnLatched))
            {
                transform.RotateAround(view.transform.position, Vector3.up,
                    smoothTurn ? turn.x * 80f * Time.deltaTime : Mathf.Sign(turn.x) * 30f);
                turnLatched = true;
            }
#endif
            Move(menu || walk.sqrMagnitude < .04f ? Vector2.zero : walk, view.transform.forward, false);
            var ray = new Ray(rightHand.position, rightHand.forward);
#if UNITY_ANDROID
            const float rayLength = 3.5f;
            bool grabPressed = rightTracked ? rightPinch : trigger;
            if (!menu && grabPressed && !wasGrip)
            {
                bool nearProp = Grab(ray, .35f, rightHand, rightTracked ? questRight.PinchPoint : (Vector3?)null);
                if (!nearProp && !rightTracked) Interact(ray);
            }
            UpdateQuestStretch(leftTracked && leftPinch, rightTracked && rightPinch);
            leftWasPinched = leftPinch;
            if (!grabPressed && wasGrip) Release(Vector3.ClampMagnitude(handVelocity, 12f));
            wasGrip = grabPressed;
#else
            bool teleport = Pressed(left, CommonUsages.primaryButton);
            float rayLength = teleport ? 12f : 3.5f;
            bool grip = right.isValid && Pressed(right, CommonUsages.gripButton);
            bool trigger = Pressed(right, CommonUsages.triggerButton);
            if (!menu && grip && !wasGrip) Grab(ray, .35f);
            if (!grip && wasGrip) Release(Vector3.ClampMagnitude(handVelocity, 12f));
            if (!menu && trigger && !wasTrigger)
            {
                if (teleport) Teleport(ray);
                else Interact(ray);
            }
            wasGrip = grip;
            wasTrigger = trigger;
#endif
            pointer.enabled = right.isValid && !menu;
            pointer.SetPosition(0, ray.origin + ray.direction * .07f);
            pointer.SetPosition(1, Physics.Raycast(ray, out var aim, rayLength) ? aim.point : ray.GetPoint(rayLength));
        }

#if UNITY_ANDROID
        void LateUpdate()
        {
            if (questTorso) UpdateQuestTorso();
        }
#endif

        static bool Pressed(Device device, InputFeatureUsage<bool> usage) =>
            device.TryGetFeatureValue(usage, out bool active) && active;

        static void Pose(Device device, Transform target)
        {
            if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
                target.localPosition = position;
            if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
                target.localRotation = rotation;
        }

        void Move(Vector2 input, Vector3 forward, bool jump)
        {
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (body.isGrounded) vertical = jump ? 5.2f : -2f;
            vertical = Mathf.Max(vertical - 16f * Time.deltaTime, -24f);
            var movement = (forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x) * 3.8f;
            body.Move((movement + Vector3.up * vertical) * Time.deltaTime);
        }

        void Teleport(Ray ray)
        {
            if (TryGetTeleportFloor(ray, out Vector3 feet)) TeleportTo(feet);
        }

        internal bool TryGetTeleportFloor(Ray ray, out Vector3 feet)
        {
            feet = default;
            if (!Physics.Raycast(ray, out var hit, 12f) || hit.normal.y < .8f ||
                hit.collider.gameObject.name != "Walkable Floor") return false;
            feet = hit.point + Vector3.up * .06f;
            return !Physics.CheckCapsule(feet + Vector3.up * .35f, feet + Vector3.up * 1.35f, .28f);
        }

        internal bool TeleportTo(Vector3 feet)
        {
            if (!body.enabled) return false;
            body.enabled = false;
            transform.position = feet - Vector3.ProjectOnPlane(view.transform.position - transform.position, Vector3.up);
            body.enabled = true;
            vertical = 0f;
            return true;
        }

        void Interact(Ray ray)
        {
            if (Physics.Raycast(ray, out var hit, 3.5f))
                hit.collider.GetComponentInParent<ClubHubInteractable>()?.Use(this);
        }

        bool Grab(Ray ray, float reach, Transform gripTransform = null, Vector3? pinchPoint = null)
        {
            if (held) return true;
            Rigidbody target = null;
            if (vr)
            {
                Vector3 center = pinchPoint ?? (gripTransform ? gripTransform.position : rightHand.position);
                float radius = pinchPoint.HasValue ? .115f : .22f;
                int count = Physics.OverlapSphereNonAlloc(center, radius, grabTargets);
                float bestDistance = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    var collider = grabTargets[i];
                    if (!collider.attachedRigidbody || !collider.attachedRigidbody.GetComponent<ClubHubProp>())
                        continue;
                    float distance = (collider.ClosestPoint(center) - center).sqrMagnitude;
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    target = collider.attachedRigidbody;
                }
            }
            else if (Physics.Raycast(ray, out var hit, reach)) target = hit.rigidbody;
            if (!target || !target.TryGetComponent(out ClubHubProp prop)) return false;
            if (rooms && !rooms.TryGrab(prop, out remoteHold)) return true;
            held = target;
            heldGravity = held.useGravity;
            if (!remoteHold) held.useGravity = false;
            grabOffset = vr ? rightHand.InverseTransformPoint(held.position) : Vector3.zero;
            lastHand = rightHand.position;
            return true;
        }

        void FixedUpdate()
        {
            if (!held) return;
            handVelocity = (rightHand.position - lastHand) / Time.fixedDeltaTime;
            lastHand = rightHand.position;
            if (remoteHold) return;
            Vector3 destination = rightHand.TransformPoint(grabOffset);
#if UNITY_ANDROID
            if (stretching) destination = (questLeft.PinchPoint + questRight.PinchPoint) * .5f;
#endif
            held.linearVelocity = Vector3.ClampMagnitude((destination - held.position) * 16f, 11f);
        }

        void Release(Vector3 velocity)
        {
            if (!held) return;
            if (rooms) rooms.Release(held.GetComponent<ClubHubProp>(), velocity, remoteHold);
            if (!remoteHold)
            {
                held.useGravity = heldGravity;
                held.linearVelocity = velocity;
            }
            remoteHold = false;
            held = null;
        }

        void SetMenu(bool open)
        {
            menu = open;
#if UNITY_ANDROID
            if (vr && open && boardKey == null)
            {
                if (!questSettings)
                {
                    var panel = new GameObject("Quest settings");
                    panel.transform.SetParent(transform, true);
                    questSettings = panel.AddComponent<TextMesh>();
                    questSettings.anchor = TextAnchor.MiddleCenter;
                    questSettings.alignment = TextAlignment.Center;
                    questSettings.fontSize = 48;
                    questSettings.characterSize = .015f;
                }
                questSettings.transform.SetPositionAndRotation(
                    view.transform.position + view.transform.forward * .9f, view.transform.rotation);
                settingsSelection = 0;
                questSettings.gameObject.SetActive(true);
                UpdateQuestSettings(Vector2.zero, false);
                settingsStickLatched = true;
            }
            else if (questSettings) questSettings.gameObject.SetActive(false);
#endif
            if (!open)
            {
                boardKey = null;
                activeBoard = null;
            }
            Cursor.lockState = !vr && !open ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = vr || open;
            if (open) Release(Vector3.zero);
        }

        public void OpenBoard(string key, ClubHubInteractable board)
        {
            boardKey = key;
            SetMenu(true);
            activeBoard = board;
            boardText = PlayerPrefs.GetString("ClubHub.Board." + key);
        }

        public void Travel(string destination)
        {
            Release(Vector3.zero);
            if (rooms && rooms.Listening)
            {
                status = "Leave the room before using a portal.";
                return;
            }
            SceneManager.LoadScene(destination);
        }

        void ToggleTurning()
        {
            smoothTurn = !smoothTurn;
            PlayerPrefs.SetInt("ClubHub.SmoothTurn", smoothTurn ? 1 : 0);
        }

        void ApplyGraphics(bool low)
        {
            if (!graphicsApplied)
            {
                pipeline = UniversalRenderPipeline.asset;
                if (pipeline) originalScale = pipeline.renderScale;
                originalMipLimit = QualitySettings.globalTextureMipmapLimit;
                graphicsApplied = true;
            }
            if (pipeline) pipeline.renderScale = low ? Mathf.Min(.8f, originalScale) : originalScale;
            QualitySettings.globalTextureMipmapLimit = low ? 1 : 0;
            PlayerPrefs.SetInt("ClubHub.LowGraphics", low ? 1 : 0);
        }

        void OnDestroy()
        {
#if UNITY_ANDROID
            if (sleepMaterial) Destroy(sleepMaterial);
#endif
            if (!graphicsApplied) return;
            if (pipeline) pipeline.renderScale = originalScale;
            QualitySettings.globalTextureMipmapLimit = originalMipLimit;
        }

        void OnGUI()
        {
            if (!body || Screen.width < 1) return;
#if UNITY_ANDROID
            if (vr && questSettings && questSettings.gameObject.activeSelf) return;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            if (ClubHubWebClient.GazeActive) return;
#endif
            if (!menu)
            {
                if (vr) return;
                GUI.Label(new Rect(Screen.width / 2f - 5, Screen.height / 2f - 12, 20, 24), "+");
                GUI.Label(new Rect(16, 12, 560, 25), SceneManager.GetActiveScene().name + "   |   Esc menu");
                if (Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 3.5f))
                {
                    var item = hit.collider.GetComponentInParent<ClubHubInteractable>();
                    string prompt = item ? "E  " + item.Prompt :
                        hit.rigidbody && hit.rigidbody.GetComponent<ClubHubProp>() ? "Left click  Grab" : "";
                    GUI.Label(new Rect(Screen.width / 2f - 95, Screen.height / 2f + 20, 300, 24), prompt);
                }
                GUI.Label(new Rect(16, 36, 600, 25), status ?? "");
                return;
            }

            GUILayout.BeginArea(new Rect(20, 20, Mathf.Min(Screen.width - 40, 510), Screen.height - 40), GUI.skin.box);
            menuScroll = GUILayout.BeginScrollView(menuScroll);
            if (boardKey != null)
            {
                GUILayout.Label("Whiteboard");
                boardText = GUILayout.TextArea(boardText, 320, GUILayout.Height(110));
                if (GUILayout.Button("Save on this device"))
                {
                    PlayerPrefs.SetString("ClubHub.Board." + boardKey, boardText);
                    PlayerPrefs.Save();
                    if (activeBoard) activeBoard.RefreshBoard();
                    SetMenu(false);
                }
            }
            else
            {
                GUILayout.Label("ClubHub");
#if !UNITY_ANDROID
                if (vr && GUILayout.Button(smoothTurn ? "Turning · Smooth" : "Turning · Snap"))
                {
                    ToggleTurning();
                }
#endif
                bool low = PlayerPrefs.GetInt("ClubHub.LowGraphics", 1) == 1;
                if (!vr && GUILayout.Button(low ? "Graphics · Low" : "Graphics · Standard"))
                    ApplyGraphics(!low);
#if (!UNITY_WEBGL && !UNITY_ANDROID) || UNITY_EDITOR
                if (!vr && Application.platform != RuntimePlatform.Android)
                {
                    var phone = ClubHubPhoneHost.Active;
                    if (phone) phone.DrawMenu();
                    else if (GUILayout.Button("Host to Phone (VR Glasses Only)"))
                    {
                        phone = ClubHubPhoneHost.GetOrCreate();
                        phone.Attach(this);
                        phone.StartHosting();
                    }
                }
                if (rooms) rooms.DrawMenu();
#endif
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button("Return to game")) SetMenu(false);
            GUILayout.EndArea();
        }
    }
}
