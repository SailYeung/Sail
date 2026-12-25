# Godot Migration Backlog

## Phase 0 — Foundation
- [x] Create isolated Godot migration branch; preserve Unity source history.
- [x] Add Godot 4.8 project, landscape Android configuration and runnable scene.
- [x] Add player movement and touch joystick foundation.
- [x] Add optional dispatch lifecycle (accept, decline, resolve).
- [x] Restore generated Blender city/character asset pack during cloud builds.
- [x] Run Godot headless editor import and headless scene startup successfully.
- [x] Produce and verify installable Android ARM64 debug APK in GitHub Actions; APK ZIP integrity passed.

## Phase 1 — Playable patrol loop
- [x] Third-person player controller and virtual joystick prototype.
- [x] First-pass patrol sedan physics proxy and mobile drive controls.
- [x] Enter/exit vehicle and separate vehicle camera.
- [x] Player-centered minimap, incident marker and road-graph route overlay.
- [x] First dispatch callout lifecycle.
- [x] Right-side touch drag camera look, configurable sensitivity and mobile sprint control (interaction range checks remain).
- [ ] Real vehicle wheel/suspension physics, handling tuning and siren audio.

## Phase 2 — Police systems
- [x] Offline MDT sample records and plate/driver lookup.
- [x] Traffic stop lifecycle, release, warning and citation outcomes.
- [x] Suspect stop/flee/detain state commands.
- [x] Pursuit lifecycle, line-of-sight check, last-known position and reacquisition.
- [x] Helicopter search proxy restricted to active pursuit; no hidden-target tracking after LOS loss.
- [x] On-demand backup unit spawning.
- [x] Tow/recovery request and completion lifecycle.
- [x] Trunk open/close proxy, six traffic cones and one extinguisher inventory item.
- [ ] Full stop/arrest/cuff/seat/transport interaction and richer MDT data.
- [ ] Backup vehicle AI, dispatch response routing and complete tow truck animation.

## Phase 3 — City and population
- [x] Restore generated Metro City GLB, nine district chunks, road graph and character proxy assets in CI.
- [x] Load generated Metro City blockout in the Godot scene when available; retain greybox fallback.
- [x] Add static collision generation for imported city meshes.
- [x] Add offline road graph pathfinding.
- [x] Add civilian traffic lane-following proxy and signal compliance.
- [x] Add red/yellow/green intersection signal prototype.
- [x] Stream nine district GLB chunks around the player; keep nearby districts loaded.
- [x] Add civilian pedestrian population with sidewalk waypoint movement proxy.
- [ ] Add crosswalk logic, pedestrian signal compliance and richer civilian behavior.
- [ ] Add lane graph integration for full traffic route selection, junction turns and detours.
- [ ] Optimize draw calls, collision complexity, LOD and memory for mobile.

## Phase 4 — Production assets and device QA
- [x] Import officer and suspect proxy GLB models conditionally when restored by cloud build.
- [ ] Replace proxies with final realistic police/civilian/suspect models, materials and shared skeleton.
- [ ] Validate rigging, skin weights, locomotion, arrest and vehicle entry/exit animations.
- [ ] Replace sedan blockout with production police vehicle model, doors, trunk, lights and equipment.
- [ ] Add production audio, siren patterns, radio and environmental sound.
- [x] Run Android ARM64 APK export and APK integrity verification.
- [ ] Install and smoke-test on OnePlus 13 (requires physical-device test).
- [ ] Profile sustained frame rate, thermal behavior, memory and battery use on device.

## Status rules
A checked source task means code/assets are present and, where noted, cloud-imported. It does not imply full visual quality, complete feature parity, runtime play testing on a physical device, or release readiness. Unity source and Blender deliverables remain preserved in the repository history; Godot is the active engine branch.
