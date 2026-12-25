# METRO POLICE procedural blockout generator
# Run: blender -b --python generate_metro_blockout.py
# Outputs: Generated/MetroCity_Blockout.blend, MetroCity_Blockout.glb, Officer_Rigged_Proxy.glb
import bpy, math, os, json
from mathutils import Vector

ROOT = os.path.abspath(os.path.dirname(__file__))
OUT = os.path.join(ROOT, "Generated")
os.makedirs(OUT, exist_ok=True)

def clear_scene():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    # Materials are created as module-level shared assets before this
    # function runs. Removing zero-user materials here invalidates those
    # Python references and breaks the first mesh that assigns a material.
    for datablocks in (bpy.data.meshes, bpy.data.curves):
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

def create_micro_surface_image(image_name, base, scale, strength):
    size = 128
    seed = sum(ord(char) for char in image_name)
    import random
    rng = random.Random(seed)
    amplitude = min(0.12, max(0.015, strength * 0.42))
    pixels = []
    for y in range(size):
        for x in range(size):
            grain = (rng.random() - 0.5) * 2.0
            wave = (math.sin((x * 0.73 + y * 0.29) * scale / 90.0) +
                    math.cos((y * 0.61 - x * 0.17) * scale / 110.0)) * 0.5
            factor = max(0.78, min(1.22, 1.0 + grain * amplitude + wave * amplitude * 0.22))
            pixels.extend((base[0] * factor, base[1] * factor, base[2] * factor, 1.0))
    image = bpy.data.images.new(image_name, width=size, height=size, alpha=True)
    image.pixels.foreach_set(pixels)
    image.filepath_raw = os.path.join(OUT, image_name + ".png")
    image.file_format = 'PNG'
    image.save()
    image.pack()
    return image


def add_micro_surface(material, scale, strength, distance):
    """Bake subtle procedural fabric/skin grain into a portable PBR color map."""
    if not material.use_nodes:
        material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    shader = nodes.get("Principled BSDF")
    if shader is None:
        return

    image_name = material.name.replace("|", "_").replace(" ", "_") + "_PBR"
    image = create_micro_surface_image(image_name, tuple(material.diffuse_color[:3]), scale, strength)
    texture = nodes.new("ShaderNodeTexImage")
    texture.name = image_name
    texture.image = image
    texture.interpolation = 'Linear'
    links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = max(
        0.35, min(0.95, shader.inputs["Roughness"].default_value))

for fabric in (DARK, VEST, PATCH, BLACK):
    add_micro_surface(fabric, 185.0, 0.12, 0.012)
add_micro_surface(SKIN, 72.0, 0.035, 0.006)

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

def point_segment_distance(px, py, ax, ay, bx, by):
    dx, dy = bx-ax, by-ay
    denom = dx*dx + dy*dy
    t = 0.0 if denom == 0 else max(0.0, min(1.0, ((px-ax)*dx+(py-ay)*dy)/denom))
    return math.hypot(px-(ax+t*dx), py-(ay+t*dy))

def path_distance(px, py, points):
    return min(point_segment_distance(px,py,*a,*b) for a,b in zip(points,points[1:]))

def road_curve(name, points, width, material, z=0.02):
    curve = bpy.data.curves.new(name, type='CURVE')
    curve.dimensions = '3D'
    curve.resolution_u = 16
    curve.bevel_depth = width * 0.5
    curve.bevel_resolution = 3
    spline = curve.splines.new('POLY')
    spline.points.add(len(points)-1)
    for p, (x,y) in zip(spline.points, points):
        p.co = (x,y,z,1)
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)
    return obj

def road_surface(name, points, width, material, z=0.02, thickness=0.18):
    # Flat ribbon mesh with a shallow underside; unlike a bevelled curve this
    # produces a drivable road deck with a predictable top surface.
    left=offset_polyline(points,width*0.5)
    right=offset_polyline(points,-width*0.5)
    count=len(points)
    verts=[]
    for x,y in left: verts.append((x,y,z))
    for x,y in right: verts.append((x,y,z))
    for x,y in left: verts.append((x,y,z-thickness))
    for x,y in right: verts.append((x,y,z-thickness))
    faces=[]
    for i in range(count-1):
        faces.append((i,i+1,count+i+1,count+i))
        faces.append((2*count+i,3*count+i,3*count+i+1,2*count+i+1))
        faces.append((i,count+i,3*count+i,2*count+i))
        faces.append((i+1,2*count+i+1,3*count+i+1,count+i+1))
    faces.extend([(0,count,3*count,2*count),(count-1,2*count-1,4*count-1,3*count-1)])
    mesh=bpy.data.meshes.new(name+" Mesh")
    mesh.from_pydata(verts,[],faces); mesh.materials.append(material); mesh.update()
    obj=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(obj)
    return obj

