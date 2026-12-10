# ClubHub

ClubHub is a social multiplayer prototype built in Unity 6000.6.12f1. The source project is based on Unity's VR Multiplayer template. ClubHub uses its existing URP, Input System, OpenXR, Netcode for GameObjects, Unity Transport, Multiplayer Services, and Vivox packages. The original template scenes and prefabs are available under `Assets/Scenes` and `Assets/VRMPAssets`.

## Start in DormRoom

Open `Assets/ClubHub/Scenes/DormRoom.unity` in the matching Unity Editor and enter Play Mode. DormRoom is the first scene in the ClubHub build. Try the duvet color interaction, toss the desk ball, then use the Club Center door. ClubCenter has reception, a lounge, basketball hoops, whiteboards, and portals to Practice, Lounge, and DormRoom. Duvet finishes and whiteboard notes save on the current device.

On Linux, if OpenXR Project Validation prevents desktop Play Mode, disable the OpenXR provider temporarily in **Project Settings → XR Plug-in Management → Standalone**. Re-enable it for the Windows PCVR build. The ClubHub Desktop build menu excludes Standalone XR loaders for the build and restores the Editor's loader list afterward.

| Action | Desktop | PCVR |
| --- | --- | --- |
| Move | WASD | Left thumbstick |
| Look | Mouse | Head tracking |
| Turn | Mouse | Right thumbstick. Press T on the companion keyboard to switch snap and smooth turning |
| Jump | Space | — |
| Interact | E | Aim the right-hand ray and press trigger |
| Grab | Left click | Hold right grip near a prop |
| Release / throw | Left click to release, right click to throw | Release right grip while moving the hand |
| Teleport | — | Hold the left primary face button and use the right trigger while pointing at the floor |
| Rooms, notes, settings | Esc | Left menu or secondary button, or Esc. Use the companion window's mouse and keyboard |

## Multiplayer

Enter ClubCenter and open the menu. Set a username, then choose a connection mode.

- **LAN** — Use **Host LAN** on one copy and **Join LAN** on the other with the host's IPv4 address. Use `127.0.0.1` for two copies on the same computer. LAN uses UDP port 7777.
- **Online** — Link the Unity project to your organization/project in **Project Settings → Services**. In Unity Cloud, configure the same environment for Authentication with anonymous sign-in, Multiplayer Services sessions, and Relay. Build both profiles with the same project and environment. Use the public room list or share a room's join code privately. The source project currently has an empty Cloud project ID.
- **Voice** — Configure Vivox in the same Unity Cloud project to enable the optional online room voice channel. Voice is opt-in and joins with the microphone muted. The room menu has local participant mute, avatar block, and local report controls. Reports save one record on the device and have no submission or review backend.

Room membership is confined to ClubCenter in this prototype. Leave the room from the menu to use a portal. Start with a two-client LAN check before validating Relay or voice.

## Build profiles

The ClubHub menu creates the profile assets with a shared scene list. The profile assets must be generated in Unity once the Editor can start.

| Profile | Target | Setup |
| --- | --- | --- |
| ClubHub Desktop | Linux x86_64 | **ClubHub → Create Desktop Build Profile**, then **ClubHub → Build Desktop** |
| ClubHub PCVR | Windows x86_64 | **ClubHub → Create PCVR Build Profile**, activate it in **File → Build Profiles**, verify OpenXR Standalone settings, then build |

If an older editor session logged an OpenXR NullReferenceException while building, allow scripts to reload. ClubHub repairs missing OpenXR feature references on reload. You can also run **ClubHub → Repair OpenXR Settings**. Use **ClubHub → Build Desktop** for Linux so its build excludes the Standalone XR loader.

PCVR requires the Windows build support module, an active Windows OpenXR runtime, and the matching controller interaction profile. Use the OpenXR **Project Validation** page for graphics API and controller requirements. The PCVR profile adds `CLUBHUB_PCVR`; the project uses the existing Standalone OpenXR provider. This Linux workspace has Linux build support only.

## Performance

ClubHub reuses the template's URP asset. The scenes use simple instancing-enabled materials, static geometry flags for lightmapping and occlusion, minimal runtime lighting without realtime shadows, and no new post-processing. Desktop starts at the Low graphics setting with reduced render scale and texture resolution. Lightmap and occlusion data still need to be baked in Unity. See [PROGRESS.md](PROGRESS.md) for what has been verified.

