# Blender Blockout Artifact Validation

Date: 2026-12-24

## CI result

- Workflow run: [51614510959](https://github.com/SailYeung/Sail/actions/runs/51614510959)
- Result: **success**
- Artifact: `metro-police-blender-blockout.zip`
- Artifact ID: `17778939716`
- Uploaded ZIP size: 2,024,887 bytes
- SHA-256: `083d86a9d2edd4eb0d8ac2f725f69392a64659e07ffa3d2845470f7ec7879d01`
- Artifact retention: 14 days (expires 2027-01-07)

## Generated files

| File | Approx. extracted size | Structural contents |
|---|---:|---|
| `MetroCity_Blockout.blend` | 14.36 MB | Blender city blockout scene |
| `MetroCity_Blockout.glb` | 3.56 MB | 2,147 meshes/nodes |
| `Officer_Proxy.glb` | 0.86 MB | 1 skinned mesh, 1 skin, 42 joints |
| `RoadNetwork.json` | 16 KB | 355 road nodes |
| `Districts/District_0_0.glb` through `District_2_2.glb` | 9 files | Nine district GLBs; mesh counts vary by district |

The ZIP contains 13 files total.

## Checks completed

1. GitHub Actions completed Blender generation and uploaded the artifact.
2. The workflow's road graph validator reported: `ROAD GRAPH OK: 355 nodes, 708 directed edges, 0 turn restrictions`.
3. The downloaded ZIP was opened successfully and all 12 GLB files were checked for glTF 2.0 magic, version, declared byte length and parseable JSON chunk.
4. The officer GLB contains one skin with 42 joints; the named skeleton includes torso, head, arms, fingers, legs and feet.
5. The artifact SHA-256 matches the Actions artifact metadata.

## Warnings and limits

- Blender reported that Draco mesh compression was unavailable. GLB export still completed successfully without Draco compression.
- These checks validate file structure and generation, not visual quality. They do not prove that the assets import cleanly into Unity, that district seams align, that normals/materials look correct, or that the officer deforms correctly when animated.
- The generated city and officer are still blockout/proxy assets. They are not final photorealistic production assets.
- The road graph currently has zero authored turn restrictions; its 708 directed edges are validated structurally, not yet validated against lane-level driving behaviour.

## Import next

Extract the ZIP and copy the `Districts` folder, `MetroCity_Blockout.glb`, `Officer_Proxy.glb` and `RoadNetwork.json` into the Unity project's asset folders. Import settings, scale, materials, Humanoid avatar mapping, district seam checks and NavMesh baking must then be verified in Unity.
