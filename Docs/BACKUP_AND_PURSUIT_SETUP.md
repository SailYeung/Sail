# Backup and pursuit prototype

## Backup units
- `BackupUnitAI.cs`: NavMesh-based unit response, arrival, follow-player, hold-position, and return states.
- `BackupRequestManager.cs`: spawns and manages a capped number of AI units.

### Scene setup
1. Create a backup vehicle/officer prefab with a `NavMeshAgent` and `BackupUnitAI`.
2. Bake a NavMesh across the test road and scene access routes.
3. Add `BackupRequestManager` to a scene manager object.
4. Assign the prefab, at least one safe spawn point, player Transform, and a return point.
5. Connect UI buttons to `RequestBackupToPlayer()`, `OrderAllUnitsToFollow()`, `OrderAllUnitsToHold()`, and `StandDownAllUnits()`.
6. For a specific incident location, call `RequestBackup(worldPosition)`.

## Mobile backup integration

The graybox scene builder creates a basic backup-officer proxy, four candidate spawn points, and mobile Request / Follow / Hold / Stand Down controls. Dispatch feedback reports when a unit cannot be created because a valid NavMesh route is unavailable. Production officer models and a baked NavMesh are still required.

## Pursuit
- `PursuitManager.cs` tracks the suspect vehicle, elapsed time, target distance, approximate speed risk, stopped/resumed state, termination, and clear.
- Visual contact uses a non-allocating raycast between patrol and suspect vehicles. When blocked or beyond the configured reacquisition radius, the pursuit remains active and preserves the last known target position instead of immediately terminating.
- After the visual-contact grace period, the HUD reports that the officer should search the last known position. When the target becomes visible again, the system restores visual contact and updates the last-seen position.
- `PursuitMobileHudController.cs` displays visual-contact state, last-known distance, and time since contact was lost.
- `MobileMinimapController.cs` adds a red last-known-position marker while visual contact is lost. The marker is clamped to the minimap edge and points toward the off-screen position.
- Visual-contact speed estimation uses Rigidbody linear velocity when available and a smoothed positional fallback. A saturated raycast hit buffer is treated as blocked to avoid false-positive visibility.
- Refusing a traffic stop in `CivilianRoadTrafficAI.cs` attempts to select a reachable road-graph destination at least 100 metres away and builds an escape route using closure-aware graph routing. When one escape leg ends, it attempts to select another connected road segment so the suspect does not immediately despawn. If no valid route can be found, the vehicle finishes its current route; it does not receive a straight-line escape path.
- Connect a vehicle AI's refusal-to-yield event to `StartPursuit(suspectVehicle)`.
- Connect the player's confirmed stop interaction to `ConfirmTargetStopped()`.
- The player or scenario logic explicitly calls `TerminatePursuit(reason)` or `ClearPursuit()`.

## Police air support

The pursuit HUD includes a Request Air control that is only visible during an active vehicle pursuit. The police helicopter proxy tracks the fleeing vehicle from above, illuminates the target with a searchlight, and searches the last known position briefly if visual contact is lost. It returns after the pursuit ends or the search interval expires. This is a simple prototype follow rig, not a final flight model or pilot simulation.

## Prototype limits
Backup navigation and pursuit risk are scaffolding only. NavMeshAgent is not production vehicle AI. Pursuit risk currently uses speed and distance as simple indicators; it does not assess pedestrians, intersections, weather, road geometry, or collision probability. No automated tactical manoeuvres are implemented. Add scene-specific testing before enabling these systems in the open world.


## Backup spawn validation

- Backup spawn points must be non-null and within 5 metres of a baked NavMesh. The manager samples the NavMesh before instantiating a unit.
- A newly created unit is removed if it cannot acquire a valid initial route. Existing units are guarded against invalid/off-NavMesh agent state.
- Ensure the backup prefab's NavMeshAgent radius, height, area mask and avoidance settings fit the authored pedestrian/vehicle navigation surfaces.

### Visual contact tuning and validation

Inspector defaults on `PursuitManager`:
- Visual contact grace period: 2.5 seconds.
- Target reacquisition radius: 110 metres.
- Line-of-sight ray height: 1.2 metres.

Test with a clear road, then place a building or opaque obstacle between the patrol and suspect vehicles. Confirm that the pursuit remains active, the last known position does not jump while occluded, the HUD changes to search status after the grace period, and visual contact returns when the obstruction is cleared. Also test a suspect beyond the reacquisition radius. Collider layers and vehicle collider placement affect raycast visibility and must be checked in Unity. Also verify the red minimap marker follows the last-seen position in both North-Up and Player-Up modes, and confirm that a fleeing vehicle follows graph-connected roads rather than crossing building blocks. The generated escape route is a prototype waypoint route, not full vehicle path planning or lane-changing AI.
