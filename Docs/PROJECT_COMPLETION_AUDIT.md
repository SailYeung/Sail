# METRO POLICE — Project Completion Audit

Last updated: 2026-12-25

Scope rule: continue only LSPDFR-equivalent police gameplay. Non-core medical-response prototypes are frozen: they are not added to the prototype scene or random callout rotation.

This audit distinguishes committed source code from assets and runtime work that has not been executed or validated. A script existing in GitHub does not mean the corresponding Unity feature is playable.

## Source modules implemented

| Area | Current source status | Remaining integration / validation |
|---|---|---|
| Player movement | 360-degree mobile joystick, sprint hook, CharacterController movement | Bind in a Unity scene; tune on touch hardware |
| Camera | Third-person follow, first-person target mode, look input, camera obstruction SphereCast | Assign camera targets and collision layers; test vehicle/door transitions |
| Patrol vehicle | Rigidbody sedan proxy, steering/throttle/brake/handbrake touch controls, alternating emergency lights, synthesized siren, enter/exit and camera target switching | Replace proxy with production vehicle, wheel/suspension physics, audio, handling tests and target-device tuning |
| Traffic stop | Runtime session manager discovers nearby pulled-over sedans, binds driver profile/procedure/controller, exposes contact → documents → selectable warning/citation/further-investigation/no-action → report flow | Player must approach within interaction range; roadside safety/path validation, multiple simultaneous stops, outcome-specific consequences, Unity physics and end-to-end play test |
| MDT | Mobile MDT panel with plate/license/name search; active traffic vehicles receive distinct fictional driver, license and vehicle records; database refreshes from active scene profiles | Add persistent world records and verify touch keyboard/search layout and query behavior in Unity |
| Suspects | Nearby-suspect detection and mobile show-hands/turn/kneel/detain/follow/stay/release controls; theft and suspicious-activity callouts spawn suspect actors with varied compliance, NavMesh flee behavior and physical follow-officer escort | Real humanoid suspect models/animations, baked NavMesh, vehicle-seat/station transport and full scenario testing |
| Dispatch | Core six callout types only; touch accept/decline/on-scene/resolve HUD, road-graph spawn anchors, route/minimap integration; theft/suspicious-activity callouts spawn suspects; collision and disabled-vehicle callouts spawn recoverable vehicle actors | Witness/evidence interactions, scenario-specific objectives and gameplay validation |
| Pursuit | Refused civilian road stops trigger pursuit tracking; fleeing traffic accelerates and does not yield; HUD shows elapsed time/risk/distance; police air support can be requested during an active pursuit and tracks the suspect/last known position with searchlight | Advanced flee route selection, target reacquisition, safe intervention, air-ground coordination and scene testing |
| Tow / recovery | Tow dispatch HUD detects eligible police-stopped or explicitly disabled civilian vehicles; a flatbed proxy arrives, loads the target, departs and removes the recovered vehicle from the active traffic pool | Road-graph route planning for tow truck, winch/tilt-bed animation, persistent impound lot, ownership/fees, callout integration and physics/obstacle testing |
| Backup | Up to three NavMesh backup units, procedural officer proxy, scene-built mobile request/follow/hold/stand-down controls, spawn/NavMesh guards | Production officer model/animations, baked NavMesh, patrol-car arrival/parking and scene testing |
| Traffic AI | Road graph routes that respect directed links and authored turn restrictions, waypoint driving, signal compliance, following distance, closure detours with route recovery, bounded spawning and recycling of completed routes | Lane-aware lane changes, safe merges, pedestrian/obstacle avoidance, production vehicle assets and collision testing |
| Roadblocks | Two-cone placement, solid closure volume, minimap markers and route detours | Prefab/collider layers, placement UI, road graph validation and gameplay testing |
| Signals | Two-axis signal phases and emergency pre-emption with yellow/all-red clearance | Assign signal heads and test curved approaches, multiple intersections and emergency routes |
| World streaming | Additive district scene streamer; Editor builder now converts the nine imported district prefabs into additive Unity scenes and appends them to Build Settings | Run the district scene builder in Unity, inspect duplicated boundary geometry/seams, configure the streamer and profile memory/loading |
| Animation bridge | Shared Mecanim parameter driver plus editor-generated placeholder idle/walk/run/hands-up/kneel/detained/escorted clips and Speed blend tree | Validate proxy deformation, replace placeholder clips with production animation and test transitions in Unity |
| Pedestrians | Shared-rig civilian proxy, bounded pooled population spawner, NavMesh wandering and flee response to nearby emergency patrol vehicles | Bake NavMesh per district, validate prefab agent/Animator setup, tune density and test performance |
| Mobile HUD | Joystick/look/action controls, minimap/routes, dispatch, traffic-stop outcome selection, pursuit/air-support panel, backup commands, suspect commands, MDT search and tow request | Run the Editor scene builder and verify touch targets, scaling and screen layouts on OnePlus 13 |
| Prototype scene | Editor menu builder can place imported city/officer prefabs and wires movement joystick, camera-look area, sprint button and upper-right live minimap | Run importer, animation builder and scene builder in Unity; resolve import/editor errors and verify vehicle/camera/animation interactions |

