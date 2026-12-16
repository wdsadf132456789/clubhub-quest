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
        readonly Collider[] bodyOverlap = new Collider[16];
        float nextBodyScan;
        bool wasFire;
        bool heldGravity, remoteHold;
        bool vr, smoothTurn, wasGrip, wasTrigger, turnLatched;
        float pitch, vertical;
        readonly Vector3[] throwPositions = new Vector3[12];
        readonly double[] throwTimes = new double[12];
        int throwCount, throwNext;
        bool throwingWithPinch;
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
            nextBodyScan = 0;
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
            // Honor the maple texture's anisotropy at shallow viewing angles.
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            moveWithRightStick = PlayerPrefs.GetInt("ClubHub.MoveWithRightStick") == 1;
            questGravity = Mathf.Clamp(PlayerPrefs.GetFloat("ClubHub.QuestGravity", 1f), .5f, 2f);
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
                    if (vr)
                    {
                        AddVRVisuals();
#if UNITY_ANDROID
                        if (gameObject.scene.name == "ClubCenter")
                            playground = ClubHubQuestPlayground.InScene(gameObject.scene);
#endif
                    }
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
#if !UNITY_ANDROID
            if (!vr) ApplyGraphics(PlayerPrefs.GetInt("ClubHub.LowGraphics", 1) == 1);
