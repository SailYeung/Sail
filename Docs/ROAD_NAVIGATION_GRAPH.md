# Road Navigation Graph

## Purpose
`RoadNavigationGraph` calculates a shortest route through a hand-authored road-junction waypoint graph. It is intended to provide the route geometry used by the minimap and future turn guidance.

## Unity setup

### Import generated road data
1. Run the Blender generator to create `Generated/RoadNetwork.json`.
2. Copy the JSON into a Unity project folder so Unity imports it as a `TextAsset`.
3. Add `RoadNavigationGraph` to a scene object at the map origin and assign the JSON to **Road Network Json**.
4. Set **Maximum Snap Distance** to a suitable distance for the playable road network (default 80 m).
5. Call `TryFindRoute` with world-space start and destination positions. A false result means the graph is empty, disconnected, or either endpoint is too far from a road waypoint.

The generated graph samples curved centre-lines at up to approximately 24 m spacing and inserts nodes where road segments cross. The source generator and Unity importer are both first-pass implementations; check crossing links and map alignment in-engine.


1. Create an empty GameObject named `RoadNavigationGraph` and add the component.
2. Create child Transforms at road junctions or meaningful bends.
3. Add one entry to **Nodes** for each junction and assign its point Transform.
4. In each node's **Connections**, add the indices of directly connected nodes. Connections should be reciprocal for two-way roads; use one-way links only where appropriate.
5. Keep nodes on the drivable road centreline. Use metres as Unity units.

## API
- `TryFindRoute(start, destination, result)`: clears and fills a caller-provided `List<Vector3>` with start, graph waypoints and destination. Returns false when the graph is empty or no connected route exists.
- The route uses Euclidean edge lengths and Dijkstra's algorithm.
- The caller owns and should reuse the result list to avoid per-request allocations.

## Minimap route display
1. Add a transparent UI object above the minimap RawImage. Match its RectTransform exactly to the RawImage and keep it inside the same clipping/mask hierarchy.
2. Add `MinimapRouteRenderer` to that object, then assign it to the **Route Renderer** field on `MobileMinimapController`. The controller supplies its minimap camera automatically.
3. Keep a reusable route list in the caller and pass the successful route to `SetRoute`. Call `ClearRoute` when navigation is cancelled or the destination is reached.

Example caller flow:

```csharp
private readonly List<Vector3> route = new List<Vector3>();

public void ShowDestination(Vector3 destination)
{
    if (roadGraph.TryFindRoute(player.position, destination, route))
        minimapRoute.SetRoute(route);
    else
        minimapRoute.ClearRoute();
}
```

The renderer projects world route points through the minimap camera and draws a cyan polyline. It is a visual overlay only; it does not move vehicles, enforce lane direction or calculate turn instructions. Points outside the minimap are clamped to its edge, so route segments can appear along the boundary. Tune line thickness for the target phone resolution.

## Current limitations
- This is waypoint-graph routing, not automatic road extraction.
- Generated junction connections are derived from geometric segment crossings; inspect the exported graph for missed grade-separated crossings or false at-grade intersections.
- The standard route method does not account for traffic or vehicle size. The closure-aware route method excludes edges intersecting active road-closure zones and respects the graph's directed connection lists. Turn restrictions, road classes, elevation-separated junctions and lane-level movement rules are not yet represented.
- The minimap route polyline and spoken/turn-by-turn guidance are not yet wired to this graph.
- Unity scene setup, route correctness and Android performance have not yet been tested in-engine.

## Road surfaces, lane markings and collision
The Blender generator now creates road and sidewalk decks as flat ribbon meshes rather than round bevelled curves. It adds double-yellow centre lines, white road-edge lines, and dashed white lane separators on wider roads. This remains a first-pass layout: inspect tight bends, intersections, overlapping sidewalk pieces and district seams in Blender.

After importing the road meshes into Unity:
1. Keep the road deck mesh as a separate object from painted marking meshes.
2. Add a MeshCollider to each road deck (or to a combined district collision mesh); do not add colliders to every painted dash.
3. Confirm the collider top matches the visible road surface and that vehicle wheel colliders contact it without bouncing.
4. Add separate simplified colliders for curbs and sidewalks. Keep decorative props out of the vehicle collision layer.
5. Test district boundaries for gaps and duplicated collision.

## Traffic signals
`TrafficSignalController` supports a standalone signal head. For a real intersection, use `TrafficIntersectionController` to coordinate two conflicting approach groups:
- Put all north/south-facing signal heads in the north-south array.
- Put all east/west-facing heads in the east-west array.
- `TrafficIntersectionController` now automatically marks every assigned signal head as externally controlled, preventing its standalone timer from overriding the coordinated phase.
- Assign the intersection controller's green, yellow and all-red durations.

The coordinated cycle gives one axis green at a time, followed by yellow and an all-red clearance interval. This is signal-state logic only: civilian vehicles do not yet obey red lights, detect stop lines or reserve junction paths. Do not treat the intersection as traffic-AI complete.

