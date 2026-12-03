"""Copia optimizada de rock_09 (Poly Haven, CC0): parte del LOD0 original (12 416 tris) y reduce con Decimate
(colapso) a tres niveles; conserva UV y material. El FBX original no se modifica."""
import bpy, bmesh
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath="/home/claude/roca/rock_09_1k.fbx")
orig = bpy.data.objects["rock_09_LOD0"]
for o in list(bpy.data.objects):
    if o != orig: bpy.data.objects.remove(o)
objetivos = [("rock_09_opt_LOD0", 1800), ("rock_09_opt_LOD1", 600), ("rock_09_opt_LOD2", 180)]
res = []
for nombre, tris in objetivos:
    ob = orig.copy(); ob.data = orig.data.copy(); ob.name = nombre; ob.data.name = nombre
    bpy.context.scene.collection.objects.link(ob)
    m = ob.modifiers.new("dec", 'DECIMATE'); m.decimate_type = 'COLLAPSE'; m.ratio = tris / 12416; m.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.scene.objects: o.select_set(o == ob)
    bpy.ops.object.modifier_apply(modifier="dec")
    ob.data.calc_loop_triangles(); res.append((nombre, len(ob.data.loop_triangles), len(ob.data.vertices)))
orig.name = "ORIGINAL_LOD0"
for o in bpy.context.scene.objects: o.select_set(o.name.startswith("rock_09_opt"))
bpy.ops.export_scene.fbx(filepath="/home/claude/roca/rock_09_opt.fbx", use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE', path_mode='STRIP', apply_unit_scale=True)
bpy.ops.wm.save_as_mainfile(filepath="/home/claude/roca/rock_09_opt.blend")
# silueta: proyecciones ortográficas en 6 direcciones, IoU contra el original
from PIL import Image, ImageDraw
import mathutils, math
def sil(ob, eje, n=400):
    me = ob.data; me.calc_loop_triangles()
    vs = [ob.matrix_world @ v.co for v in me.vertices]
    R = mathutils.Euler(eje).to_matrix()
    P = [R @ v for v in vs]
    return P, me.loop_triangles
dirs = [(0,0,0),(math.pi/2,0,0),(-math.pi/2,0,0),(0,math.pi/2,0),(0,-math.pi/2,0),(math.pi,0,0)]
ious = {}
for nombre, _, _ in res:
    vals = []
    for d in dirs:
        imgs = []
        for ob in (orig, bpy.data.objects[nombre]):
            P, T = sil(ob, d)
            imgs.append((P, T))
        xs = [p.x for p in imgs[0][0]]; ys = [p.y for p in imgs[0][0]]
        x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys); s = 380 / max(x1 - x0, y1 - y0)
        ms = []
        for P, T in imgs:
            im = Image.new('1', (400, 400), 0); dr = ImageDraw.Draw(im)
            for t in T:
                dr.polygon([((P[i].x - x0) * s + 10, (P[i].y - y0) * s + 10) for i in t.vertices], fill=1)
            ms.append(im)
        a = list(ms[0].getdata()); b = list(ms[1].getdata())
        inter = sum(1 for p, q in zip(a, b) if p and q); uni = sum(1 for p, q in zip(a, b) if p or q)
        vals.append(inter / uni)
    ious[nombre] = (min(vals), sum(vals) / len(vals))
for r in res: print("RES", r, "silueta IoU min/medio %.3f / %.3f" % ious[r[0]])
