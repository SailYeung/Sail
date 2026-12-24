# Callout / Dispatch System Setup

## Features
- Optional calls generated while the game is active; no shifts or clock-in.
- Each call has an ID, type, priority, description, district and world position.
- Lifecycle: Available → Responding → OnScene → Resolved.
- Players may decline calls. Ignored calls do not force a response.
- Resolved and declined calls are removed from the active-call limit on the next generation cycle.

## Unity setup
1. Add `DispatchSystem` to a scene-level Dispatch GameObject.
2. Create empty GameObjects at valid callout locations around the city.
3. Assign them to `Callout Spawn Points`; name each point after its district.
4. Assign the player Transform to `Player Transform`.
5. Tune the generation interval and maximum active incidents.

If no spawn points are assigned, calls use the player position (or the Dispatch object's position if no player is assigned). Configure spawn points across the playable city to avoid calls clustering in one area.

## Gameplay / UI integration
- Subscribe to `IncidentCreated` to show a new call in the dispatch list.
- Subscribe to `IncidentChanged` to refresh its status.
- Use `AcceptIncident(id)` when accepted.
- Use `DeclineIncident(id)` when declined.
- Use `MarkOnScene(id)` when the player arrives.
- Use `ResolveIncident(id)` when the response is complete.

## Scope boundary
This is the dispatch and call lifecycle foundation. It does not yet spawn encounter-specific vehicles, suspects, witnesses or evidence. Those should be implemented as focused encounter logic for individual callout types, not as unrelated side systems.


## Dispatch route and minimap integration

1. Add `DispatchNavigationBridge` to the dispatch/UI scene object.
2. Assign `DispatchSystem`, loaded `RoadNavigationGraph`, `MobileMinimapController` and the player transform.
3. After `AcceptIncident(id)` returns true, call `TrackIncident(id)` to place the destination marker and road route on the minimap.
4. Call `MarkTrackedIncidentOnScene()` when the player reaches the scene. This updates the dispatch state and clears the route.
5. Call `ClearTrackedIncident()` when the player abandons a route.

The bridge recalculates the route periodically and uses closure-aware routing. It does not spawn physical incident actors or automatically detect arrival; the callout UI/scenario controller must handle those actions.


## Prototype scene integration

The graybox scene builder now creates a mobile callout panel with Accept, Decline, On Scene and Resolve actions. On Scene is only accepted within 25 metres of the incident marker, and Resolve is only available after arrival. It wires DispatchSystem to DispatchNavigationBridge and the minimap. DispatchSpawnPointSeeder samples callout anchors from the generated road graph after the graph loads. Callouts remain abstract reports: physical traffic collision, theft, disabled vehicle or suspect scenario prefabs are still required for full scene gameplay.
