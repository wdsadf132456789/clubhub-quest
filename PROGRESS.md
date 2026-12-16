# ClubHub progress

## Quest wardrobe and four-digit rooms · 14 December 2026

- Added 14 appearance controls, five clothing collections, a rotating preview, three outfit slots, shuffle, undo and an NPC that wears the current outfit. Preserved the original shirt, hat and glasses indexes.
- Added four-digit room creation, a controller keypad, room population, meeting on another map, leaving and rejoining. See [Quest controls](QUEST.md) and [cross-play checks](NETWORKING.md).
- Unity Editor rendered ten models and checked all 101 choices, invalid codes, saved slot overwrite confirmation, loading and undo. The live browser game and the Quest client in the Editor exchanged poses and joined rooms created on either side. The current service shares head poses only. Remote outfits, hand tracking, voice, shared objects and whiteboard changes are outside the live four-digit protocol.
- On the headset, check both eyes, menu buttons, room entry from a different network, portal travel, Wi-Fi loss and frame times in a full room.

## Standalone Quest graphics · 14 December 2026

- The Android build includes DormRoom, ClubCenter, Skyline Loft, Lounge and Practice. The build processor adds painted lighting, maple boards, original wall art, room details and court geometry. The Quest menu uses the sci-fi panel with depth testing.
- The incremental build with Unity 6000.6.12f1 succeeded. The signed APK contains the new geometry in all five levels and the URP asset stores 4× MSAA and 1.0 render scale. The certificate matches the previous APK.
- Checked seven Editor views and raycast access to all eight room entrances. The local comparison page at `Build/Quality/ClubHub-comparison.html` compares room artwork at matching camera and render settings.
- Installed the graphics update on the original Quest through ADB. The installed APK's SHA-256 matched the local build. Controller input, menu readability in both eyes and ClubCenter frame timing still need testing on the headset.

## Implemented in project files

- Five serialized scenes, original primitive geometry and materials, and a shared player prefab. DormRoom includes furnishings, a mirror, props, a persistent duvet finish, and doors to ClubCenter and Skyline Loft. The live mirror is disabled on Quest. ClubCenter includes reception, seating, a basketball court, two local text whiteboards, spawn markers and three portals.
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

## Atlas map refresh

The scene processor builds the artwork on Unity's temporary scene copies. Open a built player to see the finished rooms. The original scene names, network destinations and floor colliders are preserved.

- **DormRoom** has a warm sunset palette, curtains, string lights and a star medallion.
- **Skyline Loft** has cool blue walls, a moon rug and an orbital installation under the skylight.
- **ClubCenter** has a suspended canopy, arrival plaza and matching symbols and floor stripes at the three portals.
- **PracticeRoom** has three throwing lanes. Throw the supplied balls at the rings for 1, 3 or 5 points. Bring a ball back out of the target area to score again.
- **LoungeRoom** has a night skyline and five musical floor circles. Move onto a circle to play a note. Leave and re-enter to repeat it.

Music pads and scores are local. Scores reset on scene load. Check target registration, sign readability, headset frame time and audio on hardware before release.

## Throwing props

Hold the right trigger near a loose prop, swing your hand and release the trigger during the swing. With tracked hands, pinch and open your fingers instead. Release while still to drop. After resizing, let go with the left hand first, then swing with the right.

The release uses up to 85 ms of tracked motion. Faster throws get up to 1.45× speed, capped just below 12 m/s. Throw distance and accuracy still need headset testing.

## Boardwalk update for standalone Quest

Point at a portal and tap the right trigger. Follow the portal row past Lounge in Club Center to reach the new rooms.

- **Neon Lanes** has five lanes. Grab a ball from a stand with the right trigger, swing forward and let go near the floor. Each lane tracks its own fallen pins and best rack of ten for this visit. Pins reset five seconds after the last knockdown. Loose bowling balls return automatically. Scores use quick rounds, without traditional ten-frame bonuses.
- **Coral Cove** has three pearls. Follow the dotted paths and drop each pearl in the gold ring. Deliver all three to reset the hunt.
- **Shooting Range** is the orange portal left of Dorm Room in Club Center. Grab a blaster from the firing counter with the right trigger and keep holding it. Fire with the right grip or A. On PCVR, hold grip and fire with the trigger. On desktop, left click grabs and fires, right click drops. Shoot the green START plate for a 60-second round. Near plates score 1 point per ring, swinging and far plates score more, and centre hits score triple. Hit plates fold down and pop back up. Your best round is shared with players in the same GameHub room. Dropped blasters return to the counter.

Your body collider now follows your headset in every room. When you step away from where you spawned, balls and pins no longer bounce off an invisible body at the spawn spot, and your own body never deflects balls or props.
- **Wardrobe** now has eight slots and nine collections. Try Deep dive, Pit crew, Moon bunny and Signal. Existing slots keep their numbers.

Point at the lower drawer, hold the right trigger and pull back to open it. Push forward to close it. Release to leave it in place. Open the wardrobe doors with the right trigger to edit your outfit.

In **Settings → Nameplate**, use either stick and the right trigger to enter up to 14 characters. DEL removes a character, OK saves locally and B cancels. Other updated Quest clients see the name above your avatar. Choose a nickname since room members can see it.

GameHub now accepts all seven maps. Updated Quest clients exchange controller poses, outfits, nameplates, holds and releases of numbered scene props, and per-lane bests. Pin falls and throws run on each device and can diverge. Fish, spawned items, whiteboards and wardrobe doors remain local. See [Networking](NETWORKING.md) for what was tested.
