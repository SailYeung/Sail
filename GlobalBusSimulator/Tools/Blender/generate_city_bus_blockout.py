# Blender Python: Global Bus Simulator - City Bus 01 blockout
# Run in Blender: Scripting > Open > Run Script.
# Creates a stylized, dimensioned 12 m low-floor city bus blockout.
# Orientation: vehicle front points toward +Y; Z is up. Units are meters.

import bpy
import math
from mathutils import Vector

# Clean scene
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials):
    pass

# Metric units
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

def material(name, color, metallic=0.0, roughness=0.55):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
    return mat

PAINT = material("Bus | Deep Teal Paint", (0.025, 0.24, 0.27), 0.35, 0.28)
LOWER = material("Bus | Dark Lower Trim", (0.025, 0.035, 0.04), 0.15, 0.5)
GLASS = material("Bus | Blue Grey Glass", (0.045, 0.11, 0.14), 0.25, 0.18)
RUBBER = material("Bus | Tire Rubber", (0.012, 0.014, 0.016), 0.0, 0.88)
METAL = material("Bus | Wheel Alloy", (0.32, 0.36, 0.38), 0.75, 0.25)
LIGHT = material("Bus | Lamp Lens", (0.82, 0.9, 0.78), 0.1, 0.2)
RED = material("Bus | Rear Lamp", (0.65, 0.025, 0.018), 0.1, 0.25)
INTERIOR = material("Bus | Interior Graphite", (0.075, 0.085, 0.09), 0.0, 0.7)
SEAT = material("Bus | Seat Fabric", (0.12, 0.28, 0.30), 0.0, 0.85)
DASH = material("Bus | Dashboard", (0.035, 0.045, 0.05), 0.0, 0.65)

def assign(obj, mat):
    if mat:
        obj.data.materials.append(mat)
    return obj

def cube(name, loc, scale, mat, bevel=0.04):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    if bevel > 0:
        mod = obj.modifiers.new("Soft manufactured edges", 'BEVEL')
        mod.width = bevel
        mod.segments = 3
        obj.modifiers.new("Weighted corner normals", 'WEIGHTED_NORMAL')
    return obj

def cylinder(name, loc, radius, depth, mat, rotation=(math.pi/2, 0, 0), vertices=32):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth,
                                        location=loc, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    assign(obj, mat)
    bevel = obj.modifiers.new("Rounded edges", 'BEVEL')
    bevel.width = 0.025
    bevel.segments = 2
    obj.modifiers.new("Weighted normals", 'WEIGHTED_NORMAL')
    return obj

def parent_to(obj, parent):
    obj.parent = parent
    return obj

root = bpy.data.objects.new("BUS_CITY_01_ROOT", None)
bpy.context.collection.objects.link(root)

# Main body: 12.0 L x 2.55 W x 3.20 H, bottom at z=0.42
parts = []
parts.append(cube("Body | Lower chassis", (0, 0, 0.78), (2.48, 11.55, 0.72), LOWER, 0.10))
parts.append(cube("Body | Main shell", (0, 0, 2.02), (2.52, 11.45, 2.05), PAINT, 0.16))
parts.append(cube("Body | Roof cap", (0, 0, 3.12), (2.50, 11.25, 0.16), PAINT, 0.07))
parts.append(cube("Body | Front bumper", (0, 5.79, 0.67), (2.50, 0.20, 0.32), LOWER, 0.06))
parts.append(cube("Body | Rear bumper", (0, -5.79, 0.67), (2.50, 0.20, 0.32), LOWER, 0.06))

# Side glazing bands, divided into individual panels.
for side in (-1, 1):
    x = side * 1.267
    for i, y in enumerate([3.65, 2.25, 0.85, -0.55, -1.95, -3.35, -4.75]):
        # Keep front passenger door area visually distinct.
        if side == 1 and y > 2.8:
            continue
        parts.append(cube(f"Window | Side {side} {i+1}", (x, y, 2.42),
                          (0.035, 1.22, 0.92), GLASS, 0.025))
    # Waist rail under glazing
    parts.append(cube(f"Trim | Side belt {side}", (side*1.275, -0.05, 1.82),
                      (0.035, 10.9, 0.055), LOWER, 0.01))

