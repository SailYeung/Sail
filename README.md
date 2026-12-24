# METRO POLICE — Mobile Open-World Police Simulator

A single-player, mobile-first police simulator targeting Android. The OnePlus 13 is the initial performance reference device.

## Locked design decisions

- No shifts, clock-in, clock-out or mandatory schedules.
- Free patrol at any time; dispatch incidents are optional and can be declined.
- Third-person camera by default, with a first-person camera mode toggle.
- One 360-degree movement joystick; no four-direction D-pad.
- Single-player only.
- LSPDFR-inspired patrol and police interaction loop. No unrelated life-simulation or management systems.

## Technology target

- Unity 6, Universal Render Pipeline (URP)
- C#
- Android ARM64
- Landscape orientation
- Target device: OnePlus 13
- Runtime target: 60 FPS high/balanced modes, with a 30 FPS performance cap option

## Implemented source modules

- Mobile movement joystick, look input, third-person camera and first-person target mode.
- Patrol vehicle controller, emergency lights and siren hooks.
- Traffic stops, civilian driver profiles, MDT lookup, suspect commands and detention transport.
- Dispatch callout state tracking, pursuit risk tracking and backup-unit state machines.
- Road graph routing, NPC traffic waypoint following, signal compliance, following distance and road-closure rerouting.
- Two-cone police roadblocks, closure markers on the minimap and emergency traffic-signal pre-emption.
- Shared humanoid Animator parameter bridge, pedestrian wandering/emergency response and vehicle HUD visibility switching.
- Dispatch-to-road-graph navigation and minimap route integration.
- Additive district scene streaming controller.

These are gameplay code modules and prototypes. They still require Unity scenes, prefab references, NavMesh, animation clips, input wiring, materials and runtime validation.

## Procedural asset pipeline

`Tools/Blender/generate_metro_blockout.py` creates a 3 × 3 city blockout (960 m × 780 m), road graph JSON, nine district GLBs, a combined city GLB, a Blender scene and a rigged officer proportion proxy. The officer and city remain blockout/proxy assets, not final photorealistic production art.

A GitHub Actions workflow is configured to run Blender and upload generated outputs as a workflow artifact when the generator or workflow changes. The workflow must complete successfully before generated assets can be considered produced and validated.

## Current production gates

1. Run and inspect the Blender CI artifact; fix geometry and road graph issues.
2. Create/import the Unity 6 URP project, scenes and prefabs.
3. Configure shared Humanoid avatar, animation clips and NPC variants.
4. Wire traffic, patrol, dispatch, MDT, suspect and mobile HUD references in scenes.
5. Validate road intersections, NavMesh, chunk seams and collisions in Unity.
6. Build and profile on OnePlus 13, including sustained thermal tests.

## Repository layout

- `Assets/Scripts/Player`: player movement and camera
- `Assets/Scripts/Characters`: shared humanoid animation bridge
- `Assets/Scripts/UI`: mobile controls, minimap and HUD helpers
- `Assets/Scripts/Vehicles`: patrol vehicle and trunk equipment
- `Assets/Scripts/Traffic`: traffic AI, signals, stops and road closures
- `Assets/Scripts/Navigation`: road graph and routing
- `Assets/Scripts/Police`: stop procedure, suspect and transport systems
- `Assets/Scripts/Dispatch`, `Pursuit`, `Support`, `MDT`: core police gameplay
- `Assets/Scripts/World`: additive district streaming
- `Tools/Blender`: procedural city and officer proxy generator
- `Docs`: setup, production and validation notes

A Unity 6 project scaffold is now included (`ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json`), but playable scenes, prefabs, production assets and a compiled APK are not yet present. See [Docs/PROJECT_COMPLETION_AUDIT.md](Docs/PROJECT_COMPLETION_AUDIT.md) for the precise completion boundary.
