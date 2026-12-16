# ClubHub for Quest

This standalone Android project uses the existing ClubHub controller rig and the template's Meta Quest OpenXR loader with the Oculus Touch profile. The native headset and each controller supply position and rotation. The left stick moves by default. Movement follows the headset’s horizontal facing direction. Hold the right trigger to grab a nearby prop, then release to let it go. When the controller ray points at an interactable and there is no nearby prop, press the right trigger to use it. Open Settings with the left controller menu button or Y. Use either stick to select a setting and the right trigger to confirm. Settings can move locomotion to the right stick.

Walk up to the bed in DormRoom or Skyline Loft and press **X** on the left Touch controller for a short sleep sequence.

Skyline Loft has a window onto a grass plane with transparent tree cutouts. The view is assembled when the scene loads.

## Wardrobe

In either dorm, point at the wardrobe doors and press the right trigger. **X** cycles through **Outfit**, **Face** and **Looks**. **B** closes the wardrobe. In the wardrobe the left stick always selects rows and changes choices, even if you walk with the right stick. Press the right trigger to advance or choose an action. Move the right stick sideways to rotate your preview.

- **Outfit** changes the shirt color, clothing style, accent, hat, glasses, badge and pack. Selecting Pack turns the model around.
- **Face** changes skin, hair, dye, eyes, mouth, cheek details and neckwear. Hats and glasses temporarily disappear from the preview when editing features they cover.
- **Looks** includes nine clothing collections, Shuffle and eight local slots. Select a slot, then Save or Wear. Replacing a saved look requires two trigger presses. Undo restores the appearance you had when you opened the editor.

Changes to your active outfit save automatically on the headset. Older shirt, hat and glasses selections carry over. The first-person view shows your torso and keeps your head out of view. Select **Spawn items → NPC** to place a stationary copy of your outfit in the room. It keeps that look when you change clothes.

## Four-digit rooms

Open **Y → Rooms / Multiplayer**. Choose **Create room** to get a code or **Join with code** to enter one. Use either stick and the right trigger. **DEL** removes one digit. **JOIN** connects after all four digits are entered. A leading zero counts. **B** backs out of the keypad or cancels a connection attempt.

Share the code with friends using [ClubHub Web](https://clubhub-gamehub.masd63812.workers.dev/) or another Quest. Meet on the same map, then move away from the shared spawn point to see each other. You can use portals or select **Meet in** when friends are on a different map. **Leave room** disconnects. After suspension or a lost connection, open Rooms and choose **Rejoin** if the code is still valid. See [Networking](NETWORKING.md) for limits.

## Custom hand models

The supplied `LeftHand.fbx` and `RightHand.fbx` are in `Assets/ClubHub/Resources/QuestHands/`. Unity imports each model as a GameObject asset, and ClubHub loads it by name at the corresponding Touch controller grip. To adjust alignment later, use a prefab with a local identity root at the grip pivot (+Z forward, +Y up) and put mesh corrections on a child. Move the FBX to a different resource path before giving a wrapper prefab its old name.

With optical hand tracking active, the models use the tracked wrists and finger joints. With Touch controllers, the same meshes follow the grip poses with a small wrist offset.

To resize a prop in solo play, pinch it with your right hand first. Pinch near the held prop with your left hand and move your hands apart or together. Release your left pinch to keep the size and continue holding the prop. With Touch controllers, hold the right trigger to grab the prop, then hold the left trigger near it and move the controllers apart or together. Release the left trigger to keep the size. Both controls resize uniformly in solo play.

## Build

```sh
unity build . --target Android --execute-method ClubHub.Editor.ClubHubQuestBuild.Build --output Build/Android/ClubHub-Quest.apk --allow-dirty-build --non-interactive --log-file Logs/quest-build.log --no-tail
```

The standalone APK targets ARM64 and Vulkan with Android API 29 as the minimum. The existing Meta Quest OpenXR feature includes the original Quest, and the Oculus Touch profile remains enabled.

## Quest graphics

The Android quality level uses `Assets/VRMPAssets/Settings/URP-Performant.asset` with **100% render scale** and **4× MSAA**. The head camera accepts MSAA and has dynamic resolution disabled. The 100% setting refers to the eye texture size requested by the XR runtime. Real-time shadows, HDR, extra lights and live mirror rendering remain disabled.

The Android scene processor in `Assets/ClubHub/Editor/ClubHubInteriorBake.cs` adds the room finishes to Unity's temporary scene copies at build time. The original source scenes retain their basic geometry in Edit mode. The light gradients and contact shading are painted into mesh vertices. The maple floor and decorations use two static meshes per room. These effects do not require a separate lightmap bake.

Check the doorway labels, controller menu, avatar preview, floor detail at a shallow angle and the basketball court in the headset. The Quest 1 frame-time target is about 13.9 ms at 72 Hz. Profile a full session in ClubCenter before drawing conclusions about sustained performance.

## Throwing props

Hold the right trigger near a loose prop, swing your hand and release the trigger during the swing. With tracked hands, pinch and open your fingers instead. Release while still to drop. After resizing, let go with the left hand first, then swing with the right.

The release uses up to 85 ms of tracked motion. Faster throws get up to 1.45× speed, capped just below 12 m/s. Throw distance and accuracy still need headset testing.

## Boardwalk update for standalone Quest

Point at a portal and tap the right trigger. Follow the portal row past Lounge in Club Center to reach the new rooms.

- **Neon Lanes** has five lanes. Grab a ball from a stand with the right trigger, swing forward and let go near the floor. Each lane tracks its own fallen pins and best rack of ten for this visit. Pins reset five seconds after the last knockdown. Loose bowling balls return automatically. Scores use quick rounds, without traditional ten-frame bonuses.
- **Coral Cove** has three pearls. Follow the dotted paths and drop each pearl in the gold ring. Deliver all three to reset the hunt.
- **Shooting Range** is the orange portal left of Dorm Room in Club Center. Grab a blaster from the firing counter with the right trigger and keep holding it. Fire with the right grip or A. On PCVR, hold grip and fire with the trigger. On desktop, left click grabs and fires, right click drops. Shoot the green START plate for a 60-second round. Near plates score 1 point per ring, swinging and far plates score more, and centre hits score triple. Hit plates fold down and pop back up. Your best round is shared with players in the same GameHub room. Dropped blasters return to the counter.
- **Wardrobe** now has eight slots and nine collections. Try Deep dive, Pit crew, Moon bunny and Signal. Existing slots keep their numbers.

Point at the lower drawer, hold the right trigger and pull back to open it. Push forward to close it. Release to leave it in place. Open the wardrobe doors with the right trigger to edit your outfit.

In **Settings → Nameplate**, use either stick and the right trigger to enter up to 14 characters. DEL removes a character, OK saves locally and B cancels. Other updated Quest clients see the name above your avatar. Choose a nickname since room members can see it.

GameHub now accepts all seven maps. Updated Quest clients exchange controller poses, outfits, nameplates, holds and releases of numbered scene props, per-lane bests, and room voice chat. Pin falls and throws run on each device and can diverge. Fish, spawned items, whiteboards and wardrobe doors remain local. In **Y → Settings → Voice**, cycle between Off, Listen only and Mic on (the first microphone mode asks for Android microphone permission). Other Quest players hear you through the room socket and their avatars move their mouths while you speak. See [Networking](NETWORKING.md) for what was tested.
