"""
Kunkuna v2 (referencia visual de Distichia muscoides, no reproducción botánica exacta). Trabaja sobre una COPIA de
Cojin_Distichia_Ref.blend; el original no se modifica.

Cambios respecto a v1, paso a paso:
 1. Contorno más irregular: más ruido angular y 3-5 entrantes estrechos.
 2. Hendiduras entre agrupaciones de hojas: surcos de ~12 cm de celda (Voronoi, borde entre celdas) en la geometría y
    oscurecidos en la textura.
 3. Perfil más bajo y de techo más plano (tapiz), alturas -12 a -15 %.
 4. Borde de tierra húmeda: un anillo plano alrededor de la base (falda) con recorte por alfa irregular, en la misma
    malla y el mismo material (atlas): no añade draw calls.
Texturas propias horneadas o generadas con ruido; sin fotografías.
"""
import bpy, bmesh, math, os, random
import numpy as np
from mathutils import Vector, noise
from PIL import Image

SRC = "/home/claude/cojin/Cojin_Distichia_Ref_v2_base.blend"
OUT = "/home/claude/cojin/v2"; os.makedirs(OUT, exist_ok=True)
UVS = 1.4
V_COJIN = 0.86          # parte del atlas para la superficie del cojín (v 0..0.86)
V_FALDA0, V_FALDA1 = 0.885, 0.995

bpy.ops.wm.open_mainfile(filepath=SRC)
scn = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
MAT = bpy.data.materials["M_Cojin_Distichia_Ref"]

# ---- paso 2b: hendiduras en el material (antes de hornear)
nt = MAT.node_tree; N = nt.nodes; L = nt.links
tc = next(n for n in N if n.type == 'TEX_COORD')
bsdf = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
bump = next(n for n in N if n.type == 'BUMP')
col_in = bsdf.inputs["Base Color"].links[0].from_socket
vh = N.new("ShaderNodeTexVoronoi"); vh.voronoi_dimensions = '2D'; vh.feature = 'DISTANCE_TO_EDGE'; vh.inputs["Scale"].default_value = 8.0; vh.inputs["Randomness"].default_value = 0.9
L.new(tc.outputs["Object"], vh.inputs["Vector"])
nz = N.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 14.0; nz.inputs["Detail"].default_value = 3.0
L.new(tc.outputs["Object"], nz.inputs["Vector"])
surco = N.new("ShaderNodeMapRange"); surco.inputs["From Min"].default_value = 0.0; surco.inputs["From Max"].default_value = 0.045
surco.inputs["To Min"].default_value = 1.0; surco.inputs["To Max"].default_value = 0.0; surco.clamp = True
dist = N.new("ShaderNodeMath"); dist.operation = 'MULTIPLY_ADD'; dist.inputs[1].default_value = 0.04   # borde algo ondulado
L.new(nz.outputs["Fac"], dist.inputs[0]); L.new(vh.outputs["Distance"], dist.inputs[2])
L.new(dist.outputs["Value"], surco.inputs["Value"])
mez = N.new("ShaderNodeMix"); mez.data_type = 'RGBA'; mez.blend_type = 'MIX'; mez.inputs["B"].default_value = (0.05, 0.03, 0.015, 1)
fs = N.new("ShaderNodeMath"); fs.operation = 'MULTIPLY'; fs.inputs[1].default_value = 0.55
L.new(surco.outputs["Result"], fs.inputs[0]); L.new(fs.outputs["Value"], mez.inputs["Factor"])
L.new(col_in, mez.inputs["A"])
# tono por agrupación: cada celda de 12 cm algo distinta (tapiz, no superficie uniforme)
tono = N.new("ShaderNodeMix"); tono.data_type = 'RGBA'; tono.blend_type = 'MULTIPLY'; tono.inputs["Factor"].default_value = 0.22
L.new(mez.outputs["Result"], tono.inputs["A"])
vc = N.new("ShaderNodeTexVoronoi"); vc.voronoi_dimensions = '2D'; vc.inputs["Scale"].default_value = 8.0; vc.inputs["Randomness"].default_value = 0.9
L.new(tc.outputs["Object"], vc.inputs["Vector"])
rmp = N.new("ShaderNodeValToRGB"); rmp.color_ramp.elements[0].color = (0.75, 0.80, 0.70, 1); rmp.color_ramp.elements[1].color = (1.15, 1.10, 0.95, 1)
sep = N.new("ShaderNodeSeparateColor"); L.new(vc.outputs["Color"], sep.inputs[0]); L.new(sep.outputs[0], rmp.inputs["Fac"])
L.new(rmp.outputs["Color"], tono.inputs["B"])
L.new(tono.outputs["Result"], bsdf.inputs["Base Color"])
hb = bump.inputs["Height"].links[0].from_socket
hm = N.new("ShaderNodeMath"); hm.operation = 'MULTIPLY_ADD'; hm.inputs[1].default_value = -0.6
L.new(surco.outputs["Result"], hm.inputs[0]); L.new(hb, hm.inputs[2]); L.new(hm.outputs["Value"], bump.inputs["Height"])

