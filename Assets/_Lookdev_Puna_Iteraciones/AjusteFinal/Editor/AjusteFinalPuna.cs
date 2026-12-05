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
    /// Iteración 06: acabado ambiental sobre una copia independiente de la escena de la iteración 05.
    /// Copias nuevas de escena, TerrainData y capas en _Lookdev_Puna_Iteraciones/AjusteFinal. Nada de las iteraciones anteriores se modifica.
    /// </summary>
    public static class AjusteFinalPuna
    {
        const string MENU = "Guardianes/Arte/Microprototipo Ichu (privado)/";
        const string ESC05 = "Assets/_Lookdev_Puna_Iteraciones/Composicion/Escenas/Jhovani_Sandbox_PunaLookdev_01_Composicion.unity";
        const string TD05 = "Assets/_Lookdev_Puna_Iteraciones/Composicion/Terreno_Lookdev_Composicion.asset";
        const string DIR = "Assets/_Lookdev_Puna_Iteraciones/AjusteFinal";
        const string ESCENA = DIR + "/Escenas/Jhovani_Sandbox_PunaLookdev_01_Composicion_AjusteFinal.unity";
        const string TD06 = DIR + "/Terreno_Lookdev_AjusteFinal.asset";
        const string RAIZ05 = "=== COMPOSICION ITERACION 05 (orilla sureste) ===";
        static readonly Vector2 C = new Vector2(2f, -12f);
        const float MEDIO = 10f;
        static string Log => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_AjusteFinal"));
        static float SS(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        static float P(float x, float z) => Mathf.PerlinNoise(x, z);
        static float Mascara(float x, float z)
        {
            float dx = Mathf.Abs(x - C.x), dz = Mathf.Abs(z - C.y);
            float r = Mathf.Pow(Mathf.Pow(dx, 4f) + Mathf.Pow(dz, 4f), 0.25f);
            float borde = MEDIO + 2.5f * (P(x * 0.11f + 40f, z * 0.11f - 13f) - 0.5f) * 2f;
            return 1f - SS(borde - 3.5f, borde + 1.5f, r);
        }

        [MenuItem(MENU + "15. Ajuste final: construir y capturar", priority = 60)]
        static void Construir()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Log);
            var sb = new StringBuilder($"Iteración 06 - ajuste final ({System.DateTime.Now:yyyy-MM-dd HH:mm})\n");
            foreach (var d in new[] { DIR + "/Escenas", DIR + "/Capas", DIR + "/Materiales", DIR + "/Prefabs" })
                if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));

            // ---- recursos: kunkuna v2 y barro fino
            TextureImporter Tex(string ruta, bool srgb, bool normal, bool alfa)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = srgb;
                ti.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.alphaIsTransparency = false;
                ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 4;
                ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport(); return ti;
            }
            string K = DIR + "/Kunkuna", B = DIR + "/Barro";
            Tex(K + "/T_Kunkuna_v2_BaseColor.png", true, false, true); Tex(K + "/T_Kunkuna_v2_Normal.png", false, true, false); Tex(K + "/T_Kunkuna_v2_MetalSuavidad.png", false, false, true);
            Tex(B + "/T_Barro_Fino_BaseColor.png", true, false, false); Tex(B + "/T_Barro_Fino_Normal.png", false, true, false);
            Texture2D T(string r) => AssetDatabase.LoadAssetAtPath<Texture2D>(r);

            string mp = DIR + "/Materiales/M_Kunkuna_v2_URP.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
            mat.SetTexture("_BaseMap", T(K + "/T_Kunkuna_v2_BaseColor.png")); mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", T(K + "/T_Kunkuna_v2_Normal.png")); mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", T(K + "/T_Kunkuna_v2_MetalSuavidad.png")); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 0.7f); mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.5f); mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest; mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.enableInstancing = true; EditorUtility.SetDirty(mat);
            var preK = new Dictionary<char, GameObject>();
            foreach (var v in "ABC")
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath($"{K}/Kunkuna_v2_{v}.fbx");
                mi.globalScale = 1f; mi.useFileScale = true; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false;
                mi.importCameras = false; mi.importLights = false; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.SaveAndReimport();
                var tmp = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{K}/Kunkuna_v2_{v}.fbx"));
                foreach (var r in tmp.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
                preK[v] = PrefabUtility.SaveAsPrefabAsset(tmp, $"{DIR}/Prefabs/Kunkuna_v2_{v}.prefab"); Object.DestroyImmediate(tmp);
                var me = preK[v].GetComponentInChildren<MeshFilter>().sharedMesh;
                sb.AppendLine($"Kunkuna v2 {v}: {me.triangles.Length / 3} tris, {me.vertexCount} verts, límites {me.bounds.size}, 1 submalla (atlas con recorte por alfa).");
            }

            // ---- 1. copia de la escena de la iteración 05 y capturas "antes"
            AssetDatabase.DeleteAsset(ESCENA);
            if (!AssetDatabase.CopyAsset(ESC05, ESCENA)) { Debug.LogError("[AjusteFinal] no se pudo copiar la escena"); return; }
            var esc = EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            var raices = esc.GetRootGameObjects();
            var lookdev = raices.First(r => r.name == "=== LOOKDEV PUNA 01 ===");
            var raiz = raices.First(r => r.name == RAIZ05);
            raiz.name = "=== AJUSTE FINAL ITERACION 06 (orilla sureste) ===";
            var t = lookdev.GetComponentsInChildren<Terrain>(true).OrderBy(x => x.terrainData.size.x).First();
            float nivel = lookdev.GetComponentsInChildren<Transform>(true).First(x => x.name == "Agua_Laguna").position.y;
            var cams = raiz.transform.Find("Camaras_Composicion");
            foreach (Transform v in cams) DiagnosticoComposicion.Render(v.GetComponent<Camera>(), Path.Combine(Log, $"antes_it05_{v.name.Replace("Vista_", "")}.png"), 1920, 1080);

            // ---- 5. luz: se quita el volumen local (el asset de la it05 se conserva)
            var vol = raiz.transform.Find("Volumen_Local_Orilla");
            if (vol) { Object.DestroyImmediate(vol.gameObject); sb.AppendLine("Volumen local de la it05 quitado de esta escena (su asset sigue en Composicion). Sol, cielo y volumen global sin cambios."); }

            // ---- 4a. TerrainData: copia independiente y verificación antes de tocar alturas
            AssetDatabase.DeleteAsset(TD06);
            AssetDatabase.CopyAsset(TD05, TD06);
            var td05 = AssetDatabase.LoadAssetAtPath<TerrainData>(TD05);
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TD06);
            int HR = td.heightmapResolution, SR = td.alphamapResolution;
            var h05 = td05.GetHeights(0, 0, HR, HR); var h06 = td.GetHeights(0, 0, HR, HR);
            bool igual = td != td05 && td05.heightmapResolution == HR;
            for (int j = 0; j < HR && igual; j++) for (int i = 0; i < HR; i++) if (h05[j, i] != h06[j, i]) { igual = false; break; }
            if (!igual) { Debug.LogError("[AjusteFinal] la copia del TerrainData no es idéntica al original; me detengo"); return; }
            sb.AppendLine($"TerrainData: copia {TD06} verificada (objeto distinto, {HR}x{HR} alturas idénticas a {TD05}) antes de editar.");

            // capas: copias LDF_ de las 8; los dos lodos de rocky_trail se sustituyen por barro fino en sus mismas posiciones (siguen 8 capas)
            var capas = td.terrainLayers.ToArray();
            for (int l = 0; l < capas.Length; l++)
            {
                bool barro = capas[l].name == "LDC_Lodo_Orilla" || capas[l].name == "LDC_Lodo_Saturado";
                string nombre = barro ? (capas[l].name.EndsWith("Saturado") ? "LDF_Barro_Saturado" : "LDF_Barro_Fino") : capas[l].name.Replace("LDC_", "LDF_");
                string dst = $"{DIR}/Capas/{nombre}.terrainlayer";
                AssetDatabase.DeleteAsset(dst); AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(capas[l]), dst);
                var nl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(dst);
                if (barro)
                {
                    bool sat = capas[l].name.EndsWith("Saturado");
                    nl.diffuseTexture = T(B + "/T_Barro_Fino_BaseColor.png"); nl.normalMapTexture = T(B + "/T_Barro_Fino_Normal.png");
                    nl.tileSize = sat ? new Vector2(1.1f, 1.1f) : new Vector2(1.5f, 1.5f); nl.tileOffset = sat ? new Vector2(0.37f, 0.61f) : Vector2.zero;
                    nl.diffuseRemapMin = Vector4.zero;
                    nl.diffuseRemapMax = sat ? new Vector4(1.35f, 1.45f, 1.45f, 1f) : new Vector4(1.80f, 2.00f, 2.00f, 1f);
                    nl.smoothness = sat ? 0.62f : 0.36f; nl.normalScale = sat ? 0.6f : 0.9f; nl.metallic = 0f;
                    sb.AppendLine($"Capa {Path.GetFileName(dst)}: rocky_trail sustituida por T_Barro_Fino (derivada de rocky_trail sin grava), tile {nl.tileSize.x}, remapMax {nl.diffuseRemapMax}, suavidad {nl.smoothness}.");
                }
                EditorUtility.SetDirty(nl); capas[l] = nl;
            }
            td.terrainLayers = capas;
            t.terrainData = td; t.GetComponent<TerrainCollider>().terrainData = td;

            // ---- 4b. orilla: pendiente gradual dentro del área, sin cruzar el nivel del agua
            Vector3 tp = t.transform.position, ts = td.size;
            float paso = ts.x / (HR - 1);
            int i0 = Mathf.FloorToInt((C.x - MEDIO - 5f - tp.x) / paso), i1 = Mathf.CeilToInt((C.x + MEDIO + 5f - tp.x) / paso);
            int j0 = Mathf.FloorToInt((C.y - MEDIO - 5f - tp.z) / paso), j1 = Mathf.CeilToInt((C.y + MEDIO + 5f - tp.z) / paso);
            int W = i1 - i0 + 1, H = j1 - j0 + 1;
            var hh = td.GetHeights(i0, j0, W, H);
            float Hw(int j, int i) => hh[j, i] * ts.y + tp.y - nivel;
            var agua = new bool[H, W]; int aguaAntes = 0;
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { agua[j, i] = Hw(j, i) < 0f; if (agua[j, i]) aguaAntes++; }
            int RW = Mathf.CeilToInt(4f / paso);
            var dist = new float[H, W];
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
            {
                float best = 4f;
                for (int dj = -RW; dj <= RW; dj++) { int jj = j + dj; if (jj < 0 || jj >= H) continue; for (int di = -RW; di <= RW; di++) { int ii = i + di; if (ii < 0 || ii >= W || agua[jj, ii] == agua[j, i]) continue; float d = Mathf.Sqrt(di * di + dj * dj) * paso; if (d < best) best = d; } }
                dist[j, i] = agua[j, i] ? -best : best;
            }
            var nh = (float[,])hh.Clone(); float maxBaja = 0f, maxSube = 0f; int tocados = 0;
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
            {
                float x = tp.x + (i0 + i) * paso, z = tp.z + (j0 + j) * paso, M = Mascara(x, z); if (M <= 0f) continue;
                float hw = Hw(j, i), d = dist[j, i], nhw = hw;
                if (!agua[j, i] && d < 4f)
                {
                    float obj = 0.015f + 0.09f * d + 0.02f * d * d;
                    nhw = Mathf.Lerp(hw, Mathf.Max(0.012f, Mathf.Min(hw, obj)), (1f - SS(2.5f, 4f, d)) * M);
                }
                else if (agua[j, i] && d > -3f)
                {
                    float obj = -0.03f - 0.12f * -d - 0.03f * d * d;
                    nhw = Mathf.Lerp(hw, Mathf.Min(-0.02f, Mathf.Max(hw, obj)), (1f - SS(2f, 3f, -d)) * M);
                }
                if (nhw != hw) { tocados++; maxBaja = Mathf.Max(maxBaja, hw - nhw); maxSube = Mathf.Max(maxSube, nhw - hw); }
                nh[j, i] = (nhw + nivel - tp.y) / ts.y;
            }
            // suavizado ligero de la franja editada, conservando el lado del agua de cada punto
            var sm = (float[,])nh.Clone();
            for (int j = 2; j < H - 2; j++) for (int i = 2; i < W - 2; i++)
            {
                float x = tp.x + (i0 + i) * paso, z = tp.z + (j0 + j) * paso, M = Mascara(x, z);
                if (M <= 0f || Mathf.Abs(dist[j, i]) > 3.5f) continue;
                float s = 0f, wsum = 0f;
                for (int dj = -2; dj <= 2; dj++) for (int di = -2; di <= 2; di++) { float w = Mathf.Exp(-(di * di + dj * dj) / 2.5f); s += nh[j + dj, i + di] * w; wsum += w; }
                float v = Mathf.Lerp(nh[j, i], s / wsum, M);
                float vhw = v * ts.y + tp.y - nivel;
                if (agua[j, i]) vhw = Mathf.Min(vhw, -0.02f); else vhw = Mathf.Max(vhw, 0.012f);
                sm[j, i] = (vhw + nivel - tp.y) / ts.y;
            }
            int aguaDesp = 0; for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) if (sm[j, i] * ts.y + tp.y - nivel < 0f) aguaDesp++;
            // alturas viejas para reubicar objetos
            float SueloViejo(Vector2 p) => t.SampleHeight(new Vector3(p.x, 0, p.y)) + tp.y;
            var viejos = new Dictionary<Transform, float>();
            var elementos = raiz.transform.Find("Elementos");
            foreach (Transform r in elementos.Find("Rocas_Optimizadas")) viejos[r] = SueloViejo(new Vector2(r.position.x, r.position.z));
            foreach (Transform c in cams) viejos[c] = SueloViejo(new Vector2(c.position.x, c.position.z));
            td.SetHeights(i0, j0, sm);
            sb.AppendLine($"Orilla: {tocados} puntos de altura editados en el área ({paso:F2} m entre puntos); tierra rebajada hasta {maxBaja * 100:F0} cm y lecho elevado hasta {maxSube * 100:F0} cm cerca del borde. " +
                          $"Puntos bajo el agua en la ventana: {aguaAntes} antes, {aguaDesp} después (la forma de la laguna se conserva; ningún punto cambia de lado). Fuera del área no se tocó nada.");
            float Suelo(Vector2 p) => t.SampleHeight(new Vector3(p.x, 0, p.y)) + tp.y;
            Vector3 Normal(Vector2 p) => td.GetInterpolatedNormal((p.x - tp.x) / ts.x, (p.y - tp.z) / ts.z);
            foreach (var kv in viejos) kv.Key.position += Vector3.up * (Suelo(new Vector2(kv.Key.position.x, kv.Key.position.z)) - kv.Value);

            // ---- 2b. suelo: transición más gradual (desenfoque suave de las mezclas dentro del área)
            int a0 = Mathf.FloorToInt((C.x - MEDIO - 5f - tp.x) / ts.x * (SR - 1)), a1 = Mathf.CeilToInt((C.x + MEDIO + 5f - tp.x) / ts.x * (SR - 1));
            int b0 = Mathf.FloorToInt((C.y - MEDIO - 5f - tp.z) / ts.z * (SR - 1)), b1 = Mathf.CeilToInt((C.y + MEDIO + 5f - tp.z) / ts.z * (SR - 1));
            int AW = a1 - a0 + 1, AH = b1 - b0 + 1, NL = capas.Length;
            var al = td.GetAlphamaps(a0, b0, AW, AH);
            for (int pasada = 0; pasada < 2; pasada++)
            {
                var cp = (float[,,])al.Clone();
                for (int j = 1; j < AH - 1; j++) for (int i = 1; i < AW - 1; i++)
                {
                    float x = tp.x + ts.x * (a0 + i) / (SR - 1f), z = tp.z + ts.z * (b0 + j) / (SR - 1f), M = Mascara(x, z); if (M <= 0f) continue;
                    for (int l = 0; l < NL; l++)
                    {
                        float s = 0f; for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) s += cp[j + dj, i + di, l];
                        al[j, i, l] = Mathf.Lerp(cp[j, i, l], s / 9f, M);
                    }
                }
            }
            td.SetAlphamaps(a0, b0, al);
            EditorUtility.SetDirty(td); EditorUtility.SetDirty(t);
            sb.AppendLine("Suelo: mezclas de capas suavizadas dentro del área (2 pasadas 3x3, ~0,7 m) para un paso más gradual barro - pradera.");

            // ---- 1b. kunkuna v2 en lugar de la v1, mismo sitio, giro y escala
            var gc = elementos.Find("Cojines");
            var lista = gc.Cast<Transform>().ToList(); int movidos = 0;
            foreach (var c in lista)
            {
                char v = c.name.Length > 6 ? c.name[6] : 'A';
                var p = new Vector2(c.position.x, c.position.z);
                for (int k = 0; k < 6 && Suelo(p) - nivel < 0.015f; k++)
                { // si la orilla nueva lo deja demasiado bajo, se aleja 0,3 m del agua
                    var g = new Vector2(Suelo(p + Vector2.right * 0.3f) - Suelo(p - Vector2.right * 0.3f), Suelo(p + Vector2.up * 0.3f) - Suelo(p - Vector2.up * 0.3f));
                    p += (g.sqrMagnitude > 1e-6f ? g.normalized : Vector2.right) * 0.3f; if (k == 0) movidos++;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(preK[v], gc);
                go.name = c.name.Replace("Cojin_", "Kunkuna_v2_");
                float yaw = c.rotation.eulerAngles.y;
                go.transform.SetPositionAndRotation(new Vector3(p.x, Suelo(p) - 0.004f, p.y), Quaternion.FromToRotation(Vector3.up, Normal(p)) * Quaternion.Euler(0, yaw, 0));
                go.transform.localScale = c.localScale;
                Object.DestroyImmediate(c.gameObject);
            }
            long trisK = gc.GetComponentsInChildren<MeshFilter>().Sum(m => (long)m.sharedMesh.triangles.Length / 3);
            sb.AppendLine($"Kunkuna: {gc.childCount} cojines v1 sustituidos por la v2 (mismo sitio, giro y escala; {movidos} alejados 0,3-1,8 m del agua tras suavizar la orilla). {trisK} tris. El modelo v1 y sus prefabs no se tocaron.");

            // ---- 3. Marram: las mismas 32 matas, redistribuidas en lo seco sin seguir la curva de humedad
            var gm = elementos.Find("Pajonal_Marram_provisional");
            var matas = gm.Cast<Transform>().ToList();
            var rocas = elementos.Find("Rocas_Optimizadas").Cast<Transform>().Select(r => new Vector2(r.position.x, r.position.z)).ToList();
            var kuns = gc.Cast<Transform>().Select(r => new Vector2(r.position.x, r.position.z)).ToList();
            bool SecoOk(Vector2 p) => Mascara(p.x, p.y) > 0.2f && LD.Humedad(p.x, p.y) < 0.27f && Suelo(p) - nivel > 0.4f
                && rocas.All(r => Vector2.Distance(r, p) > 0.8f) && kuns.All(k => Vector2.Distance(k, p) > 1.2f);
            List<Vector2> mejor = null; float mejorFilas = float.MaxValue; int semMejor = 0;
            for (int sem = 0; sem < 120; sem++)
            {
                var rnd = new System.Random(5100 + sem); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
                var tamanos = new List<int> { 7, 5, 4, 4, 3, 3, 2, 1, 1, 1, 1 }; // 32
                var pts = new List<Vector2>(); var centros = new List<Vector2>(); bool ok = true;
                foreach (int n in tamanos)
                {
                    Vector2 cc = Vector2.zero; bool hall = false;
                    for (int g = 0; g < 3000 && !hall; g++) { cc = C + new Vector2(R(-10.5f, 10.5f), R(-11f, 10.5f)); hall = SecoOk(cc) && centros.All(q => Vector2.Distance(q, cc) > (n == 1 ? 1.5f : 2.4f)) && pts.All(q => Vector2.Distance(q, cc) > 1.0f); }
                    if (!hall) { ok = false; break; }
                    centros.Add(cc);
                    float ang = R(0f, Mathf.PI), ex = R(0.6f, 1.6f), ez = R(0.6f, 1.2f); int puestos = 0;
                    for (int g = 0; g < 800 && puestos < n; g++)
                    {
                        var o = new Vector2(R(-1f, 1f) * ex, R(-1f, 1f) * ez); o = new Vector2(o.x * Mathf.Cos(ang) - o.y * Mathf.Sin(ang), o.x * Mathf.Sin(ang) + o.y * Mathf.Cos(ang));
                        var p = puestos == 0 ? cc : cc + o;
                        if (!SecoOk(p) || pts.Any(q => Vector2.Distance(q, p) < R(0.45f, 0.7f))) continue;
                        pts.Add(p); puestos++;
                    }
                    if (puestos < n) { ok = false; break; }
                }
                if (!ok) continue;
                // índice de filas: para cada mata, sus vecinas a < 3 m; si hay 4+ y su nube es muy alargada, cuenta como fila
                float filas = 0f;
                foreach (var p in pts)
                {
                    var v = pts.Where(q => Vector2.Distance(q, p) < 3f).ToList(); if (v.Count < 4) continue;
                    var m = new Vector2(v.Average(q => q.x), v.Average(q => q.y));
                    float sxx = v.Average(q => (q.x - m.x) * (q.x - m.x)), szz = v.Average(q => (q.y - m.y) * (q.y - m.y)), sxz = v.Average(q => (q.x - m.x) * (q.y - m.y));
                    float tr = sxx + szz, det = sxx * szz - sxz * sxz, l1 = tr / 2 + Mathf.Sqrt(Mathf.Max(0, tr * tr / 4 - det)), l2 = tr / 2 - Mathf.Sqrt(Mathf.Max(0, tr * tr / 4 - det));
                    if (l1 / Mathf.Max(l2, 1e-4f) > 6f) filas++;
                }
                // además: dispersión de la humedad bajo las matas (si todas caen en la misma curva, la varianza es mínima)
                float mMedia = pts.Average(q => LD.Humedad(q.x, q.y)), mVar = pts.Average(q => (LD.Humedad(q.x, q.y) - mMedia) * (LD.Humedad(q.x, q.y) - mMedia));
                float puntaje = filas + (mVar < 0.0004f ? 10f : 0f);
                if (puntaje < mejorFilas) { mejorFilas = puntaje; mejor = pts; semMejor = sem; }
                if (puntaje == 0f) break;
            }
            if (mejor == null || mejor.Count != matas.Count) { Debug.LogError($"[AjusteFinal] no encontré sitio seco para las {matas.Count} matas; me detengo"); return; }
            var rndM = new System.Random(77);
            for (int k = 0; k < matas.Count; k++)
            {
                var mata = matas[k]; var viejo = mata.position; var p = mejor[k];
                float giro = (float)rndM.NextDouble() * 360f;
                var rot = Quaternion.Euler(0, giro, 0);
                var hijos = mata.Cast<Transform>().ToList();
                var datos = hijos.Select(h => (h, off: h.position - viejo, hund: SueloViejoSeguro(t, h.position, tp) - h.position.y)).ToList();
                mata.position = new Vector3(p.x, Suelo(p), p.y);
                foreach (var (h, off, hund) in datos)
                {
                    var o = rot * new Vector3(off.x, 0, off.z); var q = new Vector2(p.x + o.x, p.y + o.z);
                    h.position = new Vector3(q.x, Suelo(q) - Mathf.Clamp(hund, 0.01f, 0.04f), q.y);
                    h.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Normal(q)), 0.5f)
                               * Quaternion.Euler((float)rndM.NextDouble() * 6f - 3f, (float)rndM.NextDouble() * 360f, (float)rndM.NextDouble() * 6f - 3f);
                }
            }
            int inst = gm.GetComponentsInChildren<LODGroup>().Length;
            sb.AppendLine($"Marram: las mismas {matas.Count} matas ({inst} instancias, sin añadir ni quitar) redistribuidas en 11 grupos de 1 a 7 con forma, orientación y separación al azar, solo donde la humedad < 0,27; índice de filas {mejorFilas} (semilla {semAMejor(semMejor)}). Sigue siendo Marram provisional, no ichu.");

            // cámaras: misma altura sobre el suelo nuevo (ya ajustado arriba); medición en Play nueva con capturas
            var medViejo = raiz.transform.Find("Medicion_Composicion"); if (medViejo) Object.DestroyImmediate(medViejo.gameObject);
            var med = new GameObject("Medicion_AjusteFinal"); med.transform.SetParent(raiz.transform, false);
            var mc = med.AddComponent<Camera>(); mc.depth = 10; mc.nearClipPlane = 0.03f; mc.farClipPlane = 12000f; mc.enabled = false;
            mc.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var mic = med.AddComponent<MedicionAjusteFinal>(); mic.vistas = cams; mic.objetos = elementos.gameObject; med.SetActive(false);

            foreach (Transform v in cams) DiagnosticoComposicion.Render(v.GetComponent<Camera>(), Path.Combine(Log, $"despues_it06_{v.name.Replace("Vista_", "")}.png"), 1920, 1080);
            EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Path.Combine(Log, "ajuste_final.txt"), sb.ToString());
            Debug.Log("[AjusteFinal] CONSTRUCCION_OK\n" + sb);
        }

        static int semAMejor(int s) => 5100 + s;
        static float SueloViejoSeguro(Terrain t, Vector3 p, Vector3 tp) => t.SampleHeight(p) + tp.y;

        [MenuItem(MENU + "16. Ajuste final: Play, capturas y medición", priority = 61)]
        static void Medir()
        {
            if (SceneManager.GetActiveScene().path != ESCENA) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single); }
            SessionState.SetBool("AjusteFinal_Medir", true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void Enganchar()
        {
            EditorApplication.playModeStateChanged += e =>
            {
                if (e != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("AjusteFinal_Medir", false)) return;
                SessionState.SetBool("AjusteFinal_Medir", false);
                var raiz = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith("=== AJUSTE FINAL"));
                var med = raiz ? raiz.transform.Find("Medicion_AjusteFinal") : null;
                if (med) med.gameObject.SetActive(true);
            };
        }
    }
}

#endif