def offset_polyline(points, offset):
    result=[]
    for i,(x,y) in enumerate(points):
        if i==0:
            dx,dy=points[1][0]-x,points[1][1]-y
        elif i==len(points)-1:
            dx,dy=x-points[i-1][0],y-points[i-1][1]
        else:
            d0=(x-points[i-1][0],y-points[i-1][1])
            d1=(points[i+1][0]-x,points[i+1][1]-y)
            l0=math.hypot(*d0) or 1; l1=math.hypot(*d1) or 1
            n0=(-d0[1]/l0,d0[0]/l0); n1=(-d1[1]/l1,d1[0]/l1)
            nx,ny=n0[0]+n1[0],n0[1]+n1[1]
            nl=math.hypot(nx,ny) or 1
            scale=min(abs(offset)*2,abs(offset)/max(0.25,abs((nx/nl)*n0[0]+(ny/nl)*n0[1])))
            result.append((x+(nx/nl)*scale*(1 if offset>=0 else -1),y+(ny/nl)*scale*(1 if offset>=0 else -1)))
            continue
        length=math.hypot(dx,dy) or 1
        nx,ny=-dy/length,dx/length
        result.append((x+nx*offset,y+ny*offset))
    return result

def add_road_markings(name, points, width, one_way=False):
    # Two-way roads get a double-yellow centreline; one-way roads use a
    # dashed white lane divider when wide enough.
    if width >= 12 and not one_way:
        for offset in (-0.16,0.16):
            road_curve("Double yellow | "+name,offset_polyline(points,offset),0.12,YELLOW,0.105)
    elif one_way and width >= 10:
        road_curve("One-way lane divider | "+name,points,0.10,WHITE,0.105)
    edge_offset=max(2.8,width*0.5-0.55)
    for offset in (-edge_offset,edge_offset):
        road_curve("Road edge | "+name,offset_polyline(points,offset),0.10,WHITE,0.105)
    if width >= 16:
        for offset in (-width*0.25,width*0.25):
            lane=offset_polyline(points,offset)
            for (ax,ay),(bx,by) in zip(lane,lane[1:]):
                length=math.hypot(bx-ax,by-ay)
                count=max(1,int(length/10))
                for i in range(0,count,2):
                    t0=i/count; t1=min(1,(i+1)/count)
                    road_curve("Dashed white lane | "+name,
                        [(ax+(bx-ax)*t0,ay+(by-ay)*t0),(ax+(bx-ax)*t1,ay+(by-ay)*t1)],
                        0.10,WHITE,0.108)

def segment_intersection(a, b, c, d):
    ax,ay=a; bx,by=b; cx,cy=c; dx,dy=d
    rx,ry=bx-ax,by-ay; sx,sy=dx-cx,dy-cy
    denom=rx*sy-ry*sx
    if abs(denom)<1e-8: return None
    qx,qy=cx-ax,cy-ay
    t=(qx*sy-qy*sx)/denom
    u=(qx*ry-qy*rx)/denom
    if -1e-6<=t<=1+1e-6 and -1e-6<=u<=1+1e-6:
        return max(0.0,min(1.0,t)),max(0.0,min(1.0,u)),(ax+t*rx,ay+t*ry)
    return None

