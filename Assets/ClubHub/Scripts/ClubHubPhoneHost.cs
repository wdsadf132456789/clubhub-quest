using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClubHub
{
    internal sealed class ClubHubPhoneHost : MonoBehaviour
    {
        const int FrameSize = 320;
        const float MenuDistance = 1.55f;
        const float FrameInterval = 1f / 30f;
        const float InteractSeconds = 1.25f;
        const float TeleportSeconds = 3f;

        public static ClubHubPhoneHost Active { get; private set; }

        ClubHubPhoneServer server;
        ClubHubPhoneServer.Input lastInput;
        ClubHubPlayer player;
        Camera eye;
        RenderTexture frameTexture;
        Texture2D framePixels;
        bool readingFrame, synchronousReadback;
        Quaternion heading = Quaternion.identity;
        Vector3 floorTarget;
        enum MenuAction { Resume, Teleport, Disconnect, JoinRoom, ToggleHands, Record, Camera, Spawn, Back, Apple, Ball, Cube, Puck, Bottle, Pillow, Crate, NPC }
#if UNITY_WEBGL && !UNITY_EDITOR
        TextMesh menuHandCursor;
        bool tapMenu;
        ClubHubInteractable heldDrawer;
        float drawerStartingReach, drawerStartingOpening;
        readonly ClubHubWebClient.HandDwell menuDwell = new();
#endif
        GameObject worldMenu, menuLauncher;
        Collider launchCollider;
        ClubHubInteractable markerBoard;
        LineRenderer markerStroke;
        float lastDrawTime;
        Vector3 launchOrigin, menuOpeningGaze;
        bool menuAwaitingLook;
        ClubHubProp pointerProp;
        Collider pointerDropTarget;
        float pointerDropTime, pointerReach;
        bool pointerGravity;
        Collider[] pointerColliders;
        int[] pointerLayers;

        readonly Dictionary<Collider, MenuAction> menuButtons = new();
        UnityEngine.Object gazeTarget, usedTarget;
        float lastInputTime, nextFrame, gazeTime;
        long lastCommand;
        bool calibrated, armed, hasFloor, hasTeleported, previousRunInBackground;
        string hint = "Start on your phone";
        string error;
        float progress;

        public bool UsingPhone => server != null && Time.unscaledTime - lastInputTime < 1f && lastInput != null;

        public static ClubHubPhoneHost GetOrCreate()
        {
            if (Active) return Active;
            var root = new GameObject("ClubHub Phone Host");
            DontDestroyOnLoad(root);
            Active = root.AddComponent<ClubHubPhoneHost>();
            return Active;
        }

        public void Attach(ClubHubPlayer target)
        {
            if (player == target) return;
            DropPointerProp();
            player = target;
            RemoveLauncher();
            EndMarker();
            gazeTarget = usedTarget = null;
            CloseGazeMenu();
            armed = hasTeleported = false;
            lastInputTime = float.NegativeInfinity;
            ResetDwell();
        }

        public void DrawMenu()
        {
            if (server == null)
            {
                if (GUILayout.Button("Host to Phone (VR Glasses Only)")) StartHosting();
                if (error != null) GUILayout.Label(error);
                return;
            }

            GUILayout.Label(UsingPhone ? "Phone connected" : "Waiting for phone");
            GUILayout.TextField(server.ShareUrl);
            string pairingCode = server.PendingCode;
            if (pairingCode != null)
            {
                GUILayout.Label("Check the code on the phone: " + pairingCode);
                if (GUILayout.Button("Approve this phone")) server.Approve(pairingCode);
            }
            if (server.HasApprovedPhone && GUILayout.Button("Disconnect phone")) DisconnectPhone();
            if (GUILayout.Button("Copy phone link")) GUIUtility.systemCopyBuffer = server.ShareUrl;
            if (GUILayout.Button("Copy local browser preview")) GUIUtility.systemCopyBuffer = server.LocalUrl;
            if (GUILayout.Button("Stop phone hosting")) StopHosting();
        }

        public void StartHosting()
        {
            var page = Resources.Load<TextAsset>("ClubHubPhoneViewer");
            if (!page)
            {
                error = "Phone viewer asset is missing.";
                return;
            }

            try
            {
                previousRunInBackground = Application.runInBackground;
                server = new ClubHubPhoneServer(page.text);
                eye = new GameObject("Phone render camera").AddComponent<Camera>();
                eye.transform.SetParent(transform, false);
                eye.enabled = false;
                var cameraData = eye.GetUniversalAdditionalCameraData();
                cameraData.renderShadows = false;
                cameraData.renderPostProcessing = false;
                frameTexture = new RenderTexture(FrameSize, FrameSize, 24) { antiAliasing = 1 };
                framePixels = new Texture2D(FrameSize, FrameSize, TextureFormat.RGBA32, false);
                synchronousReadback = !SystemInfo.supportsAsyncGPUReadback;
                Application.runInBackground = true;
                error = null;
            }
            catch (Exception ex)
            {
                StopHosting();
                error = "Could not start phone hosting: " + ex.Message;
            }
        }

        void StopHosting()
        {
            if (server != null)
            {
                server.Dispose();
                Application.runInBackground = previousRunInBackground;
            }
            server = null;
            RemoveLauncher();
            EndMarker();
            lastInput = null;
            lastCommand = 0;
            calibrated = false;
            CloseGazeMenu();
            armed = hasTeleported = false;
            gazeTarget = usedTarget = null;
            ResetDwell();
            if (eye) Destroy(eye.gameObject);
            if (frameTexture) Destroy(frameTexture);
            if (framePixels) Destroy(framePixels);
            eye = null;
            frameTexture = null;
            framePixels = null;
            readingFrame = false;
        }

        internal string GazeHint => hint;
        internal int GazeProgress => Mathf.RoundToInt(progress * 100f);

        void ResetDwell()
        {
            gazeTime = progress = 0;
            hasFloor = false;
        }

        public bool Drive(ClubHubPlayer target)
        {
            if (server == null || player != target) return false;
            var input = server.LatestInput;
            if (input != lastInput)
            {
                lastInput = input;
                lastInputTime = Time.unscaledTime;
            }
            if (!UsingPhone)
            {
                if (worldMenu) CloseGazeMenu();
                RemoveLauncher();
                EndMarker();
                ResetDwell();
                hint = "Waiting for phone motion";
                return false;
            }

            bool recenter = input.CommandId != lastCommand && input.Command == "recenter";
            lastCommand = input.CommandId;
            return DriveGaze(target, new Quaternion(input.X, input.Y, input.Z, input.W), recenter);
        }

        internal bool DriveGaze(ClubHubPlayer target, Quaternion rotation, bool recenter)
        {
            rotation = Quaternion.Normalize(rotation);
            if (recenter)
            {
                calibrated = false;
                RemoveLauncher();
            }
            if (!calibrated)
            {
                var horizontal = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
                if (horizontal.sqrMagnitude > .025f)
                {
                    heading = Quaternion.Inverse(Quaternion.LookRotation(horizontal));
                    calibrated = true;
                }
            }

            var view = target.View.transform;
            view.localRotation = heading * rotation;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (server == null && ClubHubWebClient.DriveRoomKeyboard(target.View, out hint))
            {
                if (menuHandCursor) menuHandCursor.gameObject.SetActive(false);
                progress = 0;
                return true;
            }
            if (server == null && tapMenu != ClubHubWebClient.HandTrackingActive)
            {
                DropPointerProp();
                tapMenu = ClubHubWebClient.HandTrackingActive;
                heldDrawer = null;
                RemoveLauncher();
                CloseGazeMenu();
                EndMarker();
                usedTarget = null;
                menuDwell.Reset();
            }
#endif
            var ray = new Ray(view.position, view.forward);
            bool dragging = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            dragging = draggedMenu;
#endif
            if (!dragging && !worldMenu && calibrated && (!menuLauncher ||
                (view.position - launchOrigin).sqrMagnitude > .16f)) PlaceLauncher(view);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (menuHandCursor) menuHandCursor.gameObject.SetActive(false);
            if (tapMenu)
            {
                UpdateHandsMode(target, ray);
                return true;
            }
#endif
            if (worldMenu) UpdateGazeMenu(ray);
            else if (!UpdateLauncher(ray, view) && !UpdatePointerProp(ray) && !UpdateMarker(ray))
            {
                Vector3 feet = default;
                bool onFloor = (armed || hasTeleported) &&
                    target.TryGetTeleportFloor(ray, out feet);
                if (onFloor && armed)
                    UpdateTeleport(target, feet);
                else
                {
                    if (!onFloor) hasTeleported = false;
                    UpdateInteraction(target, ray);
                }
            }
            return true;
        }

        Vector3 PanelCenter(bool full) => full ? new Vector3(0, -.27f, 0) : Vector3.zero;

        bool ClearMenuPosition(Vector3 position, Quaternion rotation, Transform head, Transform panel, bool full)
        {
            float scale = panel ? panel.localScale.x : 1f;
            Vector3 center = position + rotation * (PanelCenter(full) * scale);
            var extent = (full ? new Vector3(.69f, .78f, .06f) : new Vector3(.24f, .085f, .05f)) * scale;
            foreach (var hit in Physics.OverlapBox(center, extent, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!panel || !hit.transform.IsChildOf(panel)) return false;
            // Keep the entire front face reachable rather than checking only its center.
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                Vector3 corner = center + rotation * new Vector3(x * extent.x, y * extent.y, -extent.z);
                if (Physics.Linecast(head.position, corner, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    (!panel || !hit.transform.IsChildOf(panel))) return false;
            }
            return true;
        }

        bool FitMenu(Transform panel, Transform head, bool full)
        {
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .5f) forward = player.transform.forward;
            var rotation = Quaternion.LookRotation(forward, Vector3.up);
            var right = rotation * Vector3.right;
            float preferred = full ? MenuDistance : 1.15f;
            foreach (float factor in new[] { 1f, .77f, .61f })
            {
                panel.localScale = Vector3.one * factor;
                foreach (float distance in new[] { preferred, 1.02f, .73f })
                foreach (float side in full ? new[] { 0f, .32f, -.32f } : new[] { .35f, 0f, -.35f })
                foreach (float rise in new[] { 0f, .27f })
                {
                    Vector3 position = head.position + forward * distance + right * side +
                        Vector3.up * ((full ? .24f : -.21f) + rise);
                    if (!ClearMenuPosition(position, rotation, head, panel, full)) continue;
                    panel.SetPositionAndRotation(position, rotation);
                    return true;
                }
            }
            return false;
        }

        float nextLauncherAttempt;

        void PlaceLauncher(Transform head)
        {
            if (Time.unscaledTime < nextLauncherAttempt) return;
            nextLauncherAttempt = Time.unscaledTime + .25f;
            RemoveLauncher();
            launchOrigin = head.position;
            menuLauncher = new GameObject("Phone gaze menu launcher");
            if (!FitMenu(menuLauncher.transform, head, false))
            {
                RemoveLauncher();
                return;
            }
            string label = "Gaze menu";
#if UNITY_WEBGL && !UNITY_EDITOR
            if (tapMenu) label = "Tap menu";
#endif
            launchCollider = MakeMenuButton(menuLauncher.transform, label, Vector3.zero, .45f);
        }

        void RemoveLauncher()
        {
            if (gazeTarget == launchCollider) gazeTarget = null;
            if (menuLauncher)
            {
                menuLauncher.SetActive(false);
                Destroy(menuLauncher);
            }
            menuLauncher = null;
            launchCollider = null;
        }

        bool UpdateLauncher(Ray ray, Transform head)
        {
            if (!launchCollider || !Physics.Raycast(ray, out var hit, 2.5f) || hit.collider != launchCollider)
                return false;
            if (gazeTarget != launchCollider)
            {
                gazeTarget = launchCollider;
                ResetDwell();
            }
            hint = "Open gaze menu";
            gazeTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
            progress = Mathf.Clamp01(gazeTime / InteractSeconds);
            if (progress >= 1f) OpenGazeMenu(head);
            return true;
        }

        bool UpdateMarker(Ray ray, bool useHand = false)
        {
            if (!markerBoard) return false;
            if (Physics.Raycast(ray, out var hit, 3.5f) &&
                hit.collider.GetComponentInParent<ClubHubInteractable>() == markerBoard &&
                Vector3.Dot(hit.normal, -markerBoard.transform.forward) > .85f)
            {
                markerStroke = markerBoard.DrawMarker(markerStroke, hit);
                lastDrawTime = Time.unscaledTime;
                hint = useHand ? "Hand marker" : "White marker";
                return true;
            }

            markerStroke = null;
            if (Time.unscaledTime - lastDrawTime > .45f)
            {
                if (usedTarget == markerBoard) usedTarget = null;
                EndMarker();
            }
            return false;
        }

        void EndMarker()
        {
            markerBoard = null;
            markerStroke = null;
        }

        void OpenGazeMenu(Transform head)
        {
            RemoveLauncher();
            EndMarker();
            menuOpeningGaze = head.forward;
            menuAwaitingLook = true;
            worldMenu = new GameObject("Phone gaze menu");
            if (!FitMenu(worldMenu.transform, head, true))
            {
                CloseGazeMenu();
                PlaceLauncher(head);
                hint = "Turn toward open space to open the menu";
                return;
            }

            ClubHubWorldUI.AddPanel(worldMenu.transform, new Vector3(0, -.27f, .045f), 1.35f, 1.54f);
            AddMenuLabel("ClubHub", worldMenu.transform, new Vector3(0, .185f, 0), .033f);
            AddMenuButton("Resume", MenuAction.Resume, new Vector3(-.29f, -.06f, 0), .50f);
            AddMenuButton("Teleport", MenuAction.Teleport, new Vector3(.29f, -.06f, 0), .50f);
            AddMenuButton(server == null ? "Leave room" : "Disconnect from PC", MenuAction.Disconnect, new Vector3(0, -.265f, 0), .77f);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (server == null)
            {
                AddMenuButton("Join room", MenuAction.JoinRoom, new Vector3(0, -.46f, 0), .77f);
                AddMenuButton(tapMenu ? "Hands off" : "Hands on",
                    MenuAction.ToggleHands, new Vector3(-.29f, -.655f, 0), .54f);
                AddMenuButton(ClubHubWebClient.IsRecording ? "Stop recording" : "Record mode",
                    MenuAction.Record, new Vector3(.29f, -.655f, 0), .54f);
                AddMenuButton(ClubHubWebClient.HasFloatingCamera ? "Delete camera" : "Spawn camera", MenuAction.Camera, new Vector3(0, -.85f, 0), .77f);
            }
#endif
            AddMenuButton("Spawn items", MenuAction.Spawn, new Vector3(0, .375f, 0), .77f);
            ResetDwell();
        }

        void OpenSpawnMenu(Transform head)
        {
            OpenGazeMenu(head);
            if (!worldMenu) return;
            foreach (Transform child in worldMenu.transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            menuButtons.Clear();
            ClubHubWorldUI.AddPanel(worldMenu.transform, new Vector3(0,-.17f,.045f), 1.35f, 1.12f);
            AddMenuLabel("Spawn items", worldMenu.transform, new Vector3(0,.29f,0), .03f);
            for (int i = 0; i < ClubHubSpawnCatalog.Names.Length; i++)
                AddMenuButton(ClubHubSpawnCatalog.Names[i], (MenuAction)((int)MenuAction.Apple + i),
                    new Vector3(i % 2 == 0 ? -.29f : .29f, .09f - i / 2 * .18f, 0), .52f);
            AddMenuButton("Back", MenuAction.Back, new Vector3(0,-.64f,0), .52f);
        }

        void AddMenuButton(string label, MenuAction action, Vector3 position, float width)
        {
            menuButtons.Add(MakeMenuButton(worldMenu.transform, label, position, width), action);
        }

        internal static Collider MakeMenuButton(Transform parent, string label, Vector3 position, float width)
        {
            const float height = .15f;
            var button = new GameObject(label);
            button.transform.SetParent(parent, false);
            button.transform.localPosition = position;
            var collider = button.AddComponent<BoxCollider>();
            collider.size = new Vector3(width, height, .045f);
            ClubHubWorldUI.AddButton(button.transform, Vector3.zero, width, height);
            var text = AddMenuLabel(label, button.transform, Vector3.back * .027f, .024f);
            ClubHubSign.SetFittedText(text, label, .024f, width * .81f, height * .58f);
            return collider;
        }

        static TextMesh AddMenuLabel(string label, Transform parent, Vector3 position, float size)
        {
            var text = new GameObject(label + " text");
            text.transform.SetParent(parent, false);
            text.transform.localPosition = position;
            var labelMesh = ClubHubSign.AddText(text, size);
            labelMesh.text = label;
            return labelMesh;
        }

        void CloseGazeMenu()
        {
            if (worldMenu)
            {
                worldMenu.SetActive(false);
                Destroy(worldMenu);
            }
            worldMenu = null;
            menuButtons.Clear();
            gazeTarget = null;
            ResetDwell();
        }

        void UpdateGazeMenu(Ray ray)
        {
            if (menuAwaitingLook)
            {
                if (Vector3.Dot(ray.direction, menuOpeningGaze) > .996f)
                {
                    hint = "Look at a menu button";
                    return;
                }
                menuAwaitingLook = false;
            }

            if (!Physics.Raycast(ray, out var hit, 3f) || !menuButtons.TryGetValue(hit.collider, out var action))
            {
                gazeTarget = null;
                ResetDwell();
                hint = "Look at a menu button";
                return;
            }

            if (gazeTarget != hit.collider)
            {
                gazeTarget = hit.collider;
                ResetDwell();
            }
            hint = hit.collider.gameObject.name;
            gazeTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
            progress = Mathf.Clamp01(gazeTime / InteractSeconds);
            if (progress < 1f) return;

            SelectMenuAction(action);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        Transform draggedMenu;
        Vector3 menuGrabOffset;
        float menuGrabDepth;
        bool menuPinched;

        bool UpdateMenuDrag(Ray ray, Transform head, bool closed, bool pinchStarted)
        {
            if (pinchStarted && Physics.Raycast(ray, out var hit, 3f) &&
                (hit.collider == launchCollider || menuButtons.ContainsKey(hit.collider)))
            {
                draggedMenu = worldMenu ? worldMenu.transform : menuLauncher.transform;
                menuGrabDepth = hit.distance;
                menuGrabOffset = draggedMenu.position - hit.point;
            }
            if (!draggedMenu) return false;
            if (!closed)
            {
                draggedMenu = null;
                launchOrigin = head.position;
            }
            else
            {
                Vector3 position = ray.GetPoint(menuGrabDepth) + menuGrabOffset;
                if (ClearMenuPosition(position, draggedMenu.rotation, head, draggedMenu, !!worldMenu))
                    draggedMenu.position = position;
            }
            menuDwell.Reset();
            ResetDwell();
            hint = "Open your fingers to release the menu";
            return true;
        }

        void UpdateHandsMode(ClubHubPlayer target, Ray headRay)
        {
            if (ClubHubWebClient.IsHoldingCamera)
            {
                ResetDwell();
                hint = "Open your fingers to release the camera";
                return;
            }
            if (heldDrawer && UpdateDrawerPull()) return;
            if (!pointerProp && !draggedMenu && !worldMenu && armed && target.TryGetTeleportFloor(headRay, out var feet))
            {
                EndMarker();
                menuDwell.Reset();
                UpdateTeleport(target, feet);
                return;
            }

            hasTeleported = false;
            if (hasFloor) ResetDwell();

            if (!ClubHubWebClient.TryReadHandRay(target.View, out var handRay))
            {
                EndMarker();
                DropPointerProp();
                draggedMenu = null;
                menuPinched = false;
                gazeTarget = usedTarget = null;
                ResetDwell();
                menuDwell.Reset();
                hint = "Show your hand to the camera";
                return;
            }

            bool closed = ClubHubWebClient.TryGetMenuPinch(out float gap) &&
                gap < (menuPinched ? .58f : .38f);
            bool pinchStarted = closed && !menuPinched;
            menuPinched = closed;
            if (pointerProp)
            {
                if (closed) UpdatePointerProp(handRay, true);
                else DropPointerProp();
                ResetDwell();
                return;
            }

            var head = target.View.transform;
            if (UpdateMenuDrag(handRay, head, closed, pinchStarted) || UpdateTapMenu(handRay, head)) return;
            if (worldMenu)
            {
                hint = "Hold + on a menu button";
                return;
            }

            if (Physics.Raycast(handRay, out var hit, 3.5f))
            {
                var prop = hit.rigidbody ? hit.rigidbody.GetComponent<ClubHubProp>() : null;
                if (prop && !prop.Body.isKinematic)
                {
                    EndMarker();
                    gazeTarget = usedTarget = null;
                    ResetDwell();
                    ShowHandCursor(hit.point - handRay.direction * .018f, head.rotation);
                    hint = "Pinch to grab " + prop.name;
                    if (pinchStarted) BeginPointerGrab(prop, hit.distance);
                    return;
                }
                if (hit.collider.GetComponentInParent<ClubHubInteractable>())
                    ShowHandCursor(hit.point - handRay.direction * .018f, head.rotation);
            }
            if (!UpdateMarker(handRay, true)) UpdateInteraction(target, handRay, true);
        }

        bool UpdateDrawerPull()
        {
            if (!ClubHubWebClient.TryGetHandReach(out float reach))
            {
                heldDrawer = null;
                return false;
            }
            float pull = drawerStartingReach - reach;
            float opening = drawerStartingOpening + pull / .20f;
            heldDrawer.SetDrawerTravel(opening);
            hint = drawerStartingOpening >= .85f ? "Push your hand forward to close" : "Pull your hand back slowly";
            progress = Mathf.Clamp01(Mathf.Abs(pull) / .20f);
            if (opening >= 1f && pull > .025f || opening <= 0f && pull < -.025f)
                heldDrawer = null;
            return true;
        }

        bool UpdateTapMenu(Ray ray, Transform head)
        {
            bool hitButton = Physics.Raycast(ray, out var hit, 3f);
            bool opensMenu = hitButton && launchCollider && hit.collider == launchCollider;
            MenuAction action = default;
            if (!opensMenu && (!hitButton || !menuButtons.TryGetValue(hit.collider, out action)))
            {
                menuDwell.Reset();
                return false;
            }

            ResetDwell();
            gazeTarget = null;
            hint = "Hold + on " + hit.collider.gameObject.name;
            ShowHandCursor(hit.point - ray.direction * .018f, head.rotation);
            if (menuDwell.Select(hit.collider))
            {
                menuHandCursor.gameObject.SetActive(false);
                menuDwell.Reset();
                if (opensMenu) OpenGazeMenu(head);
                else SelectMenuAction(action);
            }
            else progress = menuDwell.Progress;
            return true;
        }
        void ShowHandCursor(Vector3 position, Quaternion rotation)
        {
            if (!menuHandCursor)
            {
                var cursor = new GameObject("Menu hand pointer");
                cursor.transform.SetParent(transform, false);
                menuHandCursor = ClubHubSign.AddText(cursor, .035f);
                menuHandCursor.text = "+";
            }
            menuHandCursor.gameObject.SetActive(true);
            menuHandCursor.transform.SetPositionAndRotation(position, rotation);
        }
#endif

        void SelectMenuAction(MenuAction action)
        {
            CloseGazeMenu();
            if (action == MenuAction.Spawn) { OpenSpawnMenu(player.View.transform); return; }
            if (action == MenuAction.Back) { OpenGazeMenu(player.View.transform); return; }
            if ((int)action >= (int)MenuAction.Apple)
            {
                var view = player.View.transform;
                var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
                Vector3 position = view.position + forward * 1.25f;
                if (Physics.Linecast(view.position, position, out var wall))
                    position = wall.point - forward * .22f;
                if ((position - view.position).sqrMagnitude < .35f)
                {
                    hint = "Move away from the wall to spawn";
                    return;
                }
                if (Physics.Raycast(position, Vector3.down, out var floor, 3f))
                    position = floor.point + Vector3.up * (action == MenuAction.NPC ? 0f : .20f);
                ClubHubSpawnCatalog.Spawn((int)action - (int)MenuAction.Apple, position, player.gameObject.scene);
                return;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            if (action == MenuAction.JoinRoom) ClubHubWebClient.OpenRoomKeyboard();
            if (action == MenuAction.Camera) ClubHubWebClient.StartFloatingCamera();
            if (action == MenuAction.Record) ClubHubWebClient.ToggleRecording();
            if (action == MenuAction.ToggleHands) ClubHubWebClient.ToggleHandTracking();
#endif
            if (action == MenuAction.Teleport) armed = true;
            if (action == MenuAction.Disconnect)
            {
                if (server != null) DisconnectPhone();
#if UNITY_WEBGL && !UNITY_EDITOR
                else ClubHubWebClient.LeaveRoom();
#endif
            }
        }

        void DisconnectPhone()
        {
            DropPointerProp();
            server.Unpair();
            RemoveLauncher();
            EndMarker();
            CloseGazeMenu();
            lastInput = null;
            lastCommand = 0;
            calibrated = armed = hasTeleported = false;
            usedTarget = null;
        }

        void UpdateTeleport(ClubHubPlayer target, Vector3 feet)
        {
            gazeTarget = usedTarget = null;
            if (hasTeleported)
            {
                hint = "Look up before choosing another spot";
                ResetDwell();
                return;
            }
            if (!hasFloor || Vector3.Distance(feet, floorTarget) > .4f)
            {
                floorTarget = feet;
                gazeTime = 0f;
                hasFloor = true;
            }
            hint = "Hold your gaze to teleport";
            gazeTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
            progress = Mathf.Clamp01(gazeTime / TeleportSeconds);
            if (progress < 1f) return;

            if (target.TeleportTo(feet))
            {
                RemoveLauncher();
                hasTeleported = true;
                armed = false;
            }
            ResetDwell();
        }

        bool UpdatePointerProp(Ray ray, bool useHand = false)
        {
            if (!pointerProp) return false;
            var body = pointerProp.Body;
            bool hitSurface = Physics.Raycast(ray, out var hit, 3.5f);
            var drawer = hitSurface ? hit.collider.GetComponentInParent<ClubHubInteractable>() : null;
            bool intoDrawer = drawer && drawer.IsDrawer && drawer.DrawerOpening >= .7f;
            Vector3 destination = intoDrawer ? drawer.DrawerDropPoint :
                ray.GetPoint(hitSurface ? Mathf.Min(pointerReach, Mathf.Max(.2f, hit.distance - .18f)) : pointerReach);
            body.linearVelocity = Vector3.ClampMagnitude((destination - body.position) * 14f, 8f);
            if (useHand)
            {
                hint = "Open your fingers to release";
                return true;
            }
            var surface = hitSurface ? hit.collider : null;
            if (surface != pointerDropTarget)
            {
                pointerDropTarget = surface;
                pointerDropTime = 0f;
            }
            if (surface) pointerDropTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
            hint = intoDrawer ? "Hold to put item in the drawer" : "Hold on a surface to release";
            progress = Mathf.Clamp01(pointerDropTime);
            if (progress >= 1f)
            {
                DropPointerProp();
                ResetDwell();
            }
            return true;
        }

        void BeginPointerGrab(ClubHubProp prop, float distance)
        {
            pointerProp = prop;
            usedTarget = prop;
            pointerReach = Mathf.Clamp(distance, .55f, 1.7f);
            pointerGravity = prop.Body.useGravity;
            prop.Body.useGravity = false;
            pointerColliders = prop.GetComponentsInChildren<Collider>();
            pointerLayers = new int[pointerColliders.Length];
            for (int i = 0; i < pointerColliders.Length; i++)
            {
                pointerLayers[i] = pointerColliders[i].gameObject.layer;
                pointerColliders[i].gameObject.layer = 2;
            }
        }

        void DropPointerProp()
        {
            if (pointerProp && pointerProp.Body)
            {
                pointerProp.Body.useGravity = pointerGravity;
                pointerProp.Body.linearVelocity = Vector3.zero;
            }
            if (pointerColliders != null)
                for (int i = 0; i < pointerColliders.Length; i++)
                    if (pointerColliders[i]) pointerColliders[i].gameObject.layer = pointerLayers[i];
            pointerProp = null;
            pointerColliders = null;
            pointerDropTarget = null;
            pointerDropTime = 0f;
        }

        void UpdateInteraction(ClubHubPlayer target, Ray ray, bool useHand = false)
        {
            if (hasFloor) ResetDwell();
            bool hitTarget = Physics.Raycast(ray, out var hit, 3.5f);
            var item = hitTarget ? hit.collider.GetComponentInParent<ClubHubInteractable>() : null;
            var prop = hitTarget && hit.rigidbody ? hit.rigidbody.GetComponent<ClubHubProp>() : null;
            if (!useHand && prop && !prop.Body.isKinematic)
            {
                if (gazeTarget != prop)
                {
                    gazeTarget = prop;
                    usedTarget = null;
                    ResetDwell();
                }
                hint = "Pick up " + prop.name;
                if (usedTarget == prop) return;
                gazeTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
                progress = Mathf.Clamp01(gazeTime / (useHand ? 1f : InteractSeconds));
                if (progress < 1f) return;
                BeginPointerGrab(prop, hit.distance);
                return;
            }
            if (item != gazeTarget)
            {
                gazeTarget = item;
                usedTarget = null;
                ResetDwell();
            }
            if (!item)
            {
                hint = armed ? "Look at the floor to teleport" :
                    useHand ? "Point at a door or interactive object" : "Look at a door or interactive object";
                return;
            }

            hint = item.Prompt;
            if (item == usedTarget) return;
            gazeTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
            progress = Mathf.Clamp01(gazeTime / (useHand ? 1f : InteractSeconds));
            if (progress < 1f) return;
            usedTarget = item;
            if (item.IsWhiteboard)
            {
                markerBoard = item;
                lastDrawTime = Time.unscaledTime;
                hint = useHand ? "Hand marker" : "White marker";
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            else if (useHand && item.IsDrawer)
            {
                if (ClubHubWebClient.TryGetHandReach(out drawerStartingReach))
                {
                    heldDrawer = item;
                    drawerStartingOpening = item.DrawerOpening;
                    hint = "Pull your hand back slowly";
                }
            }
#endif
            else item.Use(target);
            ResetDwell();
        }

        void LateUpdate()
        {
            if (server == null || !player || !UsingPhone || readingFrame || Time.unscaledTime < nextFrame) return;
            nextFrame = Mathf.Max(nextFrame + FrameInterval, Time.unscaledTime);
            var source = player.View;
            eye.CopyFrom(source);
            eye.enabled = false;
            eye.stereoTargetEye = StereoTargetEyeMask.None;
            eye.allowMSAA = false;
            eye.aspect = 1f;
            eye.rect = new Rect(0, 0, 1, 1);

            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = frameTexture };
            if (!RenderPipeline.SupportsRenderRequest(eye, request))
            {
                StopHosting();
                error = "Phone hosting requires a compatible URP renderer.";
                return;
            }

            try
            {
                eye.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                RenderPipeline.SubmitRenderRequest(eye, request);
                if (synchronousReadback)
                {
                    var previous = RenderTexture.active;
                    try
                    {
                        RenderTexture.active = frameTexture;
                        framePixels.ReadPixels(new Rect(0, 0, FrameSize, FrameSize), 0, 0, false);
                        PublishFrame();
                    }
                    finally { RenderTexture.active = previous; }
                    return;
                }

                var hosting = server;
                readingFrame = true;
                AsyncGPUReadback.Request(frameTexture, 0, TextureFormat.RGBA32, result =>
                {
                    if (server != hosting) return;
                    readingFrame = false;
                    if (result.hasError)
                    {
                        synchronousReadback = true;
                        return;
                    }

                    try
                    {
                        framePixels.LoadRawTextureData(result.GetData<byte>());
                        PublishFrame();
                    }
                    catch (Exception ex) { StopRendering(ex); }
                });
            }
            catch (Exception ex) { StopRendering(ex); }
        }

        void PublishFrame() =>
            server.Publish(framePixels.EncodeToJPG(56), hint, Mathf.RoundToInt(progress * 100f));

        void StopRendering(Exception exception)
        {
            StopHosting();
            error = "Phone rendering stopped: " + exception.Message;
        }

        void OnDestroy()
        {
            StopHosting();
            if (Active == this) Active = null;
        }
    }
}
