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