def build_road_network_data(roads, output_path):
    # Split road centre-lines at geometric intersections and add intermediate
    # points so the runtime graph follows curves instead of straight chords.
    segments=[]
    for road_index,road in enumerate(roads):
        name,points,width=road[:3]
        one_way=bool(road[3]) if len(road)>3 else False
        for i,(a,b) in enumerate(zip(points,points[1:])):
            segments.append({"road":road_index,"segment":i,"a":a,"b":b,
                             "one_way":one_way,"width":width,"cuts":[(0.0,a),(1.0,b)]})
    for i in range(len(segments)):
        for j in range(i+1,len(segments)):
            if segments[i]["road"]==segments[j]["road"]: continue
            hit=segment_intersection(segments[i]["a"],segments[i]["b"],segments[j]["a"],segments[j]["b"])
            if hit:
                t,u,p=hit
                segments[i]["cuts"].append((t,p))
                segments[j]["cuts"].append((u,p))
    nodes={}
    adjacency={}
    def node_id(p):
        key=(round(p[0],2),round(p[1],2))
        if key not in nodes:
            nodes[key]=len(nodes); adjacency[nodes[key]]={}
        return nodes[key]
    for seg in segments:
        cuts=sorted(seg["cuts"],key=lambda item:item[0])
        expanded=[]
        for (ta,pa),(tb,pb) in zip(cuts,cuts[1:]):
            length=math.hypot(pb[0]-pa[0],pb[1]-pa[1])
            count=max(1,int(math.ceil(length/24.0)))
            for step in range(count):
                t=step/count
                expanded.append((pa[0]+(pb[0]-pa[0])*t,pa[1]+(pb[1]-pa[1])*t))
        expanded.append(cuts[-1][1])
        ids=[node_id(p) for p in expanded]
        for a,b in zip(ids,ids[1:]):
            if a!=b:
                width=seg["width"]
                lane_count = 2 if width >= 16.0 or (seg["one_way"] and width >= 10.0) else 1
                adjacency[a][b]=(width,lane_count,seg["one_way"])
                if not seg["one_way"]: adjacency[b][a]=(width,lane_count,False)
    ordered=sorted(nodes.items(),key=lambda item:item[1])
    road_nodes=[]
    for p,index in ordered:
        links=sorted(adjacency[index].keys())
        road_nodes.append({
            "x":p[0],"z":p[1],"connections":links,
            "connectionRoadWidths":[adjacency[index][link][0] for link in links],
            "connectionLaneCounts":[adjacency[index][link][1] for link in links],
            "connectionOneWay":[adjacency[index][link][2] for link in links]
        })
    payload={"nodes":road_nodes,"turnRestrictions":[]}
    with open(output_path,"w",encoding="utf-8") as handle:
        json.dump(payload,handle,separators=(",",":"))
    print("Exported road network: %d nodes" % len(payload["nodes"]))

