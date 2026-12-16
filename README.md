# ClubHub for Oculus Quest 1

ClubHub is an independent, Rec Room-inspired social VR prototype targeting the original Oculus Quest (Quest 1). Explore a dorm and clubhouse, interact with props, and play with other people. The project is built in Unity 6000.6.12f1. The source project is based on Unity's VR Multiplayer template. ClubHub uses its existing URP, Input System, OpenXR, Netcode for GameObjects, Unity Transport, Multiplayer Services, and Vivox packages. The original template scenes and prefabs are available under `Assets/Scenes` and `Assets/VRMPAssets`.

[See the features here](#features).

## Features

Some features are one-device only. Availability varies by platform and build.

- **Play your way.** Desktop controls, PCVR, standalone Quest with Touch controllers, and PhoneVR in a mobile browser.
- **Explore and socialize.** Visit DormRoom, Skyline Loft, and ClubCenter, with lounge seating, a basketball court, and portals to Practice and Lounge rooms.
- **Interact with the world.** Grab and throw props, open drawers, change the duvet finish, and use whiteboards. PhoneVR supports marker drawing and an item spawn menu. Standalone Quest supports sleeping in bed and two-hand or two-controller prop resizing in solo play.
- **Customize your avatar.** The [Quest wardrobe](QUEST.md#wardrobe) has outfit and face controls, a rotating preview, five collections and three saved looks. Try your outfit on a full-size NPC in Spawn items.
- **Play together.** Standalone Quest and browsers use four-digit GameHub rooms. Desktop and PCVR offer LAN rooms and optional Unity Relay and Vivox voice with service setup.
- **Use PhoneVR tools.** Enable camera hand tracking, teleport from the floating menu, record a single view, spawn a third-person recording camera, or stream gameplay to a PC with a six-digit link. With Hands off, mark floor corners to resize your local dorm.

## Standalone Quest 1 support

The standalone Quest build runs directly on the headset. Build the APK with Unity’s standard Android target using Android 10 (API 29) minimum, IL2CPP, and ARM64. See [QUEST.md](QUEST.md) for the build command and headset controls.

The original Quest is enabled in the OpenXR configuration and uses Oculus Touch controllers. The Quest build requests 100% URP render scale and 4× MSAA. The five rooms use baked gradients, illuminated ceiling panels, maple boards and original wall illustrations. The APK keeps real-time shadows and live mirror rendering off. Sustained frame rate and image quality still need verification on a Quest 1.

In the headset, press **Y** or the left controller’s **Menu** button to open **ClubHub Settings**. Use either thumbstick to select **Move**, then press the right trigger to switch between the left and right movement sticks. The game saves your choice on the headset. Movement follows the direction you face.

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

See [PhoneVR](#phonevr) for setup and controls.

## Multiplayer

### Standalone Quest and browser

Open **Y → Rooms / Multiplayer** on Quest. Choose **Create room** and share the four digits with friends, or choose **Join with code** and enter their code. In [ClubHub Web](https://clubhub-gamehub.merku.workers.dev/) use the same code. Quest players can use either stick and the right trigger for the keypad. Select **JOIN** after entering the fourth digit. **B** goes back.

Up to eight players can join. Go to the same map to see each other. Using a portal keeps the connection. When players are elsewhere, the Quest room screen offers **Meet in** for the busiest other map. See [GameHub compatibility](NETWORKING.md) for what is synchronized. Desktop LAN and Unity Relay codes are separate.

### Desktop and PCVR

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

PCVR requires the Windows build support module, an active Windows OpenXR runtime, and the matching controller interaction profile. Use the OpenXR **Project Validation** page for graphics API and controller requirements. The PCVR profile adds `CLUBHUB_PCVR`; the project uses the existing Standalone OpenXR provider.

## Performance

ClubHub reuses the template's URP asset. The scenes use simple instancing-enabled materials, static geometry flags for lightmapping and occlusion, minimal runtime lighting without realtime shadows, and no new post-processing. Desktop starts at the Low graphics setting with reduced render scale and texture resolution. Lightmap and occlusion data still need to be baked in Unity. See [PROGRESS.md](PROGRESS.md) for what has been verified.

## PhoneVR

1. Open [ClubHub](https://clubhub-gamehub.merku.workers.dev/) in your phone browser. Wait for the game to load, tap **Start phone VR**, and allow motion access.
2. Hold your phone sideways and move it slightly to start the split-screen view. Use **Enter fullscreen** if offered. On iPhone, open ClubHub from the Home Screen if Safari keeps its browser bar visible.
3. Look at the floating menu button until it opens. Select **Teleport**, then hold your gaze on a clear floor spot for three seconds. Select **Teleport** again before each jump.

- **Gaze controls.** Look at an interactive object until the meter fills. On a whiteboard, keep the reticle over the board to draw after the marker activates.
- **Hand tracking.** Select **Hands on** and allow camera access. Point at a menu button and hold the **+** on it for about a second. Pinch to grab a prop, then release the pinch to drop it. Point at the whiteboard to draw. Teleport still uses your gaze after you select it from the menu.
- **Rooms.** Use **Join room** or **Create room** on the start screen. In VR, **Join room** opens the in-game keypad. Enter the four-digit code and select **Enter**.
- **Recording.** Use **Record mode** in the floating menu to capture a single view. **Spawn camera** creates a third-person camera you can reposition with hand tracking.

## Cloud-hosted Web build

The Web client renders the rooms directly in the browser. It supports browser mouse/keyboard play and a phone orientation mode with split eye views, the world-space gaze menu, and whiteboard drawing. **Teleport** must be selected in the gaze menu before each three-second floor dwell.

1. In Unity Hub, go to **Installs → Unity 6000.6.12f1 → Manage → Add modules** and install **Web Build Support**.
2. Open the project, select **ClubHub → Create Web Build Profile**, and activate **ClubHub Web** in **File → Build Profiles**. Confirm that the Web template is **ClubHub**.
3. Build into `Build/Web`. The output should contain `index.html`, the generated `Build/` files and the web app manifest. Keep the whole directory together for deployment.
4. The current build is published at `https://clubhub-gamehub.merku.workers.dev/`. The deployed package uses the ClubHub viewer and Brotli-compressed Unity assets. GameHub streams the asset parts with the matching content types. Rebuild and republish to update the browser game.

The deployed GameHub uses D1 for room codes and expiration and a Durable Object per room for connections and player poses. Its cloud-browser smoke test created a room, joined twice, relayed a pose, and observed the count drop after disconnect. Physics props, whiteboard strokes and voice are local or unavailable in this initial Web client. The Linux Desktop and PCVR room systems still use their existing backend.

## Atlas map refresh

The scene processor builds the artwork on Unity's temporary scene copies. Open a built player to see the finished rooms. The original scene names, network destinations and floor colliders are preserved.

- **DormRoom** has a warm sunset palette, curtains, string lights and a star medallion.
- **Skyline Loft** has cool blue walls, a moon rug and an orbital installation under the skylight.
- **ClubCenter** has a suspended canopy, arrival plaza and matching symbols and floor stripes at the three portals.
- **PracticeRoom** has three throwing lanes. Throw the supplied balls at the rings for 1, 3 or 5 points. Bring a ball back out of the target area to score again.
- **LoungeRoom** has a night skyline and five musical floor circles. Move onto a circle to play a note. Leave and re-enter to repeat it.

Music pads and scores are local. Scores reset on scene load. Check target registration, sign readability, headset frame time and audio on hardware before release.

## Boardwalk update for standalone Quest

Point at a portal and tap the right trigger. Follow the portal row past Lounge in Club Center to reach the new rooms.

- **Neon Lanes** has five lanes. Grab a ball from a stand with the right trigger, swing forward and let go near the floor. Each lane tracks its own fallen pins and best rack of ten for this visit. Pins reset five seconds after the last knockdown. Loose bowling balls return automatically. Scores use quick rounds, without traditional ten-frame bonuses.
- **Coral Cove** has three pearls. Follow the dotted paths and drop each pearl in the gold ring. Deliver all three to reset the hunt.
- **Shooting Range** is the orange portal left of Dorm Room in Club Center. Grab a blaster from the firing counter with the right trigger and keep holding it. Fire with the right grip or A. On PCVR, hold grip and fire with the trigger. On desktop, left click grabs and fires, right click drops. Shoot the green START plate for a 60-second round. Near plates score 1 point per ring, swinging and far plates score more, and centre hits score triple. Hit plates fold down and pop back up. Your best round is shared with players in the same GameHub room. Dropped blasters return to the counter.
- **Wardrobe** now has eight slots and nine collections. Try Deep dive, Pit crew, Moon bunny and Signal. Existing slots keep their numbers.

Point at the lower drawer, hold the right trigger and pull back to open it. Push forward to close it. Release to leave it in place. Open the wardrobe doors with the right trigger to edit your outfit.

In **Settings → Nameplate**, use either stick and the right trigger to enter up to 14 characters. DEL removes a character, OK saves locally and B cancels. Other updated Quest clients see the name above your avatar. Choose a nickname since room members can see it.

GameHub now accepts all seven maps. Updated Quest clients exchange controller poses, outfits, nameplates, holds and releases of numbered scene props, and per-lane bests. Pin falls and throws run on each device and can diverge. Fish, spawned items, whiteboards and wardrobe doors remain local. See [Networking](NETWORKING.md) for what was tested.
