# METRO POLICE procedural blockout generator
# Run: blender -b --python generate_metro_blockout.py
# Outputs: Generated/MetroCity_Blockout.blend, MetroCity_Blockout.glb, Officer_Rigged_Proxy.glb
import bpy, math, os
from mathutils import Vector

ROOT = os.path.abspath(os.path.dirname(__file__))
OUT = os.path.join(ROOT, "Generated")
os.makedirs(OUT, exist_ok=True)

def clear_scene():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)

def mat(name, color, rough=0.8, metallic=0.0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1)
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metallic
    return m

ASPHALT = mat("Road | asphalt", (0.075,0.085,0.095))
CONCRETE = mat("Sidewalk | concrete", (0.42,0.43,0.42))
WHITE = mat("Road marking | white", (0.9,0.9,0.86))
YELLOW = mat("Road marking | yellow", (0.95,0.68,0.08))
GLASS = mat("Building | blue grey glass", (0.18,0.29,0.36), 0.35)
WALLS = [mat("Building | warm concrete", (0.55,0.49,0.4)), mat("Building | brick", (0.43,0.25,0.19)), mat("Building | pale stone", (0.64,0.62,0.55))]
GREEN = mat("Street trees | foliage", (0.12,0.28,0.15))
TRUNK = mat("Street trees | trunk", (0.24,0.15,0.09))
DARK = mat("Uniform | navy", (0.035,0.075,0.14))
SKIN = mat("Character | skin proxy", (0.62,0.43,0.32))
BLACK = mat("Character | boots and belt", (0.025,0.03,0.035))
BADGE = mat("Character | badge", (0.72,0.62,0.25), 0.35)
VEST = mat("Uniform | ballistic vest", (0.055,0.095,0.13), 0.72)
PATCH = mat("Uniform | shoulder patch", (0.16,0.22,0.28), 0.78)
METAL = mat("Equipment | brushed metal", (0.32,0.35,0.38), 0.28, 0.72)
HAIR = mat("Character | hair", (0.045,0.035,0.03), 0.88)
EYE = mat("Character | eyes", (0.055,0.04,0.03), 0.25)

def cube(name, loc, scale, material, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o=bpy.context.object; o.name=name; o.dimensions=scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if material: o.data.materials.append(material)
    if bevel:
        mod=o.modifiers.new("Soft edges","BEVEL"); mod.width=bevel; mod.segments=2
        o.modifiers.new("Weighted normals","WEIGHTED_NORMAL")
    return o

def cyl(name, loc, radius, depth, material, vertices=12):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc)
    o=bpy.context.object; o.name=name
    if material: o.data.materials.append(material)
    return o

