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

## Current limitations
- This is waypoint-graph routing, not automatic road extraction.
- Generated junction connections are derived from geometric segment crossings; inspect the exported graph for missed grade-separated crossings or false at-grade intersections.
- It does not yet account for traffic, closures, turn restrictions, road classes or vehicle size.
- The minimap route polyline and spoken/turn-by-turn guidance are not yet wired to this graph.
- Unity scene setup, route correctness and Android performance have not yet been tested in-engine.
