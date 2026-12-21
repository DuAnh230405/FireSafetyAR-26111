"""Stylised virtual hand with two poses, built from metaballs.

HandFlat: open hand, fingers along +Z, back of the hand towards +Y (the door), palm towards -Y (the room).
          Origin = the back of the palm, the point that touches the door.
HandGrip: fist closed over a horizontal bar along X through the origin (a door lever), back of the hand up,
          forearm towards -Y (the room). Origin = the bar's axis.
"""
import bpy, math, os, sys
from mathutils import Vector, Quaternion

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "/home/claude/ext/out"
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

def mat(name, color, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Roughness"].default_value = rough
    return m

SKIN = mat("Skin", (0.72, 0.42, 0.30), 0.55)
SLEEVE = mat("Sleeve", (0.05, 0.08, 0.18), 0.85)

root = bpy.data.objects.new("VirtualHand", None)
scene.collection.objects.link(root)

def select_only(objs, active):
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active

def chain(points, radii):
    """A rounded tube through the points (skin modifier), radius per point."""
    me = bpy.data.meshes.new("chain")
    me.from_pydata([tuple(p) for p in points], [(i, i + 1) for i in range(len(points) - 1)], [])
    ob = bpy.data.objects.new("chain", me)
    scene.collection.objects.link(ob)
    ob.modifiers.new("Skin", "SKIN")
    for v, r in zip(me.skin_vertices[0].data, radii):
        v.radius = (r, r)
    me.skin_vertices[0].data[0].use_root = True
    sub = ob.modifiers.new("Sub", "SUBSURF")
    sub.levels = 2
    select_only([ob], ob)
    bpy.ops.object.modifier_apply(modifier="Skin")
    bpy.ops.object.modifier_apply(modifier="Sub")
    return ob

def blob(center, scale):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=1.0, location=center)
    ob = bpy.context.active_object
    ob.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return ob

def fuse(name, parts, origin, cuff_from, cuff_to):
    select_only(parts, parts[0])
    bpy.ops.object.join()
    hand = bpy.context.active_object
    hand.name = name
    r = hand.modifiers.new("Remesh", "REMESH")
    r.mode = "VOXEL"
    r.voxel_size = 0.0016
    bpy.ops.object.modifier_apply(modifier="Remesh")
    sm = hand.modifiers.new("Smooth", "SMOOTH")
    sm.factor = 0.8
    sm.iterations = 6
    bpy.ops.object.modifier_apply(modifier="Smooth")
    d = hand.modifiers.new("Decimate", "DECIMATE")
    d.ratio = 0.12
    bpy.ops.object.modifier_apply(modifier="Decimate")
    hand.data.materials.clear()
    hand.data.materials.append(SKIN)
    bpy.ops.object.shade_smooth()
    a, b = Vector(cuff_from), Vector(cuff_to)
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.031, depth=(b - a).length, location=(a + b) / 2)
    cuff = bpy.context.active_object
    cuff.rotation_mode = "QUATERNION"
    cuff.rotation_quaternion = Vector((0, 0, 1)).rotation_difference((b - a).normalized())
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    cuff.data.materials.append(SLEEVE)
    bev = cuff.modifiers.new("Bevel", "BEVEL"); bev.width = 0.004; bev.segments = 3
    bpy.ops.object.modifier_apply(modifier="Bevel")
    select_only([hand, cuff], hand)
    bpy.ops.object.join()
    bpy.ops.object.shade_smooth_by_angle(angle=0.8)
    scene.cursor.location = origin
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    hand.parent = root
    return hand

# ------------------------------------------------------------------ flat hand (fingers +Z, back of hand +Y)
parts = [blob((0, 0, 0.008), (0.043, 0.014, 0.05))]
for x, length, r in ((-0.029, 0.070, 0.0085), (-0.010, 0.080, 0.009), (0.010, 0.076, 0.009), (0.028, 0.060, 0.008)):
    p = [Vector((x, 0, 0.035)), Vector((x * 1.04, -0.001, 0.035 + length * 0.45)), Vector((x * 1.08, -0.002, 0.035 + length * 0.75)), Vector((x * 1.1, -0.003, 0.035 + length))]
    parts.append(chain(p, (r * 1.05, r, r * 0.95, r * 0.85)))
parts.append(chain([Vector((0.030, -0.004, -0.018)), Vector((0.052, -0.012, 0.006)), Vector((0.066, -0.016, 0.030)), Vector((0.074, -0.018, 0.048))], (0.013, 0.011, 0.0095, 0.0085)))
parts.append(chain([Vector((0, 0.001, -0.03)), Vector((0, 0.002, -0.10))], (0.024, 0.026)))
flat = fuse("HandFlat", parts, (0, 0.0145, 0.008), (0, 0.002, -0.085), (0, 0.002, -0.125))

# ------------------------------------------------------------------ grip around a bar along X (back of hand up, forearm -Y)
parts = [blob((0, -0.016, 0.027), (0.043, 0.045, 0.014))]
for x, r in ((-0.029, 0.0085), (-0.010, 0.009), (0.010, 0.009), (0.028, 0.008)):
    p = [Vector((x, 0.018, 0.026)), Vector((x, 0.031, 0.003)), Vector((x, 0.018, -0.020)), Vector((x, -0.006, -0.023))]
    parts.append(chain(p, (r * 1.05, r, r * 0.95, r * 0.85)))
parts.append(chain([Vector((0.036, -0.034, 0.018)), Vector((0.047, -0.030, -0.006)), Vector((0.034, -0.016, -0.022))], (0.012, 0.0105, 0.009)))
parts.append(chain([Vector((0, -0.045, 0.024)), Vector((0, -0.112, 0.002))], (0.023, 0.025)))
grip = fuse("HandGrip", parts, (0, 0, 0), (0, -0.100, 0.006), (0, -0.128, -0.003))

for o in bpy.context.selected_objects:
    o.select_set(False)
for o in [root] + list(root.children):
    o.select_set(True)
bpy.ops.export_scene.gltf(filepath=f"{OUT}/VirtualHand.glb", export_format="GLB", use_selection=True, export_apply=True, export_yup=True)
print("exported", len(flat.data.vertices), len(grip.data.vertices))

# ------------------------------------------------------------------ preview
scene.render.engine = "CYCLES"
scene.cycles.samples = int(os.environ.get("SAMPLES", "32"))
scene.cycles.use_denoising = True
scene.render.resolution_x, scene.render.resolution_y = 800, 600
scene.view_settings.view_transform = "AgX"
scene.view_settings.exposure = -0.6
world = bpy.data.worlds.new("W"); scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.7, 0.72, 0.75, 1)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.6
flat.location = (-0.12, 0.0145, 0.008)
grip.location = (0.12, 0, 0)
bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.011, depth=0.16, location=(0.12, 0, 0), rotation=(0, math.pi / 2, 0))
bpy.context.active_object.data.materials.append(mat("Bar", (0.6, 0.6, 0.62), 0.3))
ld = bpy.data.lights.new("K", "AREA"); ld.energy = 40; ld.size = 0.6
lo = bpy.data.objects.new("K", ld); scene.collection.objects.link(lo); lo.location = (0.4, -0.6, 0.5)
lo.rotation_euler = (Vector((0, 0, 0)) - lo.location).to_track_quat("-Z", "Y").to_euler()
cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); scene.collection.objects.link(cam); scene.camera = cam
cam.location = (0.2, -0.45, 0.35); cam.data.lens = 45
cam.rotation_euler = (Vector((0, 0, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.render.filepath = f"{OUT}/preview_hand.png"
bpy.ops.render.render(write_still=True)
print("rendered")