# Front windscreen, destination display, bumper lights
parts.append(cube("Glass | Front windscreen", (0, 5.735, 2.48), (2.15, 0.035, 1.02), GLASS, 0.04))
parts.append(cube("Display | Front destination", (0, 5.75, 3.02), (1.75, 0.035, 0.22), LOWER, 0.025))
for x in (-0.82, 0.82):
    parts.append(cube("Lamp | Front headlight", (x, 5.87, 0.86), (0.34, 0.07, 0.16), LIGHT, 0.035))
    parts.append(cube("Lamp | Front indicator", (x, 5.87, 0.65), (0.25, 0.07, 0.07), RED, 0.02))
    parts.append(cube("Lamp | Rear light", (x, -5.87, 1.12), (0.25, 0.07, 0.62), RED, 0.025))

# Door panels on right side (+X); door openings are represented by dark panels.
for y, label in [(4.05, "Front"), (-0.85, "Middle")]:
    parts.append(cube(f"Door | {label} frame", (1.275, y, 1.82), (0.045, 1.18, 2.05), LOWER, 0.025))
    parts.append(cube(f"Door | {label} glass", (1.302, y, 2.25), (0.025, 1.00, 1.02), GLASS, 0.015))

# Wheels: four tires on two axles. Cylinder axis is X.
for axle_y, axle_name in [(3.55, "Front"), (-3.65, "Rear")]:
    for side, side_name in [(-1, "Left"), (1, "Right")]:
        x = side * 1.24
        tire = cylinder(f"Wheel | {axle_name} {side_name} tire", (x, axle_y, 0.72),
                        0.48, 0.24, RUBBER)
        hub = cylinder(f"Wheel | {axle_name} {side_name} hub", (x + side*0.13, axle_y, 0.72),
                       0.25, 0.035, METAL)
        parts.extend([tire, hub])

# Cockpit: driver seat, dashboard, steering column and wheel.
parts.append(cube("Interior | Floor", (0, 0, 1.20), (2.20, 10.9, 0.10), INTERIOR, 0.02))
parts.append(cube("Cockpit | Dashboard", (-0.53, 4.62, 1.82), (1.30, 0.62, 0.40), DASH, 0.08))
parts.append(cube("Cockpit | Instrument cluster", (-0.55, 4.48, 2.08), (0.62, 0.12, 0.22), LOWER, 0.025))
parts.append(cube("Cockpit | Driver seat cushion", (-0.82, 3.25, 1.58), (0.62, 0.66, 0.18), SEAT, 0.07))
parts.append(cube("Cockpit | Driver seat back", (-0.82, 2.95, 1.98), (0.62, 0.18, 0.82), SEAT, 0.08))
# Steering column and wheel ring
parts.append(cylinder("Cockpit | Steering column", (-0.55, 4.16, 1.96), 0.055, 0.42, METAL,
                      rotation=(math.radians(68), 0, 0), vertices=20))
bpy.ops.mesh.primitive_torus_add(major_radius=0.28, minor_radius=0.025,
                                 major_segments=32, minor_segments=8,
                                 location=(-0.55, 4.00, 2.13),
                                 rotation=(math.radians(68), 0, 0))
steering = bpy.context.object
steering.name = "Cockpit | Steering wheel"
assign(steering, LOWER)
parts.append(steering)

# Passenger seats: two simple rows on each side of aisle.
for row, y in enumerate([2.1, 0.9, -0.3, -1.5, -2.7, -3.9]):
    for x in (-0.72, 0.72):
        parts.append(cube(f"Interior | Seat {row+1} {x}", (x, y, 1.62),
                          (0.58, 0.56, 0.16), SEAT, 0.06))
        parts.append(cube(f"Interior | Seat back {row+1} {x}", (x, y-0.22, 1.95),
                          (0.58, 0.14, 0.60), SEAT, 0.06))

# Mirrors
for side in (-1, 1):
    parts.append(cube(f"Mirror | Arm {side}", (side*1.43, 5.10, 2.65),
                      (0.10, 0.42, 0.07), LOWER, 0.02))
    parts.append(cube(f"Mirror | Housing {side}", (side*1.48, 5.18, 2.77),
                      (0.12, 0.32, 0.24), LOWER, 0.04))

# Parent all generated geometry to a single root for export.
for obj in parts:
    parent_to(obj, root)

# Set origin/root at world origin and select root hierarchy.
bpy.ops.object.select_all(action='DESELECT')
root.select_set(True)
bpy.context.view_layer.objects.active = root

# Camera-friendly viewport angle and save selection.
for area in bpy.context.screen.areas:
    if area.type == 'VIEW_3D':
        area.spaces.active.region_3d.view_distance = 19
        area.spaces.active.region_3d.view_location = Vector((0, 0, 1.5))

print("Global Bus Simulator: City Bus 01 blockout generated.")
print("Dimensions target: 12.0 m x 2.55 m x 3.2 m. Front points +Y.")
