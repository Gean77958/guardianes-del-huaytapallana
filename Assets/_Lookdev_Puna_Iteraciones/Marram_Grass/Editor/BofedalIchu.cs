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
    /// Lookdev Puna 01, iteración 03: borde de laguna y bofedal en un área de ~10 x 10 m, SOLO en la copia privada
    /// Jhovani_Sandbox_PunaLookdev_01_Ichu. Usa una COPIA del TerrainData y copias de las TerrainLayers y materiales
    /// (en _Lookdev_Puna_Iteraciones/Bofedal); el terreno, capas y materiales del lookdev original no se tocan.
    /// No usa modelos de planta: no hay en el proyecto un modelo apropiado de planta en cojín (Distichia muscoides).
    /// </summary>
    public static class BofedalIchu
    {
        const string ESCENA = "Assets/_Lookdev_Puna_Iteraciones/Marram_Grass/Escenas/Jhovani_Sandbox_PunaLookdev_01_Ichu.unity";
        const string DIRB = "Assets/_Lookdev_Puna_Iteraciones/Bofedal";
        const string TD_ORIGINAL = "Assets/_Proyecto/Ambientacion/Lookdev_Puna_01/Terreno_Lookdev.asset";
        const string TD_COPIA = DIRB + "/Terreno_Lookdev_Bofedal.asset";
        const string LDDIR = "Assets/_Proyecto/Ambientacion/Lookdev_Puna_01";
        const string PH = "Assets/_Proyecto/Terceros/PolyHaven";
        const string RAIZ_LOOKDEV = "=== LOOKDEV PUNA 01 ===";
        const string RAIZ = "=== BOFEDAL ITERACION 03 (borde de laguna) ===";
        static readonly Vector2 LAGUNA = new Vector2(-12f, -6f);
        static string Log => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Bofedal"));

        [MenuItem("Guardianes/Arte/Microprototipo Ichu (privado)/8. Bofedal: construir y capturar antes-después", priority = 20)]
        static void Construir()
        {
            if (EditorSceneManager.GetActiveScene().path != ESCENA)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            }
            var esc = SceneManager.GetActiveScene();
            var lookdev = esc.GetRootGameObjects().FirstOrDefault(r => r.name == RAIZ_LOOKDEV);
            var t = lookdev.GetComponentsInChildren<Terrain>(true).OrderBy(x => x.terrainData.size.x).First();
            var tdOrig = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_ORIGINAL);
            var sb = new StringBuilder("Iteración 03 - bofedal y borde de laguna (copia privada)\n");

            // repetible: vuelve al terreno original antes de rehacer la copia
            foreach (var r in esc.GetRootGameObjects()) if (r.name == RAIZ) Object.DestroyImmediate(r);
            if (t.terrainData != tdOrig) { t.terrainData = tdOrig; t.GetComponent<TerrainCollider>().terrainData = tdOrig; }
            Directory.CreateDirectory(Log);
            foreach (var d in new[] { DIRB, DIRB + "/Capas", DIRB + "/Materiales" })
                if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));

            var agua = lookdev.GetComponentsInChildren<Transform>(true).First(x => x.name == "Agua_Laguna");
            float nivel = agua.position.y;
            Vector3 tp = t.transform.position, ts = tdOrig.size;
            float Suelo(TerrainData td, float x, float z) => td.GetInterpolatedHeight((x - tp.x) / ts.x, (z - tp.z) / ts.z) + tp.y;

            // ---- 1. área: orilla + bofedal + pajonal dentro de ~10 m
            Vector2 c = Vector2.zero; float mejor = float.MaxValue;
            for (float cx = -12; cx <= 22; cx += 1f) for (float cz = -28; cz <= 8; cz += 1f)
            {
                int n = 0, w = 0, cj = 0, sec = 0;
                for (float dx = -5; dx <= 5; dx += 0.5f) for (float dz = -5; dz <= 5; dz += 0.5f)
                {
                    float x = cx + dx, z = cz + dz; n++;
                    float hw = Suelo(tdOrig, x, z) - nivel, m = LD.Humedad(x, z);
                    if (hw < 0) w++; else if (m > 0.55f) cj++; else if (m < 0.25f) sec++;
                }
                float fw = w / (float)n, fc = cj / (float)n, fs = sec / (float)n;
                float s = Mathf.Abs(fw - 0.18f) + Mathf.Abs(fc - 0.42f) + Mathf.Abs(fs - 0.25f);
                if (s < mejor) { mejor = s; c = new Vector2(cx, cz); }
            }
            sb.AppendLine($"Área elegida: centro ({c.x:F0}, {c.y:F0}); radio irregular 5-7 m con borde difuso (no rectangular). Nivel del agua {nivel:F2} m.");
            var dirL = (LAGUNA - c).normalized; var perp = new Vector2(-dirL.y, dirL.x);

            var raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, esc);
            var cams = new GameObject("Camaras_Bofedal").transform; cams.SetParent(raiz.transform, false);
            // orilla: punto sobre la línea hacia la laguna donde el suelo queda a ~10 cm sobre el agua
            Vector2 orilla = c; for (float k = 0; k < 9; k += 0.1f) { var p = c + dirL * k; if (Suelo(tdOrig, p.x, p.y) - nivel < 0.1f) { orilla = p; break; } }
            void Vista(string nombre, Vector2 pos, float h, Vector2 mira, float hm, float fov)
            {
                var cam = new GameObject("Vista_" + nombre).AddComponent<Camera>(); cam.transform.SetParent(cams, false);
                var p = new Vector3(pos.x, Suelo(tdOrig, pos.x, pos.y) + h, pos.y);
                var m = new Vector3(mira.x, Mathf.Max(Suelo(tdOrig, mira.x, mira.y), nivel) + hm, mira.y);
                cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(m - p));
                cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 12000f;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; cam.enabled = false;
            }
            Vista("1_Cercana", orilla - dirL * 2.6f + perp * 0.9f, 0.95f, orilla + dirL * 0.6f, 0.05f, 55f);
            Vista("2_Jugador", c - dirL * 5.5f + perp * 0.5f, 1.65f, c + dirL * 3f, 0.1f, 55f);
            Vista("3_Media", c - dirL * 16f + perp * 5f, 2.2f, c + dirL * 1f, 0.3f, 40f);
            Vista("4_Panoramica", c - dirL * 22f + perp * 9f, 10f, c + dirL * 2f, 0f, 45f);
            foreach (Transform v in cams) Render(v.GetComponent<Camera>(), Path.Combine(Log, "antes_" + v.name.Replace("Vista_", "") + ".png"));

            // ---- 2. copia del TerrainData con más resolución (1025 alturas, 1024 splat: ~0,23 m por texel)
            AssetDatabase.DeleteAsset(TD_COPIA);
            AssetDatabase.CopyAsset(TD_ORIGINAL, TD_COPIA);
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_COPIA);
            int hr0 = tdOrig.heightmapResolution, sr0 = tdOrig.alphamapResolution, nl0 = tdOrig.terrainLayers.Length;
            var h0 = tdOrig.GetHeights(0, 0, hr0, hr0); var a0 = tdOrig.GetAlphamaps(0, 0, sr0, sr0);
            const int HR = 1025, SR = 1024;
            td.heightmapResolution = HR; td.size = ts;
            var h = new float[HR, HR];
            for (int j = 0; j < HR; j++) for (int i = 0; i < HR; i++) h[j, i] = Bilineal(h0, hr0, i / (HR - 1f), j / (HR - 1f));

            // capas: copias independientes de las seis del lookdev + dos nuevas solo para el bofedal
            var capas = new TerrainLayer[8];
            for (int l = 0; l < nl0; l++)
            {
                var src = AssetDatabase.GetAssetPath(tdOrig.terrainLayers[l]);
                var dst = $"{DIRB}/Capas/{Path.GetFileNameWithoutExtension(src).Replace("LD_", "LDB_")}.terrainlayer";
                AssetDatabase.DeleteAsset(dst); AssetDatabase.CopyAsset(src, dst); capas[l] = AssetDatabase.LoadAssetAtPath<TerrainLayer>(dst);
            }
            Texture2D Tx(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/Texturas/ph_{n}.jpg");
            TerrainLayer Nueva(string nombre, string tex, float tile, Vector4 remap, float suav)
            {
                string p = $"{DIRB}/Capas/{nombre}.terrainlayer"; AssetDatabase.DeleteAsset(p);
                var tl = new TerrainLayer { diffuseTexture = Tx(tex + "_diff_2k"), normalMapTexture = Tx(tex + "_nor_gl_2k"), tileSize = new Vector2(tile, tile), smoothness = suav, metallic = 0f, diffuseRemapMax = remap, normalScale = 1f };
                AssetDatabase.CreateAsset(tl, p); return tl;
            }
            // 6: tapiz de cojín (textura de césped corto con piedrecillas, oscurecida a verde de bofedal; es textura, no la planta)
            capas[6] = Nueva("LDB_Cojin_Bofedal", "rocky_terrain_02", 1.3f, new Vector4(0.38f, 0.44f, 0.25f, 1f), 0.25f);
            // 7: lodo saturado del borde y de los ojos de agua
            capas[7] = Nueva("LDB_Lodo_Saturado", "rocky_trail", 2.0f, new Vector4(0.30f, 0.26f, 0.20f, 1f), 0.5f);
            td.terrainLayers = capas;
            td.alphamapResolution = SR;
            var a = new float[SR, SR, 8];
            for (int j = 0; j < SR; j++) for (int i = 0; i < SR; i++)
            {
                float u = i / (SR - 1f), v = j / (SR - 1f);
                for (int l = 0; l < nl0; l++) a[j, i, l] = Bilineal3(a0, sr0, u, v, l);
            }

            // ---- 3. relieve: cojines planos y algo elevados, ojos de agua pequeños, solo dentro de la máscara irregular
            float Mascara(float x, float z)
            {
                float d = Vector2.Distance(new Vector2(x, z), c);
                float r = 5.4f + 1.8f * Mathf.PerlinNoise(x * 0.18f + 31f, z * 0.18f - 7f);
                return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f * r, r, d));
            }
            float Plateau(float x, float z) { float n = 0.65f * Mathf.PerlinNoise(x * 0.95f + 3f, z * 0.95f + 11f) + 0.35f * Mathf.PerlinNoise(x * 2.3f - 5f, z * 2.3f); return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.46f, 0.58f, n)); }
            var rnd = new System.Random(20261201);
            var ojos = new List<(Vector2 p, float r)>();
            for (int k = 0, guard = 0; k < 5 && guard < 400; guard++)
            {
                var p = c + new Vector2((float)rnd.NextDouble() * 9f - 4.5f, (float)rnd.NextDouble() * 9f - 4.5f);
                float hw = Suelo(tdOrig, p.x, p.y) - nivel;
                if (LD.Humedad(p.x, p.y) < 0.6f || hw < 0.03f || hw > 0.15f || Mascara(p.x, p.y) < 0.8f) continue;
                if (ojos.Any(o => Vector2.Distance(o.p, p) < 1.8f)) continue;
                ojos.Add((p, 0.45f + 0.5f * (float)rnd.NextDouble())); k++;
            }
            float OjoAgua(float x, float z)
            {
                float m = 0f;
                foreach (var o in ojos) { float d = Vector2.Distance(new Vector2(x, z), o.p) / (o.r * (0.8f + 0.4f * Mathf.PerlinNoise(x * 2f, z * 2f))); m = Mathf.Max(m, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, d))); }
                return m;
            }
            int cambiados = 0;
            for (int j = 0; j < HR; j++) for (int i = 0; i < HR; i++)
            {
                float x = tp.x + ts.x * i / (HR - 1f), z = tp.z + ts.z * j / (HR - 1f);
                float M = Mascara(x, z); if (M <= 0f) continue;
                float y = h[j, i] * ts.y + tp.y, hw = y - nivel, m = LD.Humedad(x, z);
                float zonaCojin = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.72f, m)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.12f, hw)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.45f, hw)));
                float micro = 0.025f * (Mathf.PerlinNoise(x * 3.1f, z * 3.1f + 9f) - 0.5f);
                float ny = y + M * (zonaCojin * 0.09f * Plateau(x, z) + micro * Mathf.Clamp01(hw * 4f));
                float oj = OjoAgua(x, z) * M;
                ny = Mathf.Lerp(ny, Mathf.Min(ny, nivel - 0.06f), oj);
                h[j, i] = (ny - tp.y) / ts.y; cambiados++;
            }
            td.SetHeights(0, 0, h);
            sb.AppendLine($"Relieve: {cambiados} vértices de alturas afectados; cojines elevados hasta 9 cm con techo plano; {ojos.Count} ojos de agua de {string.Join(", ", ojos.Select(o => (o.r * 2f).ToString("F1") + " m"))} de diámetro.");

            // ---- 4. texturas del suelo dentro de la máscara
            for (int j = 0; j < SR; j++) for (int i = 0; i < SR; i++)
            {
                float x = tp.x + ts.x * i / (SR - 1f), z = tp.z + ts.z * j / (SR - 1f);
                float M = Mascara(x, z); if (M <= 0f) continue;
                float hw = td.GetInterpolatedHeight(i / (SR - 1f), j / (SR - 1f)) + tp.y - nivel, m = LD.Humedad(x, z);
                float nB = Mathf.PerlinNoise(x * 0.4f + 50f, z * 0.4f), nC = Mathf.PerlinNoise(x * 1.7f - 20f, z * 1.7f + 4f);
                float sat = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.10f + 0.08f * nC, hw));
                float lodo = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.25f + 0.2f * nB, hw))) * (1f - sat);
                float zb = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.72f, m)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.45f, hw))) * (1f - sat) * (1f - lodo * 0.7f);
                float pl = Plateau(x, z);
                float cojin = zb * pl;
                float entre = zb * (1f - pl);                       // entre cojines: suelo encharcado y pasto ralo
                float prad = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.5f, m)) * (1f - zb) * (1f - sat) * (1f - lodo);
                float seco = Mathf.Clamp01(1f - sat - lodo - zb - prad);
                float piedra = seco * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.75f, nB + 0.25f * nC));
                var w = new float[8];
                w[0] = seco - piedra; w[1] = piedra; w[2] = prad; w[3] = entre * 0.7f; w[4] = lodo; w[6] = cojin; w[7] = sat + entre * 0.3f;
                float s = w.Sum(); if (s <= 0f) continue;
                // en lo seco se conserva el suelo original del lookdev: solo se repinta lo húmedo y el borde del agua
                float humedo = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.58f, Mathf.Max(m, 1f - hw / 0.45f)));
                float Me = M * humedo;
                for (int l = 0; l < 8; l++) a[j, i, l] = Mathf.Lerp(a[j, i, l], w[l] / s, Me);
            }
            td.SetAlphamaps(0, 0, a);
            t.terrainData = td; t.GetComponent<TerrainCollider>().terrainData = td;
            EditorUtility.SetDirty(td); EditorUtility.SetDirty(t);
            sb.AppendLine($"TerrainData: copia privada {TD_COPIA}; alturas {hr0}->{HR}, splat {sr0}->{SR} (~{ts.x / SR:F2} m por texel). Original intacto.");
            sb.AppendLine("Capas (copias en _Lookdev_Puna_Iteraciones/Bofedal/Capas): " + string.Join(", ", capas.Select(x => $"{x.name} [{x.diffuseTexture.name}, tile {x.tileSize.x}, suav {x.smoothness}]")));

            // ---- 5. piedras pequeñas semienterradas (Poly Haven, materiales copiados)
            var gp = new GameObject("Piedras_Bofedal").transform; gp.SetParent(raiz.transform, false);
            var piedras = new[] { ("rock_09", $"{LDDIR}/LD_Roca_rock_09.mat") };
            var mats = new Dictionary<string, Material>(); long tris = 0; int puestas = 0;
            AssetDatabase.DeleteAsset($"{DIRB}/Materiales/LDB_Piedra_stone_01.mat");   // resto de la primera pasada
            foreach (var (id, mp) in piedras)
            {
                string dst = $"{DIRB}/Materiales/LDB_Piedra_{id}.mat"; AssetDatabase.DeleteAsset(dst);
                if (AssetDatabase.CopyAsset(mp, dst)) mats[id] = AssetDatabase.LoadAssetAtPath<Material>(dst);
            }
            for (int k = 0, guard = 0; k < 5 && guard < 600; guard++)
            {
                var p = c + new Vector2((float)rnd.NextDouble() * 10f - 5f, (float)rnd.NextDouble() * 10f - 5f);
                if (Mascara(p.x, p.y) < 0.6f) continue;
                float y = Suelo(td, p.x, p.y), hw = y - nivel, m = LD.Humedad(p.x, p.y);
                bool orillaOk = hw > -0.06f && hw < 0.25f, secoOk = m < 0.3f;
                if (!(k < 3 ? orillaOk : secoOk)) continue;
                if (OjoAgua(p.x, p.y) > 0.1f) continue;
                string id = "rock_09";
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{PH}/Resources/PH_Modelos/{id}/{id}_1k.fbx"); if (fbx == null || !mats.ContainsKey(id)) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx, gp);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterial = mats[id]; tris += r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3; }
                go.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 20f - 10f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 20f - 10f);
                var b = Limites(go); float objetivo = 0.14f + 0.24f * (float)rnd.NextDouble();
                go.transform.localScale *= objetivo / Mathf.Max(b.size.x, b.size.z);
                b = Limites(go);
                go.transform.position += new Vector3(p.x - b.center.x, y - b.min.y - b.size.y * (0.35f + 0.2f * (float)rnd.NextDouble()), p.y - b.center.z);
                puestas++; k++;
            }
            sb.AppendLine($"Piedras: {puestas} (rock_09 de Poly Haven, 14-38 cm, hundidas 35-55 %), {tris} triángulos en total. Materiales copiados: {string.Join(", ", mats.Values.Select(x => x.name))}.");
            sb.AppendLine("Vegetación: no se añadió ninguna planta. Marram Grass sin cambios (mismo número de matas). Instanciado experimental apagado.");

            foreach (Transform v in cams) Render(v.GetComponent<Camera>(), Path.Combine(Log, "despues_" + v.name.Replace("Vista_", "") + ".png"));
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
            File.WriteAllText(Path.Combine(Log, "bofedal.txt"), sb.ToString());
            Debug.Log("[Ichu] BOFEDAL_OK\n" + sb);
        }

        static float Bilineal(float[,] m, int n, float u, float v)
        {
            float fx = u * (n - 1), fy = v * (n - 1); int x0 = Mathf.Min((int)fx, n - 2), y0 = Mathf.Min((int)fy, n - 2); float tx = fx - x0, ty = fy - y0;
            return Mathf.Lerp(Mathf.Lerp(m[y0, x0], m[y0, x0 + 1], tx), Mathf.Lerp(m[y0 + 1, x0], m[y0 + 1, x0 + 1], tx), ty);
        }
        static float Bilineal3(float[,,] m, int n, float u, float v, int l)
        {
            float fx = u * (n - 1), fy = v * (n - 1); int x0 = Mathf.Min((int)fx, n - 2), y0 = Mathf.Min((int)fy, n - 2); float tx = fx - x0, ty = fy - y0;
            return Mathf.Lerp(Mathf.Lerp(m[y0, x0, l], m[y0, x0 + 1, l], tx), Mathf.Lerp(m[y0 + 1, x0, l], m[y0 + 1, x0 + 1, l], tx), ty);
        }
        static Bounds Limites(GameObject go) { var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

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