def build_city():
    # Continuous 3 x 3 district layout. Each district is 320 m x 260 m.
    # Global road coordinates align across district boundaries.
    city_w, city_h = 960, 780
    district_w, district_h = 320, 260
    ground_mat = mat("Ground | muted green",(0.19,0.23,0.18))
    for ix in range(3):
        for iy in range(3):
            cx=(ix-1)*district_w; cy=(iy-1)*district_h
            cube("District ground %d_%d"%(ix,iy),(cx,cy,-0.35),(district_w,district_h,0.6),ground_mat)
            marker=cube("District marker %d_%d"%(ix,iy),(cx,cy,-0.02),(1,1,0.02),None)
            marker.hide_render=True
            marker["district_id"]="D%d_%d"%(ix,iy)
            marker["district_size_m"]="%d x %d"%(district_w,district_h)
    # A regular street grid crosses district seams without offsets.
    x_roads=list(range(-480,481,160))
    y_roads=list(range(-390,391,130))
    for y in y_roads:
        cube("Road | east west",(0,y,0.02),(city_w,14,0.12),ASPHALT)
        for x in range(-475,476,12):
            cube("Lane dash",(x,y,0.095),(5,0.16,0.025),WHITE)
        for side in (-1,1):
            cube("Sidewalk",(0,y+side*9,0.18),(city_w,3.8,0.32),CONCRETE)
    for x in x_roads:
        cube("Road | north south",(x,0,0.02),(14,city_h,0.12),ASPHALT)
        for y in range(-385,386,12):
            cube("Lane dash",(x,y,0.095),(0.16,5,0.025),WHITE)
        for side in (-1,1):
            cube("Sidewalk",(x+side*9,0,0.18),(3.8,city_h,0.32),CONCRETE)
    # Crosswalks at every major grid intersection.
    for x in x_roads:
        for y in y_roads:
            for n in range(-5,6):
                cube("Crosswalk stripe",(x+n*1.25,y-9,0.12),(0.72,5,0.035),WHITE)
                cube("Crosswalk stripe",(x+n*1.25,y+9,0.12),(0.72,5,0.035),WHITE)
    # Place building groups in every block, leaving road and sidewalk margins.
    parcel_index=0
    for xi in range(len(x_roads)-1):
        for yi in range(len(y_roads)-1):
            left,right=x_roads[xi],x_roads[xi+1]
            bottom,top=y_roads[yi],y_roads[yi+1]
            bx=(left+right)*0.5; by=(bottom+top)*0.5
            for ox,oy in [(-34,-27),(34,-27),(-34,27),(34,27)]:
                x,y=bx+ox,by+oy
                w=42; d=32
                floors=2+(parcel_index%7)
                h=floors*3.3
                base=cube("Building mass %03d"%parcel_index,(x,y,h/2),(w,d,h),WALLS[parcel_index%len(WALLS)],0.25)
                base["district_cell"]="X%d_Y%d"%(xi,yi)
                for floor in range(floors):
                    z=2.0+floor*3.3
                    for wx in (-w*0.32,0,w*0.32):
                        cube("Facade window",(x+wx,y-d/2-0.07,z),(3.2,0.12,1.45),GLASS)
                parcel_index+=1
    # Streetlights and trees are placed consistently along sidewalks.
    for y in y_roads:
        for x in range(-460,461,40):
            cyl("Streetlight pole",(x,y+11,3.0),0.12,5.8,BLACK,8)
            cube("Streetlight head",(x,y+11,5.9),(1.0,0.35,0.18),WHITE)
    for x in range(-440,441,80):
        for y in range(-350,351,65):
            if any(abs(x-r)<22 for r in x_roads) or any(abs(y-r)<22 for r in y_roads):
                continue
            cyl("Tree trunk",(x,y,1.3),0.28,2.6,TRUNK)
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1.8,location=(x,y,3.5))
            tree=bpy.context.object; tree.name="Street tree crown"
            tree.scale=(1,1,1.2); tree.data.materials.append(GREEN)
    # Police parking apron near the central district.
    cube("Police parking apron",(-420,-20,0.1),(34,24,0.2),CONCRETE)
    for x in (-432,-420,-408):
        cube("Parking bay line",(x,-20,0.22),(0.15,18,0.03),WHITE)
    bpy.ops.object.light_add(type='SUN', location=(0,0,100))
    bpy.context.object.data.energy=2.0
    bpy.ops.object.camera_add(location=(760,-900,780))
    cam=bpy.context.object; cam.name="Blockout overview camera"
    direction=Vector((0,0,0))-cam.location
    cam.rotation_euler=direction.to_track_quat('-Z','Y').to_euler()
    cam.data.lens=45; bpy.context.scene.camera=cam
    bpy.context.scene.render.resolution_x=1800
    bpy.context.scene.render.resolution_y=1400
    bpy.context.scene.render.resolution_percentage=60


def object_intersects_district(obj, min_x, max_x, min_y, max_y):
    if obj.type not in {'MESH', 'CURVE'} or obj.hide_render:
        return False
    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    ox0 = min(p.x for p in corners); ox1 = max(p.x for p in corners)
    oy0 = min(p.y for p in corners); oy1 = max(p.y for p in corners)
    return ox1 >= min_x and ox0 <= max_x and oy1 >= min_y and oy0 <= max_y