## Map and character production

- The Blender source generator describes a 3 × 3 blockout measuring 960 m × 780 m (0.7488 km²).
- The generator includes curved arterials, neighborhood loops, cul-de-sacs, a diagonal express corridor, one-way civic access, building masses, sidewalks, props a rigged officer proportion proxy, and a neutral-clothing civilian proportion proxy on a separate copy of the same Humanoid skeleton.
- RoadNetwork.json now supports directed connections and turnRestrictions metadata; the runtime graph uses edge-state routing to enforce turn restrictions.
- The Blender GitHub Actions workflow previously generated and uploaded the `.blend`, combined city GLB/FBX, nine district GLB/FBX files, officer proxy GLB/FBX and road graph. The current source exports a civilian proxy GLB/FBX. GitHub Actions run `51701372657` completed successfully: Python syntax, Blender generation, GLB officer/civilian skin validation, road graph validation and artifact upload all passed. Artifact `17815076866` contains the civilian FBX/GLB and all nine district GLBs. The civilian armature object path is aligned with the officer rig so generated animation bindings can be shared.
- Unity Editor tooling now configures generated FBX files through ModelImporter, adds static mesh colliders to city/district geometry, sets the officer to a Humanoid Avatar import, and creates reusable city/officer/civilian/district prefabs. The prototype builder also wires a bounded pooled civilian pedestrian population when the civilian prefab is present, generates a reusable civilian sedan proxy prefab, and configures graph-driven road traffic (10 initial vehicles, 16 active maximum). Spawned vehicles receive the scene road graph at runtime. It preserves previously registered district scenes when updating Build Settings. It creates an upper-right live minimap, loads the generated 355-node road graph, and creates a sedan proxy with touch steering/throttle/brake/handbrake, enter/exit, emergency lights, synthesized siren and camera-mode controls; it also creates a callout HUD with accept/decline/on-scene/resolve controls and seeds dispatch locations from road graph nodes. An editor animation builder can generate placeholder idle/walk/run/hands-up/kneel/detained/escorted clips, create a Speed blend tree and assign the same controller to both officer and civilian Humanoid prefabs. A one-click editor validator checks the active scene's critical player, camera, minimap, vehicle and dispatch references. This editor tooling has not yet been run in Unity.
- The generated artifact was downloaded and structurally inspected: 12 GLBs passed glTF 2.0 header/length/JSON checks; the officer proxy contains one skin with 42 joints. The civilian shared-rig export has since passed CI validation and is included in artifact `17815076866`.
- The road graph validator passed with 355 nodes and 708 directed edges. There are currently zero authored turn restrictions.
- Draco compression was unavailable in the runner, but GLB export completed without compression. Unity import, visual quality, district seams and animation deformation remain unverified. See [BLENDER_ARTIFACT_VALIDATION.md](BLENDER_ARTIFACT_VALIDATION.md).
- The officer and civilian are still primitive-based rigged proportion proxies. The civilian has no police equipment and shares the officer's Humanoid bone names and hierarchy, allowing the same animation clips to be evaluated across both prefab types. The Blender source now applies conservative parent/child two-bone blending near joints and rejects unweighted, over-influenced or non-normalized vertices during generation. This is a skinning-pipeline improvement only; it is not a photorealistic finished human model, and deformation still requires Blender/Unity inspection.
- The Blender CI pipeline now runs a generated-asset validator against GLB scene structure, district file count, officer skin attributes, joint-index bounds, normalized weights and the two-influence limit. The validator is source-committed; the new workflow run must complete successfully before this check is considered passed.
- The city is still a greybox. It is not a detailed, finished open-world environment.

