using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Guardianes.Recorrido;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Escenario realista de cada zona, con datos y assets reales:
    ///  · Cordillera de fondo con el relieve real del Huaytapallana (modelo de elevación de AWS Terrain Tiles,
    ///    Terrarium z14, 1024 x 1024, unos 9 m por píxel). El nevado Lasuntay (5532 m en el modelo) queda donde
    ///    el diseño puso el Nevado_Huaytapallana; el resto del relieve conserva sus alturas reales relativas.
    ///  · Cielo HDR de Poly Haven (despejado en la puna y las laderas, nublado en el glaciar).
    ///  · Rocas escaneadas de Poly Haven repartidas junto al sendero.
    /// Las escenas no se modifican: todo se arma al dar Play.
    /// </summary>
    public class Realismo : MonoBehaviour
    {
        enum Zona { Puna, Laderas, Glaciar }
        Zona zona;
        Terrain t;

        // datos del recorte del modelo de elevación
        const int Px = 1024;
        const float MetrosPorPixel = 9.35f;       // 40 075 016 m · cos(11,9°) / 2^14 / 256
        const float CumbreX = 312f, CumbreY = 487f; // píxel del Lasuntay (5531 m, máximo del recorte; tiles 4775-4778 / 8736-8739, z14)
        const float GiroReal = -45f;              // el sendero del juego sube desde el suroeste real (lado de Huancayo) hacia la cumbre

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !Guardianes.Integracion.IntegracionZonas.EsZona(s.name) || FindFirstObjectByType<Realismo>() != null) return;
            new GameObject("Realismo (runtime)").AddComponent<Realismo>();
        }

        IEnumerator Start()
        {
            string n = SceneManager.GetActiveScene().name;
            zona = n.StartsWith("Zona3") ? Zona.Glaciar : n.StartsWith("Zona2") ? Zona.Laderas : Zona.Puna;
            t = Terrain.activeTerrain;
            yield return null; yield return null;
            Cielo();
            if (t != null) Cordillera();
            for (int i = 0; i < 90 && !LimiteRecorrido.Listo; i++) yield return null;
            if (t != null) Rocas();
        }

        // ------------------------------------------------------------------ cielo
        void Cielo()
        {
            var m = Resources.Load<Material>("Cielo_Despejado");   // mañana despejada: así se lee el nevado; las nubes y ventiscas las pone ClimaZona
            if (m == null) return;
            RenderSettings.skybox = m;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1f;
            DynamicGI.UpdateEnvironment();
            var cam = Camera.main; if (cam != null && cam.farClipPlane < 16000f) cam.farClipPlane = 16000f;
        }

        // ------------------------------------------------------------------ cordillera real
        void Cordillera()
        {
            var dem = Resources.Load<Texture2D>("RelieveReal/huaytapallana_dem_z14_4775_8736");
            if (dem == null || !dem.isReadable) { Debug.LogWarning("[Realismo] Relieve real no disponible (falta aplicar Guardianes/Arte/Aplicar realismo)."); return; }
            var px = dem.GetPixels32();
            var h = new float[Px * Px];
            for (int i = 0; i < h.Length; i++) h[i] = px[i].r * 256f + px[i].g + px[i].b / 256f - 32768f;
            // el modelo trae algunos píxeles sin dato (valores negativos enormes): se rellenan con el vecino válido
            for (int pasada = 0; pasada < 6; pasada++)
                for (int i = 0; i < h.Length; i++)
                    if (h[i] < 2000f)
                    {
                        float suma = 0f; int n = 0;
                        foreach (int k in new[] { i - 1, i + 1, i - Px, i + Px })
                            if (k >= 0 && k < h.Length && h[k] >= 2000f) { suma += h[k]; n++; }
                        if (n > 0) h[i] = suma / n;
                    }
            // el modelo viene escalonado (remuestreado de una fuente más gruesa): se suaviza para que no haya terrazas
            var hSuave = h; for (int pasada = 0; pasada < 3; pasada++) hSuave = Suavizar(hSuave, 4);   // para pendientes y color
            h = Suavizar(h, 1);                                                                          // para la malla: conserva crestas y quebradas
            // GetPixels empieza abajo a la izquierda: fila 0 = sur
            float Alt(float x, float y)   // x, y en píxeles del recorte (y hacia el sur, como la imagen)
            {
                x = Mathf.Clamp(x, 0, Px - 1.001f); y = Mathf.Clamp(y, 0, Px - 1.001f);
                int x0 = (int)x, y0 = (int)y; float fx = x - x0, fy = y - y0;
                float A(int xx, int yy) => h[(Px - 1 - yy) * Px + xx];
                return Mathf.Lerp(Mathf.Lerp(A(x0, y0), A(x0 + 1, y0), fx), Mathf.Lerp(A(x0, y0 + 1), A(x0 + 1, y0 + 1), fx), fy);
            }

            // ancla: el nevado del diseño marca la cumbre; si no existe, 1,8 km al norte del terreno
            var td = t.terrainData; var o = t.transform.position;
            var centro = o + new Vector3(td.size.x * 0.5f, 0f, td.size.z * 0.5f);
            var nevado = GameObject.Find("Nevado_Huaytapallana");
            Vector3 cumbre = nevado != null ? nevado.transform.position : centro + new Vector3(0f, 0f, 1800f);
            if (zona == Zona.Glaciar && nevado == null) cumbre = centro + new Vector3(0f, 0f, 1200f);
            // altura: lo que el modelo real dice bajo el centro del terreno = altura media del terreno jugable
            var rot = Quaternion.Euler(0f, GiroReal, 0f);
            Vector2 APixel(Vector3 w)
            {
                var d = Quaternion.Inverse(rot) * (w - cumbre);   // metros desde la cumbre, en ejes reales (x este, z norte)
                return new Vector2(CumbreX + d.x / MetrosPorPixel, CumbreY - d.z / MetrosPorPixel);
            }
            var pc = APixel(centro);
            float hMedia = t.SampleHeight(centro) + o.y;
            float desfase = hMedia - Alt(pc.x, pc.y);
            string info = "[Realismo] " + SceneManager.GetActiveScene().name + ": centro del terreno " + centro.ToString("0") + " = " + Alt(pc.x, pc.y).ToString("0") + " m reales; cumbre " + Alt(CumbreX, CumbreY).ToString("0") + " m en " + cumbre.ToString("0") + " (a " + (cumbre - centro).magnitude.ToString("0") + " m); desfase " + (hMedia - Alt(pc.x, pc.y)).ToString("0") + "; nevado del diseño " + (nevado != null ? "sí" : "no");
            Debug.Log(info);
            try { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "../Logs/Realismo.txt"), System.DateTime.Now.ToString("HH:mm:ss ") + info + "\n"); } catch { }

            // malla: rejilla de 256 x 256 sobre todo el recorte, sin la parte que ocupa el terreno jugable
            const int N = 400; float paso = (Px - 1f) / N;
            var rect = new Rect(o.x - 25f, o.z - 25f, td.size.x + 50f, td.size.z + 50f);
            var verts = new Vector3[(N + 1) * (N + 1)]; var uvs = new Vector2[verts.Length];
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float x = i * paso, y = j * paso;
                    var d = new Vector3((x - CumbreX) * MetrosPorPixel, 0f, -(y - CumbreY) * MetrosPorPixel);
                    var w = cumbre + rot * d;
                    float alt = Alt(x, y) + desfase;
                    // junto al terreno jugable, el relieve baja para no taparlo ni dejar paredes
                    var cerca = new Vector2(Mathf.Clamp(w.x, rect.xMin, rect.xMax), Mathf.Clamp(w.z, rect.yMin, rect.yMax));
                    float dist = Vector2.Distance(cerca, new Vector2(w.x, w.z));
                    float borde = t.SampleHeight(new Vector3(Mathf.Clamp(w.x, o.x, o.x + td.size.x), 0f, Mathf.Clamp(w.z, o.z, o.z + td.size.z))) + o.y;
                    alt = Mathf.Min(alt, borde - 3f + dist * 0.45f);
                    w.y = alt;
                    verts[j * (N + 1) + i] = w;
                    uvs[j * (N + 1) + i] = new Vector2(x / (Px - 1f), 1f - y / (Px - 1f));
                }
            var tris = new List<int>(N * N * 6);
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int a = j * (N + 1) + i, b = a + 1, c = a + N + 1, d = c + 1;
                    var m = (verts[a] + verts[d]) * 0.5f;
                    if (rect.Contains(new Vector2(m.x, m.z))) continue;
                    // y hacia el sur en la imagen: la fila j+1 está más al sur
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            var mesh = new Mesh { name = "Cordillera_Real_Huaytapallana", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = verts; mesh.uv = uvs; mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            // si quedó al revés (normales hacia abajo), se invierten los triángulos
            var nr = mesh.normals; float arriba = 0f; for (int k = 0; k < nr.Length; k += 97) arriba += nr[k].y;
            if (arriba < 0f) { tris.Reverse(); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); }

            var go = new GameObject("Cordillera_Real_Huaytapallana"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Cordillera_Real" };
            mat.SetTexture("_BaseMap", Coloreo(h, hSuave));
            mat.SetFloat("_Smoothness", 0.08f);
            var roca = Resources.Load<Material>("PH_Materiales/PH_rock_face_01");
            if (roca != null && roca.GetTexture("_BumpMap") != null)
            {
                mat.SetTexture("_DetailNormalMap", roca.GetTexture("_BumpMap")); mat.SetFloat("_DetailNormalMapScale", 0.6f);
                mat.SetTextureScale("_DetailAlbedoMap", new Vector2(220f, 220f)); mat.EnableKeyword("_DETAIL_MULX2");
            }
            mr.sharedMaterial = mat;

            // el fondo hecho a mano se apaga: ahora se ve el relieve real (los seracs y el frente de hielo se conservan)
            {
                foreach (var nombre in new[] { "Cordillera_Huaytapallana", "Cordillera_Lejana", "Macizo_Glaciar" })
                {
                    var g = GameObject.Find(nombre);
                    if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.enabled = false;
                }
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    if (r.name.StartsWith("Pico_") || r.name == "Nevado_Huaytapallana") r.enabled = false;
            }
        }

        static float[] Suavizar(float[] h, int r)
        {
            var tmp = new float[h.Length]; var o = new float[h.Length];
            for (int y = 0; y < Px; y++)
            {
                float suma = 0f; int n = 0;
                for (int x = -r; x <= r; x++) if (x >= 0 && x < Px) { suma += h[y * Px + x]; n++; }
                for (int x = 0; x < Px; x++)
                {
                    tmp[y * Px + x] = suma / n;
                    int sal = x - r, ent = x + r + 1;
                    if (sal >= 0) { suma -= h[y * Px + sal]; n--; }
                    if (ent < Px) { suma += h[y * Px + ent]; n++; }
                }
            }
            for (int x = 0; x < Px; x++)
            {
                float suma = 0f; int n = 0;
                for (int y = -r; y <= r; y++) if (y >= 0 && y < Px) { suma += tmp[y * Px + x]; n++; }
                for (int y = 0; y < Px; y++)
                {
                    o[y * Px + x] = suma / n;
                    int sal = y - r, ent = y + r + 1;
                    if (sal >= 0) { suma -= tmp[sal * Px + x]; n--; }
                    if (ent < Px) { suma += tmp[ent * Px + x]; n++; }
                }
            }
            return o;
        }

        /// Textura de color del relieve: nieve y hielo arriba, roca en las pendientes, pajonal y bofedal abajo.
        Texture2D Coloreo(float[] h, float[] hs)
        {
            var tex = new Texture2D(Px, Px, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, name = "Cordillera_Real_Color" };
            var c = new Color32[Px * Px];
            var pasto = new Color(0.52f, 0.47f, 0.3f); var pastoV = new Color(0.36f, 0.42f, 0.24f);
            var roca = new Color(0.36f, 0.33f, 0.31f); var rocaR = new Color(0.44f, 0.34f, 0.29f);
            var nieve = new Color(0.9f, 0.92f, 0.95f); var agua = new Color(0.16f, 0.27f, 0.33f);
            for (int y = 1; y < Px - 1; y++)
                for (int x = 1; x < Px - 1; x++)
                {
                    int i = y * Px + x;
                    float e = h[i];
                    float gx = (hs[i + 1] - hs[i - 1]) / (2f * MetrosPorPixel), gy = (hs[i + Px] - hs[i - Px]) / (2f * MetrosPorPixel);
                    float pend = Mathf.Atan(Mathf.Sqrt(gx * gx + gy * gy)) * Mathf.Rad2Deg;
                    float ruido = Mathf.PerlinNoise(x * 0.08f, y * 0.08f), ruido2 = Mathf.PerlinNoise(x * 0.5f + 3f, y * 0.5f);
                    Color col = Color.Lerp(pasto, pastoV, Mathf.PerlinNoise(x * 0.02f, y * 0.02f));
                    // lagunas: zonas planas muy bajas respecto a su entorno
                    if (pend < 0.8f && e > 4300f && e < 4800f && Mathf.Abs(h[i] - hs[i]) < 1.5f) col = agua;
                    float rocaK = Mathf.InverseLerp(20f, 34f, pend) + Mathf.InverseLerp(4650f, 4950f, e) * 0.7f + (ruido - 0.5f) * 0.3f;
                    col = Color.Lerp(col, Color.Lerp(roca, rocaR, ruido * 0.5f), Mathf.Clamp01(rocaK));
                    // nieve: sobre ~4950 m (más baja en las caras sur), menos en las paredes muy empinadas
                    // glaciar: arriba de ~5150 m y en las caras menos empinadas; las paredes quedan en roca
                    float limite = 5150f + (ruido - 0.5f) * 180f + (gy > 0f ? -50f : 50f);
                    float nieveK = Mathf.InverseLerp(limite - 30f, limite + 80f, e) * (1f - Mathf.InverseLerp(36f, 48f, pend)) * (0.75f + ruido2 * 0.5f);
                    col = Color.Lerp(col, nieve, Mathf.Clamp01(nieveK));
                    // quebradas y crestas: la curvatura del relieve oscurece los cauces (roca expuesta, sombra)
                    // y aclara las aristas; en la nieve marca canaletas y grietas
                    float lap = (h[i + 1] + h[i - 1] + h[i + Px] + h[i - Px] - 4f * h[i]) / (MetrosPorPixel * MetrosPorPixel);
                    float cauce = Mathf.Clamp01(lap * 90f), arista = Mathf.Clamp01(-lap * 90f);
                    if (nieveK > 0.3f)
                    {
                        // grietas: líneas finas que cruzan la pendiente en el hielo inclinado
                        float dirP = Mathf.Atan2(gy, gx);
                        float u = x * Mathf.Cos(dirP) + y * Mathf.Sin(dirP);
                        float grieta = Mathf.Pow(Mathf.Abs(Mathf.Sin(u * 1.7f + ruido * 6f)), 18f) * Mathf.InverseLerp(14f, 30f, pend) * (ruido2 > 0.45f ? 1f : 0f);
                        col = Color.Lerp(col, new Color(0.55f, 0.66f, 0.76f), grieta * 0.6f);
                        col = Color.Lerp(col, Color.Lerp(roca, nieve, 0.45f), cauce * 0.5f);
                    }
                    else col = Color.Lerp(col, roca * 0.75f, cauce * 0.55f);
                    col *= (0.9f + ruido2 * 0.2f) * (1f - cauce * 0.18f + arista * 0.08f);
                    c[(Px - 1 - y) * Px + x] = col;
                }
            tex.SetPixels32(c); tex.Apply(true, true);
            return tex;
        }

        // ------------------------------------------------------------------ rocas escaneadas
        void Rocas()
        {
            string[] ids = zona == Zona.Glaciar
                ? new[] { "rock_09", "stone_01", "namaqualand_boulder_04", "boulder_01" }
                : new[] { "rock_09", "stone_01", "namaqualand_boulder_02", "namaqualand_boulder_04", "boulder_01" };
            var modelos = new List<(GameObject go, Material m)>();
            foreach (var id in ids)
            {
                var g = Resources.Load<GameObject>("PH_Modelos/" + id + "/" + id + "_1k");
                var m = Resources.Load<Material>("PH_Materiales/PH_" + id);
                if (g != null) modelos.Add((g, m));
            }
            if (modelos.Count == 0) return;
            var raiz = new GameObject("Rocas_PolyHaven").transform; raiz.SetParent(transform, false);
            var td = t.terrainData; var o = t.transform.position;
            var rnd = new System.Random(zona == Zona.Puna ? 31 : zona == Zona.Laderas ? 32 : 33);
            int puestas = 0;
            for (int intento = 0; intento < 1200 && puestas < 55; intento++)
            {
                float u = (float)rnd.NextDouble(), w = (float)rnd.NextDouble();
                var p = new Vector3(o.x + u * td.size.x, 0f, o.z + w * td.size.z);
                float ds = LimiteRecorrido.DistanciaSendero(p);
                if (ds < 5f || ds > 55f) continue;
                p.y = t.SampleHeight(p) + o.y;
                var nrm = td.GetInterpolatedNormal(u, w);
                var (go, m) = modelos[rnd.Next(modelos.Count)];
                var r = Instantiate(go, raiz);
                r.name = go.name;
                float s = 0.6f + (float)rnd.NextDouble() * 1.8f;
                r.transform.position = p - nrm * 0.15f * s;
                r.transform.rotation = Quaternion.FromToRotation(Vector3.up, nrm) * Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                r.transform.localScale *= s;
                foreach (var mr in r.GetComponentsInChildren<MeshRenderer>())
                {
                    if (m != null) mr.sharedMaterial = m;
                    if (s > 1.1f && mr.GetComponent<Collider>() == null)
                    {
                        var mf = mr.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null) { var mc = mr.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = true; }
                    }
                }
                puestas++;
            }
        }
    }
}