def export_district_chunks():
    # First-pass export. Long roads can be duplicated across adjacent chunks.
    chunk_dir = os.path.join(OUT, 'Districts')
    os.makedirs(chunk_dir, exist_ok=True)
    scene_objects = list(bpy.context.scene.objects)
    for ix in range(3):
        for iy in range(3):
            cx = (ix - 1) * 320
            cy = (iy - 1) * 260
            bounds = (cx - 160, cx + 160, cy - 130, cy + 130)
            selected = [o for o in scene_objects if object_intersects_district(o, *bounds)]
            bpy.ops.object.select_all(action='DESELECT')
            for obj in selected:
                obj.select_set(True)
            if selected:
                bpy.context.view_layer.objects.active = selected[0]
                path = os.path.join(chunk_dir, 'District_%d_%d.glb' % (ix, iy))
                bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True)
                print('Exported district %d_%d (%d objects)' % (ix, iy, len(selected)))

def ellipsoid(name, loc, scale, material):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=1, location=loc)
    o=bpy.context.object; o.name=name; o.scale=scale
    bpy.ops.object.shade_smooth()
    if material: o.data.materials.append(material)
    return o

def tapered_limb(name, a, b, r1, r2, material):
    direction=Vector(b)-Vector(a)
    bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=r1, radius2=r2, depth=direction.length, location=(Vector(a)+Vector(b))*0.5)
    o=bpy.context.object; o.name=name
    o.rotation_euler=direction.to_track_quat('Z','Y').to_euler()
    if material: o.data.materials.append(material)
    bevel=o.modifiers.new("Soft edge bevel","BEVEL"); bevel.width=0.02; bevel.segments=3
    o.modifiers.new("Weighted normals","WEIGHTED_NORMAL")
    return o