def build_city():
    # Mixed American-city street plan: downtown grid is intentionally absent
    # from this first environment pass; arterials, curving neighborhoods,
    # cul-de-sacs and a diagonal express corridor define the test city.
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

    # Roads are authored as curved centerlines, not repeated orthogonal rows.
    roads = [
        ("Arterial | north sweep",[(-480,-165),(-350,-150),(-230,-118),(-95,-105),(45,-125),(185,-112),(330,-65),(480,-42)],18),
        ("Arterial | south sweep",[(-480,-335),(-350,-300),(-225,-285),(-90,-305),(55,-325),(205,-300),(350,-250),(480,-235)],16),
        ("Arterial | central curve",[(-300,-390),(-275,-280),(-235,-170),(-195,-55),(-150,65),(-95,185),(-35,285),(15,390)],17),
        ("Residential connector east",[(70,-390),(105,-315),(135,-245),(175,-185),(205,-120),(230,-45),(270,25),(330,75),(405,105),(480,118)],12),
        ("Residential connector west",[(-480,105),(-400,85),(-335,45),(-290,-10),(-270,-75),(-290,-145),(-350,-205),(-420,-240),(-480,-250)],12),
        ("Express corridor",[(-480,350),(-350,290),(-220,225),(-80,160),(60,90),(200,15),(340,-65),(480,-145)],24),
        ("North neighborhood loop",[(-410,210),(-375,275),(-310,315),(-235,300),(-195,245),(-215,185),(-285,160),(-360,170),(-410,210)],10),
        ("Central neighborhood loop",[(-80,-35),(-35,25),(35,45),(105,20),(130,-35),(100,-90),(25,-110),(-45,-90),(-80,-35)],9),
        ("East neighborhood loop",[(250,165),(300,215),(375,225),(430,190),(435,130),(390,90),(320,105),(270,130),(250,165)],10),
        ("South cul-de-sac",[(-130,-365),(-65,-350),(5,-355),(65,-380)],9),
        ("East cul-de-sac",[(350,315),(390,300),(425,270),(445,235)],8),
        ("One-way civic access", [(-455,-70),(-405,-62),(-355,-52),(-315,-28)], 8, True),
    ]
    for road in roads:
        name, points, width = road[:3]
        road_surface(name, points, width, ASPHALT, 0.025)
        add_road_markings(name, points, width, bool(road[3]) if len(road)>3 else False)

    road_paths=[r[1] for r in roads]
    build_road_network_data(roads, os.path.join(OUT, "RoadNetwork.json"))
    # Buildings occupy irregular parcels away from the curved road corridors.
    import random
    rng=random.Random(7319)
    parcel_index=0
    attempts=0
    while parcel_index < 92 and attempts < 1800:
        attempts+=1
        x=rng.uniform(-455,455); y=rng.uniform(-365,365)
        if min(path_distance(x,y,p) for p in road_paths) < 25:
            continue
        w=rng.uniform(18,38); d=rng.uniform(16,32)
        floors=rng.randint(1,8); h=floors*rng.uniform(3.0,3.5)
        rotation=rng.uniform(-0.35,0.35)
        base=cube("Building mass %03d"%parcel_index,(x,y,h/2),(w,d,h),WALLS[parcel_index%len(WALLS)],0.35)
        base.rotation_euler[2]=rotation
        base["district_cell"]="irregular"
        # Exterior-only facade glazing is batched into one mesh per building;
        # no rooms, furniture, interior walls or walkable interiors are created.
        window_verts=[]
        window_faces=[]
        floor_height=h/floors
        def add_window_quad(points, reverse=False):
            start=len(window_verts)
            window_verts.extend((px,py,pz-h*0.5) for px,py,pz in points)
            face=(start,start+1,start+2,start+3)
            window_faces.append(tuple(reversed(face)) if reverse else face)
        for floor in range(floors):
            z=(floor+0.55)*floor_height
            window_height=min(1.35,floor_height*0.58)
            for wx in (-w*0.28,0,w*0.28):
                window_width=max(1.2,w*0.12)
                x0,x1=wx-window_width*0.5,wx+window_width*0.5
                z0,z1=z-window_height*0.5,z+window_height*0.5
                for side_y in (-d*0.5-0.025,d*0.5+0.025):
                    add_window_quad(((x0,side_y,z0),(x1,side_y,z0),
                                     (x1,side_y,z1),(x0,side_y,z1)), side_y > 0)
            for wy in (-d*0.28,0,d*0.28):
                window_depth=max(1.2,d*0.12)
                y0,y1=wy-window_depth*0.5,wy+window_depth*0.5
                z0,z1=z-window_height*0.5,z+window_height*0.5
                for side_x in (-w*0.5-0.025,w*0.5+0.025):
                    add_window_quad(((side_x,y0,z0),(side_x,y1,z0),
                                     (side_x,y1,z1),(side_x,y0,z1)), side_x < 0)
        if window_faces:
            window_mesh=bpy.data.meshes.new("Facade glazing mesh %03d"%parcel_index)
            window_mesh.from_pydata(window_verts,[],window_faces)
            window_mesh.materials.append(GLASS)
            window_mesh.update()
            glazing=bpy.data.objects.new("Facade glazing %03d"%parcel_index,window_mesh)
            bpy.context.collection.objects.link(glazing)
            glazing.location=(x,y,h*0.5)
            glazing.rotation_euler[2]=rotation
        # A simple roof cap gives the building a finished silhouette without an interior.
        roof=cube("Building roof cap",(x,y,h+0.12),(w+0.45,d+0.45,0.24),WALLS[parcel_index%len(WALLS)])
        roof.rotation_euler[2]=rotation
        parcel_index+=1

    # Sidewalk-like pedestrian strips and street furniture are sampled along
    # selected local streets; the express corridor remains grade-separated-ready.
    for road in roads:
        name, points, width = road[:3]
        if width > 12:
            continue
        for (ax,ay),(bx,by) in zip(points,points[1:]):
            dx,dy=bx-ax,by-ay
            length=math.hypot(dx,dy) or 1
            nx,ny=-dy/length,dx/length
            for side in (-1,1):
                road_surface("Sidewalk | "+name,[(ax+nx*(width/2+2.2)*side,ay+ny*(width/2+2.2)*side),(bx+nx*(width/2+2.2)*side,by+ny*(width/2+2.2)*side)],3.2,CONCRETE,0.17,0.16)
        for i in range(1,len(points)-1):
            x,y=points[i]
            cyl("Streetlight pole",(x+width/2+4,y,3.0),0.10,5.8,BLACK,8)
            cube("Streetlight head",(x+width/2+4,y,5.9),(0.9,0.3,0.16),WHITE)

    # Parks and trees fill selected open pockets without imposing a street grid.
    for px,py in [(-365,5),(-5,245),(365,-165),(120,285)]:
        cube("Neighborhood park",(px,py,0.03),(48,38,0.12),GREEN,0.4)
        for i in range(7):
            tx=px+rng.uniform(-19,19); ty=py+rng.uniform(-14,14)
            cyl("Tree trunk",(tx,ty,1.1),0.22,2.2,TRUNK,10)
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1.5,location=(tx,ty,2.9))
            tree=bpy.context.object; tree.name="Park tree crown"
            tree.scale=(1,1,1.15); tree.data.materials.append(GREEN)

    # Police parking apron near the west-central arterial.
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
    # Boundary-only contact is not an intersection. This keeps adjacent
    # district ground tiles and objects that merely touch a seam from being
    # exported twice into both chunks.
    epsilon = 0.001
    return (ox1 > min_x + epsilon and ox0 < max_x - epsilon and
            oy1 > min_y + epsilon and oy0 < max_y - epsilon)

