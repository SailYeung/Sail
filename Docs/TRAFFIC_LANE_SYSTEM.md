# Traffic lane metadata and lane changes

## Generated road data

`Tools/Blender/generate_metro_blockout.py` writes the existing directed road graph plus three parallel arrays on every node:

- `connectionRoadWidths`: physical road width in metres for each outgoing connection.
- `connectionLaneCounts`: number of lanes available in the direction of that connection.
- `connectionOneWay`: whether the outgoing connection belongs to an authored one-way road.

The arrays use the same sorted order as `connections`. Two-way roads expose the same width and lane count in both directions. Current blockout assumptions are two lanes per direction on roads at least 16m wide, two lanes total on one-way roads at least 10m wide, and one lane per direction (or one total lane on one-way roads) on narrower roads.

## Runtime route generation

`RoadNavigationGraph` loads the arrays and exposes `TryGetConnectionLaneInfo`. Older/manual graph assets without lane arrays remain supported with conservative 8m / one-lane defaults.

`RoadTrafficRouteBuilder` follows connected directed graph edges. It reads the movement at the upcoming junction to select the approach lane before reaching the intersection: inner lane for left turns, outer lane for right turns, and the preferred lane for straight movements. The intersection waypoint itself is centred, then the outgoing road lane is selected for the next segment. `RoadLaneWaypointData` stores road width, lane count, directionality, selected lane, intersection/merge tags and the turn movement for each generated waypoint.

## Passing and lane-change rules

`CivilianRoadTrafficAI` may change to an adjacent lane only when:

- the current route waypoint has valid metadata for at least two lanes in the same travel direction;
- the vehicle has a slower same-direction lead vehicle within the configured following gap;
- an oriented overlap check confirms the adjacent lane is clear behind, beside and ahead;
- the next 30m contain no tagged intersection, and the route's next segment has matching lane topology;
- the vehicle is not detouring around a closure or pulling over for police;
- the lane-change cooldown has elapsed.

The route transition is eased over distance rather than moving all waypoints in one frame. On two-way roads, passing is only allowed from the outer/right lane into the inner/left lane; it never passes onto the shoulder. On one-way roads, a vehicle may use the adjacent lane in either direction. Intersection waypoints are centred, and route generation selects an inner lane for left turns and an outer lane for right turns (reversed lane indices on one-way roads). `TrafficStopLine` can optionally be restricted to Left, Straight or Right, allowing a dedicated turn-movement stop line to ignore unrelated lanes. Assign a separate signal controller to that stop line when a dedicated movement signal is authored. `TrafficSignalNetworkSeeder` now creates procedural signal heads, roadside poles, stop-line markings, and separate turn-specific stop lines at intersections found in the directed road graph. `TrafficIntersectionController` runs protected left-arrow green, amber clearance, and an all-red interval before each axis's through phase; it also supports emergency pre-emption with a yellow clearance and all-red interval. `TrafficSignalController` has separate green and amber arrow renderers. The prototype scene builder attaches the seeder automatically. For a protected movement, restrict the through stop line to Straight (and optionally Right) and create a second Left-only stop line linked to the arrow controller; otherwise the through red phase can also stop the left-turning vehicle. Current graph intersections are wired automatically at runtime; custom signal-head models and protected turn layouts can still be authored manually. Yellow remains a caution phase: vehicles with insufficient stopping distance may clear the intersection.

## Lane-reduction merges and junction right-of-way

Road route waypoints are tagged when a road segment reduces its same-direction lane count. Vehicles approaching the same merge point use a first-arrival priority rule: the vehicle closer to the merge point proceeds, while the other reduces speed and yields. Equal-distance approaches alternate priority using the last vehicle recorded as having entered that merge; an instance-ID tie-break seeds the first encounter. This provides basic zipper-style alternation at close arrivals, while clearly earlier arrivals retain priority. It is not a time-slot reservation system.

At unsignalized intersections, traffic AI compares vehicles approaching the same junction. The vehicle with the earlier arrival proceeds; close ties yield to traffic approaching from the right, and a left-turning vehicle yields to opposing straight-through traffic. Authored signal stop lines take precedence over this uncontrolled-intersection rule. This is a conservative prototype right-of-way model, not a full legal rules engine.

## Emergency response and pursuit traffic

When a patrol activates emergency lights or siren, nearby road traffic detects a same-direction patrol approaching from behind and moves toward the right shoulder. The traffic-stop command is separately sent to the nearest vehicle ahead of the patrol, rather than ordering every nearby vehicle to stop. Yielding vehicles restore their original route after the patrol passes. Drivers that refuse the targeted stop still use closure-aware road-graph escape routes; destination selection now scores route length, street connectivity and separation from the nearest patrol. Validate shoulder clearance, road width, and route restoration in Unity before tuning distances.