## Outstanding work before a playable Android build

### Required asset work
1. Run the Blender workflow and inspect the generated artifact for mesh errors, road seams, normals, scale, officer/civilian deformation and GLB import.
2. Copy generated FBX assets into `Assets/Generated`, run the generated-model import/prefab menu, run the additive district scene builder, then run the graybox scene builder; resolve any editor/import issues.
3. Replace both officer and civilian proxies with production humanoid meshes; create additional driver and suspect variants on the shared skeleton.
4. Replace the current procedural placeholder clips with production idle, walk, jog, run, hands-up, turn, kneel, detained, escort and seated animation clips; validate shared-controller deformation on both officer and civilian rigs.
5. Create patrol vehicle and civilian vehicle models, collision geometry, lights, siren audio and wheel visuals.
6. Create traffic light, road sign, sidewalk, street furniture and building asset kits.

### Required gameplay integration
1. Wire the mobile HUD: movement/look controls, interaction buttons, vehicle controls, dispatch panel, MDT, suspect commands and minimap.
2. Create and configure NavMesh surfaces and pedestrian areas in each district.
3. Connect dispatch incidents to actual spawned scenarios and route markers.
4. Add civilian pedestrian behaviour and more complete vehicle behaviour, including lane-aware turns, safe merges and obstacle handling.
5. Add authored approach zones for traffic lights; current emergency pre-emption classifies approaches by world X/Z and is a prototype.
6. Verify road closure placement, traffic collision layers, route graph connectivity and district seam continuity.

### Required verification
1. Blender CI must complete and its artifact must be inspected.
2. Unity must import all generated assets without errors and compile all scripts.
3. Run a walking/driving loop, traffic stop, suspect interaction, pursuit, backup request, roadblock and district-streaming test.
4. Build an ARM64 Android APK and test on OnePlus 13.
5. Profile sustained frame rate, memory, thermal behaviour, battery, touch controls and loading stalls.

## Explicit non-goals

- No work shifts or mandatory duty schedule.
- No bodycam.
- No unrelated life simulation or complex police-station/ prison management.
- No multiplayer.

## Completion definition

An Editor menu now configures Android landscape/IL2CPP/ARM64 and can invoke the APK build pipeline; this has not yet been run in a licensed Unity Editor. The project is not complete when source files merely exist. A feature is complete only after its scene/prefab wiring, assets, runtime behaviour and target-device performance have been validated. The current repository is a substantial gameplay-code and procedural-blockout foundation, not yet a complete Unity game or APK.


## 2026-12-25 — Civilian traffic closure recovery

