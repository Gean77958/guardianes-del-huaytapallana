"""
Cojín vegetal de referencia (representación visual basada en la morfología documentada de Distichia muscoides:
almohadilla muy compacta, hojas pequeñas de 3-7 mm). Construido en Blender paso a paso con operaciones de bpy/bmesh,
con aprobación expresa del equipo para esta excepción. Se revisa y retoca a mano antes de usarlo en producción.

Pasos (cada uno es una operación de modelado que un artista haría a mano):
 1. Malla base en anillos concéntricos (equivale a un disco subdividido) con contorno irregular.
 2. Perfil bajo y de techo casi plano, con lóbulos suaves (equivale a esculpir con Draw/Inflate y Flatten).
 3. Faldón enterrado 3 cm para que el borde no flote sobre el suelo.
 4. UV planar desde arriba con escala común (1,4 m = 0..1) para las tres variantes.
 5. Material procedural original (sin fotografías): brotes de 5-8 mm con puntas claras y huecos pardos,
    horneado a mapas de color, normal y rugosidad para URP.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, noise

OUT = "/home/claude/cojin/out"
os.makedirs(OUT, exist_ok=True)
UVS = 1.4      # metros que cubre la textura (u = (x + 0.7) / 1.4)

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
for m in list(bpy.data.materials): bpy.data.materials.remove(m)
scn = bpy.context.scene

# ---------------------------------------------------------------- material procedural
def material():
    """Brotes en roseta: cada celda de Voronoi (~8 mm) es un brote; dentro de la celda las hojas se reparten
    en ángulo (7 hojas con giro aleatorio por celda). Altura = hoja alta en el centro, baja en el borde."""
    mat = bpy.data.materials.new("M_Cojin_Distichia_Ref"); mat.use_nodes = True
    nt = mat.node_tree; N = nt.nodes; L = nt.links
    for n in list(N): N.remove(n)
    def nodo(t, **kw):
        n = N.new(t)
        for k, v in kw.items(): setattr(n, k, v)
        return n
    def mate(op, a, b=None, c=None):
        n = nodo("ShaderNodeMath", operation=op)
        for i, x in enumerate((a, b, c)):
            if x is None: continue
            if isinstance(x, (int, float)): n.inputs[i].default_value = x
            else: L.new(x, n.inputs[i])
        return n.outputs[0]
    out = nodo("ShaderNodeOutputMaterial"); bsdf = nodo("ShaderNodeBsdfPrincipled")
    tc = nodo("ShaderNodeTexCoord")
    ESC = 120.0
    vor = nodo("ShaderNodeTexVoronoi", voronoi_dimensions='2D', feature='F1'); vor.inputs["Scale"].default_value = ESC; vor.inputs["Randomness"].default_value = 0.8
    L.new(tc.outputs["Object"], vor.inputs["Vector"])
    sep = nodo("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sep.inputs[0])
    sepp = nodo("ShaderNodeSeparateXYZ"); L.new(vor.outputs["Position"], sepp.inputs[0])
    sepc = nodo("ShaderNodeSeparateColor"); L.new(vor.outputs["Color"], sepc.inputs[0])
    dx = mate('MULTIPLY', mate('SUBTRACT', sep.outputs[0], sepp.outputs[0]), ESC)
    dy = mate('MULTIPLY', mate('SUBTRACT', sep.outputs[1], sepp.outputs[1]), ESC)
    # Position sale en el espacio de entrada (sin escalar)
    ang = mate('ARCTAN2', dy, dx)
    giro = mate('MULTIPLY', sepc.outputs[0], 6.283)
    hojas = mate('COSINE', mate('MULTIPLY', mate('ADD', ang, giro), 7.0))          # -1..1, 7 hojas
    hojas = mate('POWER', mate('MULTIPLY_ADD', hojas, 0.5, 0.5), 2.2)              # hojas finas
    d = vor.outputs["Distance"]
    rad = mate('MAXIMUM', mate('SUBTRACT', 1.0, mate('DIVIDE', d, 0.78)), 0.0)    # 1 en el centro, 0 en el borde
    hoja = mate('MULTIPLY', hojas, mate('POWER', rad, 0.6))
    centro = mate('POWER', rad, 3.0)                                               # cogollo central
    altura = mate('MAXIMUM', hoja, centro)
    punta = mate('MULTIPLY', hojas, mate('MULTIPLY', mate('GREATER_THAN', d, 0.42), mate('LESS_THAN', d, 0.62)))
    nz = nodo("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 6.0; nz.inputs["Detail"].default_value = 4.0
    L.new(tc.outputs["Object"], nz.inputs["Vector"])
    ramp = nodo("ShaderNodeValToRGB"); cr = ramp.color_ramp
    cr.elements[0].position = 0.0;  cr.elements[0].color = (0.035, 0.022, 0.012, 1)   # hueco oscuro
    cr.elements[1].position = 1.0;  cr.elements[1].color = (0.20, 0.42, 0.06, 1)      # verde vivo
    e = cr.elements.new(0.10); e.color = (0.13, 0.065, 0.025, 1)                      # material pardo rojizo
    e = cr.elements.new(0.28); e.color = (0.06, 0.16, 0.025, 1)
    e = cr.elements.new(0.60); e.color = (0.12, 0.30, 0.04, 1)
    L.new(altura, ramp.inputs["Fac"])
    var = nodo("ShaderNodeMix", data_type='RGBA', blend_type='MULTIPLY'); var.inputs["Factor"].default_value = 0.25
    L.new(ramp.outputs["Color"], var.inputs["A"]); L.new(nz.outputs["Color"], var.inputs["B"])
    # variación por brote: algunos más amarillentos
    tono = nodo("ShaderNodeMix", data_type='RGBA', blend_type='MIX'); tono.inputs["B"].default_value = (0.30, 0.40, 0.08, 1)
    L.new(mate('MULTIPLY', mate('GREATER_THAN', sepc.outputs[1], 0.8), mate('MULTIPLY', altura, 0.5)), tono.inputs["Factor"])
    L.new(var.outputs["Result"], tono.inputs["A"])
    tip = nodo("ShaderNodeMix", data_type='RGBA', blend_type='MIX'); tip.inputs["B"].default_value = (0.50, 0.62, 0.28, 1)
    L.new(mate('MULTIPLY', mate('GREATER_THAN', punta, 0.45), 0.55), tip.inputs["Factor"]); L.new(tono.outputs["Result"], tip.inputs["A"])
    L.new(tip.outputs["Result"], bsdf.inputs["Base Color"])
    rr = nodo("ShaderNodeMapRange"); rr.inputs["To Min"].default_value = 0.85; rr.inputs["To Max"].default_value = 0.45
    L.new(altura, rr.inputs["Value"]); L.new(rr.outputs["Result"], bsdf.inputs["Roughness"])
    bump = nodo("ShaderNodeBump"); bump.inputs["Strength"].default_value = 1.0; bump.inputs["Distance"].default_value = 0.003
    L.new(altura, bump.inputs["Height"]); L.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    L.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat

MAT = material()

# ---------------------------------------------------------------- malla de cojín
def cojin(nombre, radio, alto, anillos, segmentos, semilla, alargado=1.0, cintura=0.0):
    me = bpy.data.meshes.new(nombre); bm = bmesh.new()
    off = Vector((semilla * 13.1, semilla * 7.7, 0))
    def R(th):
        n = noise.noise(Vector((math.cos(th) * 1.3, math.sin(th) * 1.3, semilla)) + off)
        n2 = noise.noise(Vector((math.cos(th) * 3.1, math.sin(th) * 3.1, semilla * 2)) + off)
        r = radio * (1 + 0.16 * n + 0.06 * n2)
        r /= math.sqrt((math.cos(th) / alargado) ** 2 + math.sin(th) ** 2)   # elipse
        r *= 1 - cintura * math.sin(th) ** 8                                # cintura: dos almohadillas unidas
        return r
    def Z(x, y, rho):
        if rho >= 1.0: return -0.03
        perfil = (1 - rho ** 3.4) ** 0.42          # techo casi plano, borde que cae rápido
        lob = noise.noise(Vector((x * 5.0, y * 5.0, semilla)) + off) * 0.14 + noise.noise(Vector((x * 11, y * 11, semilla + 3))) * 0.05
        return alto * perfil * (1 + lob)
    cen = bm.verts.new((0, 0, Z(0, 0, 0)))
    filas = []
    for i in range(1, anillos + 2):
        rho = min(i / anillos, 1.0) if i <= anillos else 1.06
        fila = []
        for j in range(segmentos):
            th = 2 * math.pi * j / segmentos
            r = R(th) * rho
            x, y = math.cos(th) * r, math.sin(th) * r
            fila.append(bm.verts.new((x, y, Z(x, y, rho if i <= anillos else 1.0))))
        filas.append(fila)
    for j in range(segmentos):
        bm.faces.new((cen, filas[0][j], filas[0][(j + 1) % segmentos]))
    for a in range(len(filas) - 1):
        for j in range(segmentos):
            k = (j + 1) % segmentos
            bm.faces.new((filas[a][j], filas[a + 1][j], filas[a + 1][k], filas[a][k]))
    bm.normal_update()
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops:
            l[uv].uv = ((l.vert.co.x + UVS / 2) / UVS, (l.vert.co.y + UVS / 2) / UVS)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(nombre, me); scn.collection.objects.link(ob)
    me.materials.append(MAT)
    return ob

A = cojin("Cojin_Distichia_A", 0.42, 0.12, 13, 56, 1.0)
B = cojin("Cojin_Distichia_B", 0.22, 0.08, 8, 36, 2.0)
C = cojin("Cojin_Distichia_C", 0.36, 0.10, 13, 64, 3.0, alargado=1.75, cintura=0.35)
B.location.x = 1.3; C.location.x = -1.6   # solo para verlos juntos en el .blend; se exportan con su pivote en el origen

# ---------------------------------------------------------------- horneado de texturas (plano 1,4 m con el mismo UV)
scn.render.engine = 'CYCLES'; scn.cycles.device = 'CPU'; scn.cycles.samples = 4
bpy.ops.mesh.primitive_plane_add(size=UVS, location=(0, 0, 0)); plano = bpy.context.object; plano.name = "Horneado_Plano"
plano.data.materials.append(MAT)
for l in plano.data.uv_layers.active.data: pass
def hornear(tipo, nombre, res, color):
    img = bpy.data.images.new(nombre, res, res, alpha=False, float_buffer=False)
    img.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
    nt = MAT.node_tree; tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = img
    for n in nt.nodes: n.select = False
    tn.select = True; nt.nodes.active = tn
    for o in scn.objects: o.select_set(False)
    plano.select_set(True); bpy.context.view_layer.objects.active = plano
    if tipo == 'DIFFUSE':
        scn.render.bake.use_pass_direct = False; scn.render.bake.use_pass_indirect = False; scn.render.bake.use_pass_color = True
    bpy.ops.object.bake(type=tipo, normal_space='TANGENT', margin=4)
    img.filepath_raw = f"{OUT}/{nombre}.png"; img.file_format = 'PNG'; img.save()
    nt.nodes.remove(tn)
hornear('DIFFUSE', 'T_Cojin_BaseColor', 2048, True)
hornear('NORMAL', 'T_Cojin_Normal', 2048, False)
hornear('ROUGHNESS', 'T_Cojin_Roughness', 2048, False)
plano.hide_render = True; plano.hide_viewport = True

# ---------------------------------------------------------------- medidas y exportación
info = []
for ob in (A, B, C):
    me = ob.data; me.calc_loop_triangles()
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    info.append(f"{ob.name}: {len(me.loop_triangles)} triángulos, {len(me.vertices)} vértices, {max(xs)-min(xs):.2f} x {max(ys)-min(ys):.2f} m, alto {max(zs):.3f} m sobre el suelo (+3 cm enterrados), pivote en la base (0,0,0), UV planar 1 canal, material {me.materials[0].name}")
    loc = ob.location.copy(); ob.location = (0, 0, 0)
    for o in scn.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{ob.name}.fbx", use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                             bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE', path_mode='STRIP', axis_forward='-Z', axis_up='Y')
    ob.location = loc
open(f"{OUT}/medidas_cojin.txt", "w").write("\n".join(info) + "\n")
print("\n".join(info))
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/Cojin_Distichia_Ref.blend")
