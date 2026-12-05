#if GUARDIANES_LOOKDEV_PRIVADO   // Requiere Guardianes.EditorTools.LookdevPuna01 (herramienta privada que no está en el repositorio). Sin esa clase el proyecto no compila.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using LD = Guardianes.EditorTools.LookdevPuna01;

namespace Guardianes.Privado
{
    /// <summary>
    /// Iteración 04: cojín vegetal del bofedal (representación visual con referencia en Distichia muscoides, no
    /// reproducción botánica exacta). Trabaja SOLO en una copia nueva de la escena Ichu dentro de _Lookdev_Puna_Iteraciones.
    /// No toca terreno, capas, materiales compartidos, Marram Grass ni la iteración 03.
    /// </summary>
    public static class CojinBofedal
    {
        const string MENU = "Guardianes/Arte/Microprototipo Ichu (privado)/";
        const string ESC_ICHU = "Assets/_Lookdev_Puna_Iteraciones/Marram_Grass/Escenas/Jhovani_Sandbox_PunaLookdev_01_Ichu.unity";
        const string DIR = "Assets/_Lookdev_Puna_Iteraciones/Bofedal/Cojin";
        const string ESCENA = DIR + "/Escenas/Jhovani_Sandbox_PunaLookdev_01_Ichu_Cojin.unity";
        const string RAIZ_LOOKDEV = "=== LOOKDEV PUNA 01 ===";
        const string RAIZ_ICHU = "=== MICROPROTOTIPO ICHU (Marram Grass, provisional) ===";
        const string RAIZ_BOF = "=== BOFEDAL ITERACION 03 (borde de laguna) ===";
        const string RAIZ = "=== COJIN ITERACION 04 (referencia Distichia) ===";
        static readonly string[] VAR = { "A", "B", "C" };
        static readonly float[] RADIO = { 0.44f, 0.23f, 0.67f };   // radio mayor en planta de cada variante (m)
        static readonly Vector2 LAGUNA = new Vector2(-12f, -6f), CENTRO_IT03 = new Vector2(5f, -16f);
        static string Log => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Cojin"));