def export_fbx(path, objects, include_armature=False):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    object_types = {'MESH', 'OTHER'}
    if include_armature:
        object_types.add('ARMATURE')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types=object_types,
        apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
        add_leaf_bones=False, use_armature_deform_only=False,
        mesh_smooth_type='FACE', use_mesh_modifiers=True,
        path_mode='COPY', embed_textures=True)

def create_merged_static_export_object(objects, name):
    """Copy static world geometry into one world-space mesh for fast chunk export."""
    collection = bpy.data.collections.new(name + "_ExportTemp")
    bpy.context.scene.collection.children.link(collection)
    copies = []
    for original in objects:
        if original.type not in {'MESH', 'CURVE'} or original.hide_render:
            continue
        duplicate = original.copy()
        if original.data is not None:
            duplicate.data = original.data.copy()
        collection.objects.link(duplicate)
        duplicate.matrix_world = original.matrix_world.copy()
        bpy.ops.object.select_all(action='DESELECT')
        duplicate.select_set(True)
        bpy.context.view_layer.objects.active = duplicate
        if duplicate.type == 'CURVE':
            bpy.ops.object.convert(target='MESH')
            duplicate = bpy.context.view_layer.objects.active
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        for modifier in list(duplicate.modifiers):
            bpy.ops.object.modifier_apply(modifier=modifier.name)
        copies.append(duplicate)

    if not copies:
        bpy.data.collections.remove(collection)
        return None, None

    bpy.ops.object.select_all(action='DESELECT')
    for duplicate in copies:
        duplicate.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.join()
    merged = bpy.context.view_layer.objects.active
    merged.name = name
    return merged, collection


def export_merged_static_formats(objects, name, glb_path, fbx_path):
    # Build the expensive merged mesh once, then reuse it for both exporters.
    merged, collection = create_merged_static_export_object(objects, name)
    if merged is None:
        raise RuntimeError("No static geometry to export for " + name)
    try:
        bpy.ops.object.select_all(action='DESELECT')
        merged.select_set(True)
        bpy.context.view_layer.objects.active = merged
        bpy.ops.export_scene.gltf(filepath=glb_path, export_format='GLB', use_selection=True,
                                  export_draco_mesh_compression_enable=False)
        bpy.ops.object.select_all(action='DESELECT')
        merged.select_set(True)
        bpy.context.view_layer.objects.active = merged
        export_fbx(fbx_path, [merged])
    finally:
        if merged.name in bpy.data.objects:
            bpy.data.objects.remove(merged, do_unlink=True)
        if collection.name in bpy.data.collections:
            bpy.data.collections.remove(collection)