- Fixed a route-lifecycle defect in `CivilianRoadTrafficAI`: after a civilian vehicle successfully detours around a road closure, it now retains its authored route and restores the remaining route segment after reaching the detour endpoint.
- A road-closure revision change no longer clears the detour state prematurely. This prevents a vehicle from becoming stranded on generated detour waypoints when barriers are removed or updated during the detour.
- The restored route starts from the nearest surviving authored waypoint, preserving the original loop/non-loop setting.
- Validation status: source reviewed and committed; Unity compilation, physics behaviour, and in-scene route recovery remain unverified until the project is opened and tested in Unity 6.


## 2026-12-25 — Civilian road traffic scene integration

- Added a runtime road-graph binding method to `CivilianRoadTrafficAI` and made `RoadTrafficSpawner` assign the scene graph to each spawned vehicle. This keeps scene-specific graph references out of the reusable vehicle prefab.
- The prototype scene builder now creates a simple civilian sedan proxy prefab with a kinematic Rigidbody, chassis collider, visual body/wheels and fictional driver profile, then creates a route builder and bounded traffic spawner. Patrol signal emitters now notify these Rigidbody vehicles; compliant vehicles generate a short pull-over route, stop with brake lights, and can resume from the nearest saved route waypoint after the interaction controller closes the report.
- Default prototype traffic budget: 10 initial vehicles, 16 active vehicles maximum, with five-second replenishment attempts. This is a greybox traffic integration, not a production vehicle model or a validated traffic simulation.
- Fixed the generated prefab root to be active so instantiated traffic vehicles run their AI component.
- Validation status: source committed only. The editor scene builder, prefab creation, Unity compilation, NavMesh-independent traffic motion, collision interactions and OnePlus 13 performance have not been run in Unity.


## 2026-12-25 — Police signal to civilian sedan traffic-stop response

- Extended `PoliceSignalEmitter` to relay emergency-light/siren signals to Rigidbody-based civilian road vehicles, without forcing a NavMeshAgent onto those vehicles.
- `CivilianRoadTrafficAI` now rolls a configurable compliance chance, builds a temporary roadside pull-over route, stops at its endpoint and holds brake lights. The original route and loop mode are retained.
- `TrafficStopInteractionController` now accepts either the original NavMesh driver AI or the Rigidbody road-traffic AI, and releases the latter after a successfully filed report. The generated sedan prefab now includes a fictional `CivilianDriverProfile`.
- On release, the Rigidbody vehicle rejoins at its nearest original route waypoint rather than reversing toward a stale waypoint index.
- Remaining limitation: the prototype scene builder does not yet auto-create and bind a full traffic-stop interaction UI/controller for every spawned sedan. The roadside pull-over route is a basic prototype and still needs collision/sidewalk clearance validation. Non-compliant drivers retain a refusal flag for a future pursuit/escalation system; active fleeing behaviour is not yet implemented.
- Validation status: source-only commits; no Unity compile, scene run, physics test or Android build has been performed.


## 2026-12-25 — Automatic traffic-stop workflow and refusal escalation

- Added `TrafficStopSessionManager` to the prototype scene HUD. It scans for a nearby compliant sedan that has pulled over, creates/binds the fictional driver profile, procedure tracker and interaction controller, and initializes the stop state.
- Added a compact mobile workflow: make contact, request documents, check records, select a verbal warning and file the report. A successful report releases the vehicle back onto its saved route. The driver name, procedure stage and interaction feedback are displayed in the HUD.
- Added scene-builder wiring for the traffic-stop panel and extended the Editor scene validator to require its references and the road-traffic spawner references.
- Refusal escalation now creates/uses a `PursuitManager` on the patrol vehicle. The non-compliant sedan increases its desired cruise speed and stops yielding to the patrol vehicle while continuing to respect its waypoint route, traffic signals and road closures.
- This is an initial pursuit escalation, not a complete evasive-driving system: no active lane changes, route replanning to evade the officer, spike-strip logic, pursuit UI or visual-contact/lost-target behaviour has been implemented.
- Validation status: source committed only. No Unity compilation, Editor scene build, runtime traffic-stop/pursuit test, physics validation or Android build has been performed.

