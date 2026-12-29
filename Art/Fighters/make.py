"""blender --background --python make.py -- blue,red,rapper,alien OUTDIR [picture.png]
Writes one .json per fighter (meshes for Unity) and the two palettes, saves fighters.blend next to this file with --blend,
and draws a preview."""
import json, math, os, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here); sys.dont_write_bytecode = True
import bpy
from mathutils import Matrix, Vector
import kit
args = sys.argv[sys.argv.index("--") + 1:]
name, outdir = args[0], args[1]
picture = next((a for a in args[2:] if a.endswith(".png")), None)
import fighters
every = {f: {k: p.data() for k, p in fighters.parts(f).items()} for f in name.split(",")}
os.makedirs(outdir, exist_ok=True)
for f, d in every.items():
    json.dump({"names": list(d), "meshes": list(d.values())}, open(os.path.join(outdir, f + ".json"), "w"))
for team in kit.TEAM:
    json.dump({"c": [k for c in kit.palette(team) for k in c]}, open(os.path.join(outdir, "palette-" + team + ".json"), "w"))
for f, d in every.items():
    print("PART", f, sum(len(m["t"]) // 3 for k, m in d.items() if k not in ("FaceHurt", "FaceOut", "FaceBlink")), "triangles,",
          "head size", [round(max(d["Head"]["v"][i::3]) - min(d["Head"]["v"][i::3]), 2) for i in range(3)])
parts = every[name.split(",")[0]]

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
def linear(c):
    c /= 255; return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
def swap(p):
    return Vector((p[0], p[2], p[1]))
def make(part, team, matrix):
    d = parts[part]; pal = kit.palette(team)
    v = [d["v"][i:i + 3] for i in range(0, len(d["v"]), 3)]
    m = bpy.data.meshes.new(part); m.from_pydata([swap(p) for p in v], [], [d["t"][i:i + 3][::-1] for i in range(0, len(d["t"]), 3)])
    a = m.color_attributes.new("Colour", "FLOAT_COLOR", "POINT")
    for i in range(len(v)):
        u, w = d["uv"][i * 2:i * 2 + 2]; c = pal[int(w * kit.SIDE) * kit.SIDE + int(u * kit.SIDE)]
        a.data[i].color = (*[linear(k) for k in c], 1)
    m.shade_smooth(); m.normals_split_custom_set_from_vertices([swap(d["n"][i:i + 3]) for i in range(0, len(d["n"]), 3)])
    o = bpy.data.objects.new(part, m); scene.collection.objects.link(o)
    o.matrix_world = matrix
def fighter(team, x, yaw, face="FaceCalm"):
    R = Matrix.Translation((x, 0, 0)) @ Matrix.Rotation(math.radians(yaw), 4, "Z")
    at = lambda p: Matrix.Translation(swap(p))
    def limb(part, top, end):
        a, b = swap(top), swap(end); ax = a - b
        q = Vector((0, 0, 1)).rotation_difference(ax.normalized())
        make(part, team, R @ Matrix.Translation((a + b) / 2) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((1, 1, ax.length / .4, 1)))
    hip, chest, headp = (0, .74, 0), (0, 1.205, 0), (0, 1.604, 0)
    make("Body", team, R @ at((0, 1.012, 0))); make("Shorts", team, R @ at(hip))
    H = R @ at(headp) @ Matrix.Scale(1.075, 4)
    make("Head", team, H); make(face, team, H)
    if "Dangle" in parts: make("Dangle", team, H @ Matrix.Translation(swap(fighters.PIVOT)))
    for s, side in ((-1, "L"), (1, "R")):
        foot = (s * .202, .12, -s * .073); knee = (s * .22, .42, .1 - s * .03)
        limb("Thigh" + side, (s * .163, .74, 0), knee); limb("Shin" + side, knee, foot)
        make("Boot" + side, team, R @ at(foot) @ Matrix.Rotation(math.radians(-s * 16), 4, "Z"))
    hand, elbow = (.387, 1.276, .467), (.49, 1.0, .19)
    limb("Upper", (.265, 1.205, 0), elbow); limb("Forearm", elbow, hand)
    f = (swap(hand) - swap(elbow)).normalized(); r = f.cross(Vector((0, 0, 1))).normalized(); u = r.cross(f)
    B = Matrix((r, f, u)).transposed().to_4x4()
    make("Glove", team, R @ at(hand) @ B @ Matrix.Rotation(math.radians(-21), 4, "Y"))
if picture:
    n = 0
    for f in every:
        parts = every[f]
        for yaw, team, face in [(158, "blue", "FaceCalm")] + ([(0, "coral", "FaceCalm")] if n < 4 and f != "red" else []):
            fighter(team, n * 1.05, yaw, face); n += 1
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera")); scene.collection.objects.link(cam); scene.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = n * 1.12; cam.location = ((n - 1) * .525, -8, 1.95); cam.rotation_euler = (math.radians(83), 0, 0)
    scene.render.engine = "BLENDER_WORKBENCH"; s = scene.display.shading
    s.light = "STUDIO"; s.color_type = "VERTEX"; s.show_cavity = False; s.show_shadows = False
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("World"); scene.world.color = (.45, .52, .58)
    s.background_type = "WORLD"
    scene.render.resolution_x, scene.render.resolution_y = 1800, 620; scene.render.filepath = picture
    bpy.ops.render.render(write_still=True)
if "--blend" in args:
    # A file to look through: one collection per fighter, in colour, with a floor, light and camera.
    for o in list(scene.collection.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    mat = bpy.data.materials.new("Fighter colours"); mat.use_nodes = True; nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"); bsdf.inputs["Roughness"].default_value = .75
    vc = nt.nodes.new("ShaderNodeVertexColor"); vc.layer_name = "Colour"; vc.location = (-300, 200)
    nt.links.new(vc.outputs["Color"], bsdf.inputs["Base Color"])
    gap = 1.3
    for i, f in enumerate(every):
        parts = every[f]; label = f.capitalize(); x = (i - (len(every) - 1) / 2) * gap
        before = set(scene.collection.objects)
        fighter("coral" if i % 2 else "blue", x, 180)
        # The other faces are there too, hidden. Click the eye next to a name to show one.
        calm = next(o for o in set(scene.collection.objects) - before if o.name.startswith("FaceCalm"))
        for other in ("FaceHurt", "FaceOut", "FaceBlink"):
            make(other, "blue", calm.matrix_world.copy())
        group = bpy.data.collections.new(label); scene.collection.children.link(group)
        root = bpy.data.objects.new(label, None); root.empty_display_size = .3; root.location = (x, 0, 0); group.objects.link(root)
        bpy.context.view_layer.update()
        for o in set(scene.collection.objects) - before:
            part = o.name.split(".")[0]; o.name = label + " " + part; o.data.name = o.name; o.data.materials.append(mat)
            world = o.matrix_world.copy(); group.objects.link(o); scene.collection.objects.unlink(o)
            o.parent = root; o.matrix_parent_inverse = root.matrix_world.inverted(); o.matrix_world = world
            if part in ("FaceHurt", "FaceOut", "FaceBlink"):
                o.hide_set(True); o.hide_render = True
    studio = bpy.data.collections.new("Studio"); scene.collection.children.link(studio)
    fm = bpy.data.meshes.new("Floor"); fm.from_pydata([(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], [], [(0, 1, 2, 3)])
    grey = bpy.data.materials.new("Floor"); grey.use_nodes = True
    next(n for n in grey.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.30, .52, .68, 1)
    fm.materials.append(grey); studio.objects.link(bpy.data.objects.new("Floor", fm))
    light = bpy.data.lights.new("Sun", "SUN"); light.energy = 2.6; light.angle = .15
    sun = bpy.data.objects.new("Sun", light); sun.rotation_euler = (math.radians(48), 0, math.radians(-32)); studio.objects.link(sun)
    world = bpy.data.worlds.new("Sky"); scene.world = world; world.use_nodes = True
    sky = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND"); sky.inputs[0].default_value = (.40, .68, .92, 1); sky.inputs[1].default_value = .8
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera")); studio.objects.link(cam); scene.camera = cam
    cam.location = (0, -8.2, 1.7); cam.rotation_euler = (math.radians(85), 0, 0); cam.data.lens = 50
    scene.render.engine = "BLENDER_EEVEE"; scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y, scene.render.filepath = 1600, 800, "//"
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                v = area.spaces.active; v.shading.type = "MATERIAL"; v.shading.use_scene_lights = True; v.shading.use_scene_world = True
                v.overlay.show_relationship_lines = False; v.overlay.show_extras = False
                r = v.region_3d; r.view_perspective = "PERSP"; r.view_location = (0, 0, .95); r.view_distance = 7
                r.view_rotation = Matrix.Rotation(math.radians(80), 3, "X").to_quaternion()
    for o in bpy.data.objects:
        o.select_set(False)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(here, "fighters.blend"), compress=True)