def export_district_chunks():
    # Merge each sector's static geometry once; this keeps the nine FBX/GLB
    # exports compact while preserving world-space alignment and materials.
    chunk_dir = os.path.join(OUT, 'Districts')
    os.makedirs(chunk_dir, exist_ok=True)
    scene_objects = list(bpy.context.scene.objects)
    for ix in range(3):
        for iy in range(3):
            cx = (ix - 1) * 320
            cy = (iy - 1) * 260
            bounds = (cx - 160, cx + 160, cy - 130, cy + 130)
            selected = [o for o in scene_objects if object_intersects_district(o, *bounds)]
            name = 'District_%d_%d' % (ix, iy)
            glb_path = os.path.join(chunk_dir, name + '.glb')
            fbx_path = os.path.join(chunk_dir, name + '.fbx')
            export_merged_static_formats(selected, name, glb_path, fbx_path)
            print('Exported %s (%d source objects)' % (name, len(selected)))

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
    # Distance-based skinning with a conservative parent/child blend.
    # Most proxy parts remain rigid; only vertices close to a connected joint
    # receive two-bone weights. This avoids unrelated nearby limbs stealing
    # weights while softening the elbow, shoulder, wrist, hip and knee seams.
    groups={name:officer.vertex_groups.new(name=name) for name,_,_,_ in specs}
    parent_of={name:parent for name,_,_,parent in specs}
    def segment_distance(point, head, tail):
        a=Vector(head); b=Vector(tail); ab=b-a
        t=max(0.0,min(1.0,(point-a).dot(ab)/(ab.length_squared or 1.0)))
        return (point-(a+t*ab)).length
    for v in officer.data.vertices:
        point=officer.matrix_world @ v.co
        ranked=sorted(
            ((segment_distance(point,head,tail),name)
             for name,head,tail,parent in specs),
            key=lambda item:item[0])
        best_dist,best_name=ranked[0]
        second_dist,second_name=ranked[1]
        weights=[(best_name,1.0)]
        connected=(parent_of.get(best_name)==second_name or
                   parent_of.get(second_name)==best_name)
        # Blend only in a narrow joint envelope and only across a direct
        # hierarchy link. Keep distant accessory geometry rigidly attached.
        if connected and best_dist < 0.13 and second_dist < best_dist+0.035:
            inv_best=1.0/max(best_dist*best_dist,0.0004)
            inv_second=1.0/max(second_dist*second_dist,0.0004)
            total=inv_best+inv_second
            second_weight=max(0.0,min(0.35,inv_second/total))
            weights=[(best_name,1.0-second_weight),(second_name,second_weight)]
        for group_name,weight in weights:
            groups[group_name].add([v.index],weight,'REPLACE')
    # Fail generation early if the exported proxy has missing, excessive or
    # non-normalized skin influences. Unity import should never receive a
    # partially weighted vertex from this procedural source.
    for vertex in officer.data.vertices:
        influences=[entry.weight for entry in vertex.groups]
        if not influences:
            raise RuntimeError("Officer skinning: vertex %d has no bone weights" % vertex.index)
        if len(influences)>2:
            raise RuntimeError("Officer skinning: vertex %d has more than two influences" % vertex.index)
        total=sum(influences)
        if not math.isfinite(total) or abs(total-1.0)>0.001:
            raise RuntimeError("Officer skinning: vertex %d weights sum to %.6f" % (vertex.index,total))
    mod=officer.modifiers.new("Humanoid skin","ARMATURE"); mod.object=arm
    officer.parent=arm
    arm.show_in_front=True
    officer["asset_status"]="Rigged anatomical proportion proxy; not final photorealistic character"
    officer["rig_standard"]="Unity Humanoid-compatible naming; verify avatar mapping in Unity"
    return officer