- Added a compact pursuit HUD to the prototype scene: active/terminated state, risk level, elapsed pursuit time, target distance and a player termination action. Pursuit target speed is estimated from transform displacement as well as Rigidbody velocity so kinematic civilian traffic can contribute to risk assessment.
- Fixed the bounded traffic pool lifecycle: civilian sedans that finish their generated route are now removed and replenished, while vehicles pulled over for a traffic stop remain parked and reserved until their report is filed. Random traffic route generation now filters authored turn restrictions as well as respecting directed road links.


## 2026-12-25 — Roadside towing and recovery

- Added `TowServiceManager` and a roadside recovery panel to the generated prototype HUD.
- Tow eligibility is limited to vehicles that have pulled over for a police stop or have explicitly been marked disabled through `MarkDisabledForRecovery()`; vehicles waiting at traffic signals are not tow targets.
- A tow request creates a procedural flatbed truck proxy, dispatches it to the target, positions it, animates the civilian vehicle onto the deck, and drives away before the recovered vehicle is removed from the traffic pool.
- The target vehicle is reserved while loaded so the traffic spawner cannot delete it before the flatbed finishes its departure. A cancelled dispatch restores the original civilian route after a police stop, or leaves an explicitly disabled vehicle immobilized, and restores its traffic Rigidbody state.
- This is a first-pass gameplay prototype, not a production LSPDFR-equivalent tow implementation. The tow truck now follows road-graph waypoints that avoid registered closures, but still uses direct transform movement along those points rather than collision-aware vehicle physics. It has no winch/bed tilt, animated operator, persistent impound storage or evidence/fee flow.
- Validation status: source committed only. Unity compilation, generated scene construction, runtime tow sequence, touch layout, vehicle attachment physics and Android build remain unverified.


## 2026-12-25 — EMS, doctors, medical examiner and air medical

- Added `MedicalPatient` with injured, critical, deceased, stabilized, transported and examined states.
- Added two dispatch incident types: medical emergency and fatal collision. Generated incidents create a basic patient actor; fatal collision creates a deceased patient for the medical examiner workflow.
- Added an ambulance response unit. It travels to the incident, stabilizes eligible nearby patients and marks them transported.
- Added a doctor response unit that stabilizes eligible nearby patients without automatically transporting them.
- Added a coroner / medical examiner response. It is only dispatched when a deceased patient is recorded near the selected scene, then marks that patient examined.
- Added an air-medical helicopter proxy with elevated approach, rotor animation, scene hover and departure phases.
- Added four mobile dispatch controls: ambulance, doctor, helicopter and coroner. Scene builder wiring and Editor reference validation were updated.
- These are first-pass gameplay proxies. Ground units move directly rather than using road/NavMesh routing; the helicopter uses a simple transform flight profile and does not validate landing zones or load patients; no realistic medical personnel, stretcher, hospital or forensic evidence workflow is present.
- Validation status: source committed only. Unity compilation, generated scene construction, EMS/doctor/coroner workflow, aircraft flight, touch layout and Android build remain unverified.


## 2026-12-25 — Police helicopter pursuit support

- Clarified helicopter role: the primary helicopter in METRO POLICE is a police air-support unit for tracking fleeing suspects, not an ambulance.
- Added a REQUEST AIR control to the active pursuit HUD.
- Air support can only be requested during an active vehicle pursuit with a valid suspect vehicle target.
- The police helicopter spawns above/behind the target, maintains an overhead tracking offset, faces the suspect, and uses a downward searchlight while visual contact is available.
- If the target is lost or the pursuit ends, the helicopter searches the last known position for a limited interval before returning/being removed.
- Medical dispatch UI now contains ambulance, doctor and coroner only; it no longer presents the helicopter as a medical service.
- This is a gameplay prototype: helicopter is a procedural proxy with transform-follow flight, not a final aircraft asset or flight model. No AI pilot, radio chatter, thermal camera, spotlight target identification, ground-unit coordination, or tested pursuit handoff exists yet.
- Validation status: source committed only. Unity compilation, scene validation, pursuit integration and Android device testing remain unverified.