## Phone VR glasses

Phone VR uses the running ClubHub Desktop instance. The phone browser displays the player’s view in both eye panels and sends its orientation back to Unity. The phone and desktop share one avatar. The desktop stays running while the phone is connected.

1. In a Desktop build or Editor Play Mode, press **Esc → Host to Phone (VR Glasses Only)**.
2. Copy the phone link. It looks like `https://unitytest.merkurrrr.com/test/1234` and ends at the four-digit code. Use **Stop phone hosting** to end that link.
3. Open it on the phone, hold the phone sideways while facing forward, and tap **Enable motion and start**. Allow motion access. Match the pairing code shown on both screens and select **Approve this phone** on the desktop before inserting the phone in the viewer.
4. Look at a door or interactive target until its meter fills. Look at the floating **Gaze menu** button ahead and to your right, then select **Teleport** to arm it. Hold your gaze on a clear floor spot for three seconds. Each jump uses one arm. The same menu has **Resume** and **Disconnect from PC**.

**Fullscreen.** The Start tap requests fullscreen where the browser supports it. If Safari keeps its browser controls visible on iPhone, use Add to Home Screen and reopen the same active room from the Home Screen.

**Local preview.** Copy **local browser preview** and open it on the same desktop. Select **Preview with mouse** and move the cursor to steer the view. This exercises the local stream without mobile motion permissions.

**Standalone camera viewer.** Open [cameratrack.merkurrrr.com](https://cameratrack.merkurrrr.com/) over HTTPS, allow camera access, then tap **Start hand tracking** to load MediaPipe and draw hand landmarks over both eye panels. Camera video and hand tracking run in the browser; the Worker proxies and caches the tracker library and model. Both panels repeat the same camera image, so this is a split viewer and does not provide true stereo depth. The separate Worker source is `Cloudflare/cameratrack.mjs`; its embedded page is mirrored in `Cloudflare/camera-vr.html`.

**Public relay.** The `unitytest` Cloudflare Worker serves `unitytest.merkurrrr.com` and forwards the viewer, pairing, frame, and input paths through the existing tunnel to ClubHub on loopback port 8792. Keep the desktop app hosting while you use the phone. The Worker source lives in `Cloudflare/unitytest.mjs`.

The viewer targets up to 30 JPEG updates per second at 320 × 320. It renders once per update and shows the same image in both eye panels, so there is no stereo depth. GPU readback is asynchronous where supported. Motion is rotational, and latency depends on the desktop, phone browser, and network. Hold the reticle on a whiteboard until it turns into a white marker. Aim the marker around the board to draw. Looking off the board lifts the marker. Drawings stay on that board for the current visit. Desktop whiteboard typing and room settings remain available. The DormRoom mirror updates the room reflection when the player looks toward it nearby.

## Cloud-hosted Web build

The Web client renders the rooms directly in the browser. It supports browser mouse/keyboard play and a phone orientation mode with split eye views, the world-space gaze menu, and whiteboard drawing. **Teleport** must be selected in the gaze menu before each three-second floor dwell.

1. In Unity Hub, go to **Installs → Unity 6000.6.12f1 → Manage → Add modules** and install **Web Build Support**. The Linux x86_64 module only builds the desktop executable.
2. Open the project, select **ClubHub → Create Web Build Profile**, and activate **ClubHub Web** in **File → Build Profiles**. Confirm that the Web template is **ClubHub**.
3. Build into `Build/Web`. The output should contain `index.html`, the generated `Build/` files and the web app manifest. Keep the whole directory together for deployment.
4. The current build is published at `https://clubhub-gamehub.masd63812.workers.dev/`. The deployed package uses the ClubHub viewer and Brotli-compressed Unity assets. GameHub streams the asset parts with the matching content types. Rebuild and republish to update the browser game.

The deployed GameHub uses D1 for room codes and expiration and a Durable Object per room for connections and player poses. Its cloud-browser smoke test created a room, joined twice, relayed a pose, and observed the count drop after disconnect. Physics props, whiteboard strokes and voice are local or unavailable in this initial Web client. The Linux Desktop and PCVR room systems still use their existing backend.
# who
# who
# who
