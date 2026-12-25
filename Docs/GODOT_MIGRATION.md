# METRO POLICE — Godot Migration Plan

## Engine decision
Unity is discontinued as the active development target. Godot 4.8 Standard is the new engine, using GDScript for Android portability. The Unity project remains on the original branch as a historical reference until migration parity is reached.

## Non-negotiable product constraints
- Android landscape, single-player, fictional open city, OnePlus 13 reference device.
- No shifts, clock-in/out, or forced end-of-day.
- Preserve LSPDFR-equivalent police gameplay only.
- No bodycam, prison-management simulation, unrelated life simulation, or feature creep.
- Ordinary buildings are exterior-only shells. Only essential story locations may have interiors.
- Zero-budget tooling and cloud CI where free quotas permit.

## Migration strategy
1. Keep main unchanged as the Unity archive.
2. Work on godot-migration.
3. Reuse Blender procedural source and generated GLB assets; prefer glTF/GLB over FBX.
4. Port behaviour to GDScript by system, not by line-by-line C# translation.
5. Validate each system headlessly in GitHub Actions.
6. Add Android export templates and SDK in CI, then produce a genuine ARM64 APK.
7. Do not claim runtime or device testing until the relevant run/device result exists.

## Existing Unity gameplay to preserve
- Third-person mobile movement, camera and touch controls.
- Patrol sedan driving, emergency lights/siren, enter/exit and trunk equipment.
- Civilian traffic, signals, lane graph, road closures and roadblocks.
- Optional Dispatch and six core callout types.
- Traffic stop, driver interaction, MDT/plate/license lookup and lawful outcomes.
- Suspect commands, pursuit, last-known-position search and police helicopter support.
- Backup units, tow/recovery, minimap, route navigation and district streaming.
- Officer/civilian/suspect shared humanoid rigs and animation states.

## Current Godot vertical slice
The initial Godot project includes:
- Godot 4.8 project configuration and a runnable procedural greybox scene.
- Third-person CharacterBody3D movement and a touch virtual joystick.
- Optional Dispatch singleton with create/accept/decline/on-scene/resolve lifecycle.
- Landscape mobile viewport and a compact test district made from exterior-only building masses.
- GitHub headless import/parse validation workflow.

This is a foundation slice, not feature parity or a release build. Vehicle physics, production characters, full city assets, traffic, arrest workflows, helicopter AI, and Android APK export remain to be migrated and validated.
