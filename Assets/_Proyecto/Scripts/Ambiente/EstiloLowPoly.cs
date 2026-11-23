using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Guardianes.Recorrido;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Dirección de arte low poly de la cordillera: el terreno se dibuja como una malla facetada (caras planas)
    /// coloreada por bioma (pajonal dorado, bofedal verde, roca rojiza, nieve), el sendero se marca en el suelo,
    /// se agregan peñas facetadas, nubes de volumen bajo y un cielo con degradado. La física sigue usando el
    /// TerrainCollider original: solo cambia lo que se ve.
    /// </summary>
    public class EstiloLowPoly : MonoBehaviour
    {
        enum Zona { Puna, Laderas, Glaciar }
        Zona zona;
        Terrain t;
        readonly List<Transform> nubes = new List<Transform>();
        Vector3 vientoNubes = new Vector3(1.2f, 0f, -0.5f);

        // paleta: cada bioma tiene 16 tonos en una textura de 16 x 8 (filtrado de punto)
        const int Tonos = 16, Biomas = 8;
        enum Bioma { Pajonal = 0, Pasto = 1, Bofedal = 2, Roca = 3, RocaAlta = 4, Nieve = 5, Sendero = 6, Hielo = 7 }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        /// <summary>Desactivado: el equipo eligió un estilo realista. Se deja el código por si se quiere comparar.</summary>
        public static bool Activo = false;

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (!Activo) return;
            if (m == LoadSceneMode.Additive || !Guardianes.Integracion.IntegracionZonas.EsZona(s.name) || FindFirstObjectByType<EstiloLowPoly>() != null) return;
            new GameObject("EstiloLowPoly (runtime)").AddComponent<EstiloLowPoly>();
        }

        IEnumerator Start()
        {
            string n = SceneManager.GetActiveScene().name;
            zona = n.StartsWith("Zona3") ? Zona.Glaciar : n.StartsWith("Zona2") ? Zona.Laderas : Zona.Puna;
            t = Terrain.activeTerrain;
            if (t == null) yield break;
            // espera a que el recorrido esté armado para poder marcar el sendero
            for (int i = 0; i < 90 && !LimiteRecorrido.Listo; i++) yield return null;
            var paleta = CrearPaleta();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "LowPoly_Terreno" };
            mat.SetTexture("_BaseMap", paleta);
            mat.SetFloat("_Smoothness", 0.04f);
            mat.SetFloat("_SpecularHighlights", 0f); mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.SetFloat("_EnvironmentReflections", 0f); mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            Terreno(mat);
            Sendero(mat);
            Cielo();
            Nubes();
            Penas(mat);
        }

        // ------------------------------------------------------------------ paleta
        Texture2D CrearPaleta()
        {
            Color[] baseC;
            if (zona == Zona.Glaciar)
                baseC = new[] { new Color(0.62f, 0.56f, 0.42f), new Color(0.48f, 0.52f, 0.36f), new Color(0.35f, 0.5f, 0.32f), new Color(0.44f, 0.38f, 0.36f),
                                new Color(0.55f, 0.5f, 0.5f), new Color(0.93f, 0.96f, 1f), new Color(0.6f, 0.55f, 0.5f), new Color(0.7f, 0.85f, 0.95f) };
            else if (zona == Zona.Laderas)
                baseC = new[] { new Color(0.74f, 0.64f, 0.36f), new Color(0.46f, 0.58f, 0.28f), new Color(0.3f, 0.55f, 0.26f), new Color(0.5f, 0.38f, 0.32f),
                                new Color(0.6f, 0.5f, 0.46f), new Color(0.94f, 0.96f, 1f), new Color(0.72f, 0.58f, 0.42f), new Color(0.7f, 0.86f, 0.95f) };
            else
                baseC = new[] { new Color(0.82f, 0.68f, 0.36f), new Color(0.58f, 0.62f, 0.3f), new Color(0.32f, 0.56f, 0.28f), new Color(0.56f, 0.38f, 0.3f),
                                new Color(0.66f, 0.52f, 0.46f), new Color(0.95f, 0.96f, 1f), new Color(0.76f, 0.6f, 0.42f), new Color(0.7f, 0.86f, 0.95f) };
            var tex = new Texture2D(Tonos, Biomas, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "LowPoly_Paleta" };
            var rnd = new System.Random(11);
            for (int b = 0; b < Biomas; b++)
                for (int i = 0; i < Tonos; i++)
                {
                    float k = (i / (Tonos - 1f) - 0.5f);
                    var c = baseC[b];
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    h = Mathf.Repeat(h + k * 0.025f + (float)(rnd.NextDouble() - 0.5) * 0.01f, 1f);
                    v = Mathf.Clamp01(v * (1f + k * 0.22f));
                    s = Mathf.Clamp01(s * (1f + k * 0.1f));
                    tex.SetPixel(i, b, Color.HSVToRGB(h, s, v));
                }
            tex.Apply(false, true);
            return tex;
        }

        static Vector2 UV(Bioma b, int tono) => new Vector2((Mathf.Clamp(tono, 0, Tonos - 1) + 0.5f) / Tonos, ((int)b + 0.5f) / Biomas);

        // ------------------------------------------------------------------ terreno facetado
        void Terreno(Material mat)
        {
            var td = t.terrainData; var o = t.transform.position; var size = td.size;
            int celdas = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(size.x, size.z) / 3.2f), 64, 240);
            float dx = size.x / celdas, dz = size.z / celdas;
            // alturas en la grilla
            var h = new float[celdas + 1, celdas + 1];
            float hMin = float.MaxValue, hMax = float.MinValue;
            for (int z = 0; z <= celdas; z++)
                for (int x = 0; x <= celdas; x++)
                {
                    float y = td.GetInterpolatedHeight(x / (float)celdas, z / (float)celdas);
                    h[x, z] = y; hMin = Mathf.Min(hMin, y); hMax = Mathf.Max(hMax, y);
                }
            // capas pintadas por el equipo (si tienen nombres reconocibles)
            float[,,] alfa = null; int[] capaBioma = null;
            if (td.alphamapLayers > 0)
            {
                capaBioma = new int[td.alphamapLayers];
                for (int i = 0; i < td.terrainLayers.Length && i < capaBioma.Length; i++)
                {
                    string nm = td.terrainLayers[i] != null ? td.terrainLayers[i].name.ToLowerInvariant() : "";
                    capaBioma[i] = nm.Contains("sender") || nm.Contains("camino") || nm.Contains("path") || nm.Contains("trail") || nm.Contains("tierra") ? (int)Bioma.Sendero :
                                   nm.Contains("niev") || nm.Contains("snow") ? (int)Bioma.Nieve :
                                   nm.Contains("hielo") || nm.Contains("ice") ? (int)Bioma.Hielo :
                                   nm.Contains("bofedal") || nm.Contains("musgo") || nm.Contains("moss") ? (int)Bioma.Bofedal :
                                   nm.Contains("roca") || nm.Contains("rock") || nm.Contains("piedra") || nm.Contains("grava") ? (int)Bioma.Roca : -1;
                }
                alfa = td.GetAlphamaps(0, 0, td.alphamapWidth, td.alphamapHeight);
            }
            var aguas = new List<Bounds>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string nm = r.name.ToLowerInvariant();
                if ((nm.Contains("laguna") || nm.StartsWith("agua") || nm.StartsWith("arroyo")) && !nm.Contains("lecho")) aguas.Add(r.bounds);
            }

            const int trozo = 40;   // celdas por trozo de malla (culling y < 65k vértices)
            var raiz = new GameObject("Terreno_LowPoly").transform; raiz.SetParent(transform, false);
            for (int cz = 0; cz < celdas; cz += trozo)
                for (int cx = 0; cx < celdas; cx += trozo)
                {
                    var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
                    for (int z = cz; z < Mathf.Min(cz + trozo, celdas); z++)
                        for (int x = cx; x < Mathf.Min(cx + trozo, celdas); x++)
                        {
                            var a = new Vector3(x * dx, h[x, z], z * dz);
                            var b = new Vector3((x + 1) * dx, h[x + 1, z], z * dz);
                            var c = new Vector3(x * dx, h[x, z + 1], (z + 1) * dz);
                            var d = new Vector3((x + 1) * dx, h[x + 1, z + 1], (z + 1) * dz);
                            // la diagonal alterna para que las facetas no se vean en líneas
                            bool alt = ((x * 73856093) ^ (z * 19349663)) % 2 == 0;
                            if (alt) { Tri(a, c, b); Tri(b, c, d); } else { Tri(a, c, d); Tri(a, d, b); }
                        }
                    void Tri(Vector3 p0, Vector3 p1, Vector3 p2)
                    {
                        var centro = (p0 + p1 + p2) / 3f;
                        var nrm = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                        float pend = Vector3.Angle(nrm, Vector3.up);
                        float hn = Mathf.InverseLerp(hMin, hMax, centro.y);
                        var mundo = centro + o;
                        var bioma = Clasificar(mundo, hn, pend, alfa, capaBioma, td, aguas);
                        float ruido = Mathf.PerlinNoise(mundo.x * 0.045f, mundo.z * 0.045f) * 0.6f + Mathf.PerlinNoise(mundo.x * 0.31f + 7f, mundo.z * 0.31f) * 0.4f;
                        int tono = Mathf.RoundToInt(ruido * (Tonos - 1) + (nrm.x * 3f));
                        var uv = UV(bioma, tono);
                        int i0 = verts.Count;
                        verts.Add(p0); verts.Add(p1); verts.Add(p2);
                        uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                        tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                    }
                    var m = new Mesh { name = "Terreno_LowPoly_" + cx + "_" + cz, indexFormat = IndexFormat.UInt32 };
                    m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
                    m.RecalculateNormals(); m.RecalculateBounds();
                    var go = new GameObject(m.name); go.transform.SetParent(raiz, false); go.transform.position = o - Vector3.up * 0.08f;
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
                }
            t.drawHeightmap = false;   // el terreno original sigue para la física, el ichu y los árboles
        }

        // cinta del sendero: sigue el terreno con un leve serpenteo, como un camino pisado por pastores
        void Sendero(Material mat)
        {
            var linea = LimiteRecorrido.Linea;
            if (linea.Count < 2) return;
            var pts = new List<Vector3>();
            for (int i = 0; i < linea.Count - 1; i++)
            {
                var a = linea[i]; var b = linea[i + 1]; float L = Vector2.Distance(a, b);
                int n = Mathf.Max(1, Mathf.CeilToInt(L / 1.6f));
                var perp = new Vector2(-(b - a).y, (b - a).x).normalized;
                for (int k = 0; k < n; k++)
                {
                    float u = k / (float)n;
                    var q = Vector2.Lerp(a, b, u);
                    // serpenteo suave que se anula en los extremos del tramo
                    float onda = Mathf.Sin(u * Mathf.PI) * (Mathf.PerlinNoise(q.x * 0.03f, q.y * 0.03f) - 0.5f) * Mathf.Min(10f, L * 0.08f);
                    q += perp * onda;
                    pts.Add(new Vector3(q.x, 0f, q.y));
                }
            }
            var fin = linea[linea.Count - 1]; pts.Add(new Vector3(fin.x, 0f, fin.y));
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                var d = pts[i + 1] - pts[i]; if (d.sqrMagnitude < 0.01f) continue;
                var lado = Vector3.Cross(Vector3.up, d.normalized);
                float w0 = 1.25f + (Mathf.PerlinNoise(pts[i].x * 0.2f, pts[i].z * 0.2f) - 0.5f) * 0.6f;
                float w1 = 1.25f + (Mathf.PerlinNoise(pts[i + 1].x * 0.2f, pts[i + 1].z * 0.2f) - 0.5f) * 0.6f;
                Vector3 S(Vector3 p) { p.y = t.SampleHeight(p) + t.transform.position.y + 0.07f; return p; }
                var a0 = S(pts[i] - lado * w0); var a1 = S(pts[i] + lado * w0); var b0 = S(pts[i + 1] - lado * w1); var b1 = S(pts[i + 1] + lado * w1);
                int tono = Mathf.RoundToInt(Mathf.PerlinNoise(pts[i].x * 0.15f, pts[i].z * 0.15f) * (Tonos - 1));
                var uv = UV(Bioma.Sendero, tono);
                foreach (var tri in new[] { new[] { a0, b0, a1 }, new[] { a1, b0, b1 } })
                {
                    int i0 = verts.Count; verts.AddRange(tri); uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                    tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                }
            }
            var m = new Mesh { name = "Sendero_LowPoly", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject("Sendero_LowPoly"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        Bioma Clasificar(Vector3 p, float hn, float pend, float[,,] alfa, int[] capaBioma, TerrainData td, List<Bounds> aguas)
        {
            // sendero del recorrido
            float ds = LimiteRecorrido.DistanciaSendero(p);
            if (ds < 2.4f && Mathf.PerlinNoise(p.x * 0.3f, p.z * 0.3f) > 0.35f) return Bioma.Pasto;   // borde pisado irregular bajo la cinta del sendero
            // capa pintada dominante
            if (alfa != null)
            {
                int ax = Mathf.Clamp(Mathf.RoundToInt((p.x - t.transform.position.x) / td.size.x * (td.alphamapWidth - 1)), 0, td.alphamapWidth - 1);
                int az = Mathf.Clamp(Mathf.RoundToInt((p.z - t.transform.position.z) / td.size.z * (td.alphamapHeight - 1)), 0, td.alphamapHeight - 1);
                int mejor = -1; float mv = 0.55f;
                for (int l = 0; l < capaBioma.Length; l++) if (alfa[az, ax, l] > mv) { mv = alfa[az, ax, l]; mejor = l; }
                if (mejor >= 0 && capaBioma[mejor] >= 0)
                {
                    var b = (Bioma)capaBioma[mejor];
                    if (b != Bioma.Sendero || ds < 6f) return b;
                }
            }
            // reglas por altura y pendiente
            float nieveDesde = zona == Zona.Glaciar ? 0.42f : zona == Zona.Laderas ? 0.72f : 0.8f;
            float ruidoNieve = (Mathf.PerlinNoise(p.x * 0.02f, p.z * 0.02f) - 0.5f) * 0.12f;
            if (hn > nieveDesde + ruidoNieve && pend < 42f) return zona == Zona.Glaciar && pend < 14f && hn > nieveDesde + 0.1f ? Bioma.Hielo : Bioma.Nieve;
            if (pend > 36f) return hn > 0.6f ? Bioma.RocaAlta : Bioma.Roca;
            if (pend > 29f) return Mathf.PerlinNoise(p.x * 0.08f, p.z * 0.08f) > 0.62f ? Bioma.Roca : Bioma.Pajonal;
            foreach (var w in aguas)
            {
                var c = w.center; float r = Mathf.Max(w.extents.x, w.extents.z) + 14f;
                if ((new Vector2(p.x - c.x, p.z - c.z)).sqrMagnitude < r * r && Mathf.Abs(p.y - c.y) < 12f) return Bioma.Bofedal;
            }
            if (zona == Zona.Glaciar) return hn > 0.3f ? Bioma.RocaAlta : Bioma.Pasto;
            float mezcla = Mathf.PerlinNoise(p.x * 0.012f + 3f, p.z * 0.012f);
            return mezcla > (zona == Zona.Laderas ? 0.45f : 0.6f) ? Bioma.Pasto : Bioma.Pajonal;
        }

        // ------------------------------------------------------------------ cielo
        void Cielo()
        {
            var sky = RenderSettings.skybox;
            if (sky != null && sky.shader != null && sky.shader.name.Contains("Procedural"))
            {
                sky = new Material(sky);
                sky.SetColor("_SkyTint", zona == Zona.Glaciar ? new Color(0.56f, 0.64f, 0.78f) : new Color(0.52f, 0.62f, 0.78f));
                sky.SetFloat("_AtmosphereThickness", 1.05f);
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.15f);
                if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.62f, 0.58f, 0.52f));
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.035f);
                RenderSettings.skybox = sky;
            }
            // luz ambiente en tres tonos: cielo azul, horizonte cálido y suelo terroso
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = zona == Zona.Glaciar ? new Color(0.62f, 0.7f, 0.85f) : new Color(0.58f, 0.68f, 0.85f);
            RenderSettings.ambientEquatorColor = zona == Zona.Glaciar ? new Color(0.62f, 0.62f, 0.66f) : new Color(0.72f, 0.64f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.3f, 0.25f);
            RenderSettings.fogColor = zona == Zona.Glaciar ? new Color(0.78f, 0.84f, 0.92f) : new Color(0.8f, 0.82f, 0.85f);
            DynamicGI.UpdateEnvironment();
        }

        // ------------------------------------------------------------------ nubes de volumen bajo
        void Nubes()
        {
            var mat = Guardianes.Integracion.IntegracionZonas.Mat("LowPoly_Nube", new Color(0.97f, 0.97f, 1f), 0.25f);
            var raiz = new GameObject("Nubes_LowPoly").transform; raiz.SetParent(transform, false);
            var td = t.terrainData; var o = t.transform.position;
            float alto = o.y + td.bounds.max.y + (zona == Zona.Glaciar ? 90f : 70f);
            var rnd = new System.Random(5);
            int n = zona == Zona.Glaciar ? 12 : 16;
            for (int i = 0; i < n; i++)
            {
                var c = new GameObject("Nube").transform; c.SetParent(raiz, false);
                c.position = new Vector3(o.x + (float)rnd.NextDouble() * td.size.x * 1.6f - td.size.x * 0.3f, alto + (float)rnd.NextDouble() * 60f, o.z + (float)rnd.NextDouble() * td.size.z * 1.6f - td.size.z * 0.3f);
                int bolas = 4 + rnd.Next(4);
                for (int k = 0; k < bolas; k++)
                {
                    var b = new GameObject("Bola").transform; b.SetParent(c, false);
                    float r = 26f + (float)rnd.NextDouble() * 30f;
                    b.localPosition = new Vector3((k - bolas * 0.5f) * r * 0.8f, (float)rnd.NextDouble() * 6f, (float)(rnd.NextDouble() - 0.5) * r);
                    b.localScale = new Vector3(r, r * 0.55f, r * 0.8f);
                    b.gameObject.AddComponent<MeshFilter>().sharedMesh = Facetada(1, 0.12f, i * 10 + k);
                    var mr = b.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                }
                nubes.Add(c);
            }
        }

        void Update()
        {
            if (nubes.Count == 0 || t == null) return;
            float v = Guardianes.Integracion.ClimaZona.Viento;
            var td = t.terrainData; var o = t.transform.position;
            foreach (var c in nubes)
            {
                c.position += vientoNubes * (0.6f + v * 2.5f) * Time.deltaTime;
                if (c.position.x > o.x + td.size.x * 1.4f) c.position -= new Vector3(td.size.x * 1.8f, 0f, 0f);
                if (c.position.z < o.z - td.size.z * 0.4f) c.position += new Vector3(0f, 0f, td.size.z * 1.8f);
            }
        }

        // ------------------------------------------------------------------ peñas facetadas
        void Penas(Material mat)
        {
            var raiz = new GameObject("Penas_LowPoly").transform; raiz.SetParent(transform, false);
            var td = t.terrainData; var o = t.transform.position;
            var rnd = new System.Random(zona == Zona.Puna ? 21 : zona == Zona.Laderas ? 22 : 23);
            int puestas = 0;
            for (int intento = 0; intento < 900 && puestas < 70; intento++)
            {
                float u = (float)rnd.NextDouble(), w = (float)rnd.NextDouble();
                var p = new Vector3(o.x + u * td.size.x, 0f, o.z + w * td.size.z);
                p.y = t.SampleHeight(p) + o.y;
                var nrm = td.GetInterpolatedNormal(u, w);
                float pend = Vector3.Angle(nrm, Vector3.up);
                float ds = LimiteRecorrido.DistanciaSendero(p);
                if (ds < 6f || ds > 70f) continue;              // cerca del recorrido, sin tapar el sendero
                if (pend < 12f && rnd.NextDouble() < 0.6) continue; // más peñas en las laderas
                float s = 0.6f + (float)rnd.NextDouble() * (pend > 20f ? 3.2f : 1.6f);
                var go = new GameObject("Pena"); go.transform.SetParent(raiz, false);
                go.transform.position = p - nrm * s * 0.25f;
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, nrm) * Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                go.transform.localScale = new Vector3(s * (0.8f + (float)rnd.NextDouble() * 0.6f), s * (0.5f + (float)rnd.NextDouble() * 0.5f), s * (0.8f + (float)rnd.NextDouble() * 0.6f));
                var mesh = Facetada(1, 0.28f, 100 + puestas, UV(Bioma.Roca, 4 + rnd.Next(8)));
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                if (s > 1.2f) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; mc.convex = true; }
                puestas++;
            }
        }

        // ------------------------------------------------------------------ icosfera facetada con ruido
        static readonly Dictionary<int, Mesh> cacheNubes = new Dictionary<int, Mesh>();
        static Mesh Facetada(int subdiv, float ruido, int semilla, Vector2? uv = null)
        {
            if (uv == null && cacheNubes.TryGetValue(semilla % 6, out var c0)) return c0;
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3> { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) };
            var f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int s = 0; s < subdiv; s++)
            {
                var nf = new List<int>(); var medio = new Dictionary<long, int>();
                int M(int a, int b)
                {
                    long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (medio.TryGetValue(k, out int idx)) return idx;
                    v.Add(((v[a] + v[b]) * 0.5f)); medio[k] = v.Count - 1; return v.Count - 1;
                }
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = M(a, b), bc = M(b, c), ca = M(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            var rnd = new System.Random(semilla);
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized * (0.5f + ((float)rnd.NextDouble() - 0.5f) * ruido);
            // vértices sin compartir: caras planas
            var vv = new List<Vector3>(); var uu = new List<Vector2>(); var tt = new List<int>();
            for (int i = 0; i < f.Count; i++) { vv.Add(v[f[i]]); uu.Add(uv ?? Vector2.zero); tt.Add(i); }
            var m = new Mesh { name = "Facetada_" + semilla };
            m.SetVertices(vv); m.SetUVs(0, uu); m.SetTriangles(tt, 0); m.RecalculateNormals(); m.RecalculateBounds();
            if (uv == null) cacheNubes[semilla % 6] = m;
            return m;
        }
    }
}