# ---- hornear superficie (plano 1,4 m, mismas coordenadas que el cojín)
scn.render.engine = 'CYCLES'; scn.cycles.device = 'CPU'; scn.cycles.samples = 4
bpy.ops.mesh.primitive_plane_add(size=UVS); plano = bpy.context.object; plano.data.materials.append(MAT)
def hornear(tipo, nombre, color):
    img = bpy.data.images.new(nombre, 2048, 2048, alpha=False); img.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
    tn = N.new("ShaderNodeTexImage"); tn.image = img
    for n in N: n.select = False
    tn.select = True; N.active = tn
    for o in scn.objects: o.select_set(False)
    plano.select_set(True); bpy.context.view_layer.objects.active = plano
    scn.render.bake.use_pass_direct = False; scn.render.bake.use_pass_indirect = False; scn.render.bake.use_pass_color = True
    bpy.ops.object.bake(type=tipo, normal_space='TANGENT', margin=4)
    img.filepath_raw = f"{OUT}/_{nombre}.png"; img.file_format = 'PNG'; img.save(); N.remove(tn)
hornear('DIFFUSE', 'sup_color', True); hornear('NORMAL', 'sup_normal', False); hornear('ROUGHNESS', 'sup_rugosidad', False)
bpy.data.objects.remove(plano)

# ---- falda de tierra húmeda: textura propia con ruido periódico en el eje del contorno
def fbm_periodico(h, w, semilla, octavas=5, base=4):
    rng = np.random.default_rng(semilla); acc = np.zeros((h, w)); amp = 1.0; tot = 0
    for o in range(octavas):
        f = base * 2 ** o
        ruido = rng.standard_normal((h, w)); F = np.fft.fft2(ruido)
        ky = np.fft.fftfreq(h)[:, None] * w; kx = np.fft.fftfreq(w)[None, :] * w   # ciclos por ancho, igual en ambos ejes (isótropo por píxel)
        k = np.sqrt(kx ** 2 + ky ** 2); filtro = np.exp(-((k - f) ** 2) / (2 * (0.5 * f) ** 2))
        capa = np.real(np.fft.ifft2(F * filtro)); capa = (capa - capa.mean()) / (capa.std() + 1e-9)
        acc += amp * capa; tot += amp; amp *= 0.55
    acc /= tot; return (acc - acc.min()) / (acc.max() - acc.min())
FW, FH = 2048, 248      # tira de la falda en el atlas: x = contorno (repite), y = radial
u = np.linspace(0, 1, FH)[:, None]           # 0 = bajo el cojín, 1 = borde exterior
# ruido isótropo en metros: la tira cubre ~0,9 m de contorno por ~0,2 m de radio
HI = 456
def iso(semilla, base, octavas=5):
    r = fbm_periodico(HI, FW, semilla, octavas=octavas, base=base)
    return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((FW, FH), Image.BILINEAR), np.float32) / 255
n1 = iso(11, 6); n2 = iso(23, 24)
alfa = ((n1 * 0.75 + n2 * 0.25) > (0.18 + 0.62 * u ** 1.1)).astype(np.float32)
alfa[u[:, 0] < 0.3, :] = 1.0
base = np.array([86, 66, 47], np.float32); humedo = np.array([64, 48, 34], np.float32); hoja = np.array([105, 58, 33], np.float32)
t = np.clip((u - 0.25) / 0.5, 0, 1)
colr = humedo[None, None, :] * (1 - t[..., None]) + base[None, None, :] * t[..., None]
colr = colr * (0.88 + 0.24 * n2[..., None])
motas = (iso(37, 90, octavas=2) > 0.74) & (u < 0.55)
colr[motas] = colr[motas] * 0.4 + hoja * 0.6
falda_rgba = np.dstack([np.clip(colr, 0, 255), alfa * 255]).astype(np.uint8)
falda_suav = np.full((FH, FW), 0.45 * 255 * 0.9, np.float32) * (1 - 0.3 * n2)

