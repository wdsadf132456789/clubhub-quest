# ClubHub for Quest

This standalone Android project uses the existing ClubHub controller rig and the template's Meta Quest OpenXR loader with the Oculus Touch profile. The native headset and each controller supply position and rotation. The left stick moves by default. Movement follows the headset’s horizontal facing direction. Hold the right trigger to grab a nearby prop, then release to let it go. When the controller ray points at an interactable and there is no nearby prop, press the right trigger to use it. Open Settings with the left controller menu button or Y. Use either stick to select a setting and the right trigger to confirm. Settings can move locomotion to the right stick.

Walk up to the bed in DormRoom or Skyline Loft and press **X** on the left Touch controller for a short sleep sequence.

Skyline Loft has a window onto a grass plane with transparent tree cutouts. The view is assembled when the scene loads.

## Custom hand models

The supplied `LeftHand.fbx` and `RightHand.fbx` are in `Assets/ClubHub/Resources/QuestHands/`. Unity imports each model as a GameObject asset, and ClubHub loads it by name at the corresponding Touch controller grip. To adjust alignment later, use a prefab with a local identity root at the grip pivot (+Z forward, +Y up) and put mesh corrections on a child. Move the FBX to a different resource path before giving a wrapper prefab its old name.

With optical hand tracking active, the models use the tracked wrists and finger joints. With Touch controllers, the same meshes follow the grip poses with a small wrist offset.

To resize a prop in solo play, pinch it with your right hand first. Pinch near the held prop with your left hand and move your hands apart or together. Release your left pinch to keep the size and continue holding the prop. The resize is uniform.

## Build

```sh
unity build . --target Android --execute-method ClubHub.Editor.ClubHubQuestBuild.Build --output Build/Android/ClubHub-Quest.apk --allow-dirty-build --non-interactive --log-file Logs/quest-build.log --no-tail
```

The standalone APK targets ARM64 and Vulkan with Android API 29 as the minimum. The existing Meta Quest OpenXR feature includes the original Quest, and the Oculus Touch profile remains enabled.

For the original Quest, the URP asset uses 80% render scale and 2× MSAA. It skips realtime shadows and additional lights. The Android player skips live mirror rendering to avoid a second scene render. Aim for 72 frames per second on the headset, with an approximately 13.9 ms frame budget. Verify installation, OpenXR startup, Touch input, and sustained frame timing on an original Quest before treating it as supported.
