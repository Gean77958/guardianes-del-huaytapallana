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
using LD = Guardianes.EditorTools.LookdevPuna01;

namespace Guardianes.Privado
{
    /// <summary>
    /// Iteración 05: composición ambiental de ~20 x 20 m en la orilla sureste de la laguna. Trabaja SOLO en copias nuevas
    /// (escena, TerrainData, capas, materiales y volumen) dentro de _Lookdev_Puna_Iteraciones/Composicion. Las escenas de las
    /// iteraciones 03 y 04, sus terrenos y capas no se modifican.
    /// </summary>
    public static class ComposicionPuna
    {
        const string MENU = "Guardianes/Arte/Microprototipo Ichu (privado)/";
        const string ESC04 = "Assets/_Lookdev_Puna_Iteraciones/Bofedal/Cojin/Escenas/Jhovani_Sandbox_PunaLookdev_01_Ichu_Cojin.unity";
        const string DIR = "Assets/_Lookdev_Puna_Iteraciones/Composicion";
        const string ESCENA = DIR + "/Escenas/Jhovani_Sandbox_PunaLookdev_01_Composicion.unity";
        const string TD_SRC = "Assets/_Lookdev_Puna_Iteraciones/Bofedal/Terreno_Lookdev_Bofedal.asset";
        const string TD_COPIA = DIR + "/Terreno_Lookdev_Composicion.asset";
        const string MARRAM = "Assets/_Lookdev_Puna_Iteraciones/Marram_Grass/Prefabs/Marram_Var";
        const string COJIN = "Assets/_Lookdev_Puna_Iteraciones/Bofedal/Cojin";
        const string ROCA_ORIG = "Assets/_Proyecto/Terceros/PolyHaven/Resources/PH_Modelos/rock_09/rock_09_1k.fbx";
        const string ROCA_MAT = "Assets/_Lookdev_Puna_Iteraciones/Bofedal/Materiales/LDB_Piedra_rock_09.mat";
        const string RAIZ = "=== COMPOSICION ITERACION 05 (orilla sureste) ===";
        static readonly Vector2 C = new Vector2(2f, -12f), LAGUNA = new Vector2(-12f, -6f);
        const float MEDIO = 10f;
        static readonly string[] VARS_M = { "A", "B", "C", "D", "E", "F", "G", "H" };
        static readonly Dictionary<string, float> ALTO_M = new Dictionary<string, float>
        { {"A",1.194f},{"B",0.656f},{"C",0.332f},{"D",1.097f},{"E",1.168f},{"F",1.019f},{"G",0.782f},{"H",0.703f} };
        static readonly float[] RADIO_C = { 0.44f, 0.23f, 0.67f };
        static string Log => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Composicion"));

