using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Rocas con modelos Kenney Nature Kit ya importados (Terceros/Kenney_NatureKit/Modelos), escala uniforme,
    /// materiales Bloque_Roca / Bloque_Liquen por instancia. Collider convexo solo en piezas ≥ 1,4 m de alto o ≥ 2,5 m de ancho.
    /// · Morrenas: cordones irregulares (cresta real + dos cordones laterales) con huecos, bloques grandes y satélites,
    ///   y un manto de detritos que se aclara al alejarse de la cresta.
    /// · Canchales: conos de derrubios al pie de las pendientes fuertes (bloques mayores abajo).
    /// · Roquedales de vizcacha: anillo de refugio a 9,8–15 m (más denso al lado contrario del sendero) y solo piedras
    ///   bajas (≤ 0,35 m) dentro de los 9,5 m que recorre al huir (Vizcacha.cs: 6–9 m).
    /// </summary>
    public static partial class AmbientarLaderasPrueba
    {
        const string KDIR = "Assets/_Proyecto/Terceros/Kenney_NatureKit/Modelos/";
        const float COL_ALTO = 1.4f, COL_ANCHO = 2.5f;

        class ModeloK { public GameObject go; public Vector3 tam; public float minY; }
        static Dictionary<string, ModeloK> catK;
        static Material matRoca, matLiquen;
        static int nRocas;

        static ModeloK K(string n)
        {
            if (catK == null) catK = new Dictionary<string, ModeloK>();
            if (catK.TryGetValue(n, out var m) && m.go != null) return m;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(KDIR + n + ".fbx");
            if (go == null) throw new System.Exception("No existe el modelo Kenney " + n);
            var w2l = go.transform.worldToLocalMatrix;
            var b = new Bounds(); bool primero = true;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var mb = mf.sharedMesh.bounds; var mat = w2l * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = mat.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (primero) { b = new Bounds(p, Vector3.zero); primero = false; } else b.Encapsulate(p);
                }
            }
            m = new ModeloK { go = go, tam = b.size, minY = b.min.y }; catK[n] = m; return m;
        }

        static string Elegir(Ctx c, params string[] ops) => ops[c.Ri(ops.Length)];

        static GameObject InstanciarK(Transform padre, string nombre, string modelo, bool liquen)
        {
            if (matRoca == null)
            {
                matRoca = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Proyecto/Ambientacion/Diseno/Bloque_Roca.mat");
                matLiquen = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Proyecto/Ambientacion/Diseno/Bloque_Liquen.mat");
                if (matRoca == null || matLiquen == null) throw new System.Exception("Faltan Bloque_Roca / Bloque_Liquen.");
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(K(modelo).go, padre);
            go.name = nombre + "_" + (nRocas++);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    string n = ms[i] != null ? ms[i].name : "";
                    ms[i] = liquen || n.Contains("Liquen") || n.Contains("grass") ? matLiquen : matRoca;   // la «hierba» de Kenney → liquen
                }
                r.sharedMaterials = ms;
            }
            return go;
        }

        /// Roca con la base hundida según su tamaño y la pendiente (no queda flotando en el lado de abajo).
        static GameObject Roca(Ctx c, Transform padre, string nombre, string modelo, Vector2 p, float tam, float inclinar, bool liquen)
        {
            var k = K(modelo);
            float s = tam / Mathf.Max(k.tam.x, Mathf.Max(k.tam.y, k.tam.z));
            float h = k.tam.y * s, w = Mathf.Max(k.tam.x, k.tam.z) * s;
            var go = InstanciarK(padre, nombre, modelo, liquen);
            var n = Normal(p); float pend = Vector3.Angle(Vector3.up, n) * Mathf.Deg2Rad;
            float hundir = 0.12f * h + Mathf.Tan(pend) * 0.5f * w * (1f - inclinar) * 0.9f + 0.03f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, inclinar))
                                    * Quaternion.Euler(c.Rf(-6f, 6f), c.Rf(0f, 360f), c.Rf(-6f, 6f));
            go.transform.localScale = Vector3.one * s;
            go.transform.position = new Vector3(p.x, Alto(p) - hundir - k.minY * s, p.y);
            if (h >= COL_ALTO || w >= COL_ANCHO)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = true; }
            c.Ocupar(p, w * 0.45f);
            return go;
        }

        static (float h, float w) Medidas(string modelo, float tam)
        {
            var k = K(modelo); float s = tam / Mathf.Max(k.tam.x, Mathf.Max(k.tam.y, k.tam.z));
            return (k.tam.y * s, Mathf.Max(k.tam.x, k.tam.z) * s);
        }

        static bool IntentarRoca(Ctx c, Transform g, string nombre, string modelo, Vector2 p, float tam, float inclinar, bool liquen, float distSendero = 4f)
        {
            var (h, w) = Medidas(modelo, tam);
            if (h > 1.2f) distSendero = Mathf.Max(distSendero, 7f);
            if (!Libre(c, p, w * 0.5f, h, distSendero) || c.Choca(p, w * 0.4f)) return false;
            Roca(c, g, nombre, modelo, p, tam, inclinar, liquen);
            return true;
        }

        static Vector2 Dir(Ctx c) { float a = c.Rf(0f, Mathf.PI * 2f); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }

        static string Rocas(Ctx c, Transform raiz)
        {
            nRocas = 0;
            var g = new GameObject("Rocas_Kenney").transform; g.SetParent(raiz, false);
            int vz = Roquedales(c, g);           // primero: las vizcachas tienen prioridad
            int mo = Morrenas(c, g);
            int ca = Canchales(c, g);
            int pe = Pedregal(c, g);
            return "Rocas Kenney: " + mo + " en morrenas, " + ca + " en canchales, " + pe + " en el pedregal del valle, " + vz + " en roquedales de vizcacha · total en la ambientación " + nRocas;
        }

        // ------------------------------------------------------------------ morrenas
        static int Morrenas(Ctx c, Transform padre)
        {
            int cnt = 0;
            foreach (var (cresta, nombre, interior) in new[] { (MORRENA_O, "Morrena_Oeste", 1f), (MORRENA_E, "Morrena_Este", -1f) })
            {
                var g = new GameObject(nombre).transform; g.SetParent(padre, false);
                var pts = Remuestrear(cresta, 2f); int n = pts.Count;
                var nrm = new Vector2[n]; var off = new float[n];
                for (int i = 0; i < n; i++)
                {
                    var d = (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized; nrm[i] = new Vector2(d.y, -d.x);
                    if (nrm[i].x * interior < 0f) nrm[i] = -nrm[i];      // nrm apunta hacia el centro del valle
                    float mejor = float.MinValue;
                    for (float k = -12f; k <= 12f; k += 1f) { float h = Alto(pts[i] + nrm[i] * k); if (h > mejor) { mejor = h; off[i] = k; } }
                }
                off = Suavizar(Suavizar(off, 6), 6);
                var cima = new Vector2[n]; for (int i = 0; i < n; i++) cima[i] = pts[i] + nrm[i] * off[i];

                // cordones: cresta real, uno hacia el valle y otro hacia fuera
                var cordones = new[] { (0f, 1f), (c.Rf(8f, 12f), 0.6f), (-c.Rf(7f, 11f), 0.45f) };
                foreach (var (desp, fuerza) in cordones)
                {
                    float sem = c.Rf(0f, 100f), s = c.Rf(0f, 6f), L = (n - 1) * 2f;
                    while (true)
                    {
                        s += c.Rf(3.5f, 6.5f) / Mathf.Sqrt(fuerza);
                        int i = Mathf.RoundToInt(s / 2f); if (i >= n) break;
                        if (Mathf.PerlinNoise(s * 0.03f + sem, sem) < 0.36f) continue;            // huecos: cordón discontinuo
                        var q = cima[i] + nrm[i] * (desp + 8f * (Mathf.PerlinNoise(s * 0.02f, sem + 5f) - 0.5f));
                        bool grande = c.P(0.55f * fuerza);
                        float tam = grande ? c.Rf(4.0f, 7.5f) : c.Rf(2.0f, 3.6f);
                        string m = grande ? Elegir(c, "rock_largeC", "rock_largeE", "stone_largeA", "rock_largeC", "stone_tallA")
                                          : Elegir(c, "rock_tallA", "rock_tallE", "stone_tallB", "rock_largeE", "stone_largeA");
                        if (IntentarRoca(c, g, "Decor_Bloque_Morrena", m, q, tam, 0.35f, c.P(0.25))) cnt++;
                        int sat = 3 + c.Ri(5);
                        for (int j = 0; j < sat; j++)
                        {
                            var p2 = q + Dir(c) * c.Rf(0.45f, 0.95f) * tam;
                            string m2 = Elegir(c, "rock_tallE", "stone_tallB", "stone_smallTopA", "stone_largeA", "rock_largeC", "rock_largeE");
                            if (IntentarRoca(c, g, "Decor_Roca_Morrena", m2, p2, c.Rf(0.8f, 2.2f), 0.5f, c.P(0.2))) cnt++;
                        }
                    }
                }
                // manto de detritos: más denso sobre la cresta, se aclara hacia los lados
                float semD = c.Rf(0f, 100f); int puestos = 0;
                for (int k = 0; k < 9000 && puestos < 760; k++)
                {
                    int i = c.Ri(n); float lat = c.Rf(-36f, 36f);
                    var q = cima[i] + nrm[i] * lat + new Vector2(nrm[i].y, -nrm[i].x) * c.Rf(-1f, 1f);
                    float prob = Mathf.Exp(-(lat / 19f) * (lat / 19f)) * (0.3f + 0.9f * Fbm(q, 0.04f, semD));
                    if (!c.P(prob)) continue;
                    float tam = c.Rf(0.35f, 1.1f) * (c.P(0.15) ? 1.7f : 1f);
                    string m = Elegir(c, "stone_smallFlatA", "stone_smallFlatB", "stone_smallTopA", "rock_tallE", "rock_largeE");
                    if (IntentarRoca(c, g, "Decor_Piedra_Morrena", m, q, tam, 0.8f, c.P(0.15), 3f)) { cnt++; puestos++; }
                }
            }
            return cnt;
        }

        // ------------------------------------------------------------------ canchales al pie de las laderas
        static int Canchales(Ctx c, Transform padre)
        {
            var g = new GameObject("Canchales").transform; g.SetParent(padre, false);
            var cand = new List<(Vector2 p, Vector2 arriba)>();
            for (float x = -470f; x <= 470f; x += 6f)
                for (float z = -460f; z <= 340f; z += 6f)
                {
                    var p = new Vector2(x, z);
                    if (Pendiente(p) > 16f) continue;
                    var nn = Normal(p); var arriba = -new Vector2(nn.x, nn.z);
                    if (arriba.sqrMagnitude < 1e-6f) continue; arriba.Normalize();
                    if (Pendiente(p + arriba * 14f) < 24f) continue;
                    cand.Add((p, arriba));
                }
            cand = cand.OrderBy(_ => c.r.Next()).ToList();
            var centros = new List<Vector2>(); int cnt = 0;
            foreach (var (p, arriba) in cand)
            {
                if (centros.Count >= 11) break;
                if (Fbm(p, 0.012f, 61f) < 0.42f || centros.Any(q => Vector2.Distance(q, p) < 60f) || !Libre(c, p, 3f, 0.5f, 6f)) continue;
                centros.Add(p);
                var lado = new Vector2(arriba.y, -arriba.x);
                for (int j = 0; j < 70; j++)
                {
                    float t = Mathf.Pow(c.Rf(0f, 1f), 0.8f);
                    var q = p + arriba * (t * 26f - 3f) + lado * c.Rf(-1f, 1f) * (5f + 11f * t);
                    float tam = Mathf.Lerp(1.7f, 0.3f, t) * c.Rf(0.6f, 1.2f);       // los bloques grandes ruedan más lejos
                    string m = tam > 1.1f ? Elegir(c, "rock_largeC", "rock_largeE", "stone_largeA", "rock_tallE")
                                          : Elegir(c, "stone_smallFlatA", "stone_smallFlatB", "stone_smallTopA", "rock_tallE");
                    if (IntentarRoca(c, g, "Decor_Piedra_Canchal", m, q, tam, 0.85f, c.P(0.12))) cnt++;
                }
            }
            return cnt;
        }

        // ------------------------------------------------------------------ pedregal: cantos sueltos en el fondo del valle (más arriba, más piedra)
        static int Pedregal(Ctx c, Transform padre)
        {
            var g = new GameObject("Pedregal_Valle").transform; g.SetParent(padre, false);
            int cnt = 0;
            for (int k = 0; k < 9000 && cnt < 520; k++)
            {
                var p = new Vector2(c.Rf(-230f, 230f), c.Rf(-260f, 370f));
                float prob = S01(-260f, 120f, p.y) * Mathf.Pow(Fbm(p, 0.035f, 51f), 2f) * 1.6f;
                if (!c.P(prob)) continue;
                int grupo = 1 + c.Ri(4);
                for (int j = 0; j < grupo; j++)
                {
                    var q = p + Dir(c) * c.Rf(0f, 2.5f);
                    float tam = c.Rf(0.3f, 0.9f) * (c.P(0.1) ? 1.8f : 1f);
                    string m = Elegir(c, "stone_smallFlatA", "stone_smallFlatB", "stone_smallTopA", "rock_tallE", "stone_largeA");
                    if (IntentarRoca(c, g, "Decor_Piedra_Valle", m, q, tam, 0.8f, c.P(0.2), 3f)) cnt++;
                }
            }
            return cnt;
        }

        // ------------------------------------------------------------------ roquedales de vizcacha
        static int Roquedales(Ctx c, Transform padre)
        {
            int cnt = 0, k = 0;
            foreach (var v in c.vizcachas)
            {
                var g = new GameObject("Roquedal_Vizcacha_" + (++k)).transform; g.SetParent(padre, false);
                var H = XZ(v); var s = MasCercano(H, SENDERO);
                var lejos = (H - s).sqrMagnitude > 0.01f ? (H - s).normalized : Dir(c);
                int grandes = 0, puestas = 0;
                for (int j = 0; j < 160 && puestas < 18; j++)
                {
                    var d = Dir(c); float cara = Vector2.Dot(d, lejos) * 0.5f + 0.5f;
                    if (!c.P(0.25f + 0.75f * cara)) continue;
                    var p = H + d * c.Rf(9.9f, 15f);
                    bool grande = grandes < 4;
                    float tam = grande ? c.Rf(1.8f, 2.9f) : c.Rf(0.8f, 1.6f);
                    string m = grande ? Elegir(c, "rock_tallA", "stone_tallA", "rock_largeC", "rock_largeE") : Elegir(c, "rock_tallE", "stone_tallB", "stone_largeA", "stone_smallTopA");
                    if (IntentarRoca(c, g, "Decor_Roca_Roquedal", m, p, tam, 0.4f, c.P(0.3))) { cnt++; puestas++; if (grande) grandes++; }
                }
                // piedras bajas dentro del área de huida (≤ 0,35 m: las salta)
                for (int j = 0, b = 0; j < 60 && b < 9; j++)
                {
                    var p = H + Dir(c) * c.Rf(2.5f, 9f);
                    string m = c.P(0.5) ? "stone_smallFlatA" : "stone_smallFlatB";
                    float tam = c.Rf(0.4f, 0.75f);
                    var (h, _) = Medidas(m, tam); if (h > 0.32f) tam *= 0.32f / h;
                    if (IntentarRoca(c, g, "Decor_Piedra_Roquedal", m, p, tam, 0.85f, c.P(0.3), 3f)) { cnt++; b++; }
                }
            }
            return cnt;
        }
    }
}