# ---- atlas: superficie abajo (v 0..0.86), falda arriba (v 0.885..0.995); en PNG la fila 0 es v = 1
S = 2048
def atlas(sup_png, falda_rgb, falda_a, modo):
    sup = Image.open(sup_png).convert('RGB').resize((S, int(S * V_COJIN)), Image.LANCZOS)
    a = Image.new('RGBA', (S, S), (0, 0, 0, 255))
    a.paste(sup.convert('RGBA'), (0, S - sup.height))
    y0 = int(round(S * (1 - V_FALDA1))); y1 = int(round(S * (1 - V_FALDA0)))
    tira = Image.fromarray(falda_rgb).convert('RGB').resize((S, y1 - y0)).transpose(Image.FLIP_TOP_BOTTOM)
    tira_a = Image.fromarray(falda_a).resize((S, y1 - y0), Image.NEAREST).transpose(Image.FLIP_TOP_BOTTOM)
    t = tira.convert('RGBA'); t.putalpha(tira_a); a.paste(t, (0, y0))
    # canal alfa: 255 en la superficie, recorte en la falda
    return a
colorA = atlas(f"{OUT}/_sup_color.png", falda_rgba[..., :3], falda_rgba[..., 3], 'color'); colorA.save(f"{OUT}/T_Kunkuna_v2_BaseColor.png")
plana = np.zeros((FH, FW, 3), np.uint8); plana[...] = (128, 128, 255)
normA = atlas(f"{OUT}/_sup_normal.png", plana, np.full((FH, FW), 255, np.uint8), 'n'); normA.convert('RGB').save(f"{OUT}/T_Kunkuna_v2_Normal.png")
rug = Image.open(f"{OUT}/_sup_rugosidad.png").convert('L')
suav_sup = rug.point(lambda v: 255 - v).resize((S, int(S * V_COJIN)))
ms = Image.new('RGBA', (S, S), (0, 0, 0, 0)); z = Image.new('L', suav_sup.size, 0)
ms.paste(Image.merge('RGBA', (z, z, z, suav_sup)), (0, S - suav_sup.height))
y0 = int(round(S * (1 - V_FALDA1))); y1 = int(round(S * (1 - V_FALDA0)))
fs_img = Image.fromarray(falda_suav.astype(np.uint8)).resize((S, y1 - y0)).transpose(Image.FLIP_TOP_BOTTOM)
z2 = Image.new('L', fs_img.size, 0); ms.paste(Image.merge('RGBA', (z2, z2, z2, fs_img)), (0, y0))
ms.save(f"{OUT}/T_Kunkuna_v2_MetalSuavidad.png")

# ---- material del .blend para revisar a mano: atlas con recorte por alfa
MV2 = bpy.data.materials.new("M_Kunkuna_v2_Atlas"); MV2.use_nodes = True
n2t = MV2.node_tree; b2 = n2t.nodes["Principled BSDF"]
ti = n2t.nodes.new("ShaderNodeTexImage"); ti.image = bpy.data.images.load(f"{OUT}/T_Kunkuna_v2_BaseColor.png")
n2t.links.new(ti.outputs["Color"], b2.inputs["Base Color"]); n2t.links.new(ti.outputs["Alpha"], b2.inputs["Alpha"])
b2.inputs["Roughness"].default_value = 0.6
try: MV2.blend_method = 'CLIP'
except Exception: pass