        [MenuItem(MENU + "9. Cojín: preparar, colocar y capturar", priority = 21)]
        static void Construir()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var sb = new StringBuilder($"Iteración 04 - cojín vegetal del bofedal ({System.DateTime.Now:yyyy-MM-dd HH:mm})\n");
            Directory.CreateDirectory(Log);
            foreach (var d in new[] { DIR + "/Escenas", DIR + "/Materiales", DIR + "/Prefabs" })
                if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));

            // ---- 1. importación: escala en metros, sin materiales del FBX, texturas con su tipo correcto
            foreach (var v in VAR)
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath($"{DIR}/Modelos/Cojin_Distichia_{v}.fbx");
                mi.globalScale = 1f; mi.useFileScale = true; mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false; mi.importCameras = false; mi.importLights = false; mi.isReadable = false;
                mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.meshCompression = ModelImporterMeshCompression.Off; mi.SaveAndReimport();
            }
            TextureImporter Tex(string n, bool srgb, bool normal)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath($"{DIR}/Texturas/{n}.png");
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = srgb;
                ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.anisoLevel = 4; ti.alphaSource = n.Contains("Metal") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                ti.SaveAndReimport(); return ti;
            }
            Tex("T_Cojin_BaseColor", true, false); Tex("T_Cojin_Normal", false, true); Tex("T_Cojin_MetalSuavidad", false, false);

            string mp = DIR + "/Materiales/M_Cojin_Distichia_URP.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{DIR}/Texturas/{n}.png");
            mat.SetTexture("_BaseMap", T("T_Cojin_BaseColor")); mat.SetColor("_BaseColor", new Color(0.62f, 0.66f, 0.52f, 1f));   // tono algo más oscuro y apagado para la luz de la escena
            mat.SetTexture("_BumpMap", T("T_Cojin_Normal")); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", T("T_Cojin_MetalSuavidad")); mat.SetFloat("_Smoothness", 0.8f); mat.SetFloat("_Metallic", 0f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetFloat("_EnvironmentReflections", 1f); mat.SetFloat("_SpecularHighlights", 1f);
            mat.enableInstancing = true; EditorUtility.SetDirty(mat);

            var pre = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{DIR}/Modelos/Cojin_Distichia_{VAR[i]}.fbx");
                var tmp = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                foreach (var r in tmp.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; }
                pre[i] = PrefabUtility.SaveAsPrefabAsset(tmp, $"{DIR}/Prefabs/Cojin_Distichia_{VAR[i]}.prefab");
                Object.DestroyImmediate(tmp);
                var me = pre[i].GetComponentInChildren<MeshFilter>().sharedMesh; var b = me.bounds;
                sb.AppendLine($"Variante {VAR[i]}: {me.triangles.Length / 3} triángulos, {me.vertexCount} vértices, {b.size.x:F2} x {b.size.z:F2} m en planta, alto {b.max.y:F3} m sobre el pivote (base {b.min.y:F3} m), " +
                              $"UV: {(me.uv.Length > 0 ? "canal 0" : "sin UV")}{(me.uv2.Length > 0 ? " + canal 1" : "")}, submallas {me.subMeshCount}");
            }
            long memTex = new[] { "T_Cojin_BaseColor", "T_Cojin_Normal", "T_Cojin_MetalSuavidad" }.Sum(n => Profiler.GetRuntimeMemorySizeLong(T(n)));
            sb.AppendLine($"Material: {mat.name} (URP Lit opaco, instancing activado, SRP Batcher compatible). Texturas 2048 propias horneadas en Blender (sin fotografías): {memTex / 1048576f:F1} MB en memoria con mipmaps.");

            // ---- 2. copia de la escena (la escena Ichu no se toca)
            AssetDatabase.DeleteAsset(ESCENA);
            if (!AssetDatabase.CopyAsset(ESC_ICHU, ESCENA)) { Debug.LogError("[Cojin] no se pudo copiar la escena"); return; }
            var esc = EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            var raices = esc.GetRootGameObjects();
            var lookdev = raices.First(r => r.name == RAIZ_LOOKDEV);
            var ichu = raices.FirstOrDefault(r => r.name == RAIZ_ICHU);
            var bof = raices.FirstOrDefault(r => r.name == RAIZ_BOF);
            // en la copia, la medición del ichu no debe arrancar sola al entrar en Play
            var medIchu = ichu ? ichu.transform.Find("Medicion_Play") : null; if (medIchu) medIchu.gameObject.SetActive(false);
            var t = lookdev.GetComponentsInChildren<Terrain>(true).OrderBy(x => x.terrainData.size.x).First();
            float nivel = lookdev.GetComponentsInChildren<Transform>(true).First(x => x.name == "Agua_Laguna").position.y;
            float Suelo(Vector2 p) => t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y;
            sb.AppendLine($"Escena: copia {ESCENA} (desde la escena Ichu de la iteración 03). Terreno {t.terrainData.name}, sin cambios. Nivel del agua {nivel:F2} m.");

            // obstáculos ya presentes: matas de Marram y piedras de la iteración 03
            var obst = new List<(Vector2 p, float r)>();
            if (ichu) foreach (var r in ichu.GetComponentsInChildren<Renderer>()) obst.Add((new Vector2(r.bounds.center.x, r.bounds.center.z), Mathf.Max(r.bounds.extents.x, r.bounds.extents.z)));
            if (bof) foreach (var r in bof.GetComponentsInChildren<MeshRenderer>()) obst.Add((new Vector2(r.bounds.center.x, r.bounds.center.z), Mathf.Max(r.bounds.extents.x, r.bounds.extents.z)));

            // ---- 3. área de ~5 x 5 m pegada al borde húmedo del estanque
            var dirL = (LAGUNA - CENTRO_IT03).normalized; var perp = new Vector2(-dirL.y, dirL.x);
            Vector2 orilla = CENTRO_IT03;
            for (float k = 0; k < 12; k += 0.05f) { var p = CENTRO_IT03 + dirL * k; if (Suelo(p) - nivel < 0.06f) { orilla = p; break; } }
            Vector2 A = orilla - dirL * 2.0f;   // el lado del agua del cuadro queda ~0,5 m dentro del borde mojado
            Vector2 Local(float u, float w) => A + perp * u + dirL * w;
            float Hw(Vector2 p) => Suelo(p) - nivel;
            bool EnCuadro(Vector2 p) { var d = p - A; return Mathf.Abs(Vector2.Dot(d, perp)) <= 2.5f && Mathf.Abs(Vector2.Dot(d, dirL)) <= 2.5f; }
            sb.AppendLine($"Área: cuadro de 5 x 5 m centrado en ({A.x:F1}, {A.y:F1}), orientado hacia el estanque; borde del agua en ({orilla.x:F1}, {orilla.y:F1}).");

            var raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, esc);
            var gc = new GameObject("Cojines").transform; gc.SetParent(raiz.transform, false);
            var rnd = new System.Random(20261202);
            float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            var puestos = new List<(Vector2 p, float r, string grupo)>();
            int[] porVar = new int[3]; var rechazos = new Dictionary<string, int>();
            void Rechazo(string m) { rechazos.TryGetValue(m, out int n); rechazos[m] = n + 1; }

            bool Poner(Vector2 p, int v, string grupo, float minHw, float maxHw, float solape)
            {
                if (!EnCuadro(p)) { Rechazo("fuera del cuadro"); return false; }
                float s = R(0.75f, 1.2f), r = RADIO[v] * s, giro = R(0f, 360f);
                // suelo bajo la huella: centro + 8 puntos al 85 % del radio
                float min = Suelo(p), max = min;
                for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.85f; float y = Suelo(q); min = Mathf.Min(min, y); max = Mathf.Max(max, y); }
                float hw = min - nivel, m = LD.Humedad(p.x, p.y);
                if (hw < minHw || hw > maxHw) { Rechazo("altura sobre el agua"); return false; }
                if (m < 0.42f) { Rechazo("suelo seco"); return false; }
                if (max - min > 0.20f) { Rechazo("pendiente"); return false; }
                if (obst.Any(o => Vector2.Distance(o.p, p) < o.r + r * 0.8f)) { Rechazo("marram o piedra"); return false; }
                foreach (var q in puestos)
                {
                    float d = Vector2.Distance(q.p, p);
                    if (q.grupo == grupo && grupo != "aislado") { if (d < (q.r + r) * solape) { Rechazo("solape"); return false; } }
                    else if (d < q.r + r + 0.6f) { Rechazo("separación"); return false; }
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pre[v], gc);
                go.name = $"Cojin_{VAR[v]}_{grupo}_{puestos.Count:00}";
                var n = t.terrainData.GetInterpolatedNormal((p.x - t.transform.position.x) / t.terrainData.size.x, (p.y - t.transform.position.z) / t.terrainData.size.z);
                var inclin = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, n), 0.6f);
                go.transform.SetPositionAndRotation(new Vector3(p.x, min - 0.02f, p.y), inclin * Quaternion.Euler(0, giro, 0));
                go.transform.localScale = new Vector3(s, s * R(0.85f, 1.15f), s);
                puestos.Add((p, r, grupo)); porVar[v]++; return true;
            }

            // grupos: colonias de 3-4 almohadillas que se tocan; aislados; pegados al agua; en la transición al suelo húmedo
            int Intentar(int cuantos, int intentos, System.Func<Vector2> donde, System.Func<int> variante, string grupo, float minHw, float maxHw, float solape)
            { int n = 0; for (int g = 0; g < intentos && n < cuantos; g++) if (Poner(donde(), variante(), grupo, minHw, maxHw, solape)) n++; return n; }
            int Var(float pa, float pb) { float x = (float)rnd.NextDouble(); return x < pa ? 0 : x < pa + pb ? 1 : 2; }

            var resumen = new List<string>();
            for (int g = 0; g < 2; g++)
            {
                Vector2 cg = Vector2.zero; bool ok = false;
                for (int k = 0; k < 1500 && !ok; k++) { cg = Local(R(-1.8f, 1.8f), R(-2.0f, 1.2f)); ok = EnCuadro(cg) && Hw(cg) > 0.04f && Hw(cg) < 0.40f && LD.Humedad(cg.x, cg.y) > 0.45f && puestos.All(q => Vector2.Distance(q.p, cg) > 1.6f); }
                if (!ok) continue;
                var cgf = cg; string nom = $"grupo{g + 1}";
                int n = Intentar(g == 0 ? 4 : 3, 800, () => cgf + Random2(rnd, 0.9f), () => Var(0.5f, 0.2f), nom, 0.02f, 0.45f, 0.48f);
                resumen.Add($"{nom}: {n}");
            }
            resumen.Add("junto al agua: " + Intentar(3, 600, () => Local(R(-2.3f, 2.3f), R(1.0f, 2.4f)), () => Var(0.3f, 0.6f), "agua", 0.012f, 0.08f, 0f));
            resumen.Add("aislados: " + Intentar(4, 800, () => Local(R(-2.3f, 2.3f), R(-2.4f, 1.5f)), () => Var(0.4f, 0.3f), "aislado", 0.03f, 0.40f, 0f));
            resumen.Add("transición: " + Intentar(2, 600, () => Local(R(-2.3f, 2.3f), R(-2.5f, -1.2f)), () => Var(0.2f, 0.7f), "transicion", 0.10f, 0.50f, 0f));
            long tris = 0, verts = 0;
            foreach (var mf in gc.GetComponentsInChildren<MeshFilter>()) { tris += mf.sharedMesh.triangles.Length / 3; verts += mf.sharedMesh.vertexCount; }
            float area = puestos.Sum(q => Mathf.PI * q.r * q.r * 0.8f);
            sb.AppendLine($"Cojines: {puestos.Count} ({string.Join(", ", resumen)}). Por variante A/B/C: {porVar[0]}/{porVar[1]}/{porVar[2]}. {tris} triángulos y {verts} vértices en total.");
            sb.AppendLine($"Cobertura aproximada: {area:F1} m² de 25 m² ({100f * area / 25f:F0} %). Descartes: {string.Join(", ", rechazos.Select(kv => $"{kv.Key} {kv.Value}"))}.");
            sb.AppendLine("No hay canales de agua nuevos: se usan el borde del estanque y los ojos de agua de la iteración 03 (el terreno no se modificó).");

            // ---- 4. cámaras de evaluación
            var cams = new GameObject("Camaras_Cojin").transform; cams.SetParent(raiz.transform, false);
            void Vista(string nombre, Vector2 pos, float h, Vector2 mira, float hm, float fov)
            {
                var cam = new GameObject("Vista_" + nombre).AddComponent<Camera>(); cam.transform.SetParent(cams, false);
                var p = new Vector3(pos.x, Mathf.Max(Suelo(pos), nivel) + h, pos.y);
                var m = new Vector3(mira.x, Mathf.Max(Suelo(mira), nivel) + hm, mira.y);
                cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(m - p));
                cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 12000f;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; cam.enabled = false;
            }
            var g1 = puestos.Where(q => q.grupo == "grupo1").Select(q => q.p).DefaultIfEmpty(A).Aggregate((a, b) => a + b) / Mathf.Max(1, puestos.Count(q => q.grupo == "grupo1"));
            Vista("1_Cercana", g1 - dirL * 1.2f + perp * 0.5f, 0.7f, g1, 0f, 55f);
            Vista("2_Jugador", A - dirL * 4.8f + perp * 0.4f, 1.65f, A + dirL * 1.2f, 0f, 55f);
            Vista("3_Media", A - dirL * 12f + perp * 4f, 2.0f, A, 0.1f, 40f);
            Vista("4_Panoramica", A - dirL * 24f + perp * 10f, 9f, A + dirL * 2f, 0f, 45f);

            // medición en Play (solo se activa con el menú 10)
            var med = new GameObject("Medicion_Cojin"); med.transform.SetParent(raiz.transform, false);
            var mc = med.AddComponent<Camera>(); mc.depth = 10; mc.nearClipPlane = 0.03f; mc.farClipPlane = 12000f; mc.enabled = false;
            mc.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var mic = med.AddComponent<MedicionCojin>(); mic.vistas = cams; mic.cojines = gc.gameObject; med.SetActive(false);

            foreach (Transform v in cams)
            {
                string id = v.name.Replace("Vista_", "");
                gc.gameObject.SetActive(false); Render(v.GetComponent<Camera>(), Path.Combine(Log, $"sin_{id}.png"));
                gc.gameObject.SetActive(true); Render(v.GetComponent<Camera>(), Path.Combine(Log, $"con_{id}.png"));
            }
            EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Path.Combine(Log, "cojin.txt"), sb.ToString());
            Debug.Log("[Cojin] CONSTRUCCION_OK\n" + sb);
        }

        static Vector2 Random2(System.Random r, float radio) { float a = (float)r.NextDouble() * Mathf.PI * 2f, d = radio * Mathf.Sqrt((float)r.NextDouble()); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; }

        [MenuItem(MENU + "10. Cojín: medir en Play", priority = 22)]
        static void Medir()
        {
            if (SceneManager.GetActiveScene().path != ESCENA) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single); }
            var raiz = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name == RAIZ);
            if (raiz == null) { Debug.LogError("[Cojin] Ejecuta primero el paso 9"); return; }
            SessionState.SetBool("Cojin_Medir", true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void Enganchar()
        {
            EditorApplication.playModeStateChanged += e =>
            {
                if (e != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Cojin_Medir", false)) return;
                SessionState.SetBool("Cojin_Medir", false);
                var raiz = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name == RAIZ);
                var med = raiz ? raiz.transform.Find("Medicion_Cojin") : null;
                if (med) med.gameObject.SetActive(true);
            };
        }

        static void Render(Camera c, string archivo)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            bool en = c.enabled; c.enabled = true; c.targetTexture = rt;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(c, req)) RenderPipeline.SubmitRenderRequest(c, req); else c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
            File.WriteAllBytes(archivo, tex.EncodeToPNG());
            RenderTexture.active = prev; c.targetTexture = null; c.enabled = en;
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}

#endif