## Civilian road traffic prototype
New components:
- `CivilianRoadTrafficAI`: Rigidbody-based lane waypoint follower with acceleration, steering rotation, braking lights and signal approach checks.
- `TrafficStopLine`: one stop-line marker per approach, linked to the signal controlling that lane.

### Unity setup
1. Create a lane-centre waypoint chain for each NPC route. Place points in driving order and keep them inside the drivable lane; turn paths must curve through the intersection rather than cut across it.
2. Add a non-kinematic Rigidbody and suitable vehicle collider to the NPC vehicle, then add `CivilianRoadTrafficAI`. Set the waypoint list, cruise speed and braking parameters. Ensure the vehicle model's forward axis is Unity +Z.
3. Place a `TrafficStopLine` object just before each stop line. Assign the signal head/controller for that approach and set its detection radius. Rotate the marker so its local +Z (blue axis) points in the direction vehicles approach the stop line; vehicles ignore markers facing another approach.
4. Put all stop-line objects on layers included by the vehicle's Stop Line Layer mask. Call `RefreshStopLines()` after adding/removing stop-line objects at runtime.
5. Use `TrafficIntersectionController` to coordinate the signal heads. Assign the same phase group to all heads governing the same approach.

### Current limits
This is a first traffic prototype, not a full traffic simulation. Routes are authored as lane waypoints; they are not yet generated from the road graph, and there is no lane changing, overtaking, congestion model, collision avoidance, pedestrian right-of-way, or junction reservation. The signal detector selects the nearest forward stop-line marker and uses a simple braking-distance estimate. Validate vehicle scale, Rigidbody mass/drag, collider shape, stop-line placement and turning paths in Unity before populating the city with traffic.

## Procedural civilian traffic routes
The road graph now exposes read-only node position/connection access for traffic route generation. Two components use it:

- `RoadTrafficRouteBuilder` walks connected graph nodes and creates a directional waypoint chain. It offsets points to the right of the travel direction so the vehicle follows a lane instead of the road centreline.
- `RoadTrafficSpawner` instantiates a configured civilian vehicle prefab, assigns a generated route, and maintains a configurable active-vehicle limit.

### Scene setup
1. Ensure the `RoadNavigationGraph` has loaded the generated `RoadNetwork.json` TextAsset.
2. Create a traffic manager GameObject. Add `RoadTrafficRouteBuilder` and assign the graph. Set minimum/maximum route nodes and lane offset (start around 1.8 m; tune to road width).
3. Add `RoadTrafficSpawner` to the manager. Assign the route builder and a vehicle prefab containing `CivilianRoadTrafficAI`, Rigidbody and a suitable collider.
4. Set a conservative initial count and active cap for mobile profiling. Start with 4–8 vehicles; increase only after measuring frame time and physics cost on the target device. The spawner enforces a configurable minimum distance between spawn positions to reduce initial overlaps.
5. Ensure vehicle forward is +Z, the Rigidbody is non-kinematic, and the prefab's collider does not intersect the road surface.
6. Configure stop-line markers and traffic signal groups separately; generated routes do not automatically create signals.

### Current limitations
Routes are random walks through the undirected road graph, not lane-aware navigation with legal turn restrictions. They can choose awkward turns, reverse direction on a later spawn, or cross grade-separated roads because the current graph has no road-class/elevation metadata. Lane offset is a fixed value and needs per-road width data for production. Vehicles now use a lightweight active-vehicle registry to detect the nearest vehicle ahead in a similar direction and lateral corridor. They reduce target speed using a minimum gap and time-headway model, and illuminate brake lights while following. This is a first-pass same-lane model: it does not understand lane identity, vehicle length, merging priority, junction conflicts, pedestrians, or static obstacles. Vehicles do not yet yield to emergency vehicles or recover from blocked paths. Treat this as a small-scale traffic population prototype and validate route geometry and physics in Unity before increasing spawn counts.


## Civilian vehicle following

`CivilianRoadTrafficAI` maintains a static registry of active traffic vehicles and checks for the nearest vehicle ahead within a configurable lateral corridor. It uses:
- **Minimum Following Gap**: hard lower bound before the follower commands a full stop.
- **Time Headway**: increases the desired gap as the follower travels faster.
- **Lane Detection Half Width**: limits detection to vehicles close to the current forward corridor.
- Deceleration is stronger than acceleration; brake lamps illuminate whenever following reduces the requested speed.

Start with a 5 m minimum gap, 1.25 s time headway and 1.8 m half-width, then tune against the actual vehicle prefab width, speed and lane spacing. This is not physical collision avoidance: it does not replace correctly sized colliders, lane-specific routing, safe merging or intersection reservation. Validate mixed turning paths and adjacent lanes in Unity before raising the traffic cap.


## Coordinated four-way intersection setup