## 2026-12-25 — Core gameplay integration pass

- Restricted random dispatch generation to the six original core callout types. Medical emergency and fatal-collision prototype enum values remain in source but are not generated; the separate medical response HUD is not added to the active prototype scene.
- Added a scene-built backup officer proxy, NavMesh spawn points, and mobile request/follow/hold/stand-down controls. The UI reports when no unit can be dispatched because the prefab or NavMesh setup is unavailable.
- Added nearby suspect discovery and mobile verbal-command/detention controls. Theft and suspicious-activity callouts now spawn suspect actors with cooperative, nervous or defiant response profiles; fleeing suspects attempt NavMesh movement away from the officer. Scenario actors are cleaned up when the call is declined or resolved.
- Added selectable traffic-stop outcomes: verbal warning, citation, further investigation and no action. The player can then file the stop report.
- Added a mobile MDT screen with plate, driver-license and driver-name queries. Civilian traffic vehicles receive distinct fictional identity/vehicle records; the MDT refreshes from active scene profiles before each query.
- Added physical disabled-vehicle and two-vehicle collision proxies to their corresponding dispatch callouts. Both collision vehicles and disabled vehicles are marked recoverable, linking these scenes to the existing tow request workflow. Actors are removed when the callout is declined or resolved.
- Added Editor validator checks for backup, suspect, MDT and traffic-stop outcome UI references.
- These are source-level integrations and graybox UI/proxy assets only. Unity compilation, scene generation, NavMesh baking, runtime flows, Android touch layout and target-device performance remain unverified.


## Follow-up implementation batch (2026-12-25)

- Added a mobile detainee transport panel, a patrol-car detainee seat, a station drop-off marker, stop-before-unload validation, and a terminal `Booked` suspect state. The station is currently a prototype marker, not a finished station building or booking interior.
- Tow service now resolves the road graph at runtime, plans approach/departure routes while avoiding registered closures, and cancels recovery safely if a route cannot be found. The flatbed still uses a primitive proxy and does not have collision-aware vehicle physics.
- Speeding complaints now spawn a moving civilian vehicle with a generated driver record and a higher prototype cruise speed; noise complaints spawn a visible speaker with an original spatial hum and a resident interaction actor. These remain graybox scenarios and need gameplay balancing and scene validation.
- Civilian traffic now uses allocation-free forward obstacle probes and brakes for static obstructions. Explicit road closures use the road-graph detour planner. Lane changes, merging, pedestrian-crossing behavior, and robust multi-lane obstacle avoidance remain incomplete.
- Added a mobile roadblock deploy/remove control beside a patrol vehicle. Deployment creates a physical closure volume that traffic and road-graph detours can detect.
- Added editor commands to bake and validate a NavMeshSurface. A bake has not been run here; imported city geometry, walkable layers, and agent coverage must be checked in Unity.
- Character assets and animation clips remain procedural proxies/placeholders. Realistic final meshes, textures, motion capture-quality animation, and Android profiling remain outstanding.

- The station drop-off marker is placed on a reachable generated road-network node when one is available and is only shown during an active detainee transport. A simple procedural station exterior proxy is now placed beside the drop-off when a clear footprint is available. There is still no finished station interior, booking desk workflow, or dedicated station route UI.


## Patrol trunk runtime integration

The prototype scene builder now generates a rear trunk interaction point, animated hatch pivot, four stored equipment props, and reusable hand/deployment prefabs for traffic cones, an extinguisher, a road flare, and a portable work light. It also creates the hand socket, a simple extinguisher particle spray, and a contextual mobile inventory panel.

