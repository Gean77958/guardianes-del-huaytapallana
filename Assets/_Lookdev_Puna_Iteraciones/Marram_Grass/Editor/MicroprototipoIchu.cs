#if GUARDIANES_LOOKDEV_PRIVADO   // Requiere Guardianes.EditorTools.LookdevPuna01 (herramienta privada que no está en el repositorio). Sin esa clase el proyecto no compila.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Guardianes.Privado
{
    /// <summary>
    /// Microprototipo de "ichu" con Marram Grass (Quixel Megascans, Fab Standard License, Ammophila arenaria).
    /// Todo vive en Assets/_Lookdev_Puna_Iteraciones (excluido solo en este equipo vÃ­a .git/info/exclude).
    /// Trabaja sobre una COPIA de Jhovani_Sandbox_PunaLookdev_01; no toca la escena original, zonas,
    /// materiales compartidos, scripts de gameplay ni packages.
    /// </summary>
    public static class MicroprototipoIchu
    {
        const string MENU = "Guardianes/Arte/Microprototipo Ichu (privado)/";
        const string DIR = "Assets/_Lookdev_Puna_Iteraciones/Marram_Grass";
        const string ORIGEN = "Assets/_Proyecto/Escenas/Pruebas/Jhovani_Sandbox_PunaLookdev_01.unity";
        const string ESCENA = DIR + "/Escenas/Jhovani_Sandbox_PunaLookdev_01_Ichu.unity";
        const string RAIZ_LOOKDEV = "=== LOOKDEV PUNA 01 ===";
        const string RAIZ = "=== MICROPROTOTIPO ICHU (Marram Grass, provisional) ===";
        static readonly string[] VARS = { "A", "B", "C", "D", "E", "F", "G", "H" };
        // alturas medidas en Blender sobre las mallas MID LOD0 (m)
        static readonly Dictionary<string, float> ALTO = new Dictionary<string, float>
        { {"A",1.194f},{"B",0.656f},{"C",0.332f},{"D",1.097f},{"E",1.168f},{"F",1.019f},{"G",0.782f},{"H",0.703f} };
        static string Log => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Ichu"));

        // ------------------------------------------------------------------ 1. recurso
        [MenuItem(MENU + "1. Preparar recurso (importaciÃ³n, material URP, LOD)", priority = 0)]
        static void Preparar()
        {
            if (!ExcluidoDeGit()) return;
            var sb = new StringBuilder("PreparaciÃ³n del recurso\n");
            // texturas
            Tex("T_Marram_Mid_BaseColor_Opacidad.png", ti => { ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; });
            Tex("T_Marram_Mid_Mask_URP.png", ti => { ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; });
            Tex("T_Marram_Mid_Normal.jpg", ti => { ti.textureType = TextureImporterType.NormalMap; });

            // modelos
            foreach (var v in VARS) for (int l = 0; l < 3; l++)
            {
                string p = $"{DIR}/Modelos/Marram_Var{v}_LOD{l}.fbx";
                var mi = (ModelImporter)AssetImporter.GetAtPath(p);
                if (mi == null) { Debug.LogError("[Ichu] Falta " + p); return; }
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
                mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = false;
                mi.addCollider = false; mi.isReadable = false; mi.globalScale = 1f; mi.useFileScale = true;
                mi.SaveAndReimport();
            }
            // comprobaciÃ³n de escala y pivote contra Blender
            foreach (var v in VARS)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{DIR}/Modelos/Marram_Var{v}_LOD0.fbx");
                var b = Limites(go);
                sb.AppendLine($"Var{v} LOD0: alto {b.size.y:F3} m (Blender {ALTO[v]:F3}), ancho {b.size.x:F2} x {b.size.z:F2}, base y={b.min.y:F3}, centro xz=({b.center.x:F2},{b.center.z:F2})");
                if (Mathf.Abs(b.size.y - ALTO[v]) > 0.05f * ALTO[v])
                {
                    Debug.LogError($"[Ichu] Escala u orientaciÃ³n inesperada en Var{v}: alto {b.size.y:F3} m, esperado {ALTO[v]:F3}. Me detengo.");
                    Escribir("preparacion.txt", sb.ToString()); return;
                }
            }

            // material URP Lit con recorte alfa
            string mp = $"{DIR}/Materiales/M_Marram_URP_Lit_Recorte.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            var bm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DIR}/Texturas/T_Marram_Mid_BaseColor_Opacidad.png");
            var mk = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DIR}/Texturas/T_Marram_Mid_Mask_URP.png");
            var nm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DIR}/Texturas/T_Marram_Mid_Normal.jpg");
            mat.SetTexture("_BaseMap", bm); mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", nm); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", mk); mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_SmoothnessTextureChannel", 0f); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetTexture("_OcclusionMap", mk); mat.SetFloat("_OcclusionStrength", 1f); mat.EnableKeyword("_OCCLUSIONMAP");
            mat.SetFloat("_Surface", 0f); mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.5f); mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", 0f); mat.SetFloat("_ReceiveShadows", 1f);
            if (mat.HasProperty("_CastShadows")) mat.SetFloat("_CastShadows", 1f);
            mat.SetOverrideTag("RenderType", "TransparentCutout"); mat.renderQueue = (int)RenderQueue.AlphaTest;
            mat.enableInstancing = true; mat.doubleSidedGI = true;
            EditorUtility.SetDirty(mat);
            sb.AppendLine("Material: URP Lit, opaco con Alpha Clipping 0,5, doble cara, GPU instancing activado. Base = color + opacidad; Metallic/Smoothness = mÃ¡scara (A = Gloss); OclusiÃ³n = mÃ¡scara (G = AO); Normal.");

            // prefabs por variaciÃ³n con LODGroup (LOD0-LOD2, sin billboard)
            foreach (var v in VARS)
            {
                var root = new GameObject($"Marram_Var{v}");
                var lods = new LOD[3]; float[] pantalla = { 0.20f, 0.07f, 0.012f };
                for (int l = 0; l < 3; l++)
                {
                    var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{DIR}/Modelos/Marram_Var{v}_LOD{l}.fbx");
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
                    inst.name = $"LOD{l}";
                    var rs = inst.GetComponentsInChildren<MeshRenderer>();
                    foreach (var r in rs)
                    {
                        r.sharedMaterial = mat;
                        r.shadowCastingMode = l < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                        r.lightProbeUsage = LightProbeUsage.BlendProbes; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    }
                    lods[l] = new LOD(pantalla[l], rs);
                }
                var lg = root.AddComponent<LODGroup>(); lg.SetLODs(lods); lg.fadeMode = LODFadeMode.None; lg.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root, $"{DIR}/Prefabs/Marram_Var{v}.prefab");
                Object.DestroyImmediate(root);
            }
            sb.AppendLine("Prefabs: 8 variaciones con LODGroup. Cambio a LOD1 bajo 20 % de pantalla, LOD2 bajo 7 %, desaparece bajo 1,2 %. LOD3 (billboard) no se usa. LOD2 no proyecta sombra.");
            AssetDatabase.SaveAssets();
            Escribir("preparacion.txt", sb.ToString());
            Debug.Log("[Ichu] PREPARACION_OK\n" + sb);
        }

        static void Tex(string nombre, System.Action<TextureImporter> f)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{DIR}/Texturas/{nombre}");
            ti.maxTextureSize = 2048; f(ti); ti.SaveAndReimport();
        }

        static bool ExcluidoDeGit()
        {
            string ex = Path.GetFullPath(Path.Combine(Application.dataPath, "../.git/info/exclude"));
            if (File.Exists(ex) && File.ReadAllText(ex).Contains("Assets/_Lookdev_Puna_Iteraciones")) return true;
            Debug.LogError("[Ichu] Assets/_Lookdev_Puna_Iteraciones no estÃ¡ excluido en .git/info/exclude. Me detengo para no exponer el recurso comercial.");
            return false;
        }

        // ------------------------------------------------------------------ 2. escena
        [MenuItem(MENU + "2. Construir microprototipo en una copia del lookdev", priority = 1)]
        static void Construir()
        {
            if (!ExcluidoDeGit()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ESCENA) == null)
            {
                if (!AssetDatabase.CopyAsset(ORIGEN, ESCENA)) { Debug.LogError("[Ichu] No se pudo copiar la escena"); return; }
            }
            var esc = EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            foreach (var r in esc.GetRootGameObjects()) if (r.name == RAIZ) Object.DestroyImmediate(r);
            var lookdev = esc.GetRootGameObjects().FirstOrDefault(r => r.name == RAIZ_LOOKDEV);
            if (lookdev == null) { Debug.LogError("[Ichu] La copia no tiene " + RAIZ_LOOKDEV); return; }

            var terrenos = lookdev.GetComponentsInChildren<Terrain>(true);
            var t = terrenos.OrderBy(x => x.terrainData.size.x).First();     // terreno cercano (240 m)
            var sb = new StringBuilder("ConstrucciÃ³n del microprototipo\n");

            // el pajonal provisional de detalles de terreno se apaga SOLO en esta copia (propiedad de la escena)
            foreach (var tt in terrenos) { tt.drawTreesAndFoliage = false; EditorUtility.SetDirty(tt); }
            sb.AppendLine("Pajonal provisional (detalles de terreno, ~430k cuadros) desactivado en esta copia: drawTreesAndFoliage = false.");

            // rocas existentes, para no plantar encima
            var rocas = new List<Bounds>();
            var gr = lookdev.transform.Find("Rocas");
            if (gr) foreach (var r in gr.GetComponentsInChildren<Renderer>()) rocas.Add(r.bounds);

            // elegir un sector seco y llano de 10 x 10 m dentro del nÃºcleo
            Vector3 c = Vector3.zero; float mejor = float.MaxValue;
            for (float cx = -26; cx <= 26; cx += 2) for (float cz = -26; cz <= 26; cz += 2)
            {
                float hmin = 1e9f, hmax = -1e9f, hum = 0f; bool ok = true;
                for (float dx = -6; dx <= 6 && ok; dx += 1.5f) for (float dz = -6; dz <= 6; dz += 1.5f)
                {
                    float x = cx + dx, z = cz + dz;
                    hum = Mathf.Max(hum, Guardianes.EditorTools.LookdevPuna01.Humedad(x, z));
                    float h = Suelo(t, new Vector3(x, 0, z)); hmin = Mathf.Min(hmin, h); hmax = Mathf.Max(hmax, h);
                }
                if (hum > 0.12f) continue;
                foreach (var b in rocas) { var q = b.center; if (Mathf.Abs(q.x - cx) < 7f + b.extents.x && Mathf.Abs(q.z - cz) < 7f + b.extents.z) { ok = false; break; } }
                if (!ok) continue;
                float score = (hmax - hmin) + 0.03f * Vector2.Distance(new Vector2(cx, cz), new Vector2(4f, 8f));
                if (score < mejor) { mejor = score; c = new Vector3(cx, 0, cz); }
            }
            if (mejor == float.MaxValue) { Debug.LogError("[Ichu] No encontrÃ© un sector seco y llano sin rocas"); return; }
            c.y = Suelo(t, c);
            sb.AppendLine($"Sector elegido: centro ({c.x:F1}, {c.z:F1}), humedad < 0,12, sin rocas a menos de 7 m del centro.");

            var raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, esc);
            var sector = new GameObject("Sector_10x10").transform; sector.SetParent(raiz.transform, false);
            var pre = VARS.ToDictionary(v => v, v => AssetDatabase.LoadAssetAtPath<GameObject>($"{DIR}/Prefabs/Marram_Var{v}.prefab"));
            if (pre.Values.Any(p => p == null)) { Debug.LogError("[Ichu] Faltan prefabs: ejecuta el paso 1"); return; }

            var rnd = new System.Random(20261201);
            // A baja, B media, C alta. densidad en matas/m2 y distancia mÃ­nima entre matas
            var areas = new[] { ("A_Baja", -3.4f, 0.35f, 1.15f), ("B_Media", 0f, 0.9f, 0.72f), ("C_Alta", 3.4f, 1.8f, 0.48f) };
            var conteo = new Dictionary<string, (int matas, int inst, long t0, long t1, long t2)>();
            var objetivos = new Dictionary<string, Vector3>();
            foreach (var (nombre, ax, dens, dmin) in areas)
            {
                var ga = new GameObject("Area_" + nombre).transform; ga.SetParent(sector, false);
                var pts = new List<Vector2>(); int objetivo = Mathf.RoundToInt(dens * 3.3f * 10f), intentos = 0;
                while (pts.Count < objetivo && intentos++ < 6000)
                {
                    float x = ax + (float)(rnd.NextDouble() * 3.6 - 1.8), z = (float)(rnd.NextDouble() * 10 - 5);
                    // borde irregular entre Ã¡reas y con el exterior: nada de rectÃ¡ngulos nÃ­tidos
                    float borde = 0.35f * (Mathf.PerlinNoise(x * 0.9f + 11f, z * 0.9f) - 0.5f) * 2f;
                    if (Mathf.Abs(x - ax) > 1.65f + borde || Mathf.Abs(z) > 4.9f + borde) continue;
                    // manchas: las matas se agrupan donde el suelo les favorece
                    float mancha = Mathf.PerlinNoise((c.x + x) * 0.35f + 5f, (c.z + z) * 0.35f - 3f);
                    if (rnd.NextDouble() > 0.35 + mancha) continue;
                    var p = new Vector2(x, z); float dm = dmin * (0.75f + 0.5f * (float)rnd.NextDouble());
                    if (pts.Any(q => (q - p).sqrMagnitude < dm * dm)) continue;
                    pts.Add(p);
                }
                int inst = 0; long t0 = 0, t1 = 0, t2 = 0;
                for (int i = 0; i < pts.Count; i++)
                {
                    var centro = new Vector3(c.x + pts[i].x, 0, c.z + pts[i].y);
                    var mata = new GameObject($"Mata_{i:00}").transform; mata.SetParent(ga, false); mata.position = centro;
                    // 30 % sola, 35 % de 2-3, 35 % de 4-5 variaciones juntas (la mata sola se ve demasiado rala)
                    double u = rnd.NextDouble(); int n = u < 0.30 ? 1 : u < 0.65 ? 2 + rnd.Next(2) : 4 + rnd.Next(2);
                    float altoMata = Mathf.Lerp(0.45f, 1.0f, (float)rnd.NextDouble());   // SERFOR: 15-100 cm
                    var usadas = new HashSet<string>();
                    for (int k = 0; k < n; k++)
                    {
                        string v; do v = n == 1 && rnd.NextDouble() < 0.12 ? "C" : VARS[rnd.Next(VARS.Length)]; while (n > 1 && (v == "C" || usadas.Contains(v)) && usadas.Count < 6);
                        usadas.Add(v);
                        float ang = (float)(rnd.NextDouble() * Mathf.PI * 2), rad = k == 0 ? 0f : 0.07f + 0.08f * (float)rnd.NextDouble();
                        var pos = centro + new Vector3(Mathf.Cos(ang) * rad, 0, Mathf.Sin(ang) * rad);
                        pos.y = Suelo(t, pos) - 0.015f - 0.015f * (float)rnd.NextDouble();
                        float alto = altoMata * (k == 0 ? 1f : 0.7f + 0.25f * (float)rnd.NextDouble());
                        float s = Mathf.Clamp(alto / ALTO[v], 0.5f, 1.25f);
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(pre[v], mata);
                        go.transform.position = pos;
                        var normal = t.terrainData.GetInterpolatedNormal((pos.x - t.transform.position.x) / t.terrainData.size.x, (pos.z - t.transform.position.z) / t.terrainData.size.z);
                        var incl = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), 0.5f);
                        go.transform.rotation = incl * Quaternion.Euler((float)(rnd.NextDouble() * 6 - 3), (float)(rnd.NextDouble() * 360), (float)(rnd.NextDouble() * 6 - 3));
                        go.transform.localScale = Vector3.one * s;
                        inst++;
                        var lg = go.GetComponent<LODGroup>().GetLODs();
                        t0 += TrisLOD(lg[0]); t1 += TrisLOD(lg[1]); t2 += TrisLOD(lg[2]);
                    }
                }
                conteo[nombre] = (pts.Count, inst, t0, t1, t2);
                // mata mÃ¡s cercana al borde sur del Ã¡rea: objetivo de la vista cercana
                var frente = pts.Where(q => Mathf.Abs(q.x - ax) < 1.0f).OrderBy(q => q.y).FirstOrDefault();
                objetivos[nombre] = new Vector3(c.x + frente.x, 0, c.z + frente.y);
                sb.AppendLine($"{nombre}: {pts.Count} matas ({pts.Count / 33f:F2}/m2), {inst} instancias de variaciÃ³n; triÃ¡ngulos si todo estuviera en LOD0 {t0}, LOD1 {t1}, LOD2 {t2}");
            }

            // muestra: mata individual frente a mata agrupada, al sur del sector
            var muestra = new GameObject("Muestra_Individual_vs_Agrupada").transform; muestra.SetParent(raiz.transform, false);
            Colocar(pre["A"], muestra, t, c + new Vector3(-1.0f, 0, -7.2f), 0.85f / ALTO["A"], 40f);
            var comp = new (string v, Vector3 d, float alto, float giro)[] { ("A", Vector3.zero, 0.85f, 10f), ("D", new Vector3(0.10f, 0, 0.06f), 0.70f, 130f), ("E", new Vector3(-0.09f, 0, 0.05f), 0.75f, 250f), ("B", new Vector3(0.03f, 0, -0.10f), 0.55f, 70f), ("G", new Vector3(-0.06f, 0, -0.08f), 0.60f, 300f) };
            foreach (var e in comp) Colocar(pre[e.v], muestra, t, c + new Vector3(1.0f, 0, -7.2f) + e.d, e.alto / ALTO[e.v], e.giro);

            // vistas de evaluaciÃ³n
            var gc = new GameObject("Camaras_Ichu").transform; gc.SetParent(raiz.transform, false);
            Vista(gc, t, "00_Individual_vs_Agrupada", c + new Vector3(0, 0, -10.6f), 1.1f, c + new Vector3(0, 0, -7.2f), 0.45f, 42f);
            foreach (var (nombre, ax, _, _) in areas)
            {
                var ac = c + new Vector3(ax, 0, 0); var ob = objetivos[nombre];
                Vista(gc, t, $"{nombre}_1_Cercana", ob + new Vector3(-0.5f, 0, -2.3f), 1.0f, ob, 0.4f, 50f);
                Vista(gc, t, $"{nombre}_2_Jugador", ac + new Vector3(0, 0, -6.8f), 1.65f, ac + new Vector3(0, 0, 1.0f), 0.3f, 50f);
                Vista(gc, t, $"{nombre}_3_Media", ac + new Vector3(3f, 0, 20f), 2.2f, ac, 0.5f, 34f);
                Vista(gc, t, $"{nombre}_4_Panoramica", ac + new Vector3(4f, 0, 14f), 7f, ac, 0f, 40f);
            }
            Vista(gc, t, "99_Sector_Panoramica", c + new Vector3(10f, 0, 22f), 12f, c, 0f, 42f);

            // cÃ¡mara de mediciÃ³n en Play (se activa sola al entrar en Play en esta copia)
            var med = new GameObject("Medicion_Play"); med.transform.SetParent(raiz.transform, false);
            var mc = med.AddComponent<Camera>(); mc.depth = 10; mc.nearClipPlane = 0.05f; mc.farClipPlane = 12000f; mc.tag = "Untagged";
            mc.GetUniversalAdditionalCameraData().renderPostProcessing = true; mc.enabled = false;
            var mic = med.AddComponent<MedicionIchu>(); mic.vistas = gc; mic.sectorIchu = sector.gameObject;

            EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
            Escribir("construccion.txt", sb.ToString());
            Debug.Log("[Ichu] CONSTRUCCION_OK\n" + sb);
        }

        static void Colocar(GameObject pre, Transform padre, Terrain t, Vector3 p, float s, float giro)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pre, padre);
            p.y = Suelo(t, p) - 0.02f; go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, giro, 0)); go.transform.localScale = Vector3.one * s;
        }

        static void Vista(Transform g, Terrain t, string nombre, Vector3 pos, float h, Vector3 mira, float hm, float fov)
        {
            var cam = new GameObject("Vista_" + nombre).AddComponent<Camera>(); cam.transform.SetParent(g, false);
            pos.y = Suelo(t, pos) + h; mira.y = Suelo(t, mira) + hm;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira - pos));
            cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 12000f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; cam.enabled = false;
        }

        // ------------------------------------------------------------------ 3. capturas
        [MenuItem(MENU + "3. Capturas y geometrÃ­a", priority = 2)]
        static void Capturas()
        {
            var esc = SceneManager.GetActiveScene();
            if (esc.path != ESCENA) { EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single); esc = SceneManager.GetActiveScene(); }
            var raiz = esc.GetRootGameObjects().FirstOrDefault(r => r.name == RAIZ);
            if (raiz == null) { Debug.LogError("[Ichu] Ejecuta el paso 2"); return; }
            Directory.CreateDirectory(Log);
            foreach (Transform c in raiz.transform.Find("Camaras_Ichu"))
                Render(c.GetComponent<Camera>(), Path.Combine(Log, c.name.Replace("Vista_", "") + ".png"));

            var sb = new StringBuilder("GeometrÃ­a y materiales del microprototipo\n");
            var mats = new HashSet<Material>(); int lg = 0;
            foreach (var g in raiz.GetComponentsInChildren<LODGroup>()) { lg++; foreach (var l in g.GetLODs()) foreach (var r in l.renderers) foreach (var m in r.sharedMaterials) mats.Add(m); }
            sb.AppendLine($"LODGroups (instancias de variaciÃ³n): {lg}");
            sb.AppendLine($"Materiales distintos: {mats.Count} -> {string.Join(", ", mats.Select(m => m.name + " [" + m.shader.name + ", instancing " + m.enableInstancing + "]"))}");
            foreach (var v in VARS)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{DIR}/Prefabs/Marram_Var{v}.prefab");
                var lods = p.GetComponent<LODGroup>().GetLODs();
                sb.AppendLine($"Var{v}: LOD0 {TrisLOD(lods[0])} / LOD1 {TrisLOD(lods[1])} / LOD2 {TrisLOD(lods[2])} triÃ¡ngulos");
            }
            Escribir("geometria.txt", sb.ToString());
            Debug.Log("[Ichu] CAPTURAS_OK " + Log);
        }

        [MenuItem(MENU + "4. Medir en Play", priority = 3)]
        static void Medir()
        {
            if (SceneManager.GetActiveScene().path != ESCENA) EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            var raiz = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name == RAIZ);
            raiz.transform.Find("Medicion_Play").GetComponent<Camera>().enabled = true;
            EditorApplication.isPlaying = true;
        }

        // ------------------------------------------------------------------ utilidades
        static float Suelo(Terrain t, Vector3 p) => t.SampleHeight(p) + t.transform.position.y;
        static long TrisLOD(LOD l) { long n = 0; foreach (var r in l.renderers) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) for (int i = 0; i < mf.sharedMesh.subMeshCount; i++) n += mf.sharedMesh.GetIndexCount(i) / 3; } return n; }
        static Bounds Limites(GameObject go)
        {
            var inst = Object.Instantiate(go); var rs = inst.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Object.DestroyImmediate(inst); return b;
        }
        static void Escribir(string f, string s) { Directory.CreateDirectory(Log); File.WriteAllText(Path.Combine(Log, f), s); }

        static void Render(Camera c, string archivo)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            bool en = c.enabled; c.enabled = true; c.targetTexture = rt;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(c, req)) RenderPipeline.SubmitRenderRequest(c, req); else c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
            File.WriteAllBytes(archivo, tex.EncodeToPNG());
            RenderTexture.active = prev; c.targetTexture = null; c.enabled = en;
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}

#endif