def build_civilian_proxy(source_armature):
    # Neutral-clothing civilian using the officer Humanoid bone layout.
    parts=[]
    shirt=mat("Civilian | muted blue shirt",(0.12,0.19,0.25),0.88)
    pants=mat("Civilian | charcoal trousers",(0.10,0.11,0.12),0.9)
    skin=mat("Civilian | skin proxy",(0.58,0.39,0.29),0.9)
    shoes=mat("Civilian | shoes",(0.035,0.035,0.04),0.9)
    add_micro_surface(shirt, 165.0, 0.10, 0.010)
    add_micro_surface(pants, 190.0, 0.11, 0.010)
    add_micro_surface(shoes, 125.0, 0.08, 0.008)
    add_micro_surface(skin, 72.0, 0.035, 0.006)
    def add(obj): parts.append(obj)
    add(ellipsoid("Civilian pelvis",(0,0,0.94),(0.18,0.13,0.16),pants))
    add(ellipsoid("Civilian torso",(0,0,1.31),(0.235,0.135,0.29),shirt))
    add(ellipsoid("Civilian neck",(0,0,1.59),(0.07,0.07,0.10),skin))
    add(ellipsoid("Civilian head",(0,-0.005,1.73),(0.105,0.105,0.135),skin))
    add(ellipsoid("Civilian hair",(0,0.035,1.79),(0.10,0.09,0.075),HAIR))
    for side,label in [(-1,"L"),(1,"R")]:
        add(ellipsoid("Civilian shoulder "+label,(side*0.25,0,1.48),(0.09,0.11,0.11),shirt))
        add(tapered_limb("Civilian upper arm "+label,(side*0.27,0,1.45),(side*0.34,0,1.18),0.075,0.06,shirt))
        add(ellipsoid("Civilian elbow "+label,(side*0.34,0,1.18),(0.06,0.06,0.06),skin))
        add(tapered_limb("Civilian forearm "+label,(side*0.34,0,1.17),(side*0.35,-0.02,0.94),0.058,0.042,skin))
        add(ellipsoid("Civilian hand "+label,(side*0.35,-0.035,0.90),(0.045,0.035,0.065),skin))
        add(ellipsoid("Civilian thigh "+label,(side*0.105,0,0.72),(0.095,0.105,0.24),pants))
        add(ellipsoid("Civilian knee "+label,(side*0.105,0,0.48),(0.07,0.08,0.08),pants))
        add(tapered_limb("Civilian lower leg "+label,(side*0.105,0,0.46),(side*0.105,0,0.15),0.068,0.05,pants))
        add(ellipsoid("Civilian shoe "+label,(side*0.105,-0.055,0.085),(0.07,0.14,0.06),shoes))
    bpy.ops.object.select_all(action='DESELECT')
    for part in parts: part.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    civilian=bpy.context.object
    civilian.name="MP_Civilian_Proportion_Proxy"
    arm_data=source_armature.data.copy()
    arm_data.name="MP_Civilian_HumanoidRig"
    # Keep the armature object name identical so generated animation binding paths match.
    arm=bpy.data.objects.new("MP_Officer_HumanoidRig",arm_data)
    bpy.context.collection.objects.link(arm)
    deform_bones=[bone for bone in arm_data.bones if bone.use_deform]
    groups={bone.name:civilian.vertex_groups.new(name=bone.name) for bone in deform_bones}
    segments=[]
    parent_of={}
    for bone in deform_bones:
        segments.append((bone.name,Vector(bone.head_local),Vector(bone.tail_local)))
        parent_of[bone.name]=bone.parent.name if bone.parent else None
    if len(segments)<30:
        raise RuntimeError("Civilian rig does not contain the complete shared Humanoid skeleton")

    def distance_to_bone(point, head, tail):
        delta=tail-head
        t=max(0.0,min(1.0,(point-head).dot(delta)/(delta.length_squared or 1.0)))
        return (point-(head+t*delta)).length

    for vertex in civilian.data.vertices:
        point=civilian.matrix_world @ vertex.co
        ranked=sorted(
            ((distance_to_bone(point,head,tail),name) for name,head,tail in segments),
            key=lambda item:item[0])
        best_distance,best_name=ranked[0]
        second_distance,second_name=ranked[1]
        weights=[(best_name,1.0)]
        connected=(parent_of.get(best_name)==second_name or
                   parent_of.get(second_name)==best_name)
        if connected and best_distance<0.13 and second_distance<best_distance+0.035:
            inv_best=1.0/max(best_distance*best_distance,0.0004)
            inv_second=1.0/max(second_distance*second_distance,0.0004)
            second_weight=max(0.0,min(0.35,inv_second/(inv_best+inv_second)))
            weights=[(best_name,1.0-second_weight),(second_name,second_weight)]
        for group_name,weight in weights:
            groups[group_name].add([vertex.index],weight,'REPLACE')

    for vertex in civilian.data.vertices:
        influences=[entry.weight for entry in vertex.groups]
        if not influences or len(influences)>2:
            raise RuntimeError("Civilian skinning: invalid influence count on vertex %d" % vertex.index)
        total=sum(influences)
        if not math.isfinite(total) or abs(total-1.0)>0.001:
            raise RuntimeError("Civilian skinning: vertex %d weights sum to %.6f" % (vertex.index,total))
    modifier=civilian.modifiers.new("Shared Humanoid skin","ARMATURE")
    modifier.object=arm
    civilian.parent=arm
    civilian["asset_status"]="Neutral-clothing civilian proportion proxy; not final character art"
    civilian["rig_standard"]="Shares officer Humanoid bone names and hierarchy"
    return civilian,arm


