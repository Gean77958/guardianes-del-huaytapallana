using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Abra del mirador: rebaja la loma norte SOLO lo que exige la línea de visión de la cámara de juego desde el Hito 7
    /// hacia el hielo del pico principal, y suaviza el resultado como una silla natural (sin cortes).
    /// Siempre parte de las alturas del terreno ORIGINAL (solo lectura), así que se puede repetir sin acumular.
    /// Solo escribe en la copia del terreno de Carlos_ArtTest.
    /// </summary>
    public static partial class AmbientarPunaPrueba
    {
        const string TD_FUENTE = "Assets/_Proyecto/Ambientacion/PruebaArte/Terreno/Terreno_ArtTest.asset";

        /// limite: bajada máxima admitida en un punto (m). Solo se destapan los rayos que caben en ese límite.
        public static string Abra(float limite, bool aplicar, float zCresta = 430f)
        {
            var esc = EscenaPrueba();
            var t = Terrain.activeTerrain; var td = t.terrainData;
            if (AssetDatabase.GetAssetPath(td) != TD_COPIA) return "El terreno activo no es la copia.";
            var fuente = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_FUENTE);
            int res = td.heightmapResolution;
            float alto = td.size.y, celda = td.size.x / (res - 1);
            var h0 = fuente.GetHeights(0, 0, res, res);           // [z, x] normalizado, del original (no se escribe)
            Vector3 org = t.transform.position;
            float H(float x, float z)
            {
                float fx = Mathf.Clamp((x - org.x) / celda, 0, res - 1.001f), fz = Mathf.Clamp((z - org.z) / celda, 0, res - 1.001f);
                int ix = (int)fx, iz = (int)fz; float ax = fx - ix, az = fz - iz;
                float a = Mathf.Lerp(h0[iz, ix], h0[iz, ix + 1], ax), b = Mathf.Lerp(h0[iz + 1, ix], h0[iz + 1, ix + 1], ax);
                return Mathf.Lerp(a, b, az) * alto + org.y;
            }

            // cámara de juego en el Hito 7 (dist 5,5 · altura 1,6) con la vista levantada hacia el pico principal
            var hito = new Vector3(9f, H(9f, 321f), 321f);
            var foco = hito + Vector3.up * 1.6f;
            var camPos = foco - Quaternion.Euler(12f, 0f, 0f) * Vector3.forward * 5.5f;
            var objetivo = new Vector3(-935f, 420f, 1844f);   // cumbre visible del macizo glaciar (725 m), con la vista algo bajada para ver su base
            float yawPico = Mathf.Atan2(objetivo.x - hito.x, objetivo.z - hito.z) * Mathf.Rad2Deg;

            // render SIN terreno: qué píxeles son nieve/hielo del macizo alrededor de la cumbre (±14°)
            const int W = 480, HH = 270;
            var go = new GameObject("_camAbra") { hideFlags = HideFlags.HideAndDontSave };
            var cm = go.AddComponent<Camera>();
            cm.transform.position = camPos; cm.transform.LookAt(objetivo);
            cm.fieldOfView = 60f; cm.nearClipPlane = 0.2f; cm.farClipPlane = 8000f;
            bool dibujar = t.drawHeightmap; t.drawHeightmap = false;
            var rt = new RenderTexture(W, HH, 24); cm.targetTexture = rt; cm.Render();
            var prevRT = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, HH, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, HH), 0, 0); tex.Apply();
            var px = tex.GetPixels32();
            RenderTexture.active = prevRT; cm.targetTexture = null; t.drawHeightmap = dibujar;

            // necesidad de rebaje por celda (m)
            var nec = new float[res, res];
            int hielo = 0, tapados = 0, destapados = 0;
            float margen = 0.3f;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                bool claro = Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > 165 || (c.b > 175 && c.b > c.r + 8 && c.g > 150);
                if (!claro) continue;
                var d = cm.ViewportPointToRay(new Vector3((i % W + 0.5f) / W, (i / W + 0.5f) / HH, 0f)).direction;
                if (Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, yawPico)) > 14f) continue;
                hielo++;
                // recorrer el rayo sobre el terreno y anotar cuánto sobresale en cada punto
                var exceso = new List<(int x, int z, float e)>(); float peor = 0f;
                for (float s = 20f; s < 900f; s += celda * 0.5f)
                {
                    var p = camPos + d * s;
                    if (p.x < org.x || p.x > org.x + td.size.x || p.z < org.z || p.z > org.z + td.size.z) break;
                    float e = H(p.x, p.z) - p.y + margen;
                    if (e <= 0f) continue;
                    exceso.Add((Mathf.RoundToInt((p.x - org.x) / celda), Mathf.RoundToInt((p.z - org.z) / celda), e)); peor = Mathf.Max(peor, e);
                }
                if (exceso.Count == 0) continue;
                tapados++;
                if (peor > limite) continue;                 // no cabe en el límite: ese rayo se queda tapado
                bool cerca = false; foreach (var q in exceso) if (org.z + q.z * celda < zCresta) { cerca = true; break; }
                if (cerca) continue;                         // lo tapa la ladera cercana: no se abre una zanja hacia el mirador
                destapados++;
                foreach (var (x, z, e) in exceso)
                    for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = Mathf.Clamp(x + dx, 0, res - 1), zz = Mathf.Clamp(z + dz, 0, res - 1);
                        nec[zz, xx] = Mathf.Max(nec[zz, xx], e);
                    }
            }
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);

            // forma natural: ensanchar (máximo en 14 celdas ≈ 27 m), suavizar (gauss σ≈10 celdas) y no quedar por debajo de lo necesario
            var anc = MaxFiltro(nec, res, 14);
            var suave = Gauss(anc, res, 10f);
            float maxBajada = 0f; int celdas = 0; float zMin = float.MaxValue, xMin = float.MaxValue, xMax = float.MinValue;
            var h = (float[,])h0.Clone();
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    float b = Mathf.Max(nec[z, x], suave[z, x]);
                    if (b < 0.05f) continue;
                    h[z, x] = Mathf.Max(0f, h0[z, x] - b / alto);
                    maxBajada = Mathf.Max(maxBajada, b); celdas++;
                    float wz = org.z + z * celda, wx = org.x + x * celda;
                    zMin = Mathf.Min(zMin, wz); xMin = Mathf.Min(xMin, wx); xMax = Mathf.Max(xMax, wx);
                }

            // protección: el Hito 7 y el sendero no se tocan
            float bajaHito = (h0[Mathf.RoundToInt((321f - org.z) / celda), Mathf.RoundToInt((9f - org.x) / celda)] - h[Mathf.RoundToInt((321f - org.z) / celda), Mathf.RoundToInt((9f - org.x) / celda)]) * alto;
            float distSendero = float.MaxValue;
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++)
                if (h[z, x] != h0[z, x]) distSendero = Mathf.Min(distSendero, CrearPruebaArteHolotna.DistSendero(new Vector2(org.x + x * celda, org.z + z * celda)));

            var sb = new StringBuilder();
            sb.Append("cresta z≥" + zCresta.ToString("0") + " · límite " + limite.ToString("0") + " m · hielo central " + hielo + " px, tapado " + tapados + ", destapado " + destapados +
                      " (" + (tapados > 0 ? 100f * destapados / tapados : 0f).ToString("0") + " %) · bajada máx " + maxBajada.ToString("0.0") + " m en " + celdas +
                      " celdas · zona x[" + xMin.ToString("0") + "," + xMax.ToString("0") + "] z≥" + zMin.ToString("0") +
                      " · Hito 7 baja " + bajaHito.ToString("0.00") + " m · celda tocada más cercana al sendero a " + distSendero.ToString("0") + " m");
            if (!aplicar) return sb.Append(" (sin aplicar)").ToString();
            if (bajaHito > 0.001f || distSendero < 40f) return sb.Append(" · NO SE APLICA: tocaría el hito o el sendero").ToString();

            Undo.RegisterCompleteObjectUndo(td, "Abra del mirador");
            td.SetHeights(0, 0, h);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(esc);
            return sb.Append(" · APLICADO en la copia").ToString();
        }

        static float[,] MaxFiltro(float[,] a, int n, int r)
        {
            var tmp = new float[n, n]; var o = new float[n, n];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { float m = 0f; for (int k = -r; k <= r; k++) { int xx = x + k; if (xx >= 0 && xx < n) m = Mathf.Max(m, a[z, xx]); } tmp[z, x] = m; }
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { float m = 0f; for (int k = -r; k <= r; k++) { int zz = z + k; if (zz >= 0 && zz < n) m = Mathf.Max(m, tmp[zz, x]); } o[z, x] = m; }
            return o;
        }

        static float[,] Gauss(float[,] a, int n, float sigma)
        {
            int r = Mathf.CeilToInt(sigma * 3f); var w = new float[2 * r + 1]; float s = 0f;
            for (int k = -r; k <= r; k++) { w[k + r] = Mathf.Exp(-k * k / (2f * sigma * sigma)); s += w[k + r]; }
            for (int k = 0; k < w.Length; k++) w[k] /= s;
            var tmp = new float[n, n]; var o = new float[n, n];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { float v = 0f; for (int k = -r; k <= r; k++) v += a[z, Mathf.Clamp(x + k, 0, n - 1)] * w[k + r]; tmp[z, x] = v; }
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { float v = 0f; for (int k = -r; k <= r; k++) v += tmp[Mathf.Clamp(z + k, 0, n - 1), x] * w[k + r]; o[z, x] = v; }
            return o;
        }
    }
}
