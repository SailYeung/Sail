# City Bus 01 - Blockout generation guide

## Blender blockout generator

Run `Tools/Blender/generate_city_bus_blockout.py` in Blender's Scripting workspace. It creates a dimensioned primitive-based city bus blockout with exterior shell, side windows, front windscreen, destination display, door panels, wheels, mirrors, dashboard, steering wheel, driver seat, and passenger seats.

### Coordinate convention

- Blender Z is up.
- Vehicle front points along +Y.
- Approximate overall dimensions: 12.0 m long, 2.55 m wide, 3.2 m high.
- Vehicle root is named `BUS_CITY_01_ROOT`.

### Export to Unity

1. Select the generated root and its children.
2. Export as FBX.
3. Use Blender's FBX options with object types Mesh and Empty; apply transform as appropriate for the target Unity project.
4. In Unity, verify forward axis, scale (1 Blender unit = 1 meter), wheel positions, and collider fit.
5. Replace blockout meshes incrementally with production assets; do not use this primitive generator as a final vehicle asset.

## Production modeling checklist

- Refine body silhouette, wheel arches, bumper transitions, door seams and roof equipment.
- Add UVs, normal maps, roughness variation, decals and interior materials.
- Create separate door pivots and wheel pivots for animation.
- Create LOD0/LOD1/LOD2 and collision meshes.
- Use shared materials and texture atlases where practical for Android.
- Build cockpit camera anchor at the driver's eye position and validate mirror visibility.
- Keep brand badges and distinctive protected styling out unless licensed.

## Limitations

This generator produces a greybox/prototype mesh from primitives. It does not create a photorealistic, manufacturer-accurate bus, production UVs, rigged animations, or a finished Unity prefab. It must be opened in Blender and checked before use.
