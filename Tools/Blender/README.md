# METRO POLICE Blender asset tools

This folder contains procedural source tools for the first environment and character blockout.

## Requirements
- Blender with the glTF 2.0 exporter enabled (standard Blender builds include it).
- No external Python packages are required.

## Generate the first blockout
From a terminal:

    blender -b --python Tools/Blender/generate_metro_blockout.py

The script writes files to Tools/Blender/Generated:
- MetroCity_Blockout.blend — editable Blender scene.
- RoadNetwork.json — curved road centreline waypoint graph with intersection links.
- MetroCity_Blockout.glb — combined city blockout export for glTF workflows.
- MetroCity_Blockout.fbx — combined city FBX for Unity's native model importer.
- Districts/District_0_0.glb through District_2_2.glb — nine first-pass district GLB exports.
- Districts/District_0_0.fbx through District_2_2.fbx — nine Unity-native FBX district exports.
- Officer_Proxy.glb and Civilian_Proxy.glb — rigged anatomical officer and civilian proxies (not final character art).
- Officer_Proxy.fbx — rigged officer FBX for Unity Humanoid Avatar import.

Open the .blend file in Blender to inspect and edit the generated scene. Import the GLB files into Unity using the normal Assets import workflow.

## What is included
- Connected 3 x 3 district blockout, 960m x 780m overall (nine 320m x 260m districts).
- Mixed street network: sweeping arterials, curving neighborhood connectors, residential loops, cul-de-sacs and a diagonal express corridor.
- Flat road-deck and sidewalk ribbon meshes, double-yellow centre lines, white road edges, dashed lane separators on wider arterials, and a parking apron.
- Irregularly placed exterior-only building shells with four-sided facade glazing and simple roof caps, plus selected sidewalk segments, street lights, park pockets and trees.
- One stylized officer proportion proxy with original generic materials.

## Important production status
These are greybox/proportion assets, not finished game art. The officer proxy has a first-pass armature and placeholder finger/face controls; production skinning and animation are not complete. The city has no detailed interiors, finished road signage, traffic AI, baked lighting or baked NavMesh. The current lane markings are first-pass procedural geometry; inspect joins, curves and intersections before production. The mixed road layout is a first-pass visual blockout; it still needs road-surface junction cleanup, driveability checks and a connected navigation graph. Replace proxy geometry with production models and optimize meshes/materials before release.

Generated binary exports are intentionally not committed by this script. Keep the source generator in Git; generate the Blender and GLB files locally or in a Blender-enabled CI runner.

## Next asset milestones
1. Replace the officer proxy with a fully modeled humanoid mesh and Unity Humanoid-compatible armature.
2. Create civilian and suspect variants reusing the same skeleton.
3. Replace city massing with modular building, curb, road and prop kits.
4. Split the district into additive Unity scene sectors and bake pedestrian navigation.

## Realism target
The visual target is grounded, contemporary photorealism rather than low-poly or cartoon styling. Use real-world scale, adult human proportions, believable clothing construction, restrained color palettes and physically based materials (Principled BSDF). For production characters, prioritize a clean facial topology, detailed hands, layered uniform garments, stitched seams, fabric roughness variation, leather/rubber boots and separate metal equipment. Use high-quality normal/roughness maps where available, then author optimized LODs for mobile.

The generated officer remains an anatomical proportion proxy, not a realistic finished character. The latest pass adds proxy ballistic-vest panels, shoulder patches, radio, belt pouches, holster, knee pads, hair mass and simple facial landmarks. These are separate primitive details joined into the proxy mesh; they do not provide production facial topology, realistic hair strands, cloth simulation, texture maps or finished animation. The city remains a greybox. Do not present either as final art.

For the OnePlus 13 target, keep a high-detail source mesh and bake detail to normal maps; ship optimized game meshes, texture atlases and LODs. Prefer baked lighting and carefully budgeted real-time shadows rather than using desktop-quality settings everywhere.

## Rigged officer proxy
The generator exports `Generated/Officer_Proxy.glb` and FBX with a first-pass deform armature and Unity-oriented humanoid bone names (Hips, Spine, Chest, Neck, Head, UpperArm, LowerArm, Hand, UpperLeg, LowerLeg and Foot, left/right). Skinning now uses nearest-segment weights with a conservative two-bone blend only between directly connected parent/child bones inside a narrow joint envelope. Generation also fails if any vertex has no weights, more than two influences, or a non-normalized weight sum. This should soften some elbow, shoulder, wrist, hip and knee transitions while keeping most separate equipment and proxy parts rigid. It remains a technical rigging proxy, not production skinning: inspect deformation, correct Unity Avatar mapping, add production hands/feet/facial rigging and author final animation clips before gameplay use.