        static float SS(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        static float P(float x, float z) => Mathf.PerlinNoise(x, z);

        [MenuItem(MENU + "12. Composición: construir y capturar", priority = 41)]
        static void Construir()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Log);
            var sb = new StringBuilder($"Iteración 05 - composición ambiental orilla sureste ({System.DateTime.Now:yyyy-MM-dd HH:mm})\n");
            foreach (var d in new[] { DIR, DIR + "/Escenas", DIR + "/Capas", DIR + "/Materiales", DIR + "/Rocas", DIR + "/Prefabs" })
                if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));

            // ---- 0. roca optimizada (copia decimada en Blender del LOD0 de rock_09, el FBX original no se toca)
            var rocaPre = PrepararRoca(sb);

            // ---- 1. copia de la escena de la iteración 04
            AssetDatabase.DeleteAsset(ESCENA);
            if (!AssetDatabase.CopyAsset(ESC04, ESCENA)) { Debug.LogError("[Composicion] no se pudo copiar la escena"); return; }
            var esc = EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            var raices = esc.GetRootGameObjects();
            var lookdev = raices.First(r => r.name == "=== LOOKDEV PUNA 01 ===");
            var it03 = raices.First(r => r.name.StartsWith("=== BOFEDAL ITERACION 03"));
            var it04 = raices.First(r => r.name.StartsWith("=== COJIN ITERACION 04"));
            var t = lookdev.GetComponentsInChildren<Terrain>(true).OrderBy(x => x.terrainData.size.x).First();
            float nivel = lookdev.GetComponentsInChildren<Transform>(true).First(x => x.name == "Agua_Laguna").position.y;
            float Suelo(Vector2 p) => t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y;
            float Hw(Vector2 p) => Suelo(p) - nivel;
            Vector3 Normal(Vector2 p) => t.terrainData.GetInterpolatedNormal((p.x - t.transform.position.x) / t.terrainData.size.x, (p.y - t.transform.position.z) / t.terrainData.size.z);
            float Mascara(float x, float z)
            {
                float dx = Mathf.Abs(x - C.x), dz = Mathf.Abs(z - C.y);
                float r = Mathf.Pow(Mathf.Pow(dx, 4f) + Mathf.Pow(dz, 4f), 0.25f);
                float borde = MEDIO + 2.5f * (P(x * 0.11f + 40f, z * 0.11f - 13f) - 0.5f) * 2f;
                return 1f - SS(borde - 3.5f, borde + 1.5f, r);
            }

            var raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, esc);
            var cams = new GameObject("Camaras_Composicion").transform; cams.SetParent(raiz.transform, false);
            var dirL = (LAGUNA - C).normalized; var perp = new Vector2(-dirL.y, dirL.x);
            void Vista(string nombre, Vector2 pos, float h, Vector2 mira, float hm, float fov)
            {
                var cam = new GameObject("Vista_" + nombre).AddComponent<Camera>(); cam.transform.SetParent(cams, false);
                var p = new Vector3(pos.x, Mathf.Max(Suelo(pos), nivel) + h, pos.y);
                var m = new Vector3(mira.x, Mathf.Max(Suelo(mira), nivel) + hm, mira.y);
                cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(m - p));
                cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 12000f;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; cam.enabled = false;
            }
            // la cercana se coloca después, cuando se conocen los cojines; las otras tres ya
            Vista("2_Jugador", new Vector2(3.5f, -23.5f), 1.65f, new Vector2(-1.5f, -8f), 0f, 55f);
            Vista("3_Media", new Vector2(12f, -35f), 3.0f, new Vector2(0f, -10f), 0f, 40f);
            Vista("4_Panoramica", new Vector2(21f, -43f), 16f, new Vector2(-2f, -9f), 0f, 42f);

            // ---- 2. terreno: copia del TerrainData de la it03 y copias de sus capas con el color de las húmedas corregido
            AssetDatabase.DeleteAsset(TD_COPIA);
            AssetDatabase.CopyAsset(TD_SRC, TD_COPIA);
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_COPIA);
            var capas = td.terrainLayers.ToArray();
            // Las capas de pradera húmeda y bofedal usan ph_sparse_grass, cuyo color medio es (79,61,21) frente a (172,147,121) del pasto seco:
            // con remap <= 0,6 salían ~4 veces más oscuras (lineal) y formaban el halo negro. remap = min + textura * (max - min).
            var aclarar = new Dictionary<string, (Vector4 min, Vector4 max, float suav, float tile)>
            {
                { "LDB_Pradera_Humeda", (new Vector4(0.06f, 0.06f, 0.04f, 0f), new Vector4(1.21f, 1.55f, 1.2f, 1f), 0.08f, 4f) },
                { "LDB_Bofedal", (new Vector4(0.04f, 0.06f, 0.03f, 0f), new Vector4(0.94f, 1.55f, 1.2f, 1f), 0.20f, 2.2f) },
                { "LDB_Lodo_Orilla", (new Vector4(0.02f, 0.02f, 0.015f, 0f), new Vector4(0.44f, 0.39f, 0.31f, 1f), 0.40f, 1.6f) },
                { "LDB_Cojin_Bofedal", (new Vector4(0.03f, 0.04f, 0.03f, 0f), new Vector4(0.65f, 0.70f, 0.90f, 1f), 0.25f, 1.3f) },
                { "LDB_Lodo_Saturado", (new Vector4(0.03f, 0.025f, 0.02f, 0f), new Vector4(0.40f, 0.35f, 0.28f, 1f), 0.58f, 1.2f) },
            };
            for (int l = 0; l < capas.Length; l++)
            {
                string src = AssetDatabase.GetAssetPath(capas[l]);
                string dst = $"{DIR}/Capas/{capas[l].name.Replace("LDB_", "LDC_")}.terrainlayer";
                AssetDatabase.DeleteAsset(dst); AssetDatabase.CopyAsset(src, dst);
                var nl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(dst);
                if (aclarar.TryGetValue(capas[l].name, out var v))
                {
                    sb.AppendLine($"Capa {nl.name}: remapMin {capas[l].diffuseRemapMin} -> {v.min}, remapMax {capas[l].diffuseRemapMax} -> {v.max}, suavidad {capas[l].smoothness} -> {v.suav}, tile {capas[l].tileSize.x} -> {v.tile}");
                    nl.diffuseRemapMin = v.min; nl.diffuseRemapMax = v.max; nl.smoothness = v.suav; nl.tileSize = new Vector2(v.tile, v.tile); EditorUtility.SetDirty(nl);
                }
                capas[l] = nl;
            }
            td.terrainLayers = capas;
            t.terrainData = td; t.GetComponent<TerrainCollider>().terrainData = td;
            sb.AppendLine($"TerrainData: copia {TD_COPIA} (desde la it03); capas copiadas a {DIR}/Capas. Alturas sin cambios.");

            var rnd = new System.Random(20261205);
            float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            var comp = new GameObject("Elementos").transform; comp.SetParent(raiz.transform, false);

            // ---- 3. rocas: las 5 de la it03 se reemplazan por la copia optimizada en el mismo sitio; se añaden 3 en lo seco
            var gr = new GameObject("Rocas_Optimizadas").transform; gr.SetParent(comp, false);
            var rocas = new List<(Vector2 p, float r)>();
            var piedras03 = it03.transform.Find("Piedras_Bofedal");
            long trisRocaAntes = 0, trisRocaDesp = 0;
            var rocaMat = AssetDatabase.LoadAssetAtPath<Material>(ROCA_MAT);
            Quaternion corr = CorreccionEje(rocaPre);
            foreach (Transform s in piedras03)
            {
                var lgO = s.GetComponentInChildren<LODGroup>();
                trisRocaAntes += lgO ? TrisLOD(lgO.GetLODs()[0]) : s.GetComponentsInChildren<MeshFilter>().Sum(m => (long)m.sharedMesh.triangles.Length / 3);
                var b0 = Limites(s.gameObject);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(rocaPre, gr);
                go.transform.SetPositionAndRotation(s.position, s.rotation * corr); go.transform.localScale = s.localScale;
                var b1 = Limites(go);
                go.transform.position += b0.center - b1.center;   // mismo sitio aunque el pivote del FBX difiera
                go.name = "Roca_it03_" + s.GetSiblingIndex();
                trisRocaDesp += TrisLOD(go.GetComponent<LODGroup>().GetLODs()[0]);
                rocas.Add((new Vector2(b0.center.x, b0.center.z), Mathf.Max(b0.extents.x, b0.extents.z)));
            }
            piedras03.gameObject.SetActive(false);
            int nuevas = 0;
            for (int g = 0; g < 2000 && nuevas < 3; g++)
            {
                var p = C + new Vector2(R(-9f, 9f), R(-9.5f, -3f));
                if (Mascara(p.x, p.y) < 0.5f || LD.Humedad(p.x, p.y) > 0.32f || Hw(p) < 0.4f) continue;
                if (rocas.Any(q => Vector2.Distance(q.p, p) < 3.5f)) continue;
                float objetivo = nuevas == 0 ? 0.85f : R(0.35f, 0.6f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(rocaPre, gr); go.name = "Roca_nueva_" + nuevas;
                var n = Normal(p);
                go.transform.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, n), 0.7f) * Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f)) * corr;
                var b = Limites(go); go.transform.localScale *= objetivo / Mathf.Max(b.size.x, b.size.z);
                b = Limites(go);
                float hund = R(0.35f, 0.5f);
                go.transform.position += new Vector3(p.x - b.center.x, Suelo(p) - b.min.y - b.size.y * hund, p.y - b.center.z);
                trisRocaDesp += TrisLOD(go.GetComponent<LODGroup>().GetLODs()[0]);
                rocas.Add((p, objetivo * 0.5f)); nuevas++;
            }
            sb.AppendLine($"Rocas: 5 de la it03 reemplazadas en el mismo lugar por la copia optimizada + {nuevas} nuevas en el pajonal (0,35-0,85 m, hundidas 35-50 %). LOD0 dibujado: antes {trisRocaAntes} tris (5 rocas), ahora {trisRocaDesp} tris ({rocas.Count} rocas).");

            // ---- 4. cojines: colonias en el bofedal, con claros entre ellas; nunca más altos que el modelo
            var matC = AssetDatabase.LoadAssetAtPath<Material>(COJIN + "/Materiales/M_Cojin_Distichia_URP.mat");
            string matCp = DIR + "/Materiales/LDC_Cojin_Distichia.mat";
            AssetDatabase.DeleteAsset(matCp); AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(matC), matCp);
            var matC5 = AssetDatabase.LoadAssetAtPath<Material>(matCp);
            matC5.SetColor("_BaseColor", new Color(0.60f, 0.64f, 0.50f, 1f)); matC5.SetFloat("_Smoothness", 0.7f); EditorUtility.SetDirty(matC5);
            var preC = new[] { "A", "B", "C" }.Select(v => AssetDatabase.LoadAssetAtPath<GameObject>($"{COJIN}/Prefabs/Cojin_Distichia_{v}.prefab")).ToArray();
            var gc = new GameObject("Cojines").transform; gc.SetParent(comp, false);
            var cojines = new List<(Vector2 p, float r)>();
            int Var(float pa, float pb) { float x = (float)rnd.NextDouble(); return x < pa ? 0 : x < pa + pb ? 1 : 2; }
            var rech = new Dictionary<string, int>(); void Rech(string k) { rech.TryGetValue(k, out int n); rech[k] = n + 1; }
            bool PonerCojin(Vector2 p, int v, bool colonia, Vector2 centroCol)
            {
                if (Mascara(p.x, p.y) < 0.85f) { Rech("borde"); return false; }
                float sx = R(0.8f, 1.25f), sz = R(0.8f, 1.25f), sy = R(0.75f, 1.0f);
                float r = RADIO_C[v] * Mathf.Max(sx, sz);
                float min = Suelo(p), max = min;
                for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.85f; float y = Suelo(q); min = Mathf.Min(min, y); max = Mathf.Max(max, y); }
                float hw = min - nivel, m = LD.Humedad(p.x, p.y);
                if (hw < 0.015f || hw > 0.40f) { Rech("altura"); return false; }
                if (m < 0.5f) { Rech("seco"); return false; }
                if (max - min > 0.18f) { Rech("pendiente"); return false; }
                if (rocas.Any(q => Vector2.Distance(q.p, p) < q.r + r * 0.7f)) { Rech("roca"); return false; }
                foreach (var q in cojines)
                {
                    float d = Vector2.Distance(q.p, p);
                    bool mismaCol = colonia && Vector2.Distance(q.p, centroCol) < 2.2f;
                    if (mismaCol ? d < (q.r + r) * 0.5f : d < q.r + r + 0.9f) { Rech("separación"); return false; }
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(preC[v], gc);
                go.name = $"Cojin_{"ABC"[v]}_{cojines.Count:00}";
                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>()) mr.sharedMaterial = matC5;
                var incl = Quaternion.FromToRotation(Vector3.up, Normal(p));
                go.transform.SetPositionAndRotation(new Vector3(p.x, min - 0.025f, p.y), incl * Quaternion.Euler(0, R(0f, 360f), 0));
                go.transform.localScale = new Vector3(sx, sy, sz);
                cojines.Add((p, r)); return true;
            }
            var centros = new List<Vector2>(); var resumenCol = new List<int>();
            for (int g = 0; g < 4000 && centros.Count < 5; g++)
            {
                var p = C + new Vector2(R(-9f, 9f), R(-9f, 9f));
                if (Mascara(p.x, p.y) < 0.9f || LD.Humedad(p.x, p.y) < 0.6f || Hw(p) < 0.04f || Hw(p) > 0.3f) continue;
                if (centros.Any(q => Vector2.Distance(q, p) < 3.2f)) continue;
                centros.Add(p);
            }
            foreach (var cc in centros)
            {
                int quiero = 2 + rnd.Next(4), n = 0;
                for (int g = 0; g < 600 && n < quiero; g++)
                {
                    var a = R(0f, Mathf.PI * 2f); var d = R(0f, 1.3f);
                    if (PonerCojin(cc + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d, Var(0.45f, 0.3f), true, cc)) n++;
                }
                resumenCol.Add(n);
            }
            int sueltos = 0;
            for (int g = 0; g < 3000 && sueltos < 5; g++)
                if (PonerCojin(C + new Vector2(R(-9f, 9f), R(-9f, 9f)), Var(0.3f, 0.55f), false, Vector2.zero)) sueltos++;
            long trisC = gc.GetComponentsInChildren<MeshFilter>().Sum(m => (long)m.sharedMesh.triangles.Length / 3);
            sb.AppendLine($"Cojines: {cojines.Count} ({centros.Count} colonias de {string.Join("/", resumenCol)} + {sueltos} sueltos), escala vertical 0,75-1,0 (nunca más altos que el modelo), apoyados en la normal del terreno y hundidos 2,5 cm; {trisC} tris. Material copia {matCp}. Descartes: {string.Join(", ", rech.Select(kv => kv.Key + " " + kv.Value))}.");

            // ---- 5. pajonal: matas de Marram (provisional, no es Jarava ichu) en grupos con claros, solo en lo seco
            var gm = new GameObject("Pajonal_Marram_provisional").transform; gm.SetParent(comp, false);
            var preM = VARS_M.ToDictionary(v => v, v => AssetDatabase.LoadAssetAtPath<GameObject>($"{MARRAM}{v}.prefab"));
            var matas = new List<Vector2>(); int instM = 0; long tM0 = 0, tM1 = 0, tM2 = 0;
            void Mata(Vector2 p, float altoMata)
            {
                var mata = new GameObject($"Mata_{matas.Count:00}").transform; mata.SetParent(gm, false); mata.position = new Vector3(p.x, Suelo(p), p.y);
                double u = rnd.NextDouble(); int n = u < 0.35 ? 1 : u < 0.75 ? 2 + rnd.Next(2) : 4;
                var usadas = new HashSet<string>();
                for (int k = 0; k < n; k++)
                {
                    string v; int guard = 0; do v = VARS_M[rnd.Next(VARS_M.Length)]; while ((n > 1 && v == "C" || usadas.Contains(v)) && guard++ < 20);
                    usadas.Add(v);
                    float ang = R(0f, Mathf.PI * 2f), rad = k == 0 ? 0f : R(0.07f, 0.15f);
                    var q = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(preM[v], mata);
                    go.transform.position = new Vector3(q.x, Suelo(q) - R(0.015f, 0.03f), q.y);
                    go.transform.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Normal(q)), 0.5f) * Quaternion.Euler(R(-3f, 3f), R(0f, 360f), R(-3f, 3f));
                    float alto = altoMata * (k == 0 ? 1f : R(0.7f, 0.95f));
                    go.transform.localScale = Vector3.one * Mathf.Clamp(alto / ALTO_M[v], 0.5f, 1.25f);
                    var lods = go.GetComponent<LODGroup>().GetLODs(); tM0 += TrisLOD(lods[0]); tM1 += TrisLOD(lods[1]); tM2 += TrisLOD(lods[2]);
                    instM++;
                }
                matas.Add(p);
            }
            bool SecoOk(Vector2 p, float mMax) => Mascara(p.x, p.y) > 0.3f && LD.Humedad(p.x, p.y) < mMax && Hw(p) > 0.35f
                && !rocas.Any(q => Vector2.Distance(q.p, p) < q.r + 0.35f) && !cojines.Any(q => Vector2.Distance(q.p, p) < q.r + 0.8f);
            var grupos = new List<Vector2>();
            for (int g = 0; g < 8000 && grupos.Count < 7; g++)
            {
                var p = C + new Vector2(R(-10f, 10f), R(-10.5f, 10f));
                if (!SecoOk(p, 0.28f) || Mascara(p.x, p.y) < 0.35f || grupos.Any(q => Vector2.Distance(q, p) < 3.0f)) continue;
                grupos.Add(p);
            }
            foreach (var gp in grupos)
            {
                int quiero = 3 + rnd.Next(5), n = 0;
                for (int g = 0; g < 300 && n < quiero; g++)
                {
                    var a = R(0f, Mathf.PI * 2f); var p = gp + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R(0.2f, 1.5f);
                    if (!SecoOk(p, 0.3f) || matas.Any(q => Vector2.Distance(q, p) < R(0.45f, 0.7f))) continue;
                    Mata(p, R(0.4f, 0.9f)); n++;
                }
            }
            int borde = 0;   // pocas matas bajas sueltas, repartidas al azar en lo seco (no siguen la curva de humedad)
            for (int g = 0; g < 3000 && borde < 4; g++)
            {
                var p = C + new Vector2(R(-10f, 10f), R(-11f, 10f));
                if (!SecoOk(p, 0.34f) || matas.Any(q => Vector2.Distance(q, p) < 2.5f)) continue;
                Mata(p, R(0.3f, 0.55f)); borde++;
            }
            sb.AppendLine($"Pajonal: {matas.Count} matas de Marram ({grupos.Count} grupos + {borde} sueltas al azar en lo seco), {instM} instancias; tris si todo estuviera en LOD0 {tM0}, LOD1 {tM1}, LOD2 {tM2}. Es el Marram provisional existente, no Jarava ichu.");

            // ---- 6. suelo: transición agua - lodo saturado - barro - bofedal - pradera - pajonal, con manchas y claros
            int SR = td.alphamapResolution, NL = capas.Length;
            Vector3 tp = t.transform.position, ts = td.size;
            int i0 = Mathf.Max(0, Mathf.FloorToInt((C.x - MEDIO - 5f - tp.x) / ts.x * (SR - 1))), i1 = Mathf.Min(SR - 1, Mathf.CeilToInt((C.x + MEDIO + 5f - tp.x) / ts.x * (SR - 1)));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((C.y - MEDIO - 5f - tp.z) / ts.z * (SR - 1))), j1 = Mathf.Min(SR - 1, Mathf.CeilToInt((C.y + MEDIO + 5f - tp.z) / ts.z * (SR - 1)));
            int W = i1 - i0 + 1, H = j1 - j0 + 1;
            var alfa = td.GetAlphamaps(i0, j0, W, H);
            int idx(string n) { int k = System.Array.FindIndex(capas, c => c.name == "LDC_" + n); if (k < 0) throw new System.Exception("falta capa " + n); return k; }
            int LSeco = idx("Pajonal_Seco"), LPed = idx("Suelo_Pedregoso"), LPra = idx("Pradera_Humeda"), LBof = idx("Bofedal"), LOri = idx("Lodo_Orilla"), LCoj = idx("Cojin_Bofedal"), LSat = idx("Lodo_Saturado");
            var area = new double[NL]; double nArea = 0;
            // distancia (m) al agua más cercana (laguna y ojos de agua), hasta 3 m
            float tex = ts.x / (SR - 1); int RW = Mathf.CeilToInt(3f / tex);
            var agua = new bool[H, W];
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) agua[j, i] = td.GetInterpolatedHeight((i0 + i) / (SR - 1f), (j0 + j) / (SR - 1f)) + tp.y < nivel;
            var dAgua = new float[H, W];
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
            {
                float best = 3f;
                if (agua[j, i]) best = 0f;
                else for (int dj = -RW; dj <= RW; dj++) { int jj = j + dj; if (jj < 0 || jj >= H) continue; for (int di = -RW; di <= RW; di++) { int ii = i + di; if (ii < 0 || ii >= W || !agua[jj, ii]) continue; float d = Mathf.Sqrt(di * di + dj * dj) * tex; if (d < best) best = d; } }
                dAgua[j, i] = best;
            }
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
            {
                float x = tp.x + ts.x * (i0 + i) / (SR - 1f), z = tp.z + ts.z * (j0 + j) / (SR - 1f);
                float M = Mascara(x, z); if (M <= 0f) continue;
                float hw = td.GetInterpolatedHeight((i0 + i) / (SR - 1f), (j0 + j) / (SR - 1f)) + tp.y - nivel, m = LD.Humedad(x, z);
                float n1 = P(x * 0.22f + 7f, z * 0.22f - 3f), n2 = P(x * 0.9f + 1f, z * 0.9f + 5f), n3 = P(x * 2.1f - 4f, z * 2.1f + 2f);
                var w = new float[NL];
                if (hw < 0f) w[LSat] = 1f;
                else
                {
                    float dW = dAgua[j, i] + 0.25f * (n3 - 0.5f);
                    float mN = m + 0.18f * (n1 - 0.5f) + 0.08f * (n3 - 0.5f);
                    float sat = 1f - SS(0.1f, 0.45f + 0.7f * n1, dW);                                   // lodo saturado: 0,3-1,2 m desde el agua
                    float ori = (1f - SS(0.5f, 1.1f + 1.6f * n1, dW)) * (1f - sat) * (1f - 0.7f * SS(0.58f, 0.72f, mN)) * SS(0.3f, 0.6f, n2);   // barro a manchas
                    float bof = SS(0.50f, 0.64f, mN) * (1f - sat) * (1f - ori);
                    float claro = SS(0.66f, 0.78f, n2) * bof;                       // pozas y suelo desnudo dentro del bofedal
                    float pra = SS(0.28f, 0.45f, mN) * (1f - SS(0.55f, 0.68f, mN)) * (1f - sat) * (1f - ori);
                    float sec = (1f - SS(0.25f, 0.42f, mN)) * (1f - sat) * (1f - ori);
                    float ped = sec * SS(0.66f, 0.80f, P(x * 0.45f + 20f, z * 0.45f - 9f) + 0.2f * (n3 - 0.5f));
                    w[LSeco] = sec - ped; w[LPed] = ped; w[LPra] = pra; w[LBof] = bof - claro + 0.2f * claro; w[LOri] = ori; w[LSat] = sat + 0.8f * claro;
                    // contacto de cada cojín con el suelo: debajo, capa de cojín; alrededor, un anillo húmedo irregular
                    foreach (var q in cojines)
                    {
                        float d = Vector2.Distance(q.p, new Vector2(x, z)); if (d > q.r + 1f) continue;
                        float dentro = 1f - SS(0.7f * q.r, 0.95f * q.r, d);
                        float anillo = SS(0.6f * q.r, 0.95f * q.r, d) * (1f - SS(q.r + 0.15f, q.r + 0.55f + 0.25f * n3, d));
                        w[LCoj] += 2f * dentro; w[LSat] += 0.7f * anillo; w[LBof] += 0.6f * anillo;
                    }
                    // pie de las rocas: algo de suelo pedregoso alrededor
                    foreach (var q in rocas)
                    {
                        float d = Vector2.Distance(q.p, new Vector2(x, z));
                        w[LPed] += 0.8f * (1f - SS(q.r * 0.8f, q.r + 0.5f + 0.3f * n3, d));
                    }
                }
                float s = 0f; for (int l = 0; l < NL; l++) { w[l] = Mathf.Max(0f, w[l]); s += w[l]; }
                if (s <= 0f) continue;
                for (int l = 0; l < NL; l++) { alfa[j, i, l] = Mathf.Lerp(alfa[j, i, l], w[l] / s, M); if (M > 0.9f && hw >= 0f) area[l] += alfa[j, i, l]; }
                if (M > 0.9f && hw >= 0f) nArea++;
            }
            td.SetAlphamaps(i0, j0, alfa);
            EditorUtility.SetDirty(td); EditorUtility.SetDirty(t);
            sb.AppendLine($"Suelo repintado en un cuadro irregular (superelipse, borde con ruido y fundido de ~5 m) de {W}x{H} texeles ({ts.x / (SR - 1):F2} m/texel). Proporción en el interior emergido: " +
                          string.Join(", ", Enumerable.Range(0, NL).Where(l => area[l] / nArea > 0.005).Select(l => $"{capas[l].name.Replace("LDC_", "")} {100 * area[l] / nArea:F0} %")));

            // ---- 7. luz local: volumen local suave (solo dentro del cuadro y su fundido); el sol y el volumen global no se tocan
            string vp = DIR + "/Materiales/LDC_Volumen_Local.asset";
            AssetDatabase.DeleteAsset(vp);
            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            var ca = perfil.Add<ColorAdjustments>(true); ca.postExposure.Override(0.25f);
            var smh = perfil.Add<ShadowsMidtonesHighlights>(true); smh.shadows.Override(new Vector4(1f, 1f, 1f, 0.04f));
            AssetDatabase.CreateAsset(perfil, vp);
            foreach (var c in perfil.components) AssetDatabase.AddObjectToAsset(c, perfil);
            var vgo = new GameObject("Volumen_Local_Orilla"); vgo.transform.SetParent(raiz.transform, false);
            vgo.transform.position = new Vector3(C.x, nivel + 4f, C.y);
            var box = vgo.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(2 * MEDIO + 2f, 12f, 2 * MEDIO + 2f);
            var vol = vgo.AddComponent<Volume>(); vol.isGlobal = false; vol.blendDistance = 8f; vol.priority = 5f; vol.sharedProfile = perfil;
            sb.AppendLine("Luz local: Volume local (caja 22 x 12 x 22 m, fundido 8 m, prioridad 5): postExposure 0,25 (global 0,15) y sombras +0,04. Solo afecta a cámaras dentro de la caja o su fundido.");

            // ---- 8. vista cercana (frente a la colonia más próxima al agua) y capturas antes/después
            var col = cojines.OrderBy(q => Hw(q.p)).FirstOrDefault().p;
            if (col == Vector2.zero) col = C;
            var haciaSeco = -dirL;
            Vista("1_Cercana", col + haciaSeco * 1.6f + perp * 0.4f, 0.9f, col - haciaSeco * 0.6f, 0f, 55f);
            cams.Find("Vista_1_Cercana").SetAsFirstSibling();

            // "antes" = estado de la iteración 04 en estas mismas vistas
            var aplicar = new System.Action<bool>(despues =>
            {
                comp.gameObject.SetActive(despues); vgo.SetActive(despues);
                piedras03.gameObject.SetActive(!despues);
                it04.transform.Find("Cojines").gameObject.SetActive(!despues);
                var tdUsar = despues ? td : AssetDatabase.LoadAssetAtPath<TerrainData>(TD_SRC);
                t.terrainData = tdUsar; t.GetComponent<TerrainCollider>().terrainData = tdUsar;
            });
            aplicar(false);
            foreach (Transform v in cams) DiagnosticoComposicion.Render(v.GetComponent<Camera>(), Path.Combine(Log, $"antes_it04_{v.name.Replace("Vista_", "")}.png"), 1920, 1080);
            aplicar(true);
            foreach (Transform v in cams) DiagnosticoComposicion.Render(v.GetComponent<Camera>(), Path.Combine(Log, $"despues_it05_{v.name.Replace("Vista_", "")}.png"), 1920, 1080);
            vgo.SetActive(false);
            DiagnosticoComposicion.Render(cams.Find("Vista_2_Jugador").GetComponent<Camera>(), Path.Combine(Log, "despues_it05_2_Jugador_sin_volumen_local.png"), 1920, 1080);
            vgo.SetActive(true);
            it04.transform.Find("Cojines").gameObject.SetActive(false);   // reemplazados por los de la composición

            // medición en Play (se activa con el menú 13)
            var med = new GameObject("Medicion_Composicion"); med.transform.SetParent(raiz.transform, false);
            var mc = med.AddComponent<Camera>(); mc.depth = 10; mc.nearClipPlane = 0.03f; mc.farClipPlane = 12000f; mc.enabled = false;
            mc.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var mic = med.AddComponent<MedicionComposicion>(); mic.vistas = cams; mic.objetos = comp.gameObject; med.SetActive(false);

            EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Path.Combine(Log, "composicion.txt"), sb.ToString());
            Debug.Log("[Composicion] CONSTRUCCION_OK\n" + sb);
        }

        static GameObject PrepararRoca(StringBuilder sb)
        {
            string rf = DIR + "/Rocas/rock_09_opt.fbx";
            var mi = (ModelImporter)AssetImporter.GetAtPath(rf);
            mi.globalScale = 1f; mi.useFileScale = true; mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false; mi.importCameras = false; mi.importLights = false; mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.SaveAndReimport();
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(rf);
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ROCA_MAT);
            var rs = tmp.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray();
            foreach (var r in rs) r.sharedMaterial = mat;
            rs[2].shadowCastingMode = ShadowCastingMode.Off;
            var lg = tmp.GetComponent<LODGroup>(); if (!lg) lg = tmp.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(0.10f, new Renderer[] { rs[0] }), new LOD(0.035f, new Renderer[] { rs[1] }), new LOD(0.006f, new Renderer[] { rs[2] }) });
            lg.RecalculateBounds();
            var pre = PrefabUtility.SaveAsPrefabAsset(tmp, DIR + "/Prefabs/Roca_rock_09_opt.prefab");
            Object.DestroyImmediate(tmp);
            var orig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ROCA_ORIG));
            var lgo = orig.GetComponent<LODGroup>();
            string lodsO = lgo ? string.Join(" / ", lgo.GetLODs().Select(l => $"{l.screenRelativeTransitionHeight:F3}:{TrisLOD(l)}")) : "sin LODGroup";
            Object.DestroyImmediate(orig);
            sb.AppendLine($"Roca original rock_09_1k: LODGroup {lodsO} (umbral:tris). Optimizada: " + string.Join(" / ", pre.GetComponent<LODGroup>().GetLODs().Select(l => $"{l.screenRelativeTransitionHeight:F3}:{TrisLOD(l)}")) + "; LOD2 sin sombra.");
            return pre;
        }

        // la copia exportada desde Blender puede llegar con otros ejes: se busca la rotación que iguala las proporciones del LOD0 original
        static Quaternion CorreccionEje(GameObject rocaPre)
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ROCA_ORIG));
            var bo = o.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).First().bounds.size;
            Object.DestroyImmediate(o);
            Quaternion mejor = Quaternion.identity; float err = float.MaxValue;
            foreach (var e in new[] { Vector3.zero, new Vector3(-90, 0, 0), new Vector3(90, 0, 0), new Vector3(0, 0, 90), new Vector3(0, 0, -90), new Vector3(180, 0, 0) })
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(rocaPre); g.transform.rotation = Quaternion.Euler(e);
                var b = g.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).First().bounds.size;
                Object.DestroyImmediate(g);
                float d = (b - bo).magnitude; if (d < err) { err = d; mejor = Quaternion.Euler(e); }
            }
            Debug.Log($"[Composicion] corrección de ejes de la roca: {mejor.eulerAngles}, error {err:F4} m");
            return mejor;
        }

        static long TrisLOD(LOD l) => l.renderers.Where(r => r).Sum(r => { var mf = r.GetComponent<MeshFilter>(); return mf && mf.sharedMesh ? (long)mf.sharedMesh.triangles.Length / 3 : 0; });
        static Bounds Limites(GameObject go) { var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

        [MenuItem(MENU + "13. Composición: medir en Play", priority = 42)]
        static void Medir()
        {
            if (SceneManager.GetActiveScene().path != ESCENA) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single); }
            SessionState.SetBool("Composicion_Medir", true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void Enganchar()
        {
            EditorApplication.playModeStateChanged += e =>
            {
                if (e != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Composicion_Medir", false)) return;
                SessionState.SetBool("Composicion_Medir", false);
                var raiz = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name == RAIZ);
                var med = raiz ? raiz.transform.Find("Medicion_Composicion") : null;
                if (med) med.gameObject.SetActive(true);
            };
        }
    }
}

#endif
