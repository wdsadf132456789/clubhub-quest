# ClubHub for Oculus Quest 1

ClubHub is an independent, Rec Room-inspired social VR prototype targeting the original Oculus Quest (Quest 1). Explore a dorm and clubhouse, play mini-games in eight rooms, interact with props, and play and talk with other people. The project is built in Unity 6000.6.12f1. The source project is based on Unity's VR Multiplayer template. ClubHub uses its existing URP, Input System, OpenXR, Netcode for GameObjects, Unity Transport, Multiplayer Services, and Vivox packages. The original template scenes and prefabs are available under \`Assets/Scenes\` and \`Assets/VRMPAssets\`.

The playable client is also published at [ClubHub Web](https://clubhub-gamehub.merku.workers.dev/), which also hosts the GameHub relay for four-digit rooms.

- [Features](#features)
- [Rooms](#rooms)
- [Controls](#controls)
- [Multiplayer and voice chat](#multiplayer-and-voice-chat)
- [Building](#building)
- [Project structure](#project-structure)

## Features

Some features are one-device only. Availability varies by platform and build.

- **Play your way.** Desktop controls, PCVR, standalone Quest with Touch controllers or hand tracking, and PhoneVR in a mobile browser.
- **Eight rooms.** DormRoom, Skyline Loft, ClubCenter, PracticeRoom, LoungeRoom, Neon Lanes, Coral Cove and the Shooting Range. Rooms are linked by portals from ClubCenter.
- **Mini-games.** Throwing lanes in Practice, musical floor circles in Lounge, five bowling lanes in Neon Lanes, a pearl hunt in Coral Cove, and 60-second blaster rounds in the Shooting Range.
- **Interact with the world.** Grab and throw props, open drawers, change the duvet finish, and use whiteboards. PhoneVR supports marker drawing and an item spawn menu. Standalone Quest supports sleeping in bed and two-hand or two-controller prop resizing in solo play.
- **Customize your avatar.** The [Quest wardrobe](QUEST.md#wardrobe) has outfit and face controls, a rotating preview, nine clothing collections and eight saved looks. Try your outfit on a full-size NPC in Spawn items. A nameplate of up to 14 characters is shown above your avatar to other Quest players.
- **Play together.** Standalone Quest and browsers use four-digit GameHub rooms for up to eight players. Quest players in the same room can talk with built-in voice chat. Desktop and PCVR offer LAN rooms and optional Unity Relay and Vivox voice with service setup.
- **Use PhoneVR tools.** Enable camera hand tracking, teleport from the floating menu, record a single view, spawn a third-person recording camera, or stream gameplay to a PC with a six-digit link. With Hands off, mark floor corners to resize your local dorm.

Your body collider follows your headset in VR in every room. When you step away from where you spawned, balls and pins no longer bounce off an invisible body at the spawn spot, and your own body never deflects balls or props.

## Standalone Quest 1 support

The standalone Quest build runs directly on the headset. Build the APK with Unity's standard Android target using Android 10 (API 29) minimum, IL2CPP, and ARM64. See [QUEST.md](QUEST.md) for the build command and headset controls.

The original Quest is enabled in the OpenXR configuration and uses Oculus Touch controllers. The Quest build requests 100% URP render scale and 4× MSAA. The rooms use baked gradients, illuminated ceiling panels, maple boards and original wall illustrations, added to temporary scene copies at build time. The APK keeps real-time shadows and live mirror rendering off. Sustained frame rate and image quality still need verification on a Quest 1.

In the headset, press **Y** or the left controller's **Menu** button to open **ClubHub Settings**. Use either thumbstick to select **Move**, then press the right trigger to switch between the left and right movement sticks. The game saves your choice on the headset. Movement follows the direction you face.

## Rooms

Open \`Assets/ClubHub/Scenes/DormRoom.unity\` in the matching Unity Editor and enter Play Mode. DormRoom is the first scene in the ClubHub build. Point at a door or portal and use the interact control (right trigger on Quest, **E** on desktop) to travel.

The scene processor builds the room artwork on Unity's temporary scene copies, so open a built player to see the finished rooms. The original scene names, network destinations and floor colliders are preserved.

| Room | How to reach it | What to do |
| --- | --- | --- |
| **DormRoom** | Start here | Warm sunset palette, curtains, string lights and a star medallion. Try the duvet color, toss the desk ball, edit your outfit in the wardrobe, sleep in bed, then use the Club Center door. |
| **Skyline Loft** (LoftDorm) | Door in DormRoom | Cool blue walls, a moon rug, an orbital installation under the skylight, and a window onto a grass plane with tree cutouts. |
| **ClubCenter** | Door in DormRoom or Skyline Loft | Reception, a lounge, a basketball court, whiteboards and a playground (ladder, monkey bars, swing). The portal row on the far wall leads to the other rooms. |
| **PracticeRoom** | ClubCenter portal row | Three throwing lanes. Throw the supplied balls at the rings for 1, 3 or 5 points. Bring a ball back out of the target area to score again. |
| **LoungeRoom** | ClubCenter portal row | Night skyline and five musical floor circles. Move onto a circle to play a note. Leave and re-enter to repeat it. |
| **Neon Lanes** | Portal row past Lounge | Five bowling lanes (see below). |
| **Coral Cove** | Portal row past Neon Lanes | Pearl hunt (see below). |
| **Shooting Range** | Orange portal left of Dorm Room | Blaster target range with 60-second rounds (see below). |

Duvet finishes and whiteboard notes save on the current device. Music pads and scores are local, and scores reset on scene load.

### Neon Lanes

Five bowling lanes, each with its own ball stand. Grab a ball from a stand, swing forward and let go near the floor. Each lane tracks its own fallen pins and best rack of ten for this visit. Pins reset five seconds after the last knockdown, and loose bowling balls return automatically. Scores use quick rounds, without traditional ten-frame bonuses. In a GameHub room, lane bests are shared with the other players on the map.

### Coral Cove

Three pearls sit on stands. Follow the dotted paths and drop each pearl in the gold ring. Deliver all three to restore the reef; the hunt resets a few seconds later.

### Shooting Range

The Shooting Range is the orange **SHOOTING RANGE** portal to the left of Dorm Room in ClubCenter. The door back to ClubCenter stands on the left side of the room, behind the firing line.

- **Blasters.** Three blasters rest on the firing counter. Grab one and keep holding it to shoot. Dropped blasters return to the counter on their own.
- **Start a round.** Shoot the green **START** plate on the right to begin a 60-second round. The hanging board shows your score, the time left and the best round.
- **Targets.** Three lanes each have a near plate, a swinging middle plate and a small far plate, and two runners move across the range. A hit plate folds down and pops back up.
- **Scoring.** Points are the ring you hit (1 for the outer ring, 2 for the middle, 3 for the centre) multiplied by the plate's value: 1 for near plates, 2 for the swinging middle plates, 3 for far plates and one runner, and 4 for the other runner. Only hits during a round count. Your best round is shared with players in the same GameHub room.

| Platform | Hold the blaster | Fire |
| --- | --- | --- |
| Standalone Quest | Hold the right trigger | Right grip or **A** (jump is disabled while you hold a blaster) |
| PCVR | Hold the right grip | Right trigger |
| Desktop | Left click to grab | Left click fires toward the crosshair, right click drops |
| Hand tracking (Quest) | Pinch | Not available |

## Controls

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

| Action | Standalone Quest | PhoneVR |
| --- | --- | --- |
| Move | Left thumbstick by default. Change it in Settings | Use Teleport |
| Look | Head tracking | Phone motion |
| Turn | Turn your head or body | Turn your phone |
| Interact | Aim the right-hand ray and press trigger | Aim with your gaze or tracked hand until the meter fills |
| Grab | Hold the right trigger near a prop | Pinch near a prop with hand tracking enabled in the Web build |
| Release / throw | Release the right trigger | Release the pinch in hand tracking mode |
| Teleport | — | Select **Teleport** in the gaze menu, then look at a clear floor spot for three seconds |
| Open menu | Press Y or the left Menu button | Select the floating menu in the game world |
| Change outfit | Open the wardrobe with the right trigger, then X for Outfit, Face or Looks | Avatar settings in the Web build |
| Multiplayer | Rooms / Multiplayer, then Create room or Join with code | Create or join from the browser lobby, or choose Join room in-game |
| Sleep in bed | Press X near the bed | — |

On Quest, hold the right trigger near a loose prop, swing your hand and release the trigger during the swing to throw. With tracked hands, pinch and open your fingers instead. Release while still to drop. Point at the lower drawer, hold the right trigger and pull back to open it, and push forward to close it.

In **Settings → Nameplate**, use either stick and the right trigger to enter up to 14 characters. **DEL** removes a character, **OK** saves locally and **B** cancels. Choose a nickname, since room members can see it.

See [PhoneVR](#phonevr) for setup and controls.

## Multiplayer and voice chat

### Standalone Quest and browser

Open **Y → Rooms / Multiplayer** on Quest. Choose **Create room** and share the four digits with friends, or choose **Join with code** and enter their code. In [ClubHub Web](https://clubhub-gamehub.merku.workers.dev/) use the same code. Quest players can use either stick and the right trigger for the keypad. Select **JOIN** after entering the fourth digit. **B** goes back.

Up to eight players can join a room. Codes accept new connections for six hours. Go to the same map to see each other. Using a portal keeps the connection. When players are elsewhere, the Quest room screen offers **Meet in** for the busiest other map. Desktop LAN and Unity Relay codes are separate.

The relay is \`https://clubhub-gamehub.merku.workers.dev\`. It accepts all eight maps. Updated Quest clients exchange head and controller poses, outfits, nameplates, holds and releases of numbered scene props, per-lane bowling bests and the Shooting Range best. Pin falls and throws run on each device and can diverge. Shooting Range shots and hits are shown on the device that fires. Fish, spawned items, whiteboards and wardrobe doors remain local. The relay provides no authoritative physics or persistent world state. See [Networking](NETWORKING.md) for what was tested.

### Voice chat (Quest)

Quest headsets relay microphone voice through the same GameHub room socket. In **Y → Settings → Voice**, cycle between **Voice: Off**, **Voice: Listen only** and **Voice: Mic on**. Choosing a microphone mode the first time asks for Android microphone permission; until it is granted the row shows **Voice: Allow microphone**. Other updated Quest players in the same room hear you, and their avatars move their mouths while you speak. Voice only works inside an active GameHub room. The browser client does not send or play this voice chat.

### Desktop and PCVR

Enter ClubCenter and open the menu. Set a username, then choose a connection mode.

- **LAN** — Use **Host LAN** on one copy and **Join LAN** on the other with the host's IPv4 address. Use \`127.0.0.1\` for two copies on the same computer. LAN uses UDP port 7777.
- **Online** — Link the Unity project to your organization/project in **Project Settings → Services**. In Unity Cloud, configure the same environment for Authentication with anonymous sign-in, Multiplayer Services sessions, and Relay. Build both profiles with the same project and environment. Use the public room list or share a room's join code privately. The source project currently has an empty Cloud project ID.
- **Voice** — Configure Vivox in the same Unity Cloud project to enable the optional online room voice channel. Voice is opt-in and joins with the microphone muted. The room menu has local participant mute, avatar block, and local report controls. Reports save one record on the device and have no submission or review backend.

Room membership is confined to ClubCenter in this prototype. Leave the room from the menu to use a portal. Start with a two-client LAN check before validating Relay or voice.

## Building

### Standalone Quest

\`\`\`sh
unity build . --target Android --execute-method ClubHub.Editor.ClubHubQuestBuild.Build --output Build/Android/ClubHub-Quest.apk --allow-dirty-build --non-interactive --log-file Logs/quest-build.log --no-tail
\`\`\`

The standalone APK targets ARM64 and Vulkan with Android API 29 as the minimum. Use incremental builds and keep the Library, Bee and Gradle caches; see [AGENTS.md](AGENTS.md).

### Desktop and PCVR profiles

The ClubHub menu creates the profile assets with a shared scene list. The profile assets must be generated in Unity once the Editor can start.

| Profile | Target | Setup |
| --- | --- | --- |
| ClubHub Desktop | Linux x86_64 | **ClubHub → Create Desktop Build Profile**, then **ClubHub → Build Desktop** |
| ClubHub PCVR | Windows x86_64 | **ClubHub → Create PCVR Build Profile**, activate it in **File → Build Profiles**, verify OpenXR Standalone settings, then build |

If an older editor session logged an OpenXR NullReferenceException while building, allow scripts to reload. ClubHub repairs missing OpenXR feature references on reload. You can also run **ClubHub → Repair OpenXR Settings**. Use **ClubHub → Build Desktop** for Linux so its build excludes the Standalone XR loader.

PCVR requires the Windows build support module, an active Windows OpenXR runtime, and the matching controller interaction profile. Use the OpenXR **Project Validation** page for graphics API and controller requirements. The PCVR profile adds \`CLUBHUB_PCVR\`; the project uses the existing Standalone OpenXR provider.

### Web build

The Web client renders the rooms directly in the browser. It supports browser mouse/keyboard play and a phone orientation mode with split eye views, the world-space gaze menu, and whiteboard drawing. **Teleport** must be selected in the gaze menu before each three-second floor dwell.

1. In Unity Hub, go to **Installs → Unity 6000.6.12f1 → Manage → Add modules** and install **Web Build Support**.
2. Open the project, select **ClubHub → Create Web Build Profile**, and activate **ClubHub Web** in **File → Build Profiles**. Confirm that the Web template is **ClubHub**.
3. Build into \`Build/Web\`. The output should contain \`index.html\`, the generated \`Build/\` files and the web app manifest. Keep the whole directory together for deployment.
4. The current build is published at \`https://clubhub-gamehub.merku.workers.dev/\`. The deployed package uses the ClubHub viewer and Brotli-compressed Unity assets. GameHub streams the asset parts with the matching content types. Rebuild and republish to update the browser game.

The deployed GameHub uses D1 for room codes and expiration and a Durable Object per room for connections and player poses. The Linux Desktop and PCVR room systems still use their existing backend.

## PhoneVR

1. Open [ClubHub](https://clubhub-gamehub.merku.workers.dev/) in your phone browser. Wait for the game to load, tap **Start phone VR**, and allow motion access.
2. Hold your phone sideways and move it slightly to start the split-screen view. Use **Enter fullscreen** if offered. On iPhone, open ClubHub from the Home Screen if Safari keeps its browser bar visible.
3. Look at the floating menu button until it opens. Select **Teleport**, then hold your gaze on a clear floor spot for three seconds. Select **Teleport** again before each jump.

- **Gaze controls.** Look at an interactive object until the meter fills. On a whiteboard, keep the reticle over the board to draw after the marker activates.
- **Hand tracking.** Select **Hands on** and allow camera access. Point at a menu button and hold the **+** on it for about a second. Pinch to grab a prop, then release the pinch to drop it. Point at the whiteboard to draw. Teleport still uses your gaze after you select it from the menu.
- **Rooms.** Use **Join room** or **Create room** on the start screen. In VR, **Join room** opens the in-game keypad. Enter the four-digit code and select **Enter**.
- **Recording.** Use **Record mode** in the floating menu to capture a single view. **Spawn camera** creates a third-person camera you can reposition with hand tracking.

## Performance

ClubHub reuses the template's URP asset. The scenes use simple instancing-enabled materials and minimal runtime lighting without realtime shadows. Desktop starts at the Low graphics setting with reduced render scale and texture resolution. The Quest room finishes are vertex-painted at build time and do not need a lightmap bake. See [PROGRESS.md](PROGRESS.md) for what has been verified. Check target registration, sign readability, headset frame time and audio on hardware before release.

## Project structure

| Path | Contents |
| --- | --- |
| \`Assets/ClubHub/Scenes/\` | The eight rooms: DormRoom, ClubCenter, PracticeRoom, LoungeRoom, LoftDorm, NeonLanes, CoralCove, ShootingRange |
| \`Assets/ClubHub/Scripts/\` | Player rig and controls, props, interactions, wardrobe and avatars, GameHub client (\`ClubHubGameHub.cs\`, \`GameHubSocket.cs\`), voice (\`ClubHubVoice.cs\`), Neon Lanes and Coral Cove (\`ClubHubBoardwalk.cs\`), Shooting Range (\`ClubHubRange.cs\`), Web and PhoneVR client |
| \`Assets/ClubHub/Editor/\` | Quest build (\`ClubHubQuestBuild.cs\`), build profiles, and the Android scene processor that bakes room art (\`ClubHubInteriorBake.cs\`, \`BoardwalkRooms.cs\`, \`RangeRooms.cs\`) |
| \`Assets/ClubHub/Prefabs/\` | The shared \`ClubHub Player\` prefab |
| \`Assets/ClubHub/Resources/\`, \`Assets/ClubHub/Materials/\` | Shaders, materials, audio, hand models and the phone viewer page |
| \`Cloudflare/\` | GameHub relay worker (\`gamehub.mjs\`), schema and live room test (\`check-room.mjs\`) |
| \`QUEST.md\` | Quest controls, wardrobe, rooms and build command |
| \`NETWORKING.md\` | GameHub protocol, compatibility and connection checks |
| \`PROGRESS.md\` | Implementation notes and verification history |

Run \`node Cloudflare/check-room.mjs\` for a live two-client relay test. It creates a temporary four-digit room.