#endif
            SetMenu(false);
            yield break;
        }

        void Update()
        {
            if (!body) return;
            IgnorePropCollisions();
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
                if (held && ClubHubRange.IsBlaster(held)) ClubHubRange.Fire(held, ray);
                else if (held) Release(view.transform.forward * 3);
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
        TextMesh questSettings, settingsTitle, settingsHint;
        ClubHubLocalAvatar questAvatar;
        ClubHubWardrobe wardrobe;
        ClubHubGameHub gameHub;
        ClubHubRoomMenu roomMenu;
        int roomRevision;
        bool avatarSettings, roomSettings;
        TextMesh sleepPrompt;
        Collider bedCollider;
        bool wasSleepPressed, sleeping;
        Material sleepMaterial;

        ClubHubQuestPlayground playground;
        bool leftClimbing, rightClimbing, lastClimbLeft, lastClimbRight, ridingSwing, lastSwingButton;
        Vector3 leftClimbAnchor, rightClimbAnchor, lastSwingSeat;

        bool UpdateQuestPlayground(Device left, Device right, Vector2 leftStick)
        {
            if (!playground) return false;

            bool leftTrigger = left.isValid && Pressed(left, CommonUsages.triggerButton);
            bool rightTrigger = right.isValid && Pressed(right, CommonUsages.triggerButton);
            bool swingButton = left.isValid && Pressed(left, CommonUsages.primaryButton);
            bool nearSwing = playground.ShowPrompt(view.transform.position, ridingSwing, menu);
            bool pressedX = swingButton && !lastSwingButton && !menu;
            lastSwingButton = swingButton;

            if (pressedX && (nearSwing || ridingSwing))
            {
                ridingSwing = !ridingSwing;
                if (ridingSwing)
                {
                    Release(Vector3.zero);
                    leftClimbing = rightClimbing = false;
                    lastSwingSeat = playground.Seat;
                    Vector3 feet = transform.position;
                    Vector3 head = view.transform.position;
                    Vector3 move = lastSwingSeat - new Vector3(head.x, feet.y, head.z);
                    body.Move(move - Vector3.up * .32f);
                }
                else
                {
                    playground.Park();
                    body.Move(Vector3.forward * .55f);
                }
            }

            bool attachLeft = leftTrigger && !lastClimbLeft;
            bool attachRight = rightTrigger && !lastClimbRight;
            lastClimbLeft = leftTrigger;
            lastClimbRight = rightTrigger;

            if (ridingSwing)
            {
                Vector3 seat = playground.Pump(menu ? 0f : leftStick.y);
                body.Move(seat - lastSwingSeat);
                lastSwingSeat = seat;
                vertical = 0f;
                return true;
            }

            leftClimbing &= leftTrigger && !menu;
            rightClimbing &= rightTrigger && !menu;
            if (!menu && !held)
            {
                if (attachLeft && playground.CanGrip(leftHand.position))
                {
                    leftClimbing = true;
                    leftClimbAnchor = leftHand.position;
                }
                if (attachRight && playground.CanGrip(rightHand.position))
                {
                    rightClimbing = true;
                    rightClimbAnchor = rightHand.position;
                }
            }
            if (!leftClimbing && !rightClimbing) return false;

            Vector3 pull = Vector3.zero;
            if (leftClimbing) pull += leftClimbAnchor - leftHand.position;
            if (rightClimbing) pull += rightClimbAnchor - rightHand.position;
            if (leftClimbing && rightClimbing) pull *= .5f;
            body.Move(Vector3.ClampMagnitude(pull, 4f * Time.deltaTime));
            vertical = 0f;
            return true;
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


        bool questSpawnMenu, gravityStickLatched, wasQuestJump;
        float questGravity = 1f;
        string questSpawnMessage;

        ClubHubInteractable closet, pulling;
        float pullStart, pullValue;
        internal void BeginPull(ClubHubInteractable drawer)
        {
            pulling=drawer;
            pullStart=drawer.transform.parent.InverseTransformPoint(rightHand.position).z;
            pullValue=drawer.DrawerOpening;
        }

        internal void OpenCloset(ClubHubInteractable cabinet)
        {
            SetMenu(true);
            closet=cabinet;
            closet.SetOpen(true);
            avatarSettings=true;
            wardrobe.Open(questAvatar);
            RefreshQuestMenu();
        }

        const string Keys="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-_";
        bool editingName,keyLatch;
        int keyIndex;
        string draft;
        void NameInput(Vector2 stick,bool confirm,bool back)
        {
            if (stick.sqrMagnitude<.09f) keyLatch=false;
            if(back) editingName=false;
            else if(confirm)
            {
                if(keyIndex==39 && draft.Length>0)
                {
                    ClubHubGameHub.DisplayName=draft;
                    editingName=false;
                }
                else if(keyIndex==38 && draft.Length>0) draft=draft.Substring(0,draft.Length-1);
                else if(keyIndex<Keys.Length && draft.Length<14) draft+=Keys[keyIndex];
            }
            else if(!keyLatch && stick.sqrMagnitude>.42f)
            {
                keyLatch=true;
                int step=Mathf.Abs(stick.x)>Mathf.Abs(stick.y) ? (stick.x>0?1:-1) : (stick.y>0?-8:8);
                keyIndex=(keyIndex+40+step)%40;
            }
            else return;
            settingsStickLatched=true;
            RefreshQuestMenu();
        }

        void UpdateQuestSettings(Vector2 stick, bool confirm)
        {
            bool redraw = confirm || gameHub.Revision != roomRevision;
            int rows = questSpawnMenu ? ClubHubSpawnCatalog.Names.Length + 1 : 8;
            if (Mathf.Abs(stick.y) < .25f) settingsStickLatched = false;
            if (!settingsStickLatched && Mathf.Abs(stick.y) > .65f)
            {
                settingsSelection = (settingsSelection + (stick.y < 0 ? 1 : rows - 1)) % rows;
                settingsStickLatched = true;
                redraw = true;
            }

            if (Mathf.Abs(stick.x) < .25f) gravityStickLatched = false;
            if (!questSpawnMenu && settingsSelection == 4 &&
                !gravityStickLatched && Mathf.Abs(stick.x) > .65f)
            {
                questGravity = Mathf.Clamp(questGravity + Mathf.Sign(stick.x) * .25f, .5f, 2f);
                PlayerPrefs.SetFloat("ClubHub.QuestGravity", questGravity);
                PlayerPrefs.Save();
                gravityStickLatched = true;
                redraw = true;
            }

            if (confirm && questSpawnMenu)
            {
                if (settingsSelection == ClubHubSpawnCatalog.Names.Length)
                {
                    questSpawnMenu = false;
                    settingsSelection = 3;
                }
                else
                {
                    var forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
                    var origin = view.transform.position;
                    var position = origin + forward * 1.25f;
                    if (forward == Vector3.zero ||
                        Physics.SphereCast(origin, .25f, forward, out _, 1.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        !Physics.Raycast(position, Vector3.down, out var surface, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        questSpawnMessage = "Face a clear spot to spawn";
                    else
                    {
                        bool npc = ClubHubSpawnCatalog.Names[settingsSelection] == "NPC";
                        ClubHubSpawnCatalog.Spawn(settingsSelection, surface.point + Vector3.up * (npc ? 0f : .25f), gameObject.scene, -forward);
                        questSpawnMessage = "";
                    }
                }
            }
            else if (confirm)
            {
                switch (settingsSelection)
                {
                    case 0:
                        moveWithRightStick = !moveWithRightStick;
                        PlayerPrefs.SetInt("ClubHub.MoveWithRightStick", moveWithRightStick ? 1 : 0);
                        PlayerPrefs.Save();
                        break;
                    case 1:
                        editingName=true;
                        draft=ClubHubGameHub.DisplayName;
                        keyIndex=39;
                        keyLatch=true;
                        break;
                    case 2:
                        ClubHubMusic.Cycle();
                        break;
                    case 3:
                        questSpawnMenu = true;
                        questSpawnMessage = "";
                        settingsSelection = 0;
                        break;
                    case 5:
                        roomSettings = true;
                        roomMenu.Open(gameHub,this);
                        break;
                    case 6:
                        gameHub.CycleVoice();
                        break;
                    case 7:
                        SetMenu(false);
                        return;
                }
            }

            if (redraw) RefreshQuestMenu();
        }

        void RefreshQuestMenu()
        {
            wardrobe.gameObject.SetActive(avatarSettings);
            roomRevision = gameHub.Revision;
            roomMenu.gameObject.SetActive(roomSettings);
            bool subMenu = avatarSettings || roomSettings;
            settingsTitle.gameObject.SetActive(!subMenu);
            settingsHint.gameObject.SetActive(!subMenu);
            if (subMenu)
            {
                questSettings.text = "";
                return;
            }
            string Row(int i, string label) => (settingsSelection == i
                ? "<color=#79FDE3>›  " + label + "  ‹</color>" : label) + "\n";
            var hint = "Stick to select     •     Trigger to confirm";
            string options;
            if(editingName)
            {
                settingsTitle.text=draft+"_";
                options="";
                for(int i=0;i<40;i++)
                {
                    string key=i==39 ? "OK" : i==38 ? "DEL" : Keys[i].ToString();
                    options+=(i==keyIndex ? "<color=#79FDE3>["+key+"]</color>" : " "+key+" ")+(i%8==7 ? "\n" : "   ");
                }
                hint="Stick to move   •   Trigger to type   •   OK saves   •   B cancels";
            }
            else if (questSpawnMenu)
            {
                settingsTitle.text = "SPAWN ITEMS";
                options = "";
                for (int i = 0; i < ClubHubSpawnCatalog.Names.Length; i++)
                    options += Row(i, ClubHubSpawnCatalog.Names[i]);
                options += Row(ClubHubSpawnCatalog.Names.Length, "Back");
                if (!string.IsNullOrEmpty(questSpawnMessage)) hint = questSpawnMessage;
            }
            else
            {
                var movement = moveWithRightStick ? "Right stick" : "Left stick";
                int gravityStep = Mathf.RoundToInt((questGravity - .5f) * 4f);
                string slider = new string('-', gravityStep) + "|" + new string('-', 6 - gravityStep);
                settingsTitle.text = "CLUBHUB   /   SETTINGS";
                if (settingsSelection == 4) hint = "Move the stick left or right to adjust gravity";
                string room = gameHub.Online ? $"Rooms   /   {gameHub.Code}   ({gameHub.Count}/8)" :
                    gameHub.Connecting ? "Rooms   /   Connecting..." : "Rooms   /   Multiplayer";
                options = Row(0, "Move: " + movement) +
                    Row(1, "Nameplate   /   " + ClubHubGameHub.DisplayName) + Row(2, ClubHubMusic.Label) + Row(3, "Spawn items") +
                    Row(4, $"Gravity  [{slider}]  {questGravity:P0}") + Row(5, room) + Row(6, gameHub.VoiceLabel) + Row(7, "Return to game");
            }
            ClubHubSign.SetFittedText(questSettings, options.TrimEnd(), .0135f, .89f, .49f);
            ClubHubSign.SetFittedText(settingsHint, hint, .0098f, .88f, .056f);
        }
        Vector3 stretchScale, stretchDestination, stretchOffset;
        bool leftWasResizing, stretching, stretchUsesHands;

        void UpdateQuestStretch(bool useHands, bool leftActive, bool rightActive, Vector3 leftPoint, Vector3 rightPoint)
        {
            if (stretchUsesHands != useHands)
            {
                EndQuestStretch();
                leftWasResizing = false;
                stretchUsesHands = useHands;
            }

            bool started = leftActive && (!leftWasResizing || !wasGrip);
            leftWasResizing = leftActive;
            if (!held || remoteHold || (rooms && rooms.Listening) || !rightActive || !leftActive)
            {
                EndQuestStretch();
                return;
            }

            float distance = Vector3.Distance(leftPoint, rightPoint);
            Vector3 midpoint = (leftPoint + rightPoint) * .5f;
            if (!stretching && started && distance >= .08f)
            {
                foreach (var collider in held.GetComponentsInChildren<Collider>())
                {
                    if ((collider.ClosestPoint(leftPoint) - leftPoint).sqrMagnitude > .018f) continue;
                    stretching = true;
                    stretchStart = distance;
                    stretchScale = held.transform.localScale;
                    stretchOffset = held.position - midpoint;
                    break;
                }
            }

            if (!stretching) return;
            float ratio = Mathf.Clamp(distance / stretchStart, .5f, 2.5f);
            held.transform.localScale = stretchScale * ratio;
            stretchDestination = midpoint + stretchOffset * ratio;
        }

        void EndQuestStretch()
        {
            if (stretching && held) grabOffset = rightHand.InverseTransformPoint(held.position);
            stretching = false;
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
            questAvatar = gameObject.AddComponent<ClubHubLocalAvatar>();
            questAvatar.Initialize(AvatarLook.Read(), true);
            gameHub = ClubHubGameHub.Attach(this, questAvatar);
            questAvatar.Follow(view.transform);

            var bed = GameObject.Find("Bed frame");
            if (bed && bed.TryGetComponent(out bedCollider))
            {
                var label = new GameObject("Bed controls");
                label.transform.SetParent(transform, true);
                label.transform.position = bedCollider.bounds.center + Vector3.up * .86f;
                sleepPrompt = ClubHubSign.AddText(label, .015f);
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
            FollowHead();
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
            bool jumpButton = Pressed(right, CommonUsages.primaryButton);
            bool jump = jumpButton && !wasQuestJump;
            wasQuestJump = jumpButton;
            bool blaster = held && !remoteHold && ClubHubRange.IsBlaster(held);
            if (blaster) jump = false;
            bool onPlayground = UpdateQuestPlayground(left, right, walk);
            bool trigger = Pressed(right, CommonUsages.triggerButton);
            bool triggerPressed = trigger && !wasTrigger;
            wasTrigger = trigger;
            if (menu && questSettings && questSettings.gameObject.activeSelf)
            {
                pointer.enabled = false;
                if (!onPlayground) Move(Vector2.zero, view.transform.forward, false);
                var stick = walk.sqrMagnitude > turn.sqrMagnitude ? walk : turn;
                bool back = Pressed(right, CommonUsages.secondaryButton);
                if(editingName) NameInput(stick,triggerPressed,back);
                else if (avatarSettings || roomSettings)
                {
                    bool open = avatarSettings
                        ? wardrobe.Navigate(walk,turn.x,triggerPressed,Pressed(left,CommonUsages.primaryButton),back)
                        : roomMenu.Navigate(stick,triggerPressed,back);
                    if (!open)
                    {
                        if(avatarSettings) { SetMenu(false); return; }
                        avatarSettings = roomSettings = false;
                        settingsStickLatched = true;
                        RefreshQuestMenu();
                    }
                }
                else UpdateQuestSettings(stick, triggerPressed);
                return;
            }
            if (moveWithRightStick) (walk, turn) = (turn, walk);
            if (onPlayground)
            {
                pointer.enabled = false;
                wasGrip = trigger;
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
#if UNITY_ANDROID
            Move(menu || walk.sqrMagnitude < .04f ? Vector2.zero : walk, view.transform.forward, !menu && jump);
#else
            Move(menu || walk.sqrMagnitude < .04f ? Vector2.zero : walk, view.transform.forward, false);
#endif
            var ray = new Ray(rightHand.position, rightHand.forward);
#if UNITY_ANDROID
            const float rayLength = 3.5f;
            bool grabPressed = rightTracked ? rightPinch : trigger;
            if (!menu && grabPressed && !wasGrip)
            {
                bool nearProp = Grab(ray, .35f, rightHand, rightTracked ? questRight.PinchPoint : (Vector3?)null);
                if (!nearProp && !rightTracked) Interact(ray);
            }
            if(pulling)
            {
                if(!trigger || !right.isValid || menu) pulling=null;
                else
                {
                    float z=pulling.transform.parent.InverseTransformPoint(rightHand.position).z;
                    pulling.SetDrawerTravel(pullValue+(pullStart-z)/.66f);
                }
            }
            // Holding a blaster: the trigger keeps hold, grip or A fires.
            bool fire = blaster && (Pressed(right, CommonUsages.gripButton) || jumpButton);
            if (!menu && fire && !wasFire && ClubHubRange.Fire(held)) right.SendHapticImpulse(0, .55f, .05f);
            wasFire = fire;
            bool resizing = stretching;
            if (rightTracked)
                UpdateQuestStretch(true, !blaster && leftTracked && leftPinch, rightPinch,
                    leftTracked ? questLeft.PinchPoint : leftHand.position, questRight.PinchPoint);
            else
                UpdateQuestStretch(false, !blaster && left.isValid && Pressed(left, CommonUsages.triggerButton),
                    right.isValid && trigger, leftHand.position, rightHand.position);
            UpdateThrow(right, grabPressed, rightTracked, resizing || stretching);
            questRight?.CurlAround(held);
            questLeft?.CurlAround(stretching ? held : null);
            wasGrip = grabPressed;
#else
            bool teleport = Pressed(left, CommonUsages.primaryButton);
            float rayLength = teleport ? 12f : 3.5f;
            bool grip = right.isValid && Pressed(right, CommonUsages.gripButton);
            bool trigger = Pressed(right, CommonUsages.triggerButton);
            if (!menu && grip && !wasGrip) Grab(ray, .35f);
            UpdateThrow(right, grip, false, false);
            if (!menu && trigger && !wasTrigger)
            {
                if (held && !remoteHold && ClubHubRange.IsBlaster(held))
                {
                    if (ClubHubRange.Fire(held)) right.SendHapticImpulse(0, .55f, .05f);
                }
                else if (teleport) Teleport(ray);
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
            if (questAvatar) questAvatar.Follow(view.transform);
        }
#endif

        // The CharacterController sits on the rig root, but room-scale tracking moves the head away from it.
        // Keep the capsule under the headset so props meet the player where they really stand.
        void FollowHead()
        {
            if (!body.enabled) return;
            Vector3 head = view.transform.localPosition;
            var next = new Vector3(head.x, body.center.y, head.z);
            if ((next - body.center).sqrMagnitude < .0004f) return;
            // Only slide the capsule into free space, so leaning into a wall never shoves the rig.
            Vector3 middle = transform.TransformPoint(next);
            float reach = Mathf.Max(0f, body.height * .5f - body.radius);
            int count = Physics.OverlapCapsuleNonAlloc(middle - Vector3.up * (reach - .12f), middle + Vector3.up * reach,
                body.radius * .9f, bodyOverlap, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (bodyOverlap[i] != body && !bodyOverlap[i].attachedRigidbody) return;
            body.center = next;
        }

        // Balls, pins and other loose props pass through the player's own capsule instead of bouncing off it.
        void IgnorePropCollisions()
        {
            if (Time.unscaledTime < nextBodyScan || !body.enabled) return;
            nextBodyScan = Time.unscaledTime + 1f;
            foreach (var rigidbody in FindObjectsByType<Rigidbody>())
            {
                if (rigidbody.isKinematic && !rigidbody.GetComponent<ClubHubProp>()) continue;
                foreach (var collider in rigidbody.GetComponentsInChildren<Collider>())
                    if (collider != body && collider.attachedRigidbody == rigidbody)
                        Physics.IgnoreCollision(body, collider, true);
            }
        }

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
            float gravity = 16f;
#if UNITY_ANDROID
            if (vr) gravity *= questGravity;
#endif
            vertical = Mathf.Max(vertical - gravity * Time.deltaTime, -24f);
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
            nextBodyScan = 0;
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
#if UNITY_ANDROID
            if (gameHub && !gameHub.Take(prop)) return true;
#endif
            held = target;
            heldGravity = held.useGravity;
            if (!remoteHold) held.useGravity = false;
            grabOffset = vr ? rightHand.InverseTransformPoint(held.position) : Vector3.zero;
            if (ClubHubRange.IsBlaster(held)) grabOffset = Vector3.zero;
            throwCount = throwNext = 0;
            return true;
        }

        // Sample once per XR pose, including the frame that opens the hand.
        // Track the grab point so a wrist flick also moves an offset prop.
        void UpdateThrow(Device controller, bool pressed, bool pinch, bool resizing)
        {
            if (!held) return;
            bool tracked = pinch || (controller.isValid &&
                controller.TryGetFeatureValue(CommonUsages.devicePosition, out _) &&
                (!controller.TryGetFeatureValue(CommonUsages.isTracked, out bool active) || active));
            if (!tracked || resizing || (throwCount > 0 && throwingWithPinch != pinch))
            {
                throwCount = 0;
                if (!pressed || !tracked) Release(Vector3.zero);
                return;
            }
            throwingWithPinch = pinch;
            double now = Time.timeAsDouble;
            Vector3 point = rightHand.TransformPoint(grabOffset);
            int length = throwPositions.Length;
            int previous = (throwNext + length - 1) % length;
            // Do not turn tracking corrections or a long frame stall into a launch.
            if (throwCount > 0 && (now - throwTimes[previous] > .10 ||
                (point - throwPositions[previous]).sqrMagnitude > .45f * .45f))
                throwCount = 0;
            throwPositions[throwNext] = point;
            throwTimes[throwNext] = now;
            throwNext = (throwNext + 1) % length;
            throwCount = Mathf.Min(length, throwCount + 1);
            if (pressed) return;

            // Fit a line over the final 85 ms to smooth tracking jitter.
            Vector3 sum = Vector3.zero, weighted = Vector3.zero;
            float time = 0, squares = 0;
            int count = 0;
            for (int i = 0; i < throwCount; i++)
            {
                int index = (throwNext + length - 1 - i) % length;
                float age = (float)(now - throwTimes[index]);
                if (age > .085f) break;
                Vector3 delta = point - throwPositions[index];
                sum += delta;
                weighted += delta * age;
                time += age;
                squares += age * age;
                count++;
            }
            float denominator = count * squares - time * time;
            Vector3 velocity = denominator > .00005f
                ? (count * weighted - sum * time) / denominator : Vector3.zero;
            float speed = velocity.magnitude;
            float gain = Mathf.Lerp(1f, 1.45f, Mathf.InverseLerp(.5f, 3f, speed));
            Release(speed < .24f ? Vector3.zero : Vector3.ClampMagnitude(velocity * gain, 11.99f));
        }

        void FixedUpdate()
        {
            if (!held) return;
            if (remoteHold) return;
            Vector3 destination = rightHand.TransformPoint(grabOffset);
#if UNITY_ANDROID
            if (stretching) destination = stretchDestination;
#endif
            held.linearVelocity = Vector3.ClampMagnitude((destination - held.position) * 16f, 11f);
            if (ClubHubRange.IsBlaster(held))
            {
                // Keep the barrel lined up with the hand so shots go where the controller points.
                held.angularVelocity = Vector3.zero;
                held.MoveRotation(rightHand.rotation);
            }
        }

        void Release(Vector3 velocity)
        {
#if UNITY_ANDROID
            EndQuestStretch();
#endif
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
            if(closet) closet.SetOpen(false);
            closet=null;
            editingName=false;
            pulling=null;
            if (vr && open && boardKey == null)
            {
                if (!questSettings)
                {
                    var panel = new GameObject("Quest settings");
                    panel.transform.SetParent(transform, true);
                    ClubHubWorldUI.AddPanel(panel.transform, new Vector3(0,0,.022f), 1.16f, .89f);
                    questSettings = ClubHubSign.AddText(panel, .0135f);
                    questSettings.richText = true;
                    settingsTitle = ClubHubWorldUI.Caption(panel.transform, "Title", .298f, .014f, new Color(.54f,.91f,1f));
                    settingsHint = ClubHubWorldUI.Caption(panel.transform, "Controls", -.306f, .0098f, new Color(.75f,.86f,1f));

                    wardrobe = new GameObject("Avatar settings").AddComponent<ClubHubWardrobe>();
                    wardrobe.transform.SetParent(panel.transform,false);
                    roomMenu = new GameObject("Multiplayer").AddComponent<ClubHubRoomMenu>();
                    roomMenu.transform.SetParent(panel.transform,false);
                }
                questSettings.transform.SetPositionAndRotation(
                    view.transform.position + view.transform.forward * .9f, view.transform.rotation);
                settingsSelection = 0;
                avatarSettings = roomSettings = false;
                questSpawnMenu = false;
                gravityStickLatched = true;
                questSettings.gameObject.SetActive(true);
                RefreshQuestMenu();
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
                if (held && ClubHubRange.IsBlaster(held))
                    GUI.Label(new Rect(Screen.width / 2f - 95, Screen.height / 2f + 44, 360, 24), "Left click  Fire     Right click  Drop");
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
