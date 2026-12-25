# World Chunk Streaming

## Overview
`WorldChunkStreamer` loads and unloads district Unity scenes additively around the player. It is a runtime foundation for expanding the city beyond the initial 3 x 3 blockout.

## Scene preparation
1. Run **METRO POLICE → Import Generated FBX Assets & Create Prefabs** after copying the Blender artifact into `Assets/Generated`.
2. Run **METRO POLICE → Build Additive District Scenes**. This creates up to nine scenes under `Assets/Scenes/World` and appends the generated scenes to Build Settings without removing the prototype scene.
3. Run **METRO POLICE → Validate District Scene Setup** to check that all nine district prefabs/scenes exist and are enabled in Build Settings.
4. The generated sector centers are aligned to the 320 m east-west by 260 m north-south grid. Their FBX objects already use world-space coordinates; the scene builder intentionally leaves each prefab root at identity.
5. Each district scene contains its imported district prefab and its static mesh colliders. The main prototype scene is not automatically switched to streaming; it currently contains the combined city mesh. Do not enable `WorldChunkStreamer` until the prototype uses district-only geometry and district seams, overlapping boundary objects, persistent player ownership and memory budget have been checked in Unity.
6. For manual streaming setup, place one `WorldChunkStreamer` in the persistent bootstrap scene, assign the player Transform, and add one Chunk entry per district. Use scene names without `.unity` and world-space centers (X, Z): `((x - 1) * 320, (z - 1) * 260)` for indices 0–2.
7. Keep district centers aligned to the same 320 m x 260 m grid.

## Runtime behavior
- Refreshes the desired chunk set at a configurable interval.
- Delays district unload by a configurable grace period (default two seconds), then rechecks player position to avoid unnecessary unload/reload pop-in when the player crosses back into a chunk.
- Loads nearby scenes using `LoadSceneMode.Additive`.
- Unloads scenes outside the configured radius.
- Avoids duplicate load/unload requests while an operation is in progress.
- `loadRadius` is measured in district-grid steps; the optional extra half-step keeps adjacent boundary chunks available.

## Important limitations
- The editor scene builder creates Unity district scenes from the already-exported FBX prefabs; it does not geometrically clip meshes at district boundaries.
- Scene names must be valid and included in the Android build.
- No persistent cross-scene object ownership, save-state migration, occlusion strategy, or memory budget management is implemented yet.
- The Blender generator also exports nine district FBX/GLB selections. Objects crossing a sector boundary may be included in more than one export, so inspect seams for overlapping geometry and z-fighting before enabling streaming.
- Unity Play Mode and Android device tests have not yet been run. Profile memory and loading hitches before increasing the number of active districts.
