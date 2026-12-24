# World Chunk Streaming

## Overview
`WorldChunkStreamer` loads and unloads district Unity scenes additively around the player. It is a runtime foundation for expanding the city beyond the initial 3 x 3 blockout.

## Scene preparation
1. Split the city into district scenes. Use the existing district footprint as a starting point: 320 m east-west by 260 m north-south.
2. Keep each district's geometry and local props inside its own scene. Avoid duplicating shared boundary roads and props.
3. Add every district scene to Build Settings / Build Profiles.
4. Place one `WorldChunkStreamer` in the persistent bootstrap scene.
5. Assign the player Transform and add one Chunk entry per district. Set each entry's scene name exactly as it appears in Build Settings and its world-space center (X, Z).
6. Keep district centers aligned to the 320 m x 260 m grid.

## Runtime behavior
- Refreshes the desired chunk set at a configurable interval.
- Loads nearby scenes using `LoadSceneMode.Additive`.
- Unloads scenes outside the configured radius.
- Avoids duplicate load/unload requests while an operation is in progress.
- `loadRadius` is measured in district-grid steps; the optional extra half-step keeps adjacent boundary chunks available.

## Important limitations
- This component does not create district scenes or split the Blender export automatically.
- Scene names must be valid and included in the Android build.
- No persistent cross-scene object ownership, save-state migration, occlusion strategy, or memory budget management is implemented yet.
- The current Blender generator still exports one combined city blockout; district scene authoring/export remains a separate pipeline task.
- Unity Play Mode and Android device tests have not yet been run. Profile memory and loading hitches before increasing the number of active districts.