### Hand and face proxy controls
The officer generator now adds separate proxy finger/thumb geometry, two-segment finger bones, thumb bones, and lightweight Jaw/Eye controls. These are structural placeholders for later animation and facial work; they do not provide production-quality hand deformation, facial expressions, or final skinning. The GLB export includes both the skinned mesh and armature.


## Generated road navigation data
The generator writes `Generated/RoadNetwork.json`. It samples curved road centre-lines, splits crossing road segments at detected intersections, and stores directional waypoint connections (reciprocal links for two-way roads, one-direction links for one-way roads), turn restrictions, and per-connection lane metadata. `connectionRoadWidths`, `connectionLaneCounts`, and `connectionOneWay` are parallel arrays aligned with each node's sorted `connections` array. The first-pass lane assumptions are two lanes per direction on roads at least 16m wide, two lanes total on one-way roads at least 10m wide, and one lane per direction (or one total lane on one-way roads) on narrower roads. Import this JSON as a Unity `TextAsset` at `Assets/Generated/RoadNetwork.json`, assign it to `RoadNavigationGraph.roadNetworkJson`, and keep the graph component at the same world origin as the generated map. `maximumSnapDistance` rejects route requests too far from the road network. `validate_road_network.py` checks lane metadata array lengths and values as well as graph topology. Validate intersection topology, lane placement and route output in Unity before relying on it for traffic or dispatch navigation.

## District exports
The generator also writes nine district GLBs under `Generated/Districts/`, using the same 320 m × 260 m district grid as the runtime chunk streamer. Objects whose world-space bounds intersect a district are included in that district export. This is an initial partitioning pass: long road/sidewalk meshes can be duplicated in neighboring exports and are not clipped at district borders. Check seams and remove duplicate geometry or replace these exports with properly clipped modular road segments before production. The script has not yet been run in a Blender environment as part of this repository workflow.

## Connected city blockout
The current generator creates a 3 × 3 layout of adjacent 320 m × 260 m districts (960 m × 780 m total). Major road coordinates are calculated in shared world space and continue across district edges. This is still a dense visual blockout; validate geometry, navigation, collision and performance in Blender/Unity before treating it as a playable map.


## Automated generation

The repository includes `.github/workflows/generate-blender-blockout.yml`. It installs Blender on an Ubuntu runner, executes the generator, checks that the combined scene, nine district GLBs, officer proxy and road graph exist, validates the road graph JSON, then uploads all generated files as the `metro-police-blender-blockout` workflow artifact. Trigger it from GitHub Actions with **Run workflow**, or update the generator/workflow files to trigger the path-based push workflow. Generated binaries are artifacts, not committed source files.

The road graph validator is `Tools/Blender/validate_road_network.py`. It checks JSON structure, finite coordinates, valid directed connections and valid turn-restriction node triples. It does not validate driveability, NavMesh, lane geometry or grade-separated intersections. The generated-asset validator is `Tools/Blender/validate_generated_assets.py`; CI runs it after export to check GLB structure, all nine district files, officer skin presence, valid joint references, normalized weights and the two-influence limit. These automated checks do not replace visual deformation review in Blender/Unity.


### One-way road metadata
The generator now supports an optional fourth boolean in each road tuple. When true, graph edges are emitted only in the authored point order and road markings avoid the two-way double-yellow centreline. The first blockout includes one one-way civic access connector. The JSON also contains `turnRestrictions`, initially empty; authored restrictions use `{fromNode, viaNode, toNode}` triples.


District chunk export excludes objects that only touch a sector boundary, preventing adjacent ground tiles from being duplicated solely because their bounds share an edge. Objects that genuinely cross a sector boundary are still exported whole into each intersected sector; inspect those road/building seams in Unity before enabling streaming in a larger world.


## Building production rule — exterior shells only

- Ordinary city buildings are non-enterable exterior models, following the GTA V-style environment approach.
- Model the street-facing silhouette, facade materials, windows, doors as visual facade elements, roofline and only the exterior details visible from normal gameplay cameras.
- Do not build interior rooms, interior walls, furniture, stairwells, interior lighting, or walkable interior collision for ordinary buildings.
- Only explicitly designated main-story locations may receive a separate playable interior scene, and only to the extent required by that mission.
- Use simplified collision, shared facade materials/atlases, LODs and occlusion culling. Do not spend mobile GPU or memory budget on unseen interiors.
- The current procedural buildings remain blockout shells; their facade treatment is a structural placeholder, not final architecture art.