# ---- mallas v2
def kunkuna(nombre, radio, alto, anillos, segmentos, semilla, alargado=1.0, cintura=0.0):
    rnd = random.Random(semilla)
    me = bpy.data.meshes.new(nombre); bm = bmesh.new()
    off = Vector((semilla * 13.1, semilla * 7.7, 0))
    entrantes = [(rnd.uniform(0, 2 * math.pi), rnd.uniform(0.10, 0.17), rnd.uniform(0.10, 0.18)) for _ in range(rnd.randint(3, 5))]
    def R(th):
        c, s = math.cos(th), math.sin(th)
        n = noise.noise(Vector((c * 1.3, s * 1.3, semilla)) + off)
        n2 = noise.noise(Vector((c * 3.1, s * 3.1, semilla * 2)) + off)
        n4 = noise.noise(Vector((c * 7.0, s * 7.0, semilla * 3)) + off)
        r = radio * (1 + 0.22 * n + 0.09 * n2 + 0.04 * n4)
        for (fi, w, p) in entrantes:
            d = math.atan2(math.sin(th - fi), math.cos(th - fi))
            r *= 1 - p * math.exp(-(d / w) ** 2)
        r /= math.sqrt((c / alargado) ** 2 + s ** 2)
        r *= 1 - cintura * s ** 8
        return r
    def Z(x, y, rho):
        perfil = max(0.0, 1 - rho ** 3.0) ** 0.50      # menos domo que v1 (más bajo), borde redondeado, no pared
        lob = noise.noise(Vector((x * 5.0, y * 5.0, semilla)) + off) * 0.12 + noise.noise(Vector((x * 11, y * 11, semilla + 3))) * 0.05
        d, _ = noise.voronoi(Vector((x * 8.0, y * 8.0, 0.37 * semilla)))
        surco = 1 - min(1.0, (d[1] - d[0]) / 0.22)          # 1 en la hendidura entre agrupaciones
        return alto * perfil * (1 + lob) - 0.011 * surco * perfil
    th_list = [2 * math.pi * j / segmentos for j in range(segmentos)]
    Rs = [R(th) for th in th_list]
    cen = bm.verts.new((0, 0, Z(0, 0, 0)))
    filas = []
    for i in range(1, anillos + 1):
        rho = i / anillos
        filas.append([bm.verts.new((math.cos(th) * Rs[j] * rho, math.sin(th) * Rs[j] * rho, Z(math.cos(th) * Rs[j] * rho, math.sin(th) * Rs[j] * rho, rho) if rho < 1 else 0.004)) for j, th in enumerate(th_list)])
    filas.append([bm.verts.new((math.cos(th) * Rs[j] * 1.03, math.sin(th) * Rs[j] * 1.03, -0.04)) for j, th in enumerate(th_list)])
    caras_cojin = []
    for j in range(segmentos): caras_cojin.append(bm.faces.new((cen, filas[0][j], filas[0][(j + 1) % segmentos])))
    for a in range(len(filas) - 1):
        for j in range(segmentos):
            k = (j + 1) % segmentos
            caras_cojin.append(bm.faces.new((filas[a][j], filas[a + 1][j], filas[a + 1][k], filas[a][k])))
    # falda: anillos 0.92, 1.12, 1.40 a 6 mm del suelo, contorno con ruido propio
    radios_f = [0.92, 1.12, 1.40]
    ff = []
    for rf in radios_f:
        fila = []
        for j, th in enumerate(th_list):
            e = 1 + (0.10 * noise.noise(Vector((math.cos(th) * 2.3, math.sin(th) * 2.3, semilla + 9))) if rf > 1 else 0)
            fila.append(bm.verts.new((math.cos(th) * Rs[j] * rf * e, math.sin(th) * Rs[j] * rf * e, 0.006)))
        ff.append(fila)
    caras_falda = []
    for a in range(len(ff) - 1):
        for j in range(segmentos):
            k = (j + 1) % segmentos
            caras_falda.append(bm.faces.new((ff[a][j], ff[a + 1][j], ff[a + 1][k], ff[a][k])))
    bm.normal_update()
    for f in caras_falda:
        if f.normal.z < 0: f.normal_flip()
    uv = bm.loops.layers.uv.new("UVMap")
    for f in caras_cojin:
        for l in f.loops:
            l[uv].uv = ((l.vert.co.x + UVS / 2) / UVS, (l.vert.co.y + UVS / 2) / UVS * V_COJIN)
    perim = sum(Rs) / segmentos * 2 * math.pi * 1.1
    rep = max(1, round(perim / 0.9))
    idx = {v: (a, j) for a, fila in enumerate(ff) for j, v in enumerate(fila)}
    for f in caras_falda:
        js = [idx[l.vert][1] for l in f.loops]
        for l in f.loops:
            a, j = idx[l.vert]
            if j == 0 and max(js) == segmentos - 1: j = segmentos     # cierre de la costura
            l[uv].uv = (j / segmentos * rep, V_FALDA0 + (V_FALDA1 - V_FALDA0) * (radios_f[a] - 0.92) / (1.40 - 0.92))
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(nombre, me); scn.collection.objects.link(ob); me.materials.append(MV2)
    return ob

A = kunkuna("Kunkuna_v2_A", 0.42, 0.105, 20, 72, 1.0)
B = kunkuna("Kunkuna_v2_B", 0.22, 0.068, 12, 44, 2.0)
C = kunkuna("Kunkuna_v2_C", 0.36, 0.088, 20, 84, 3.0, alargado=1.75, cintura=0.35)
B.location.x = 1.3; C.location.x = -1.6

info = []
for ob in (A, B, C):
    me = ob.data; me.calc_loop_triangles()
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    cuerpo = [v.co for v in me.vertices if v.co.z > 0.0065 or v.co.z < 0.0055]
    cx = [p.x for p in cuerpo]; cy = [p.y for p in cuerpo]
    info.append(f"{ob.name}: {len(me.loop_triangles)} tris, {len(me.vertices)} verts, cojín {max(cx)-min(cx):.2f} x {max(cy)-min(cy):.2f} m, con falda {max(xs)-min(xs):.2f} x {max(ys)-min(ys):.2f} m, alto {max(zs):.3f} m, 1 material (atlas con recorte por alfa)")
    loc = ob.location.copy(); ob.location = (0, 0, 0)
    for o in scn.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{ob.name}.fbx", use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                             bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE', path_mode='STRIP', axis_forward='-Z', axis_up='Y')
    ob.location = loc
open(f"{OUT}/medidas_kunkuna_v2.txt", "w").write("\n".join(info) + "\n"); print("\n".join(info))
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/Kunkuna_v2.blend")
