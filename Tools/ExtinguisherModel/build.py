"""Builds a 4 kg ABC powder fire extinguisher (MFZL4 style) with separate, pivoted parts.

Blender Z-up, metres. Front (label, gauge) faces -Y. Handles point +X. Hose on -X side.
Parts with their own pivot so the app can animate them:
  Lever      origin = hinge; rotate about local Y (tip goes down) to squeeze
  SafetyPin  origin = pin centre; translate along -Y to pull it out (ring and seal come with it)
  Nozzle     origin = where the horn meets the hose; NozzleTip empty = spray origin
"""
import bpy, bmesh, math, sys, os
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "/home/claude/ext/out"
TEX = "/home/claude/ext/tex"
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ---------------------------------------------------------------- materials
def mat(name, color, metal=0.0, rough=0.5, coat=0.0, image=None, emission=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    p = nt.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Metallic"].default_value = metal
    p.inputs["Roughness"].default_value = rough
    if coat:
        p.inputs["Coat Weight"].default_value = coat
        p.inputs["Coat Roughness"].default_value = 0.08
    if image:
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(image)
        nt.links.new(t.outputs["Color"], p.inputs["Base Color"])
    return m

M_RED = mat("Paint_Red", (0.62, 0.025, 0.02), 0.15, 0.3, coat=0.6)
M_BLACK = mat("Plastic_Black", (0.02, 0.02, 0.022), 0.0, 0.55)
M_RUBBER = mat("Rubber_Hose", (0.015, 0.015, 0.015), 0.0, 0.8)
M_ALU = mat("Metal_Aluminium", (0.78, 0.78, 0.8), 1.0, 0.3)
M_DARK = mat("Metal_Valve", (0.08, 0.08, 0.09), 0.9, 0.35)
M_BRASS = mat("Metal_Brass", (0.8, 0.6, 0.25), 1.0, 0.3)
M_CHROME = mat("Metal_Chrome", (0.9, 0.9, 0.92), 1.0, 0.12)
M_YELLOW = mat("Seal_Yellow", (0.95, 0.75, 0.05), 0.0, 0.4)
M_LABEL = mat("Label", (1, 1, 1), 0.0, 0.45, image=f"{TEX}/label.png")
M_GAUGE = mat("Gauge_Face", (1, 1, 1), 0.0, 0.3, image=f"{TEX}/gauge.png")

# ---------------------------------------------------------------- helpers
root = bpy.data.objects.new("FireExtinguisher", None)
scene.collection.objects.link(root)

def make(name, bm, material, origin=(0, 0, 0), parent=None, smooth_angle=0.6, bevel=0.0, mats=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.transform(Matrix.Translation(-Vector(origin)))
    ob = bpy.data.objects.new(name, me)
    ob.location = origin
    scene.collection.objects.link(ob)
    for m in (mats or [material]):
        me.materials.append(m)
    if bevel:
        b = ob.modifiers.new("Bevel", "BEVEL")
        b.width = bevel
        b.segments = 3
        b.limit_method = "ANGLE"
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.selected_objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.ops.object.shade_smooth_by_angle(angle=smooth_angle)
    ob.parent = parent or root
    if ob.parent is not root:
        ob.location = Vector(origin) - ob.parent.matrix_world.translation
    return ob

def revolve(profile, segs=64, axis=Vector((0, 0, 1)), center=Vector((0, 0, 0)), frame=None):
    """profile: list of (r, h) along the axis. frame: Matrix to place the result."""
    bm = bmesh.new()
    vs = [bm.verts.new((r, 0, h)) for r, h in profile]
    es = [bm.edges.new((vs[i], vs[i + 1])) for i in range(len(vs) - 1)]
    bmesh.ops.spin(bm, geom=vs + es, cent=(0, 0, 0), axis=(0, 0, 1), angle=2 * math.pi, steps=segs, use_merge=True)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if frame is not None:
        bmesh.ops.transform(bm, matrix=frame, verts=bm.verts)
    return bm

def cyl(r, length, segs=32):
    return [(0, 0), (r, 0), (r, length), (0, length)]

def frame_to(pos, direction):
    """Matrix taking local +Z to direction, placed at pos."""
    z = Vector(direction).normalized()
    q = Vector((0, 0, 1)).rotation_difference(z)
    return Matrix.Translation(pos) @ q.to_matrix().to_4x4()

def box(center, size):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return bm

def sweep(points, width, thick):
    """Rectangular bar along a polyline in the XZ plane; width along Y."""
    bm = bmesh.new()
    rings = []
    pts = [Vector(p) for p in points]
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        side = Vector((0, 1, 0))
        up = t.cross(side).normalized() * -1
        hw, ht = width / 2, thick / 2
        ring = [bm.verts.new(p + side * sy * hw + up * sz * ht) for sy, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for k in range(4):
            bm.faces.new((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

# ---------------------------------------------------------------- body
body_profile = [(0, 0.006), (0.058, 0.006), (0.066, 0.008), (0.071, 0.012), (0.0742, 0.018), (0.075, 0.026),
                (0.075, 0.355), (0.0745, 0.364), (0.0725, 0.372), (0.069, 0.381), (0.063, 0.390),
                (0.055, 0.398), (0.045, 0.404), (0.034, 0.409), (0.026, 0.412), (0.021, 0.414), (0.0, 0.414)]
make("Body", revolve(body_profile, 72), M_RED, smooth_angle=0.7)

make("BaseRing", revolve([(0.060, 0.0), (0.0765, 0.0), (0.0772, 0.004), (0.0772, 0.024), (0.0755, 0.028),
                          (0.071, 0.028), (0.071, 0.004), (0.060, 0.004), (0.060, 0.0)], 72), M_BLACK, smooth_angle=0.5)

# label: a cylindrical patch facing -Y
bm = bmesh.new()
uv = bm.loops.layers.uv.new()
R, z0, z1, span, nu = 0.0758, 0.13, 0.33, math.radians(150), 48
grid = []
for i in range(nu + 1):
    th = -math.pi / 2 - span / 2 + span * i / nu
    grid.append((bm.verts.new((R * math.cos(th), R * math.sin(th), z0)), bm.verts.new((R * math.cos(th), R * math.sin(th), z1))))
for i in range(nu):
    f = bm.faces.new((grid[i][0], grid[i + 1][0], grid[i + 1][1], grid[i][1]))
    for loop, (u, v) in zip(f.loops, ((i / nu, 0), ((i + 1) / nu, 0), ((i + 1) / nu, 1), (i / nu, 1))):
        loop[uv].uv = (u, v)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
for f in bm.faces:  # normals outward
    if f.normal.dot(f.calc_center_median().to_2d().to_3d()) < 0:
        f.normal_flip()
make("Label", bm, M_LABEL, smooth_angle=3.1)

# ---------------------------------------------------------------- valve
make("Collar", revolve([(0.019, 0.411), (0.026, 0.411), (0.027, 0.414), (0.027, 0.428), (0.026, 0.431), (0.019, 0.431)], 48), M_BRASS)
make("ValveNut", revolve([(0.0, 0.430), (0.028, 0.430), (0.028, 0.437), (0.0, 0.437)], 6), M_DARK, smooth_angle=0.3)
valve = box((0.0, 0.0, 0.4555), (0.05, 0.05, 0.037))
bm2 = box((0.0, 0.0, 0.477), (0.034, 0.036, 0.008)); bm2.to_mesh(tmp := bpy.data.meshes.new("t")); valve.from_mesh(tmp)
bm3 = revolve(cyl(0.0075, 0.02), 32, frame=frame_to(Vector((-0.024, 0, 0.445)), (-1, 0, 0))); bm3.to_mesh(tmp); valve.from_mesh(tmp)
bm4 = revolve(cyl(0.0035, 0.044), 24, frame=frame_to(Vector((-0.012, -0.022, 0.483)), (0, 1, 0))); bm4.to_mesh(tmp); valve.from_mesh(tmp)
VALVE = make("Valve", valve, M_DARK, bevel=0.0015, smooth_angle=0.5)

# carry handle (fixed) with a rubber grip sleeve
handle_pts = [(0.018, 0, 0.447), (0.05, 0, 0.446), (0.08, 0, 0.443), (0.11, 0, 0.438), (0.135, 0, 0.432), (0.148, 0, 0.424)]
make("CarryHandle", sweep(handle_pts, 0.026, 0.006), M_ALU, bevel=0.0012, smooth_angle=0.5)
make("HandleGrip", sweep([(0.07, 0, 0.4435), (0.09, 0, 0.441), (0.11, 0, 0.438), (0.13, 0, 0.4335)], 0.03, 0.011), M_BLACK, bevel=0.003, smooth_angle=0.8)

# lever (squeeze), origin at the hinge
hinge = Vector((-0.012, 0, 0.483))
lever_pts = [(-0.012, 0, 0.483), (0.01, 0, 0.488), (0.04, 0, 0.494), (0.07, 0, 0.498), (0.10, 0, 0.5), (0.13, 0, 0.499), (0.145, 0, 0.494)]
LEVER = make("Lever", sweep(lever_pts, 0.024, 0.006), M_ALU, origin=hinge, bevel=0.0012, smooth_angle=0.5)

# safety pin through the lever stop, ring hanging in front, yellow tamper seal
pin_c = Vector((0.052, 0, 0.471))
pin = revolve(cyl(0.0022, 0.07), 16, frame=frame_to(pin_c + Vector((0, 0.035, 0)), (0, -1, 0)))
ring = bmesh.new()
bmesh.ops.create_circle(ring, segments=8, radius=0.0017)
tor = bmesh.new()
rc = pin_c + Vector((0.0135, -0.037, 0))
steps = 40
prev = None
first = None
for s in range(steps):
    a = 2 * math.pi * s / steps
    c = rc + Vector((math.cos(a) * 0.0135, 0, math.sin(a) * 0.0135))
    tangent = Vector((-math.sin(a), 0, math.cos(a)))
    m = frame_to(c, tangent)
    loop = [tor.verts.new(m @ Vector((math.cos(b) * 0.0017, math.sin(b) * 0.0017, 0))) for b in [2 * math.pi * k / 8 for k in range(8)]]
    if prev:
        for k in range(8):
            tor.faces.new((prev[k], prev[(k + 1) % 8], loop[(k + 1) % 8], loop[k]))
    else:
        first = loop
    prev = loop
for k in range(8):
    tor.faces.new((prev[k], prev[(k + 1) % 8], first[(k + 1) % 8], first[k]))
tor.to_mesh(tmp); pin.from_mesh(tmp)
seal = revolve(cyl(0.0055, 0.003), 24, frame=frame_to(pin_c + Vector((0, -0.029, -0.024)), (0, -1, 0)))
for f in seal.faces:
    f.material_index = 1
seal.to_mesh(tmp); pin.from_mesh(tmp)
wire = revolve(cyl(0.0006, 0.02), 8, frame=frame_to(pin_c + Vector((0, -0.03, 0)), (0, 0, -1)))
wire.to_mesh(tmp); pin.from_mesh(tmp)
PIN = make("SafetyPin", pin, M_CHROME, origin=pin_c, mats=[M_CHROME, M_YELLOW], smooth_angle=0.8)

# pressure gauge on the front of the valve
g = Vector((-0.006, -0.025, 0.454))
make("GaugeCase", revolve([(0, 0), (0.016, 0), (0.0172, 0.002), (0.0172, 0.010), (0.0158, 0.0115), (0.0145, 0.0115), (0.0145, 0.009), (0, 0.009)], 48,
                          frame=frame_to(g, (0, -1, 0))), M_CHROME, smooth_angle=0.6)
bm = bmesh.new()
uvl = bm.loops.layers.uv.new()
m = frame_to(g + Vector((0, -0.0095, 0)), (0, -1, 0))
ring_v = [bm.verts.new(m @ Vector((math.cos(a) * 0.0146, math.sin(a) * 0.0146, 0))) for a in [2 * math.pi * k / 48 for k in range(48)]]
f = bm.faces.new(ring_v)
for loop in f.loops:
    lp = m.inverted() @ loop.vert.co
    loop[uvl].uv = (0.5 + lp.x / 0.0292 * 0.92, 0.5 + lp.y / 0.0292 * 0.92)
if f.normal.y > 0:
    f.normal_flip()
make("GaugeFace", bm, M_GAUGE, smooth_angle=3.1)

# ---------------------------------------------------------------- hose and nozzle
make("HoseFerrule", revolve(cyl(0.0095, 0.014), 32, frame=frame_to(Vector((-0.043, 0, 0.445)), (-1, 0, 0))), M_ALU)
cu = bpy.data.curves.new("HoseCurve", "CURVE")
cu.dimensions = "3D"
cu.bevel_depth = 0.0068
cu.bevel_resolution = 4
cu.resolution_u = 16
sp = cu.splines.new("BEZIER")
hose_pts = [(-0.056, 0, 0.445), (-0.072, 0, 0.438), (-0.085, 0, 0.418), (-0.092, 0, 0.385), (-0.093, 0, 0.33), (-0.093, 0, 0.25), (-0.092, 0, 0.19), (-0.0905, 0, 0.162)]
sp.bezier_points.add(len(hose_pts) - 1)
for bp, p in zip(sp.bezier_points, hose_pts):
    bp.co = p
    bp.handle_left_type = bp.handle_right_type = "AUTO"
hc = bpy.data.objects.new("HoseCurve", cu)
scene.collection.objects.link(hc)
bpy.context.view_layer.objects.active = hc
hc.select_set(True)
bpy.ops.object.convert(target="MESH")
HOSE = bpy.context.active_object
HOSE.name = "Hose"
HOSE.data.materials.append(M_RUBBER)
HOSE.parent = root
bpy.ops.object.shade_smooth()

noz_origin = Vector((-0.0905, 0, 0.162))
noz = revolve([(0.0, 0.0), (0.0095, 0.0), (0.0095, -0.016), (0.0082, -0.02), (0.0088, -0.035), (0.0115, -0.055), (0.0165, -0.075),
               (0.0175, -0.078), (0.0145, -0.078), (0.0105, -0.06), (0.0055, -0.04), (0.0, -0.04)], 40,
              frame=Matrix.Translation(noz_origin))
NOZZLE = make("Nozzle", noz, M_BLACK, origin=noz_origin, smooth_angle=0.6)
tip = bpy.data.objects.new("NozzleTip", None)
scene.collection.objects.link(tip)
tip.parent = NOZZLE
tip.location = (0, 0, -0.078)
tip.empty_display_size = 0.02

make("HoseClip", box((-0.084, 0, 0.30), (0.022, 0.02, 0.012)), M_BLACK, bevel=0.002)

# ---------------------------------------------------------------- export the model alone
for o in bpy.context.selected_objects:
    o.select_set(False)
for o in [root] + list(root.children_recursive):
    o.select_set(True)
bpy.ops.export_scene.gltf(filepath=f"{OUT}/FireExtinguisher_ABC4.glb", export_format="GLB", use_selection=True,
                          export_apply=True, export_yup=True, export_image_format="AUTO")
print("exported")

# ---------------------------------------------------------------- preview renders
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = int(os.environ.get("SAMPLES", "48"))
scene.cycles.use_denoising = True
scene.render.resolution_x, scene.render.resolution_y = 800, 1000
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - Medium High Contrast"
scene.view_settings.exposure = -0.6
world = bpy.data.worlds.new("W"); scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.75, 0.77, 0.8, 1)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.25

floor = bpy.data.meshes.new("floor")
bm = bmesh.new()
bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=3)
bm.to_mesh(floor)
fo = bpy.data.objects.new("Floor", floor); scene.collection.objects.link(fo)
fo.data.materials.append(mat("Floor", (0.35, 0.36, 0.38), 0, 0.6))
wall = bpy.data.objects.new("Wall", floor.copy()); scene.collection.objects.link(wall)
wall.rotation_euler = (math.radians(90), 0, 0); wall.location = (0, 0.6, 0)

def light(name, loc, energy, size, color=(1, 1, 1)):
    ld = bpy.data.lights.new(name, "AREA"); ld.energy = energy; ld.size = size; ld.color = color
    lo = bpy.data.objects.new(name, ld); scene.collection.objects.link(lo); lo.location = loc
    d = Vector((0, 0, 0.3)) - Vector(loc)
    lo.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
light("Key", (0.9, -1.0, 1.2), 70, 0.8)
light("Fill", (-1.1, -0.6, 0.6), 18, 1.2, (0.85, 0.9, 1.0))
light("Rim", (-0.3, 1.0, 1.0), 45, 0.6)

cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam

def shot(name, loc, target, lens):
    cam.location = loc
    cam.data.lens = lens
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = f"{OUT}/{name}.png"
    bpy.ops.render.render(write_still=True)
    print("rendered", name)

which = os.environ.get("SHOTS", "front,valve,use").split(",")
if "front" in which:
    shot("preview_front", (0.62, -0.95, 0.5), (0.0, 0, 0.255), 55)
if "valve" in which:
    shot("preview_valve", (0.20, -0.26, 0.56), (0.03, 0, 0.462), 60)
if "use" in which:
    LEVER.rotation_euler = (0, math.radians(17), 0)
    PIN.location = PIN.location + Vector((0, -0.07, -0.01))
    shot("preview_use", (0.22, -0.30, 0.56), (0.04, -0.03, 0.462), 50)
