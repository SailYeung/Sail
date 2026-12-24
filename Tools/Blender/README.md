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
- MetroCity_Blockout.glb — city blockout export.
- Officer_Proxy.glb — simple officer proportion proxy.

Open the .blend file in Blender to inspect and edit the generated scene. Import the GLB files into Unity using the normal Assets import workflow.

## What is included
- Approx. 320m x 260m compact city test district.
- Three east-west and three north-south road corridors.
- Lane dashes, sidewalks, a marked intersection and parking apron.
- Modular placeholder building masses, windows, street lights and trees.
- One stylized officer proportion proxy with original generic materials.

## Important production status
These are greybox/proportion assets, not finished game art. The officer proxy is not rigged and has no animation. The city has no detailed interiors, road traffic logic, baked lighting or baked NavMesh. Replace proxy geometry with production models and optimize meshes/materials before release.

Generated binary exports are intentionally not committed by this script. Keep the source generator in Git; generate the Blender and GLB files locally or in a Blender-enabled CI runner.

## Next asset milestones
1. Replace the officer proxy with a fully modeled humanoid mesh and Unity Humanoid-compatible armature.
2. Create civilian and suspect variants reusing the same skeleton.
3. Replace city massing with modular building, curb, road and prop kits.
4. Split the district into additive Unity scene sectors and bake pedestrian navigation.