- Walk to the rear of the patrol vehicle and open the trunk.
- Take a cone, extinguisher, flare, or work light. Stock is tracked by item ID.
- Deploy cones/flares/work lights onto the ground, or return held equipment to the trunk.
- Hold the extinguisher spray control while carrying the extinguisher. The spray is currently a particle-only prototype; it does not suppress simulated fire.
- The panel appears only near the trunk or while carrying equipment.

Run **METRO POLICE / Build Graybox Prototype Scene**, then **METRO POLICE / Validate Prototype Scene** in Unity. Prefab generation and scene wiring are editor operations and have not been executed in this environment.


## Detainee unload and NavMesh validation hardening

- Detainee unloading now requires a nearby baked NavMesh point before detaching the suspect from the patrol-car seat.
- The suspect is marked as at-station only after the NavMeshAgent is enabled and successfully warped to the sampled position. If sampling or warping fails, the suspect is re-parented to the transport seat and the booking state is not advanced.
- The mobile transport HUD disables the station action if the station marker or transport vehicle reference is unavailable.
- The prototype scene validator now checks for actual baked NavMesh triangulation, not only the presence of a NavMeshSurface component.
- Validation status: source review and structural checks only. A real bake, agent placement, station unload, and booking run still require Unity Editor execution.


## Detainee station navigation integration

- The detainee transport HUD now requests a closure-aware road-graph route from the patrol vehicle to the station drop-off while a subject is loaded.
- The station waypoint and route are displayed through the existing top-right minimap. The HUD reports when no open road route is available and clears its station waypoint after unloading/booking.
- The prototype scene builder binds the existing minimap to the transport HUD, and the scene validator checks this reference.
- Validation status: code and serialized builder wiring committed; Unity scene generation, minimap rendering and route-following remain untested.


## Civilian traffic speed variation

- `RoadTrafficSpawner` now assigns a bounded randomized cruise speed to each newly spawned civilian sedan (default range 8.5–13 m/s), rather than every NPC using an identical cruise speed.
- Existing vehicle-following gap logic, traffic signal stops, road-closure routing, police pull-over response and obstacle braking remain in place.
- This improves basic traffic flow variation only; it is not lane changing, overtaking, merging or a complete traffic model.


## Speeding complaint route selection

- Speeding complaint vehicles now select a reachable road-graph destination through bounded attempts instead of always aiming toward a fixed world-space direction.
- The route planner avoids registered road closures. If no valid route is found after the bounded attempts, the incident vehicle remains stationary rather than driving off-road.
- Validation status: source committed; generated incident placement and runtime route selection still require Unity testing.


## 2026-12-25 — Latest generated asset and district-streaming hardening

- Blender workflow run [51718271859](https://github.com/SailYeung/Sail/actions/runs/51718271859) completed successfully. Artifact `metro-police-blender-blockout` (ID `17822835444`) contains 50 files; the downloaded ZIP passed archive integrity testing. This confirms export/package integrity only, not Unity import or visual quality.
- C# source validation runs [51718940289](https://github.com/SailYeung/Sail/actions/runs/51718940289) and [51718951633](https://github.com/SailYeung/Sail/actions/runs/51718951633) completed successfully after the district-streaming change.
- `WorldChunkStreamer` now waits for a configurable two-second unload grace period and rechecks whether the player has returned to the district before unloading. This reduces avoidable unload/reload pop-in when crossing chunk boundaries.
- District streaming remains intentionally unconfigured in the prototype scene: the current prototype contains the combined city mesh, while district exports may overlap at sector boundaries. Do not enable additive streaming until the prototype switches to district-only geometry and seams/ownership are inspected in Unity.
- Source validation commit: `6092610a2c823feaadcd1a2fb7c5c7936d010851`; documentation follow-up commits are recorded after it. These CI checks parse C# and verify source contracts; they are not Unity compilation, Play Mode, NavMesh bake, Android APK, or OnePlus 13 tests.