For each four-way junction:
1. Create one `TrafficIntersectionController` on a manager object.
2. Assign every northbound and southbound signal head to **North South Signals**; assign every eastbound and westbound head to **East West Signals**. These arrays represent conflicting movement groups, not the physical side of the pole.
3. Set the green, yellow and all-red clearance durations on the intersection controller. The controller automatically takes ownership of assigned signal heads.
4. Place one `TrafficStopLine` marker per incoming lane/approach, not one marker in the middle of the intersection. Assign the signal head controlling that approach.
5. Rotate each stop-line marker's local +Z axis toward incoming traffic. The NPC checks both the marker's forward direction and its own heading, preventing it from responding to a nearby signal belonging to a crossing road.
6. Test each approach separately: north/south green while east/west is red; transition through yellow; all-red clearance; then east/west green. Confirm no two conflicting groups display green simultaneously.

**Important limits:** the current controller is a fixed-time two-phase controller. It does not yet provide protected left-turn arrows, pedestrian phases, vehicle-actuated detection, emergency pre-emption, adaptive timing, or lane-specific turn phases. A multi-lane intersection with separate turn movements needs additional signal groups and conflict-phase logic rather than placing every signal in only two arrays.


## Closure-aware routing and police roadblocks

- TryFindRouteAvoidingClosures(start, destination, result) uses Dijkstra search while rejecting graph edges that intersect active RoadClosureBarrier detection zones.
- Connections are directional. A one-way street must have a forward connection only; reciprocal links represent a two-way street.
- PoliceRoadblockDeploymentController consumes two trunk traffic cones, places them across a lane, and creates a solid closure volume with a visual tape span.
- CivilianRoadTrafficAI attempts a closure-aware reroute when a closure blocks its forward path. On success it uses a small configurable lateral offset from the graph centreline and follows the detour to its route destination. If no route exists, it remains stopped.
- Closure registry revisions allow a vehicle to retry when the active closure set changes. The AI suppresses the original closure stop check while following a successful detour to prevent a stop/turn deadlock.
- RoadClosureMinimapOverlay projects active closure locations onto the minimap.

### Required scene wiring

1. Assign the same loaded RoadNavigationGraph to each civilian vehicle's Road Graph field.
2. Ensure the graph JSON has valid node indices and directional connections.
3. Add RoadClosureMinimapOverlay to a RectTransform stretched over the minimap RawImage. Assign the minimap camera, RawImage and marker root.
4. Add PoliceRoadblockDeploymentController to the officer/interaction manager. Assign the trunk controller, officer transform and ground mask.
5. Test with a small graph that has two alternative routes: close one edge, verify the NPC selects the other; close both, verify it stops safely.

### Limits

This is road-level rerouting, not lane-level path planning. The lane offset is a simple lateral shift, not a validated lane change or merge. The current procedural road export is mostly two-way; one-way roads need directed links. No-left-turn/no-U-turn restrictions, intersection reservations, emergency vehicle yield paths, dynamic congestion costs and overpass elevation metadata are not implemented. Verify that closure colliders and NPC vehicle colliders use compatible physics layers.


## Directed roads and turn restrictions

- Generated node connections preserve direction. Normal roads export reciprocal connections; one-way roads export only in the authored point order.
- The Blender blockout now includes a short one-way civic access street and writes an empty turnRestrictions array for the runtime schema.
- To prohibit a specific movement, add a Turn Restriction entry to the RoadNavigationGraph Inspector: fromNode is the incoming node, viaNode is the intersection node, and toNode is the prohibited outgoing node.
- Both normal Dijkstra routing and closure-aware routing use the previous/current/next edge state, so a restriction blocks only that movement rather than the entire outgoing road.
- Closure-aware routing also checks the start and destination connector segments so a route cannot silently snap across a closure at either endpoint.

Node indices refer to the generated RoadNetwork.json order. Inspector-authored restrictions are preserved and merged with JSON restrictions. Re-exporting the Blender road network can change indices; re-check or regenerate restrictions after changing road geometry.


## Emergency traffic-signal pre-emption

- Assign the intersection's north/south and east/west signal heads to their respective arrays.
- Assign the player patrol vehicle's emergency light references and siren AudioSource.
- When a registered patrol vehicle approaches with emergency lights or siren active, the intersection changes to all-red clearance, then grants green to the nearest approach axis.
- When the vehicle passes, the controller applies all-red clearance before returning to the normal north/south-first cycle.
- Pre-emption has a maximum hold time to avoid a permanently blocked phase if the vehicle stops nearby.
- This first pass classifies approaches against world X/Z axes. Curved approaches and multiple lanes need authored approach zones for production accuracy.


## Pedestrians and dispatch routing

- `PedestrianWanderAI` requires a NavMeshAgent and a baked NavMesh. Configure its wander center/radius and speed on the pedestrian prefab. Nearby active patrol vehicles with emergency lights or siren cause a simple flee response.
- `DispatchNavigationBridge` connects an accepted `PoliceIncident` to the road graph and minimap. Call `TrackIncident(id)` after `AcceptIncident(id)` succeeds; call `MarkTrackedIncidentOnScene()` on arrival.
- Dispatch route refresh uses closure-aware pathfinding. Physical incident spawning and automatic arrival detection remain scenario/UI responsibilities.
