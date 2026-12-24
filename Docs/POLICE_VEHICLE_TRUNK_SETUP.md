# Police vehicle trunk and equipment

## Included behavior

`PoliceVehicleTrunkController` provides a contextual rear-trunk interaction:
- Open/close the hatch with a short rotation animation.
- Show stored equipment props while stock is available.
- Take an item into the officer's hand socket.
- Place a traffic cone on the ground.
- Return held equipment to its storage slot.
- Track remaining quantity and notify the HUD through events.

The first equipment IDs are:
- `traffic_cone`: can be deployed onto the ground.
- `fire_extinguisher`: can be taken and held; the spray controller supports press-and-hold discharge with a limited canister duration. Return it to the trunk after use.
- `road_flare`: can be taken and deployed on the ground.
- `portable_work_light`: can be taken and deployed on the ground.
- `first_aid_kit` and `barricade_tape`: can be stored and carried as props; their use interactions are not implemented yet.

## Unity setup

1. Add `PoliceVehicleTrunkController` to the patrol car root.
2. Create a rear interaction point at the centre of the bumper and assign **Trunk Interaction Point**.
3. Assign the player root to **Player** and set **Interaction Distance** (start at 2.5 m).
4. Assign the boot lid pivot to **Hatch**. The pivot must be located at the hinge. Tune **Hatch Open Local Euler** to match the vehicle model.
5. Create a **HandSocket** transform on the officer's hand and assign it.
6. Assign **Placement Origin** near the officer's feet/front side. Set the ground layer mask so cones are placed on roads and sidewalks, not on vehicles or props.
7. Add equipment entries:
   - ID: `traffic_cone`, display name: Traffic Cone, quantity: desired stock, stored visual: cone prop in the boot, hand prefab: cone pickup/deployment prefab.
   - ID: `fire_extinguisher`, display name: Fire Extinguisher, quantity: desired stock, stored visual: extinguisher prop in the boot, hand prefab: extinguisher held model.
8. Create contextual mobile buttons and connect:
   - Trunk button → `Interact()`
   - Equipment button → `TakeEquipment("traffic_cone")` or `TakeEquipment("fire_extinguisher")`
   - Place cone button → `DeployHeldEquipment()`
   - Return equipment button → `PlaceHeldEquipment()`
9. Subscribe to `TrunkStateChanged`, `EquipmentChanged`, and `InteractionMessage` to refresh the equipment panel and HUD prompts.
10. Add `FireExtinguisherUseController` to the officer or held-equipment interaction object. Assign the trunk controller, spray ParticleSystem and AudioSource. Connect a press-and-hold mobile button to `BeginSpray()` on press and `EndSpray()` on release.
11. Add inventory entries with IDs exactly matching `road_flare`, `portable_work_light`, `first_aid_kit` and `barricade_tape` where required. Assign a suitable hand prefab to each. Road flares and portable work lights use `DeployHeldEquipment()`; other items remain hand-held until returned.

## Model and prefab requirements

- The hatch pivot should rotate around the actual hinge; do not rotate the entire vehicle root.
- Stored visuals are separate child objects under the trunk interior.
- Hand prefabs should have their own scale/orientation tuned for the hand socket.
- The traffic-cone prefab used for deployment should have a collider appropriate for placement and should not contain a Rigidbody that launches it on spawn.
- Keep deployed cones as world objects. A later cleanup/interaction pass can allow officers to pick them up again.

## Current limitations

This is the trunk inventory and prop interaction foundation. Extinguisher discharge is a visual/audio effect with a limited use duration; it does not yet calculate fire suppression, extinguish fire entities or resolve fire incidents. Deployed road flares/work lights are static props; blinking, illumination setup and automatic cleanup still require prefab configuration and follow-up work. There is no vehicle-specific trunk inventory persistence or multiplayer synchronization. Unity prefab wiring, hatch pivot tuning and Android touch testing are still required.


## Deploying traffic cones and police tape

### Traffic cones
- Take `traffic_cone` from the trunk.
- Use the contextual **Place Equipment** button to call `DeployHeldEquipment()`.
- The cone prefab is spawned at the ground point in front of the assigned placement origin.
- Repeat by returning to the trunk and taking another cone. Each deployment consumes one unit from trunk stock.

### Barricade tape
1. Add `BarricadeTapeDeploymentController` to the officer or a scene interaction manager.
2. Assign the trunk controller, officer root, and (optionally) a placement origin near the officer's feet.
3. Assign a yellow/black tape material and an optional anchor-post prefab. If no post prefab is supplied, simple cylinder posts are generated.
4. Set the ground mask to road/sidewalk surfaces only.
5. Take `barricade_tape` from the trunk.
6. Connect the **Place Tape Point** button to `PlacePoint()`. Press once at the first endpoint, move to the other endpoint, and press again.
7. Connect **Cancel** to `CancelPlacement()`. Connect an authorized cleanup action to `ClearDeployedTape()` if the scene needs to remove all tape created by this controller.
8. Subscribe to `StatusChanged` for prompts such as first-anchor confirmation and invalid span feedback.