def duplicate_character_variant(source_mesh, source_armature, asset_name, palette, shape):
    """Duplicate a skinned civilian with an independent rig and outfit palette."""
    arm = source_armature.copy()
    arm.data = source_armature.data.copy()
    arm.name = "MP_Officer_HumanoidRig"
    arm.data.name = asset_name + "_HumanoidRig"
    bpy.context.collection.objects.link(arm)
    arm.matrix_world = source_armature.matrix_world.copy()

    mesh = source_mesh.copy()
    mesh.data = source_mesh.data.copy()
    mesh.name = "MP_" + asset_name + "_SkinnedMesh"
    bpy.context.collection.objects.link(mesh)
    mesh.matrix_world = source_mesh.matrix_world.copy()
    mesh.parent = arm
    width_scale, height_scale, head_scale = shape
    for vertex in mesh.data.vertices:
        vertex.co.z *= height_scale
        if vertex.co.z > 1.58:
            vertex.co.x *= head_scale
            vertex.co.y *= head_scale
        elif 1.05 < vertex.co.z < 1.58:
            vertex.co.x *= width_scale
    mesh.data.update()
    for modifier in mesh.modifiers:
        if modifier.type == 'ARMATURE':
            modifier.object = arm

    for slot in mesh.material_slots:
        source_name = slot.material.name if slot.material else ""
        if source_name in palette:
            variant = slot.material.copy()
            variant.name = asset_name + " | " + source_name.split("|")[-1].strip()
            color = palette[source_name]
            variant.diffuse_color = (*color, 1.0)
            shader = variant.node_tree.nodes.get("Principled BSDF") if variant.use_nodes else None
            if shader:
                shader.inputs["Base Color"].default_value = (*color, 1.0)
                shader.inputs["Roughness"].default_value = 0.78
            texture_nodes = [node for node in variant.node_tree.nodes if node.type == 'TEX_IMAGE']
            if texture_nodes:
                image_name = (asset_name + "_" + source_name.split("|")[-1].strip()).replace(" ", "_")
                texture_nodes[0].image = create_micro_surface_image(image_name, color, 165.0, 0.10)
            slot.material = variant

    mesh["asset_status"] = "Rigged civilian outfit variant; shared Humanoid hierarchy; prototype art"
    mesh["variant"] = asset_name
    return mesh, arm


def export_selected(path, objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True,
                              export_draco_mesh_compression_enable=False)

clear_scene()
build_city()
city_objects=list(bpy.context.scene.objects)
export_merged_static_formats(city_objects, "MetroCity_Blockout",
    os.path.join(OUT,"MetroCity_Blockout.glb"),
    os.path.join(OUT,"MetroCity_Blockout.fbx"))
export_district_chunks()
# Keep city in blend, create and export separate officer proxy.
officer=build_officer_proxy()
export_selected(os.path.join(OUT,"Officer_Proxy.glb"),[officer,officer.parent])
export_fbx(os.path.join(OUT,"Officer_Proxy.fbx"),[officer,officer.parent],include_armature=True)
civilian,civilian_armature=build_civilian_proxy(officer.parent)
export_selected(os.path.join(OUT,"Civilian_Proxy.glb"),[civilian,civilian_armature])
export_fbx(os.path.join(OUT,"Civilian_Proxy.fbx"),[civilian,civilian_armature],include_armature=True)

# Outfit variants use independent skinned meshes/rigs and distinct PBR colors.
variant_palettes = {
    "Civilian_Alt_Proxy": {
        "shape": (1.035, 0.985, 1.04),
        "Civilian | muted blue shirt": (0.34,0.22,0.17),
        "Civilian | charcoal trousers": (0.18,0.20,0.22),
        "Civilian | shoes": (0.045,0.04,0.035),
    },
    "Driver_Proxy": {
        "shape": (0.98, 1.02, 0.96),
        "Civilian | muted blue shirt": (0.12,0.20,0.16),
        "Civilian | charcoal trousers": (0.10,0.12,0.11),
        "Civilian | shoes": (0.025,0.03,0.025),
    },
    "Suspect_Proxy": {
        "shape": (1.055, 1.0, 0.97),
        "Civilian | muted blue shirt": (0.30,0.075,0.055),
        "Civilian | charcoal trousers": (0.075,0.10,0.19),
        "Civilian | shoes": (0.025,0.025,0.03),
    },
}
for variant_name, palette in variant_palettes.items():
    shape = palette.pop("shape")
    variant_mesh, variant_arm = duplicate_character_variant(
        civilian, civilian_armature, variant_name, palette, shape)
    export_selected(os.path.join(OUT, variant_name + ".glb"), [variant_mesh, variant_arm])
    export_fbx(os.path.join(OUT, variant_name + ".fbx"), [variant_mesh, variant_arm], include_armature=True)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,"MetroCity_Blockout.blend"))
print("METRO POLICE blockout generated in: "+OUT)
