# Godot Migration Backlog

## Phase 0 — Foundation
- [x] Create isolated Godot migration branch.
- [x] Add Godot 4.8 project and runnable greybox scene.
- [x] Add player movement and touch joystick foundation.
- [x] Add optional dispatch lifecycle.
- [ ] Run headless Godot validation and resolve all errors.
- [ ] Configure Android ARM64 export and produce a real APK.

## Phase 1 — Playable patrol loop
- [ ] Production-scale player capsule, camera orbit/look and vehicle entry/exit.
- [x] First-pass patrol sedan physics proxy, mobile steering/throttle/brake/reverse and emergency light toggle (runtime handling/audio still unverified).
- [ ] Basic minimap and route navigation.
- [ ] Traffic stop interaction and first callout objective.

## Phase 2 — Police systems
- [ ] Driver profiles and MDT records.
- [ ] Suspect compliance commands, detain/follow/release.
- [ ] Pursuit lifecycle, LOS, last-known position and reacquisition.
- [ ] Helicopter support restricted to active vehicle pursuits.
- [ ] Backup units and tow/recovery.
- [ ] Trunk inventory and deployable cones/extinguisher.

## Phase 3 — City and population
- [ ] Import nine district GLBs and road graph JSON.
- [ ] Exterior-only buildings, road junction cleanup and collision.
- [ ] Civilian traffic with signal compliance and route detours.
- [ ] Pedestrian population and navigation equivalents.
- [ ] District streaming, pooling and performance budgets.

## Phase 4 — Production
- [ ] Realistic officer/civilian/suspect models and shared skeleton.
- [ ] Animation state machine and procedural animation validation.
- [ ] Audio, emergency lighting and vehicle handling polish.
- [ ] Android performance profiling on OnePlus 13.
- [ ] APK smoke test, install test and release checklist.

## Status rules
A checked source task means code/assets exist in the Godot branch. It does not imply visual validation, runtime play testing, APK installation, or device performance testing.