def build_officer_proxy():
    # Approx. 1.78m adult proportions; anatomical blockout, not final character art.
    parts=[]
    def add(o): parts.append(o)
    add(ellipsoid("Pelvis",(0,0,0.94),(0.19,0.13,0.17),DARK))
    add(ellipsoid("Chest",(0,0,1.31),(0.255,0.145,0.30),DARK))
    add(ellipsoid("Abdomen",(0,0,1.08),(0.19,0.13,0.19),DARK))
    add(ellipsoid("Neck",(0,0,1.59),(0.075,0.075,0.11),SKIN))
    add(ellipsoid("Head",(0,-0.005,1.73),(0.105,0.105,0.135),SKIN))
    add(ellipsoid("Nose",(0,-0.105,1.73),(0.025,0.035,0.04),SKIN))
    for side,label in [(-1,"L"),(1,"R")]:
        add(ellipsoid("Ear "+label,(side*0.108,0,1.74),(0.025,0.035,0.045),SKIN))
        add(ellipsoid("Shoulder "+label,(side*0.265,0,1.48),(0.105,0.12,0.12),DARK))
        add(tapered_limb("Upper arm "+label,(side*0.29,0,1.45),(side*0.34,0,1.18),0.085,0.065,DARK))
        add(ellipsoid("Elbow "+label,(side*0.34,0,1.18),(0.065,0.065,0.065),DARK))
        add(tapered_limb("Forearm "+label,(side*0.34,0,1.17),(side*0.35,-0.02,0.94),0.065,0.045,DARK))
        add(ellipsoid("Hand "+label,(side*0.35,-0.035,0.90),(0.05,0.035,0.075),SKIN))
        for finger in range(4):
            fx=side*(0.322+finger*0.018); z0=0.885-abs(1.5-finger)*0.006
            add(tapered_limb("Finger %d %s"%(finger+1,label),(fx,-0.045,z0),(fx,-0.05,z0-0.065),0.010,0.007,SKIN))
        add(tapered_limb("Thumb "+label,(side*0.305,-0.04,0.91),(side*0.275,-0.05,0.855),0.014,0.009,SKIN))
        add(ellipsoid("Thigh "+label,(side*0.105,0,0.72),(0.105,0.115,0.24),DARK))
        add(ellipsoid("Knee "+label,(side*0.105,0,0.48),(0.075,0.085,0.085),DARK))
        add(tapered_limb("Lower leg "+label,(side*0.105,0,0.46),(side*0.105,0,0.15),0.075,0.055,DARK))
        add(ellipsoid("Boot "+label,(side*0.105,-0.055,0.085),(0.075,0.15,0.07),BLACK))
    add(cube("Duty belt",(0,-0.005,0.99),(0.43,0.30,0.065),BLACK,0.025))
    add(cube("Radio",(0.19,-0.17,1.13),(0.055,0.045,0.15),BLACK,0.012))
    add(cube("Badge",(0.13,-0.151,1.40),(0.055,0.018,0.075),BADGE,0.01))
    add(cube("Chest pocket L",(-0.13,-0.145,1.37),(0.10,0.018,0.09),DARK,0.012))
    add(cube("Chest pocket R",(0.13,-0.145,1.37),(0.10,0.018,0.09),DARK,0.012))
    # Layered uniform details: vest shell, seams, equipment and facial landmarks.
    add(ellipsoid("Ballistic vest front",(0,-0.151,1.30),(0.218,0.035,0.245),VEST))
    add(cube("Vest front panel",(0,-0.184,1.31),(0.31,0.018,0.29),VEST,0.025))
    add(cube("Vest lower hem",(0,-0.195,1.13),(0.34,0.018,0.025),PATCH,0.008))
    add(cube("Vest zipper",(0,-0.198,1.31),(0.012,0.012,0.27),METAL,0.004))
    add(cube("Vest shoulder strap L",(-0.13,-0.16,1.51),(0.075,0.035,0.12),VEST,0.012))
    add(cube("Vest shoulder strap R",(0.13,-0.16,1.51),(0.075,0.035,0.12),VEST,0.012))
    add(cube("Shoulder patch L",(-0.292,-0.105,1.43),(0.075,0.025,0.09),PATCH,0.012))
    add(cube("Shoulder patch R",(0.292,-0.105,1.43),(0.075,0.025,0.09),PATCH,0.012))
    add(cube("Radio antenna",(0.19,-0.18,1.235),(0.012,0.012,0.13),METAL,0.003))
    add(cube("Belt pouch L",(-0.19,-0.17,0.99),(0.09,0.07,0.12),BLACK,0.012))
    add(cube("Belt pouch R",(0.12,-0.17,0.99),(0.085,0.07,0.12),BLACK,0.012))
    add(cube("Holster",(0.235,-0.12,0.91),(0.09,0.12,0.19),BLACK,0.018))
    add(cube("Knee pad L",(-0.105,-0.105,0.49),(0.12,0.035,0.13),PATCH,0.018))
    add(cube("Knee pad R",(0.105,-0.105,0.49),(0.12,0.035,0.13),PATCH,0.018))
    add(ellipsoid("Hair back",(0,0.045,1.755),(0.095,0.07,0.105),HAIR))
    for side,label in [(-1,"L"),(1,"R")]:
        add(ellipsoid("Eye "+label,(side*0.043,-0.099,1.765),(0.012,0.009,0.009),EYE))
        add(tapered_limb("Eyebrow "+label,(side*0.065,-0.102,1.785),(side*0.022,-0.104,1.789),0.008,0.008,HAIR))
    add(tapered_limb("Mouth",( -0.025,-0.105,1.685),(0.025,-0.105,1.685),0.006,0.006,HAIR))
    add(ellipsoid("Cap crown",(0,-0.005,1.875),(0.12,0.115,0.055),DARK))
    add(cube("Cap visor",(0,-0.085,1.86),(0.19,0.12,0.018),BLACK,0.012))
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    officer=bpy.context.object; officer.name="MP_Officer_Proportion_Proxy"
    # Build a deform rig using Blender/Unity-friendly humanoid bone names.
    arm_data=bpy.data.armatures.new("MP_Officer_HumanoidRig")
    arm=bpy.data.objects.new("MP_Officer_HumanoidRig",arm_data)
    bpy.context.collection.objects.link(arm)
    bpy.context.view_layer.objects.active=arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    specs = [
        ("Hips",(0,0,0.90),(0,0,1.08),None),
        ("Spine",(0,0,1.08),(0,0,1.30),"Hips"),
        ("Chest",(0,0,1.30),(0,0,1.52),"Spine"),
        ("Neck",(0,0,1.52),(0,0,1.62),"Chest"),
        ("Head",(0,0,1.62),(0,0,1.84),"Neck"),
    ]
    for side,label in [(-1,"L"),(1,"R")]:
        specs += [
            ("Shoulder."+label,(0,0,1.48),(side*0.265,0,1.48),"Chest"),
            ("UpperArm."+label,(side*0.265,0,1.48),(side*0.34,0,1.18),"Shoulder."+label),
            ("LowerArm."+label,(side*0.34,0,1.18),(side*0.35,-0.02,0.94),"UpperArm."+label),
            ("Hand."+label,(side*0.35,-0.02,0.94),(side*0.35,-0.04,0.84),"LowerArm."+label),
            ("Thumb.01."+label,(side*0.305,-0.04,0.91),(side*0.275,-0.05,0.855),"Hand."+label),
            ("Thumb.02."+label,(side*0.275,-0.05,0.855),(side*0.26,-0.05,0.83),"Thumb.01."+label),
            ("UpperLeg."+label,(side*0.10,0,0.90),(side*0.105,0,0.48),"Hips"),
            ("LowerLeg."+label,(side*0.105,0,0.48),(side*0.105,0,0.15),"UpperLeg."+label),
            ("Foot."+label,(side*0.105,0,0.15),(side*0.105,-0.16,0.07),"LowerLeg."+label),
        ]
    specs += [("Jaw",(0,-0.005,1.70),(0,-0.035,1.64),"Head"),("Eye.L",(-0.045,-0.085,1.755),(-0.045,-0.12,1.755),"Head"),("Eye.R",(0.045,-0.085,1.755),(0.045,-0.12,1.755),"Head")]
    for side,label in [(-1,"L"),(1,"R")]:
        for finger in range(4):
            x=side*(0.322+finger*0.018); z=0.885-abs(1.5-finger)*0.006; parent="Hand."+label
            for segment in range(2):
                name="Finger%d.%02d.%s"%(finger+1,segment+1,label); z1=z-segment*0.032; z2=z-(segment+1)*0.032
                specs.append((name,(x,-0.045,z1),(x,-0.05,z2),parent)); parent=name
    bones={}
    for name,head,tail,parent in specs:
        bone=arm_data.edit_bones.new(name)
        bone.head=head; bone.tail=tail
        if parent: bone.parent=arm_data.edit_bones.get(parent)
        bones[name]=bone
    bpy.ops.object.mode_set(mode='OBJECT')
    # Assign each vertex to the closest bone segment for a stable first-pass skin.
    import mathutils
    groups={name:officer.vertex_groups.new(name=name) for name,_,_,_ in specs}
    for v in officer.data.vertices:
        p=officer.matrix_world @ v.co
        best_name=None; best_dist=1e9
        for name,head,tail,parent in specs:
            a=Vector(head); b=Vector(tail); ab=b-a
            t=max(0.0,min(1.0,(p-a).dot(ab)/(ab.length_squared or 1.0)))
            d=(p-(a+t*ab)).length
            if d<best_dist: best_dist=d; best_name=name
        groups[best_name].add([v.index],1.0,'REPLACE')
    mod=officer.modifiers.new("Humanoid skin","ARMATURE"); mod.object=arm
    officer.parent=arm
    arm.show_in_front=True
    officer["asset_status"]="Rigged anatomical proportion proxy; not final photorealistic character"
    officer["rig_standard"]="Unity Humanoid-compatible naming; verify avatar mapping in Unity"
    return officer

def export_selected(path, objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True)

clear_scene()
build_city()
city_objects=list(bpy.context.scene.objects)
export_selected(os.path.join(OUT,"MetroCity_Blockout.glb"),city_objects)
export_district_chunks()
# Keep city in blend, create and export separate officer proxy.
officer=build_officer_proxy()
export_selected(os.path.join(OUT,"Officer_Proxy.glb"),[officer,officer.parent])
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,"MetroCity_Blockout.blend"))
print("METRO POLICE blockout generated in: "+OUT)
