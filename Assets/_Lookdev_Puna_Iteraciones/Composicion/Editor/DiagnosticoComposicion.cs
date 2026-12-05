#if GUARDIANES_LOOKDEV_PRIVADO   // Requiere Guardianes.EditorTools.LookdevPuna01 (herramienta privada que no está en el repositorio). Sin esa clase el proyecto no compila.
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
    /// <summary>Iteración 05: diagnóstico de solo lectura de la escena de la iteración 04 (no guarda nada).</summary>
    public static class DiagnosticoComposicion
    {
        const string ESC04 = "Assets/_Lookdev_Puna_Iteraciones/Bofedal/Cojin/Escenas/Jhovani_Sandbox_PunaLookdev_01_Ichu_Cojin.unity";
        static string Log => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Composicion"));

        [MenuItem("Guardianes/Arte/Microprototipo Ichu (privado)/11. Composición: diagnóstico (solo lectura)", priority = 40)]
        static void Diagnostico()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var esc = EditorSceneManager.OpenScene(ESC04, OpenSceneMode.Single);
            Directory.CreateDirectory(Log);
            var sb = new StringBuilder($"Diagnóstico iteración 05 ({System.DateTime.Now:yyyy-MM-dd HH:mm}) sobre {ESC04}\n\n");
            var raices = esc.GetRootGameObjects();
            sb.AppendLine("Raíces: " + string.Join(" | ", raices.Select(r => $"{r.name}{(r.activeSelf ? "" : " (inactiva)")}")));

            // luz y ambiente
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.AppendLine($"Luz {l.name} ({l.type}) activa={l.isActiveAndEnabled} int={l.intensity:F2} color={l.color} rot={l.transform.eulerAngles} sombras={l.shadows} fuerza={l.shadowStrength:F2} bias={l.shadowBias:F2} nbias={l.shadowNormalBias:F2}");
            sb.AppendLine($"RenderSettings: ambientMode={RenderSettings.ambientMode} ambientIntensity={RenderSettings.ambientIntensity} sky={RenderSettings.ambientSkyColor} eq={RenderSettings.ambientEquatorColor} ground={RenderSettings.ambientGroundColor} skybox={(RenderSettings.skybox ? RenderSettings.skybox.name : "ninguno")} sun={(RenderSettings.sun ? RenderSettings.sun.name : "ninguno")}");
            var sh = RenderSettings.ambientProbe; sb.AppendLine($"ambientProbe L0 (r,g,b) = {sh[0, 0]:F3}, {sh[1, 0]:F3}, {sh[2, 0]:F3}; reflexión por defecto: {RenderSettings.defaultReflectionMode} int={RenderSettings.reflectionIntensity}");
            sb.AppendLine($"Lightmapping: lightingSettings={(Lightmapping.TryGetLightingSettings(out var ls) ? ls.name : "ninguno")}, lightingDataAsset={(Lightmapping.lightingDataAsset ? Lightmapping.lightingDataAsset.name : "ninguno")}");
            sb.AppendLine($"Niebla: {RenderSettings.fog} {RenderSettings.fogMode} {RenderSettings.fogStartDistance}-{RenderSettings.fogEndDistance} {RenderSettings.fogColor}");
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                sb.Append($"Volume {v.name} global={v.isGlobal} prioridad={v.priority} peso={v.weight} perfil={(v.sharedProfile ? AssetDatabase.GetAssetPath(v.sharedProfile) : "-")}:");
                if (v.sharedProfile) foreach (var c in v.sharedProfile.components)
                {
                    sb.Append($" [{c.GetType().Name} activo={c.active}");
                    foreach (var p in c.parameters.Where(p => p.overrideState)) sb.Append($" {p.GetType().Name}={p.GetType().GetProperty("value")?.GetValue(p)}");
                    sb.Append("]");
                }
                sb.AppendLine();
            }

            // terreno y capas
            var lookdev = raices.First(r => r.name == "=== LOOKDEV PUNA 01 ===");
            foreach (var tt in lookdev.GetComponentsInChildren<Terrain>(true))
                sb.AppendLine($"Terreno {tt.name}: data={AssetDatabase.GetAssetPath(tt.terrainData)} tam={tt.terrainData.size} pos={tt.transform.position} alturas={tt.terrainData.heightmapResolution} splat={tt.terrainData.alphamapResolution} mat={(tt.materialTemplate ? tt.materialTemplate.name : "-")} pixelError={tt.heightmapPixelError} basemapDist={tt.basemapDistance} drawInstanced={tt.drawInstanced} detalles={tt.terrainData.detailPrototypes.Length} árboles={tt.terrainData.treePrototypes.Length}");
            var t = lookdev.GetComponentsInChildren<Terrain>(true).OrderBy(x => x.terrainData.size.x).First();
            var td = t.terrainData;
            for (int l = 0; l < td.terrainLayers.Length; l++)
            {
                var tl = td.terrainLayers[l];
                sb.AppendLine($"  capa {l} {tl.name} ({AssetDatabase.GetAssetPath(tl)}): dif={(tl.diffuseTexture ? tl.diffuseTexture.name : "-")} nor={(tl.normalMapTexture ? tl.normalMapTexture.name : "-")} tile={tl.tileSize} remapMin={tl.diffuseRemapMin} remapMax={tl.diffuseRemapMax} suav={tl.smoothness} normalScale={tl.normalScale}");
            }
            var agua = lookdev.GetComponentsInChildren<Transform>(true).First(x => x.name == "Agua_Laguna");
            float nivel = agua.position.y;
            var mr = agua.GetComponent<MeshRenderer>();
            sb.AppendLine($"Agua_Laguna pos={agua.position} escala={agua.localScale} mat={(mr ? mr.sharedMaterial.name : "-")} shader={(mr ? mr.sharedMaterial.shader.name : "-")}");
            foreach (Transform c in lookdev.transform) sb.AppendLine($"  hijo lookdev: {c.name} ({c.childCount} hijos) activo={c.gameObject.activeSelf}");

            // objetos de interés
            void Lista(string raiz)
            {
                var r = raices.FirstOrDefault(x => x.name == raiz); if (!r) return;
                foreach (Transform c in r.transform)
                {
                    var rs = c.GetComponentsInChildren<Renderer>(true);
                    if (rs.Length == 0) { sb.AppendLine($"  {raiz} / {c.name}: sin renderers, pos {c.position}"); continue; }
                    var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
                    long tris = c.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh).Sum(m => (long)m.sharedMesh.triangles.Length / 3);
                    sb.AppendLine($"  {raiz} / {c.name}: {rs.Length} renderers, {tris} tris (LOD incluidos), límites centro {b.center} tamaño {b.size}");
                }
            }
            foreach (var r in raices) Lista(r.name);

            // mapa cenital 70 x 70 m (0,1 m/px): agua, capa dominante, humedad, objetos
            const float X0 = -41f, Z0 = -43f, TAM = 70f; const int N = 700;
            var paleta = new[] { new Color(0.75f, 0.62f, 0.38f), new Color(0.55f, 0.52f, 0.48f), new Color(0.45f, 0.55f, 0.25f), new Color(0.25f, 0.40f, 0.15f), new Color(0.35f, 0.25f, 0.15f), new Color(0.40f, 0.40f, 0.42f), new Color(0.10f, 0.55f, 0.20f), new Color(0.20f, 0.13f, 0.08f) };
            var img = new Texture2D(N, N, TextureFormat.RGB24, false);
            int sr = td.alphamapResolution; var a = td.GetAlphamaps(0, 0, sr, sr); int nl = td.terrainLayers.Length;
            Vector3 tp = t.transform.position, ts = td.size;
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float x = X0 + TAM * i / N, z = Z0 + TAM * j / N;
                float u = (x - tp.x) / ts.x, v = (z - tp.z) / ts.z;
                float y = td.GetInterpolatedHeight(u, v) + tp.y;
                Color col;
                if (y < nivel) col = Color.Lerp(new Color(0.15f, 0.30f, 0.65f), new Color(0.05f, 0.10f, 0.35f), Mathf.Clamp01((nivel - y) / 0.6f));
                else
                {
                    int ai = Mathf.Clamp(Mathf.RoundToInt(u * (sr - 1)), 0, sr - 1), aj = Mathf.Clamp(Mathf.RoundToInt(v * (sr - 1)), 0, sr - 1);
                    col = Color.black; for (int l = 0; l < nl; l++) col += paleta[l % paleta.Length] * a[aj, ai, l];
                    float hw = y - nivel; col *= 0.75f + 0.25f * Mathf.Clamp01(hw / 1.5f);
                }
                float m = LD.Humedad(x, z);
                if (Mathf.Abs(m - 0.5f) < 0.012f || Mathf.Abs(m - 0.25f) < 0.012f) col = Color.white;
                if ((Mathf.Abs(x % 5f) < 0.05f) || (Mathf.Abs(z % 5f) < 0.05f)) col = Color.Lerp(col, Color.black, 0.35f);
                img.SetPixel(i, j, col);
            }
            void Punto(Vector3 p, Color c, int r)
            {
                int ci = (int)((p.x - X0) / TAM * N), cj = (int)((p.z - Z0) / TAM * N);
                for (int dj = -r; dj <= r; dj++) for (int di = -r; di <= r; di++) if (di * di + dj * dj <= r * r) { int ii = ci + di, jj = cj + dj; if (ii >= 0 && jj >= 0 && ii < N && jj < N) img.SetPixel(ii, jj, c); }
            }
            foreach (var r in raices)
            {
                if (r.name.Contains("ICHU")) foreach (var x in r.GetComponentsInChildren<LODGroup>(true)) Punto(x.transform.position, Color.yellow, 2);
                if (r.name.Contains("BOFEDAL")) foreach (var x in r.GetComponentsInChildren<MeshRenderer>(true)) Punto(x.bounds.center, Color.red, 4);
                if (r.name.Contains("COJIN")) foreach (var x in r.GetComponentsInChildren<MeshRenderer>(true)) Punto(x.bounds.center, Color.magenta, 4);
                foreach (var c in r.GetComponentsInChildren<Camera>(true)) Punto(c.transform.position, Color.cyan, 3);
            }
            if (lookdev) foreach (var x in lookdev.GetComponentsInChildren<MeshRenderer>(true)) if (x.name != "Agua_Laguna" && x.bounds.size.x < 20f) Punto(x.bounds.center, new Color(1f, 0.5f, 0f), 2);
            img.Apply(); File.WriteAllBytes(Path.Combine(Log, "mapa_cenital_70m.png"), img.EncodeToPNG()); Object.DestroyImmediate(img);
            sb.AppendLine($"\nMapa: x {X0}..{X0 + TAM}, z {Z0}..{Z0 + TAM} (0,1 m/px, norte = +z arriba, rejilla cada 5 m). Blanco: humedad 0,25 y 0,5. Amarillo Marram, magenta cojines, rojo piedras it03, naranja objetos del lookdev, cian cámaras.");

            // render cenital real (ortográfico) del mismo cuadro
            var go = new GameObject("tmp_cenital"); var cam = go.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = TAM / 2f; cam.aspect = 1f; cam.nearClipPlane = 1f; cam.farClipPlane = 500f;
            go.transform.SetPositionAndRotation(new Vector3(X0 + TAM / 2f, nivel + 150f, Z0 + TAM / 2f), Quaternion.Euler(90f, 0f, 0f));
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            Render(cam, Path.Combine(Log, "render_cenital_70m.png"), 1400, 1400);
            Object.DestroyImmediate(go);

            File.WriteAllText(Path.Combine(Log, "diagnostico.txt"), sb.ToString());
            Debug.Log("[Composicion] DIAGNOSTICO_OK");
        }

        public static void Render(Camera c, string archivo, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            bool en = c.enabled; c.enabled = true; c.targetTexture = rt;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(c, req)) RenderPipeline.SubmitRenderRequest(c, req); else c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(archivo, tex.EncodeToPNG());
            RenderTexture.active = prev; c.targetTexture = null; c.enabled = en;
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}

#endif
