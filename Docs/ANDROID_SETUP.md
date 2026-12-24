# Android Setup — OnePlus 13

## Project settings
Use Unity 6 with Universal Render Pipeline (URP).

In **File → Build Profiles**:
- Select Android.
- Switch platform to Android.
- Set orientation to Landscape Left / Landscape Right.
- Set package identifier, for example: `com.sailyeung.metropolice`.
- Set Minimum API Level to a level supported by the selected Unity version and target distribution.
- Use ARM64 (arm64-v8a).
- Enable IL2CPP for release builds.
- Use Vulkan with OpenGL ES fallback only after device testing.

## OnePlus 13 testing
Treat the OnePlus 13 as the reference high-end Android device, but do not hard-code device-specific assumptions.
- Test 60 FPS first, then evaluate a 90/120 FPS option only if stable.
- Provide 30/60 FPS caps.
- Test sustained performance after 15–20 minutes to check thermal throttling.
- Test touch input near screen edges and system gesture areas.
- Test battery use and device temperature.
- Test with both high and medium graphics presets.

## Recommended quality tiers
### High
High-quality textures, medium shadows, moderate traffic density, high LOD distance.

### Balanced
Medium textures, low/medium shadows, reduced pedestrian density, moderate LOD distance.

### Performance
Lower render scale, minimal real-time shadows, low traffic/pedestrian density, aggressive LOD.

## Build
Use Build Profiles to create an APK for local testing. For Play Store distribution, create an Android App Bundle (AAB) and configure signing.

## Important
The GitHub repository currently contains source scripts and design documentation, not a compiled APK or complete Unity scene. Unity project creation, assets, scene wiring, device testing, and Android signing are still required.


## Camera and character animation wiring

- Add `HumanoidAnimationDriver` to the player and NPC humanoid roots.
- Assign the Animator, CharacterController or NavMeshAgent, and (for suspects) SuspectBehaviorAI.
- Animator parameters supported by default: Float `Speed`; Bool `Grounded`, `HandsUp`, `Kneeling`, `Detained`, `Escorted`, `Fleeing`. Rename them in the component if the Animator Controller uses different names.
- The driver only sends state parameters. The actual Mecanim Animator Controller, humanoid clips, avatar mapping and retargeting still need to be authored/imported.
- Set the third-person camera collision mask to world geometry and exclude the player, vehicle and UI layers to avoid the camera SphereCast hitting the player itself.


## Open the Unity project scaffold

1. Install Unity Hub and Unity Editor **6000.0.33f1** with Android Build Support, Android SDK & NDK Tools and OpenJDK.
2. In Unity Hub choose **Add project from disk** and select the repository root containing `ProjectSettings/ProjectVersion.txt`.
3. Allow Package Manager to resolve `Packages/manifest.json` (URP 17.0.3, AI Navigation 2.0.8, Input System 1.11.2 and uGUI 2.0.0).
4. The repository currently has scripts and project settings but no committed playable scene, prefabs or URP Renderer asset. Create/import those before expecting a playable build.
5. Keep Active Input Handling on **Both** while the current scripts still use legacy editor keyboard input and EventSystem pointer interfaces. The mobile joystick itself reads touch pointer events.
6. After scenes and assets are configured, add the playable scene to Build Profiles and follow the Android settings above.


## One-click Android ARM64 APK build

The repository includes an Editor build menu at **METRO POLICE → Configure Android ARM64 Build** and **METRO POLICE → Build Android ARM64 APK**.

1. In Unity Hub, install Unity 6.0.33f1 with **Android Build Support**, including Android SDK & NDK Tools and OpenJDK.
2. Import the generated FBX assets, create prefabs, build the officer prototype animations, and build the graybox prototype scene.
3. Run **METRO POLICE → Validate Active Prototype Scene** and fix any reported missing references.
4. Run **METRO POLICE → Configure Android ARM64 Build**. Unity switches the active target to Android; wait for the target switch/reimport to finish.
5. Run **METRO POLICE → Build Android ARM64 APK**. The output path is `Builds/Android/METRO_POLICE.apk`.

The build script sets landscape orientation, IL2CPP, ARM64 only, minimum Android API 26, automatic target API, Linear color space and a unique application identifier. A local Unity Editor, licensed build environment and Android toolchain are still required. This repository has not yet produced or tested an APK; the script is a reproducible build entry point, not proof of a successful device build.
