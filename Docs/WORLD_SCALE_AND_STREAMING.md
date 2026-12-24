# METRO POLICE — World Scale and Streaming Plan

## Current procedural blockout size
The generator defines each streaming sector as **320 m × 260 m = 83,200 m² (0.0832 km²)** and arranges nine sectors into a connected **960 m × 780 m = 0.7488 km²** blockout. This is a first-pass greybox, not a finished or runtime-validated open-world boundary. The sector footprint is a streaming unit, not the size of the entire game world.

## Final world scope
The final city boundary is intentionally **not fixed yet**. Do not treat the prototype footprint as the complete game map, and do not silently hard-code a final city size before driving, navigation, streaming and Android performance tests.

The intended world composition is:
- Downtown / central business district
- Residential neighborhoods
- Commercial corridors
- Industrial and port areas
- Connected highways and interchanges
- Airport and surrounding service roads
- Outskirts and smaller towns

## Recommended world construction
Build the world from reusable, measured chunks rather than one enormous scene:
- Use a consistent world unit: 1 Unity unit = 1 metre.
- Keep environment chunks on a measured streaming grid, but do not force the street network itself into a grid. Use authored road connectors at chunk boundaries and vary local street geometry by district type.
- Separate terrain, road network, buildings, street furniture, vegetation and traffic/navigation data.
- Use additive scene loading or an equivalent addressable streaming pipeline.
- Load nearby chunks, retain a small forward-driving buffer, and unload distant chunks safely.
- Use LOD groups, occlusion culling, GPU instancing and pooled traffic/pedestrian actors.
- Keep collision and navigation meshes simpler than visible geometry.
- Profile on the target Android device before increasing chunk density or view distance.

## Scale validation gates
1. Validate the existing 320 m × 260 m district on foot and in a vehicle.
2. Add adjacent chunks and verify road/pavement continuity at every seam.
3. Test pursuit driving across multiple chunks without visible loading pauses.
4. Measure memory, CPU/GPU frame time and sustained frame rate on the target phone.
5. Expand the world only after the streaming budget is stable.

## Street network direction
The first city generator pass now uses curved arterial corridors, irregular neighborhood connectors, residential loops, cul-de-sacs and a diagonal express corridor instead of a uniform orthogonal street grid. The nine streaming sectors remain rectangular for predictable loading; sector boundaries are a technical partition, not a rule that streets must be straight or orthogonal. Road continuity, intersections, driveability and route graph connectivity still require Blender/Unity validation.

## Current status and limitations
The Blender script currently generates a blockout district, not a finished city. No final world boundary, full road graph, production terrain, Unity streaming scene or Android performance benchmark has been completed. The final map size must be selected after a representative multi-district performance test.


## Expanded procedural layout (generator update)
The Blender generator has been expanded from one 320 m × 260 m test district to a **3 × 3 connected blockout grid**, measuring **960 m × 780 m = 748,800 m² (0.7488 km²)**. The nine district ground tiles meet edge-to-edge. Road centerlines use shared world coordinates so streets continue across district seams. This remains a procedural blockout, not a finished open world or a validated runtime-streaming implementation.
