# ClubHub progress

## Implemented in project files

- Four serialized scenes, original primitive geometry and materials, and a shared player prefab. DormRoom includes furnishings, a render-texture mirror, props, a persistent duvet finish, and a lobby door. ClubCenter includes reception, seating, a basketball court, two local text whiteboards, spawn markers and three portals.
- Desktop movement, mouse look, jumping, interaction, grabbing and throwing. PCVR code for OpenXR startup, tracked head and hands, smooth walking, snap and smooth turns, floor teleportation, and physical right-hand grabbing.
- ClubCenter room UI for LAN, online public and private sessions, public room search, and join codes. The shared networking code replicates player names and poses and sends server-controlled prop snapshots. Clients send grab and throw requests. The room menu includes leaving, avatar blocking and a single local report record. Online voice has opt-in, self-mute and participant mute controls.
- Profile creation menus for Linux Desktop and Windows PCVR. The Desktop build action uses the profile with XR disabled for that build. The PCVR profile uses the template's Standalone OpenXR setup.
- A lower-resolution desktop graphics mode, untangled scene geometry for indoor culling, and lightmap-ready settings. The global scene list now starts with DormRoom and includes all four ClubHub scenes.

## Verification

- Inspected the project, installed package versions, template code and content, URP settings, and available build modules. Unity Pipeline 1.0.1 is installed. The interactive Editor published a Pipeline descriptor after launch. This shell cannot open TCP loopback sockets to the live Editor.
- The initial batch launch exited during Licensing Client initialization. After the terms were accepted in the interactive Editor, Unity compiled the project and imported the ClubHub assets. The Editor log contained no C# compiler errors and did contain template/sample warnings. Live Console checks, Play Mode, player builds, and headset tests remain pending.
- Offline Roslyn compilation checked ClubHub C# against the installed Unity 6000.6.12f1 and package assemblies. Static scene checks verified asset GUID references, scene roots, prefab wiring, unique prop IDs and portal destinations.
- Cloud is unlinked. Authentication, Relay, public/private behavior, two-client replication, and Vivox have no functional test result.

## Remaining work and known limitations

- Create the two native Build Profile assets from the Editor menus. Windows build support is absent on this machine.
- Bake lightmaps and occlusion data in each ClubHub scene, inspect the visual result, and measure desktop performance on the Intel HD 620.
- Verify Desktop play first, then client/host LAN, then mixed Desktop/PCVR, then online sessions and voice. Check disconnect/rejoin, late join, simultaneous grabs, prop reset, and connection failures.
- Basketball supports tossing but has no scoring. Whiteboard text and furniture finishes are local. Portals currently require leaving an active room, and PCVR room/whiteboard menus use the desktop companion window.
- Blocking currently hides an avatar for the current connection. Use voice mute separately. Persistent, account-level blocking and a report submission/review service are still pending.

## Phone VR glasses

- Added the desktop hosting menu, stereo browser viewer, orientation input, gaze interactions and menu, and a three-second dwell on clear floor for teleportation. The host can stay active through scene changes.
- The copied link ends at the four-digit code. The desktop approves each phone using a matching pairing code. Published the `unitytest` Worker and attached the custom domain. An additional tunnel ingress forwards only ClubHub phone routes to port 8792.
- Desktop and PCVR passed offline C# compilation. Browser-script checks covered neutral orientation, quaternion normalization, invalid sensor input, and mouse preview input. Cloudflared validated the proposed ingress and matched the stream path. The sandbox blocks loopback TCP, so the HTTP stream, stereo rendering and real-phone tracking still require runtime testing.

## Desktop build repair

- The build log traced the failure to OpenXR build preprocessing. The template OpenXR asset listed 24 references to missing Meta OpenXR scripts. The Editor repair removes unresolved entries on script reload and before a ClubHub Desktop build. The repair code passed offline compilation. A new Unity build is pending.

## Phone streaming performance

- Changed the phone stream to one 448 × 448 camera render per update, targeting up to 15 FPS with asynchronous GPU readback where available. Both eye panels show the same image. Phone render shadows and post-processing are disabled.
- Unity CLI could not reach the live Editor Pipeline. Offline Desktop and PCVR compilation and browser syntax checks passed. Actual frame rate and latency remain unmeasured.

- The next phone viewer revision requests fullscreen on Start and targets up to 30 FPS at 320 × 320. The gaze menu spawns 1.55 m in front of the player as a world-space panel and uses head raycasts for dwell selection. Browser support and effective frame rate still need a phone test.

- Added the DormRoom reflection, an in-world gaze-menu launcher, and phone whiteboard marker strokes. Published and verified the room-specific standalone web app manifest. Unity Play Mode and phone verification are pending.

## Cloud GameHub and Unity Web

- Deployed GameHub, one Durable Object per multiplayer room, and D1 room metadata. A live cloud-browser smoke test confirmed room creation, two WebSocket clients, pose delivery and disconnect accounting.
- Added Unity Web scene/profile setup, browser-hosted motion and gaze controls, and web avatar pose rendering. Teleport now requires choosing the world-space Teleport action each time.
- Desktop, PCVR, and Web C# variants passed offline compilation. Web Build Support was installed and the Unity Web player built successfully. The game was published with the ClubHub page and compressed assets. A live cloud browser booted Unity and reached the menu. Real-device FPS measurement and multiplayer prop replication are pending.

## Standalone camera viewer

- Added a browser camera split-view with optional MediaPipe hand landmarks in `Cloudflare/camera-vr.html` and deployed it as the separate `cameratrack` Worker at `https://cameratrack.merkurrrr.com/`.
- The Worker proxies and caches MediaPipe runtime files and model. Fixed an unavailable package version and a double-slash WASM URL. Cloudflare Browser Rendering initialized the hand tracker and model; camera permission and live landmark tracking still need a real phone test. The page shows initialization stage and startup errors. Both eyes repeat the same image, with no stereo depth.
