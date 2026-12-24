# Road Navigation Graph

## Purpose
`RoadNavigationGraph` calculates a shortest route through a hand-authored road-junction waypoint graph. It is intended to provide the route geometry used by the minimap and future turn guidance.

## Unity setup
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
- Junction connections must be authored and validated in the Unity scene.
- It does not yet account for traffic, closures, turn restrictions, road classes or vehicle size.
- The minimap route polyline and spoken/turn-by-turn guidance are not yet wired to this graph.
- Unity scene setup, route correctness and Android performance have not yet been tested in-engine.