## Unity validation checklist

1. Regenerate the Blender blockout and confirm the road graph validator reports lane metadata edges.
2. Extract the `metro-police-blender-blockout` artifact so `RoadNetwork.json` is at `Tools/Blender/Generated/RoadNetwork.json`.
3. In Unity, run `METRO POLICE → Import Generated Road Network`, then rebuild the prototype scene. Verify arterial roads expose two lanes per direction while narrow residential roads expose one.
4. Enter Play Mode and confirm the seeder creates traffic signals at the 12 current graph intersections. Check each stop line faces incoming traffic and each signal pole is on the roadside.
5. Run traffic on a wide arterial; confirm vehicles spawn within lane centres.
6. Put a slow vehicle ahead on a two-lane section; confirm a following vehicle changes to the adjacent lane only when it is clear.
7. Place another vehicle beside or ahead in the adjacent lane; confirm the passing vehicle brakes and waits.
8. Confirm a two-way vehicle never passes from the inner/left lane to the outer/right lane, and never crosses into opposing traffic.
9. Test left and right turns; verify lane metadata selects the correct approach lane and intersection waypoints remain centred.
10. Verify protected left-arrow phases allow left turns only, while straight/right movements obey their own signal.
11. Configure a turn-specific stop line and verify only vehicles making that movement obey its signal; verify yellow caution stopping distance.
12. Create a two-lane-to-one-lane road transition with two vehicles; verify close arrivals alternate and clearly earlier arrivals retain priority.
13. Test an unsignalized four-way intersection with vehicles arriving from different directions; verify right-side and opposing-straight yielding.
14. Activate patrol lights/siren behind traffic; verify nearby cars move right, only the nearest vehicle ahead receives a traffic-stop command, and yielding cars resume their route after the patrol passes.
15. Test a refused traffic stop; verify escape route avoids closures and prefers connected streets away from patrol.
16. Repeat on a narrow road and at an intersection; confirm no lane change occurs where a second same-direction lane is unavailable.
17. Test road closures and police pull-over interactions; lane changing must not override either system.

This remains a prototype traffic model. It does not yet implement full lane-to-lane connectivity through complex multi-leg junctions, alternating zipper-merge reservations, custom high-detail signal-head models and nonstandard signal layouts, pedestrian crossing right-of-way, or physically simulated emergency pull-over manoeuvres.


## Automated source and runtime validation

- GitHub Actions workflow `.github/workflows/validate-unity-csharp.yml` parses all C# files under `Assets` with the tree-sitter C# grammar and checks the traffic-system source contracts.
- `TrafficSignalNetworkSeeder` reports generated intersection, signal-head, and stop-line counts and validates lamp references and signal-group configuration after building the network.
- `TrafficIntersectionController` checks every phase transition for more than one simultaneously active green movement group and logs an error if conflicting greens are detected.
- In Unity Play Mode, run `METRO POLICE/Validate Active Prototype Scene`. The scene validator checks the generated signal network, movement groups, and conflicting green phases.
- The source workflow is not a Unity compiler. Unity Editor compilation, Play Mode physics/traffic tests, and Android device tests still require a real Unity installation and runtime.

## Pursuit traffic adaptation and emergency passage fallback

- A non-compliant road vehicle periodically evaluates a new reachable escape route and immediately retries when the road-closure revision changes. The old route remains active if no valid replacement can be found.
- Failed route searches are throttled by the same refresh interval so a missing route cannot cause a graph search every physics tick.
- Emergency passage yielding uses the right shoulder only when the lane metadata indicates enough lateral room and a clearance check succeeds.
- If there is no usable shoulder, the civilian vehicle follows a short in-lane yielding stop rather than crossing the centre line. A blocked rejoin is retried at a throttled interval.
- These behaviours still require Unity Play Mode testing with multiple traffic vehicles, road closures, and a moving patrol vehicle.


## Road-closure topology revision

- Enabling or disabling a barrier increments the shared road-closure revision.
- Reconfiguring an active barrier's detection envelope or collider dimensions also increments the revision.
- Moving, rotating, or scaling a deployed barrier is detected in `LateUpdate` and increments the revision, allowing pursuit escape routes to be refreshed against the changed closure layout.
- These revision notifications are lightweight invalidation signals; the route planner still performs the actual closure-aware graph search. Validate repeated barrier movement and route refresh cost in Unity before using animated or frequently moving barriers.