The tape is a visual cordon between two points. It does not physically stop vehicles or pedestrians, create a police perimeter AI state, or automatically block navigation. The current implementation creates a new tape segment for each pair of points; it does not yet support multi-segment connected perimeters or persistence across save/load.


## Physical road closure and traffic response

- Add `RoadClosureBarrier` to each deployed roadblock/barrier prefab. The component requires a non-trigger Collider and registers itself while active.
- Tune **Traffic Detection Radius** to cover the width of the blocked lane and **Detection Distance** to the desired approach scan range.
- `CivilianRoadTrafficAI` checks active closure markers in front of the vehicle and brakes to a stop before the obstruction. Brake lamps are enabled while waiting.
- Place barriers across the lane, not parallel to traffic. Use more than one barrier to cover multiple lanes.
- Remove or disable the barrier object to release the traffic stop.

This is a safe-stop response, not a complete detour planner. Vehicles do not yet select a parallel lane, calculate an alternate road-graph route, or coordinate with other vehicles to turn around. The actual barrier prefab must also have a solid collider to physically prevent passage.


## Automatic traffic detours around closures

1. Add the scene's `RoadNavigationGraph` reference to every civilian traffic prefab's `CivilianRoadTrafficAI` component.
2. Assign the same graph instance used by the dispatch/navigation system. Confirm its generated road JSON is loaded and its nodes are connected in both directions where two-way traffic is intended.
3. Place active `RoadClosureBarrier` objects across the blocked lane. Their detection radius should cover the closure width.
4. When a civilian vehicle reaches its safe stopping zone, it requests a route from its current position to its current route destination. The graph pathfinder rejects road edges that pass through active closure zones.
5. If a route exists, the vehicle replaces its current waypoint chain with the detour. If no valid route exists or no graph is assigned, it remains stopped before the closure.
6. Removing all active closures resets the one-attempt detour guard for traffic vehicles.

The current detour is a first-pass graph reroute, not lane-level navigation. Generated graph paths follow road centreline nodes, so lane offsets, turn restrictions, one-way streets, overpass elevation separation, congestion costs and smooth lane-change maneuvers still need refinement. The route is recalculated once per vehicle for an active closure set; it is not continuously replanned.


## Deployable two-cone roadblock

1. Add `PoliceRoadblockDeploymentController` to the officer or a scene interaction manager.
2. Assign the same `PoliceVehicleTrunkController`, the officer transform and an optional placement origin.
3. Set the ground mask to road/sidewalk surfaces only. Exclude vehicles, cones and the officer.
4. Take one `traffic_cone` from the open trunk.
5. Connect the **Place Roadblock Point** mobile action to `PlaceRoadblockPoint()`. The first press places the first cone.
6. Take a second cone and place it across the lane. The controller creates a solid closure volume and a visual tape span between the cones.
7. To close multiple lanes, deploy another two-cone roadblock across the next lane. Connect an authorized **Clear Roadblocks** action to `ClearRoadblocks()`.
8. Subscribe to `StatusChanged` for placement prompts and invalid-width feedback.

The closure volume is registered with `RoadClosureBarrier`. Civilian traffic checks it for safe stopping and road-graph detours. The collider must be on layers that collide with civilian vehicles. The two cones and tape are visual markers; the generated box volume is the traffic obstruction.

## Minimap road-closure markers

1. Add a transparent UI overlay RectTransform stretched exactly over the minimap RawImage.
2. Add `RoadClosureMinimapOverlay` to the overlay object.
3. Assign the minimap camera, the same RawImage used by `MobileMinimapController`, and the overlay RectTransform as **Marker Root**.
4. Optionally assign a road-closure icon sprite. Without one, a simple colored marker is created.
5. Active `RoadClosureBarrier` objects automatically appear on the map and disappear when removed or disabled.

## Civilian response near patrol vehicles

`PoliceVehicleController` registers active patrol cars. Civilian traffic slows when a patrol vehicle is ahead in its driving corridor and stops at very close range. Active emergency lights or siren apply a lower crawl-speed cap. This is a proximity-based courtesy response; it does not yet implement a full pull-over/yield maneuver, lane-change planning or right-of-way negotiation.

## Routing constraints

The road graph stores directed adjacency lists. If a connection exists only from node A to node B, a route can travel A→B but not B→A; reciprocal connections represent two-way links. The closure-aware Dijkstra search respects these directed links and rejects edges intersecting active closure zones. The current procedural road export still creates mostly reciprocal connections, so one-way streets must be authored as one-directional links in the graph data.

Turn restrictions (for example, no-left-turn or no-U-turn) are not yet encoded as edge-to-edge movement rules. Lane-level changes and safe merging are also not implemented; the detour uses a small configurable lane offset from road-centreline graph points. These limitations must be addressed before treating the traffic model as production-ready.
