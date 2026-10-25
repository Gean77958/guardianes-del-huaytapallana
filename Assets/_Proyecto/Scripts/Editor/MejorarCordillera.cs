using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Cordillera glaciar low-poly del Huaytapallana en tres capas, dentro de su propia raíz
    /// "=== CORDILLERA MEJORADA (generado) ===":
    ///   1. Colinas delanteras (pajonal y roca parda).
    ///   2. Macizo glaciar: varias cumbres con una gran rampa de nieve y hielo que mira a la cámara, lenguas
    ///      glaciares que bajan por los valles y crestas de roca oscura en los lomos que las separan.
    ///   3. Cordillera lejana nevada con colores atmosféricos.
    /// Perfil del macizo (de la cresta hacia la cámara): arista corta → rampa glaciar (~30°) → banda de roca
    /// empinada → colinas. La nieve se decide con campos suaves (altura relativa a cada cumbre y espolones),
    /// no por triángulo, para que forme superficies amplias y continuas.
    /// La cordillera original de "=== PUNA (generado) ===" no se toca: se lee (solo lectura) para que las capas
    /// nuevas la envuelvan y no asome. No cambia luz, niebla ni cámara. Repetible (mismo resultado, mismos GUID)
    /// y reversible con "Quitar cordillera mejorada".
    /// </summary>
    public static class MejorarCordillera
    {
        const string RAIZ = "=== CORDILLERA MEJORADA (generado) ===";
        const string PUNA = "=== PUNA (generado) ===";
        const string ORIGINAL = "Cordillera_Huaytapallana";
        const string ESCENA = "Carlos_Sandbox";
        const string DIR = "Assets/_Proyecto/Ambientacion/CordilleraMejorada";
        const int SEMILLA = 5557;            // altitud del Huaytapallana (m s. n. m.)
        const float MARGEN = 30f;            // cuánto quedan las capas nuevas por encima de la original
        const float BASE = 30f;              // altura del pie de las montañas (el altiplano lejano está a 38 m)
        const string U = "Mejorar cordillera";

        // macizo
        const float MX0 = -2400f, MX1 = 2400f, MZ0 = 800f, MZ1 = 2750f;
        const float FRENTE = 1250f, DORSO = 650f;
        // colinas
        const float CX0 = -1800f, CX1 = 1800f, CZ0 = 640f, CZ1 = 1080f;
        // lejana
        const float LX0 = -4500f, LX1 = 4500f, LZ0 = 2850f, LZ1 = 3700f;

        enum Tipo { Pajonal, RocaParda, RocaGris, Nieve, Hielo }
        const int TIPOS = 5;

        delegate float FAltura(float x, float z);
        delegate Tipo FTipo(float h, float pendiente, float x, float z);

        // cumbres del macizo: x, altura, anchura
        static readonly Vector3[] CUMBRES =
        {
            new Vector3(-60f, 1080f, 330f), new Vector3(330f, 1000f, 270f), new Vector3(-520f, 970f, 300f),
            new Vector3(820f, 900f, 360f), new Vector3(-1080f, 920f, 340f), new Vector3(1420f, 800f, 420f),
            new Vector3(-1750f, 760f, 460f), new Vector3(2050f, 640f, 420f), new Vector3(-2200f, 620f, 400f),
        };

        // ------------------------------------------------------------------ menús
        [MenuItem("Guardianes/Ambientación/★ Mejorar cordillera", priority = 5)]
        public static void Mejorar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA &&
                !EditorUtility.DisplayDialog("Cordillera",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿Continuar igual?",
                    "Sí", "Cancelar"))
                return;

            try
            {
                EditorUtility.DisplayProgressBar("Cordillera", "Leyendo la cordillera original…", 0.05f);
                var env = new Envolvente();
                var puna = GameObject.Find(PUNA);
                var orig = puna != null ? puna.transform.Find(ORIGINAL) : null;
                if (orig != null)
                    foreach (var mf in orig.GetComponentsInChildren<MeshFilter>(true))
                        if (mf.sharedMesh != null) env.Agregar(mf.sharedMesh, mf.transform);
                if (env.Triangulos == 0)
                    Debug.LogWarning("[Cordillera] No se encontró " + PUNA + "/" + ORIGINAL + "; las capas nuevas no podrán envolverla.");

                Carpeta(DIR + "/Mallas"); Carpeta(DIR + "/Materiales");
                var cerca = new[]
                {
                    Mat("Cordillera_Pajonal", new Color(0.52f, 0.45f, 0.29f), 0.05f),
                    Mat("Cordillera_RocaParda", new Color(0.34f, 0.26f, 0.20f), 0.10f),
                    Mat("Cordillera_RocaGris", new Color(0.25f, 0.25f, 0.27f), 0.12f),
                    Mat("Cordillera_Nieve", new Color(0.95f, 0.96f, 0.98f), 0.30f),
                    Mat("Cordillera_Hielo", new Color(0.66f, 0.82f, 0.93f), 0.50f),
                };
                var lejana = Mat("Lejana_RocaParda", new Color(0.40f, 0.43f, 0.51f), 0.05f);
                var lejos = new[]
                {
                    lejana, lejana,
                    Mat("Lejana_RocaGris", new Color(0.36f, 0.40f, 0.49f), 0.08f),
                    Mat("Lejana_Nieve", new Color(0.86f, 0.90f, 0.97f), 0.30f),
                    Mat("Lejana_Hielo", new Color(0.72f, 0.82f, 0.93f), 0.40f),
                };

                // raíz propia: se reutiliza y se vacía
                GameObject raiz = null;
                foreach (var go in escena.GetRootGameObjects())
                {
                    if (go.name != RAIZ) continue;
                    if (raiz == null) raiz = go; else Undo.DestroyObjectImmediate(go);
                }
                if (raiz == null) { raiz = new GameObject(RAIZ); Undo.RegisterCreatedObjectUndo(raiz, U); }
                for (int i = raiz.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);
                Undo.RecordObject(raiz.transform, U);
                raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                raiz.transform.localScale = Vector3.one;

                var r = new System.Random(SEMILLA);
                int total = 0;
                var cuenta = new int[TIPOS];

                EditorUtility.DisplayProgressBar("Cordillera", "Colinas delanteras…", 0.2f);
                total += Objeto(raiz.transform, "Colinas_Delanteras",
                    Capa("Cordillera_Colinas", CX0, CX1, CZ0, CZ1, 72, 9, AlturaColinas, TipoColinas, env, r, null), cerca);

                EditorUtility.DisplayProgressBar("Cordillera", "Macizo glaciar…", 0.45f);
                total += Objeto(raiz.transform, "Macizo_Huaytapallana",
                    Capa("Cordillera_Macizo", MX0, MX1, MZ0, MZ1, 96, 39, AlturaMacizo, TipoMacizo, env, r, cuenta), cerca);

                EditorUtility.DisplayProgressBar("Cordillera", "Cordillera lejana…", 0.8f);
                total += Objeto(raiz.transform, "Cordillera_Lejana",
                    Capa("Cordillera_Lejana", LX0, LX1, LZ0, LZ1, 90, 9, AlturaLejana, TipoLejana, null, r, null), lejos);

                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = raiz;
                float tm = Mathf.Max(1, cuenta[0] + cuenta[1] + cuenta[2] + cuenta[3] + cuenta[4]);
                Debug.Log("[Cordillera] Listo: 3 capas, " + total + " triángulos. Macizo: nieve " + Mathf.RoundToInt(100f * cuenta[3] / tm) +
                          " %, hielo " + Mathf.RoundToInt(100f * cuenta[4] / tm) + " %, roca " + Mathf.RoundToInt(100f * (cuenta[1] + cuenta[2]) / tm) +
                          " %. Original envuelta (" + env.Triangulos + " triángulos leídos, sin modificar).");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Guardianes/Ambientación/Quitar cordillera mejorada", priority = 6)]
        public static void Quitar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            int n = 0;
            foreach (var go in escena.GetRootGameObjects())
                if (go.name == RAIZ) { Undo.DestroyObjectImmediate(go); n++; }
            if (n == 0) { Debug.Log("[Cordillera] No había cordillera mejorada en la escena."); return; }
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Debug.Log("[Cordillera] Cordillera mejorada quitada; queda la original de " + PUNA + ".");
        }

        // ------------------------------------------------------------------ campos suaves
        static float Perlin(float x, float z) => Mathf.PerlinNoise(x + 37.1f, z + 91.7f);
        static float Crestas(float x, float z) => 1f - Mathf.Abs(2f * Perlin(x, z) - 1f);   // ruido con aristas
        static float Suave(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        // caída suave hacia los bordes de una capa (sin paredes verticales)
        static float Borde(float a, float a0, float a1, float ancho) => Suave((a - a0) / ancho) * Suave((a1 - a) / ancho);

        static float CrestaZ(float x) => 2000f + 170f * Mathf.Sin(x * 0.0011f + 0.7f) + 80f * Mathf.Sin(x * 0.0031f + 2f);

        static float CrestaH(float x)
        {
            float c = 430f + 90f * Perlin(x * 0.0018f, 3.1f);
            foreach (var p in CUMBRES)
            {
                float k = (x - p.x) / p.z;
                c = Mathf.Max(c, p.y * Mathf.Exp(-k * k));
            }
            return c + (Crestas(x * 0.004f, 11f) - 0.5f) * 60f;
        }

        // 0 en la cresta → 1 al pie (cara que mira a la cámara)
        static float UFrente(float x, float z) => Mathf.Clamp01((CrestaZ(x) - z) / FRENTE);

        // perfil frontal: arista → rampa glaciar → banda de roca → colinas
        static float Perfil(float u)
        {
            if (u < 0.06f) return 1f - 0.08f * (u / 0.06f);                          // arista (~40°)
            if (u < 0.50f) return 0.92f - 0.34f * ((u - 0.06f) / 0.44f);               // rampa glaciar (~30°)
            if (u < 0.74f) return 0.58f - 0.40f * Suave((u - 0.50f) / 0.24f);          // pared de roca (~55°)
            return 0.18f * (1f - Suave((u - 0.74f) / 0.26f));                          // pie
        }

        // espolones (+) y valles (−) que bajan por la cara frontal; peso máximo en la rampa y la pared
        static float Espolon(float x, float z) => Mathf.Sin(x * 0.0068f + 6.6f * Perlin(x * 0.0012f, z * 0.0012f));
        static float PesoEspolon(float u) => Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.04f) / 0.86f));

        static float AlturaMacizo(float x, float z)
        {
            float cresta = CrestaH(x);
            float d = z - CrestaZ(x), forma, u;
            if (d <= 0f) { u = Mathf.Clamp01(-d / FRENTE); forma = Perfil(u); }
            else { u = Mathf.Clamp01(d / DORSO); forma = Mathf.Pow(1f - u, 1.2f); }
            float alto = BASE + (cresta - BASE) * forma;
            if (d <= 0f) alto += Espolon(x, z) * cresta * 0.07f * PesoEspolon(u);
            // la superficie del glaciar es lisa; la roca (arista y pared) es rugosa
            float rugoso = d > 0f || u < 0.06f || (u > 0.5f && u < 0.78f) ? 1f : 0.3f;
            alto += (Crestas(x * 0.009f, z * 0.009f) - 0.5f) * 60f * rugoso * forma;
            float colinas = BASE + 80f * Perlin(x * 0.0021f + 5f, z * 0.0021f + 9f);
            float borde = Borde(x, MX0, MX1, 450f) * Suave((MZ1 - z) / 300f);
            return Mathf.Lerp(12f, Mathf.Max(alto, colinas), borde);
        }

        static float AlturaColinas(float x, float z)
        {
            float cz = 860f + 70f * Mathf.Sin(x * 0.0024f + 1.1f);
            float d = (z - cz) / 210f;
            float cresta = 70f + 170f * Mathf.Pow(Perlin(x * 0.0016f + 21f, 4f), 1.4f) + (Crestas(x * 0.006f, 2f) - 0.5f) * 60f;
            float forma = Mathf.Clamp01(1f - d * d);
            float borde = Borde(x, CX0, CX1, 350f) * Borde(z, CZ0, CZ1, 60f);
            return Mathf.Lerp(12f, 15f + Mathf.Max(0f, cresta) * forma, borde);
        }

        static float CrestaLejana(float x) =>
            900f + 450f * Perlin(x * 0.0011f + 40f, 1.7f) + (Crestas(x * 0.0035f, 9f) - 0.5f) * 220f
            + 250f * Mathf.Clamp01(Mathf.Abs(x) / 3000f);                              // asoma a los lados del macizo

        static float AlturaLejana(float x, float z)
        {
            float cz = 3250f + 150f * Mathf.Sin(x * 0.0009f + 0.3f);
            float d = z - cz;
            float u = d < 0f ? Mathf.Clamp01(-d / 420f) : Mathf.Clamp01(d / 450f);
            float forma = Mathf.Pow(1f - u, 1.3f);
            float h = BASE + (CrestaLejana(x) - BASE) * forma + (Crestas(x * 0.007f, z * 0.007f) - 0.5f) * 70f * forma;
            return Mathf.Lerp(0f, h, Borde(x, LX0, LX1, 800f) * Borde(z, LZ0, LZ1, 80f));
        }

        // ------------------------------------------------------------------ materiales por cara
        static Tipo TipoMacizo(float h, float p, float x, float z)
        {
            float cresta = CrestaH(x);
            float hn = (h - BASE) / Mathf.Max(1f, cresta - BASE);   // 0 pie, 1 cumbre
            float u = UFrente(x, z);
            float e = Espolon(x, z) * PesoEspolon(u);
            float valle = Mathf.Clamp01(-e * 1.4f), lomo = Mathf.Clamp01(e * 1.4f);
            float ruido = Perlin(x * 0.003f + 3.3f, z * 0.003f + 1.7f);
            bool atras = z > CrestaZ(x);

            // límite inferior del glaciar: baja por los valles (lenguas), sube por los lomos
            float limite = 0.55f - 0.32f * valle + 0.10f * lomo + 0.08f * (ruido - 0.5f);
            if (atras) limite = 0.45f;
            if (h > 280f && hn > limite)
            {
                if (p > 52f) return Tipo.RocaGris;                                 // paredes y aristas verticales
                if (lomo > 0.6f && p > 36f && hn < 0.9f) return Tipo.RocaGris;     // crestas que separan las lenguas
                if (valle > 0.25f && hn < limite + 0.30f) return Tipo.Hielo;       // lenguas glaciares
                if (hn < limite + 0.08f) return Tipo.Hielo;                        // frente azulado del glaciar
                if (p > 28f && ruido > 0.64f) return Tipo.Hielo;                   // hielo expuesto en la ladera
                return Tipo.Nieve;
            }
            if (h > 280f && hn > limite - 0.06f && p < 34f && valle > 0.15f) return Tipo.Hielo;   // morrena con hielo
            if (p > 40f || lomo > 0.5f || hn > 0.3f) return ruido > 0.45f ? Tipo.RocaGris : Tipo.RocaParda;
            return h > 140f ? Tipo.RocaParda : Tipo.Pajonal;
        }

        static Tipo TipoColinas(float h, float p, float x, float z)
        {
            float ruido = Perlin(x * 0.004f + 3.3f, z * 0.004f + 1.7f);
            if (p > 34f) return ruido > 0.5f ? Tipo.RocaGris : Tipo.RocaParda;
            if (h > 170f + 40f * ruido) return Tipo.RocaParda;
            return ruido > 0.72f ? Tipo.RocaParda : Tipo.Pajonal;
        }

        static Tipo TipoLejana(float h, float p, float x, float z)
        {
            float hn = (h - BASE) / Mathf.Max(1f, CrestaLejana(x) - BASE);
            float ruido = Perlin(x * 0.002f + 5f, z * 0.002f);
            if (p > 54f) return Tipo.RocaGris;
            if (hn > 0.48f + 0.10f * (ruido - 0.5f)) return hn < 0.58f ? Tipo.Hielo : Tipo.Nieve;
            return ruido > 0.5f ? Tipo.RocaGris : Tipo.RocaParda;
        }

        // ------------------------------------------------------------------ malla facetada
        static Mesh Capa(string nombre, float x0, float x1, float z0, float z1, int nx, int nz,
                         FAltura altura, FTipo tipo, Envolvente env, System.Random r, int[] cuenta)
        {
            float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz, radio = 0.9f * Mathf.Max(dx, dz);
            var P = new Vector3[nx + 1, nz + 1];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = x0 + i * dx, z = z0 + j * dz;
                    float jx = (float)(r.NextDouble() - 0.5) * 0.5f, jz = (float)(r.NextDouble() - 0.5) * 0.5f;
                    if (i > 0 && i < nx) x += jx * dx;                  // rejilla algo irregular: facetas menos repetitivas
                    if (j > 0 && j < nz) z += jz * dz;
                    float h = altura(x, z);
                    if (env != null && i > 0 && i < nx && j > 0 && j < nz)
                    {
                        float e = env.Altura(x, z, radio);
                        if (e > float.MinValue) h = Mathf.Max(h, e + MARGEN);
                    }
                    P[i, j] = new Vector3(x, h, z);
                }

            var listas = new List<Vector3>[TIPOS];
            for (int k = 0; k < TIPOS; k++) listas[k] = new List<Vector3>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-6f) return;                     // triángulo degenerado
                if (n.y < 0f) { var t = b; b = c; c = t; n = -n; }      // siempre hacia arriba: sin caras invertidas
                float pend = Vector3.Angle(n, Vector3.up);
                var cen = (a + b + c) / 3f;
                int k = (int)tipo(cen.y, pend, cen.x, cen.z);
                if (cuenta != null) cuenta[k]++;
                var l = listas[k];
                l.Add(a); l.Add(b); l.Add(c);
            }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    Vector3 p00 = P[i, j], p10 = P[i + 1, j], p01 = P[i, j + 1], p11 = P[i + 1, j + 1];
                    // la diagonal sigue la arista más alta: crestas afiladas
                    if (p00.y + p11.y >= p10.y + p01.y) { Tri(p00, p01, p11); Tri(p00, p11, p10); }
                    else { Tri(p00, p01, p10); Tri(p10, p01, p11); }
                }

            var v = new List<Vector3>();
            var m = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
            var subs = new List<int>[TIPOS];
            for (int k = 0; k < TIPOS; k++)
            {
                subs[k] = new List<int>(listas[k].Count);
                foreach (var p in listas[k]) { subs[k].Add(v.Count); v.Add(p); }
            }
            m.SetVertices(v);
            m.subMeshCount = TIPOS;
            for (int k = 0; k < TIPOS; k++) m.SetTriangles(subs[k], k);
            m.RecalculateNormals();   // vértices sin compartir → caras planas
            m.RecalculateBounds();
            return Reutilizar(m, DIR + "/Mallas/" + nombre + ".asset");
        }

        static int Objeto(Transform padre, string nombre, Mesh malla, Material[] mats)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = ShadowCastingMode.Off;   // como la original: a más de 1 km no hay sombras en tiempo real
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return malla.triangles.Length / 3;
        }

        // ------------------------------------------------------------------ envolvente de la cordillera original (solo lectura)
        class Envolvente
        {
            const float CELDA = 100f;
            readonly List<Vector3> v = new List<Vector3>();
            readonly Dictionary<long, List<int>> tris = new Dictionary<long, List<int>>();
            readonly Dictionary<long, List<int>> verts = new Dictionary<long, List<int>>();
            public int Triangulos => v.Count / 3;

            static long K(int i, int j) => ((long)i << 32) ^ (uint)j;
            static int Ce(float a) => Mathf.FloorToInt(a / CELDA);

            static void Poner(Dictionary<long, List<int>> d, long k, int id)
            {
                if (!d.TryGetValue(k, out var l)) d[k] = l = new List<int>();
                l.Add(id);
            }

            public void Agregar(Mesh m, Transform t)
            {
                var vs = m.vertices; var ts = m.triangles;
                for (int k = 0; k + 2 < ts.Length; k += 3)
                {
                    int id = v.Count;
                    Vector3 a = t.TransformPoint(vs[ts[k]]), b = t.TransformPoint(vs[ts[k + 1]]), c = t.TransformPoint(vs[ts[k + 2]]);
                    v.Add(a); v.Add(b); v.Add(c);
                    int i0 = Ce(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), i1 = Ce(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
                    int j0 = Ce(Mathf.Min(a.z, Mathf.Min(b.z, c.z))), j1 = Ce(Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
                    for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) Poner(tris, K(i, j), id);
                    for (int q = 0; q < 3; q++) Poner(verts, K(Ce(v[id + q].x), Ce(v[id + q].z)), id + q);
                }
            }

            /// <summary>Altura máxima de la cordillera original en (x, z) y de sus vértices a menos de <paramref name="radio"/>.</summary>
            public float Altura(float x, float z, float radio)
            {
                float h = float.MinValue;
                if (tris.TryGetValue(K(Ce(x), Ce(z)), out var l))
                    foreach (int id in l)
                    {
                        Vector3 a = v[id], b = v[id + 1], c = v[id + 2];
                        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                        if (Mathf.Abs(d) < 1e-6f) continue;
                        float w1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                        float w2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                        float w3 = 1f - w1 - w2;
                        if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
                        h = Mathf.Max(h, w1 * a.y + w2 * b.y + w3 * c.y);
                    }
                // vértices cercanos (cumbres entre dos puntos de la rejilla)
                int ci = Ce(x), cj = Ce(z), rr = Mathf.CeilToInt(radio / CELDA);
                float r2 = radio * radio;
                for (int i = ci - rr; i <= ci + rr; i++)
                    for (int j = cj - rr; j <= cj + rr; j++)
                        if (verts.TryGetValue(K(i, j), out var lv))
                            foreach (int id in lv)
                            {
                                float ex = v[id].x - x, ez = v[id].z - z;
                                if (ex * ex + ez * ez < r2) h = Mathf.Max(h, v[id].y);
                            }
                return h;
            }
        }

        // ------------------------------------------------------------------ utilidades
        static Material Mat(string nombre, Color c, float liso)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", liso);
            return Reutilizar(m, DIR + "/Materiales/" + nombre + ".mat");
        }

        // Si el asset ya existe se sobrescribe con el recién generado (mismo GUID); si no, se crea.
        static T Reutilizar<T>(T nuevo, string ruta) where T : Object
        {
            var existente = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (existente == null)
            {
                AssetDatabase.CreateAsset(nuevo, ruta);
                return nuevo;
            }
            string nombre = existente.name;
            EditorUtility.CopySerialized(nuevo, existente);
            existente.name = nombre;
            EditorUtility.SetDirty(existente);
            Object.DestroyImmediate(nuevo);
            return existente;
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }
    }

    // ======================================================================================================
    // Versión 3: glaciar del Huaytapallana diseñado para la cámara real del Game View.
    // La versión anterior (MejorarCordillera) queda intacta; esta usa su propia raíz y su propio menú.
    // ======================================================================================================

    /// <summary>
    /// Campos de altura y de glaciar (solo System.Math, sin tipos de Unity: se pueden verificar fuera del Editor).
    /// La forma se define en coordenadas polares desde la cámara inicial del Guardián: así el glaciar ocupa la
    /// franja visible del Game View (por encima de las colinas del terreno, ~6,5°, y por debajo del HUD superior:
    /// con la cámara inclinada 12° el borde superior de la pantalla está a +18° y el panel de salud tapa ~12–17°
    /// en el centro). Las dos cumbres principales quedan en los huecos libres del HUD, a ±22°.
    /// </summary>
    public static class CampoGlaciar
    {
        public const float CX = 140f, CY = 31f, CZ = -305f, YAW0 = -3.9f;   // cámara de referencia
        public const float BASE = 30f;                                      // pie (el altiplano lejano está a 38 m)
        public const float NIEVE = 335f;                                    // límite del glaciar en las laderas
        public const float LENGUA = 235f;                                   // límite de las lenguas en los valles
        public const float FONDO = 650f;                                    // caída por detrás de la cresta
        const float RAD = (float)(System.Math.PI / 180.0);

        // valles glaciares: azimut (°), ancho (m), profundidad (m). Siguen la línea de visión: en pantalla son
        // lenguas blancas verticales separadas por costillas de roca.
        public static readonly float[] VAZ = { -36f, -28f, -18.5f, -11.5f, -3.5f, 4f, 11.5f, 18.5f, 28f, 36f };
        static readonly float[] VW = { 110f, 120f, 150f, 130f, 160f, 140f, 130f, 150f, 120f, 110f };
        public static readonly float[] VH = { 70f, 90f, 120f, 95f, 110f, 100f, 95f, 120f, 90f, 70f };

        // ---------------------------------------------------------------- ruido de gradiente propio (determinista)
        static readonly int[] P = Permutacion(5557);
        static int[] Permutacion(int semilla)
        {
            var b = new int[256];
            for (int i = 0; i < 256; i++) b[i] = i;
            var r = new System.Random(semilla);
            for (int i = 255; i > 0; i--) { int j = r.Next(i + 1); int t = b[i]; b[i] = b[j]; b[j] = t; }
            var p = new int[512];
            for (int i = 0; i < 512; i++) p[i] = b[i & 255];
            return p;
        }
        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float Grad(int h, float x, float y)
        {
            switch (h & 7)
            {
                case 0: return x + y; case 1: return -x + y; case 2: return x - y; case 3: return -x - y;
                case 4: return x; case 5: return -x; case 6: return y; default: return -y;
            }
        }
        public static float Ruido(float x, float y)
        {
            int xi = (int)System.Math.Floor(x), yi = (int)System.Math.Floor(y);
            float xf = x - xi, yf = y - yi;
            xi &= 255; yi &= 255;
            float u = Fade(xf), v = Fade(yf);
            int aa = P[P[xi] + yi], ab = P[P[xi] + yi + 1], ba = P[P[xi + 1] + yi], bb = P[P[xi + 1] + yi + 1];
            float x1 = Lerp(Grad(aa, xf, yf), Grad(ba, xf - 1f, yf), u);
            float x2 = Lerp(Grad(ab, xf, yf - 1f), Grad(bb, xf - 1f, yf - 1f), u);
            return Clamp01(0.5f + 0.5f * Lerp(x1, x2, v));
        }
        static float Crestas(float x, float y) => 1f - System.Math.Abs(2f * Ruido(x, y) - 1f);
        public static float Clamp01(float t) => t < 0f ? 0f : t > 1f ? 1f : t;
        public static float S(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
        static float Gs(float a, float mu, float sigma) { float k = (a - mu) / sigma; return (float)System.Math.Exp(-k * k); }

        // ---------------------------------------------------------------- geometría en polares desde la cámara
        public static void Polar(float x, float z, out float az, out float r)
        {
            float dx = x - CX, dz = z - CZ;
            r = (float)System.Math.Sqrt(dx * dx + dz * dz);
            az = (float)(System.Math.Atan2(dx, dz) / RAD) - YAW0;
        }

        public static void Direccion(float az, out float dx, out float dz)
        {
            double a = (az + YAW0) * RAD;
            dx = (float)System.Math.Sin(a); dz = (float)System.Math.Cos(a);
        }

        /// <summary>Elevación (°) de la cresta vista desde la cámara de referencia.</summary>
        public static float Elevacion(float az)
        {
            float e = 10.2f;
            e += 5.6f * Gs(az, -22.5f, 3.4f);     // cumbre principal (izquierda)
            e += 4.8f * Gs(az, 23.5f, 3.0f);      // segunda cumbre (derecha)
            e += 1.3f * Gs(az, -15f, 2.4f);       // hombros
            e += 1.0f * Gs(az, 15.5f, 2.2f);
            e += 0.9f * Gs(az, -6f, 2.5f);        // picos centrales bajos, por debajo del panel de salud
            e += 0.7f * Gs(az, 7f, 2.0f);
            e -= 1.4f * Gs(az, 0.5f, 3.0f);       // collado central
            e -= 1.1f * Gs(az, -10.5f, 1.8f);
            e -= 1.0f * Gs(az, 11f, 1.8f);
            e += (Crestas(az * 0.35f, 3.7f) - 0.5f) * 1.0f;    // dientes de la arista
            float lado = S((System.Math.Abs(az) - 30f) / 6f);
            e = Lerp(e, 9.6f, lado * 0.6f);                     // bajo los paneles de las esquinas
            e -= 5.5f * S((System.Math.Abs(az) - 40f) / 14f);          // el macizo se pierde hacia los lados
            return e;
        }

        public static float RadioCresta(float az) =>
            2350f + 220f * Gs(az, 0f, 16f) - 260f * S((System.Math.Abs(az) - 24f) / 14f) + 120f * (Ruido(az * 0.08f, 9.1f) - 0.5f);

        public static float LargoFrente(float az) => 760f + 320f * (Ruido(az * 0.06f, 4.4f) - 0.5f);

        public static float AlturaCresta(float az) => CY + RadioCresta(az) * (float)System.Math.Tan(Elevacion(az) * RAD);

        /// <summary>Peso del valle glaciar más cercano (0–1, forma de U), su profundidad y cuánto es lomo entre valles.</summary>
        public static void Valle(float az, float r, out float peso, out float hondo, out float lomo)
        {
            peso = 0f; hondo = 0f;
            float dmin = 99f;
            for (int v = 0; v < VAZ.Length; v++)
            {
                float da = az - VAZ[v];
                if (System.Math.Abs(da) > 30f) continue;
                float q = r * (float)System.Math.Abs(System.Math.Sin(da * RAD)) / VW[v];
                if (q < dmin) dmin = q;
                float uq = System.Math.Max(0f, 1f - q * q);
                if (uq > peso) peso = uq;
                if (uq * VH[v] > hondo) hondo = uq * VH[v];
            }
            lomo = S((dmin - 0.85f) / 0.35f);
        }

        /// <summary>Altura del macizo (sin el alisado del hielo). u: 0 cresta → 1 pie (negativo detrás de la cresta).</summary>
        public static float Altura(float x, float z, out float u, out float az, out float r, out float valle, out float lomo)
        {
            Polar(x, z, out az, out r);
            valle = 0f; lomo = 0f; u = 1f;
            if (System.Math.Abs(az) > 62f) return BASE;
            float R = RadioCresta(az), H = AlturaCresta(az), L = LargoFrente(az);
            float h;
            if (r <= R)
            {
                u = (R - r) / L;
                h = u >= 1f ? BASE : BASE + (H - BASE) * (float)System.Math.Pow(1f - u, 0.7f);   // cae más rápido que la línea de visión: la cresta es la silueta
            }
            else
            {
                float t = (r - R) / FONDO;
                u = -t;
                h = BASE + (H - BASE) * (float)System.Math.Pow(1f - S(t), 1.2f);
            }
            float rel = Clamp01((h - BASE) / System.Math.Max(1f, H - BASE));
            float gPre = S((h - NIEVE + 30f) / 80f);
            h += (Crestas(x * 0.0075f, z * 0.0075f) - 0.5f) * 55f * (1f - 0.65f * gPre) * rel;   // roca rugosa, hielo más liso
            if (r <= R)
            {
                Valle(az, r, out valle, out float hondo, out lomo);
                float prof = S((u - 0.05f) / 0.12f) * (1f - S((u - 0.9f) / 0.1f));
                h -= hondo * prof;
            }
            h = System.Math.Max(h, BASE + 22f * Ruido(x * 0.002f, z * 0.002f));
            float q = System.Math.Max(System.Math.Abs(x), System.Math.Abs(z));                 // nada sobre el terreno jugable (±500 m)
            return BASE + (h - BASE) * S((q - 600f) / 200f);
        }

        /// <summary>Cobertura glaciar (0–1): sobre el límite de nieve, lenguas por los valles; costillas y nunataks de roca.</summary>
        public static float Glaciar(float h, float u, float valle, float lomo, float az, float x, float z)
        {
            float g = S((h - NIEVE) / 70f);
            if (u > 0.04f) g = System.Math.Max(g, valle * S((h - LENGUA) / 50f));
            if (u >= 0f)
            {
                float sel = Ruido(az * 0.21f + 2.3f, 0.7f);                 // no todos los lomos son de roca
                g -= 0.85f * lomo * S((sel - 0.4f) / 0.15f) * S((u - 0.12f) / 0.1f);
            }
            g -= 0.9f * S((Ruido(x * 0.006f + 11f, z * 0.006f + 5f) - 0.72f) / 0.06f);   // islotes de roca
            return Clamp01(g);
        }

        // ---------------------------------------------------------------- cordillera lejana (atmosférica)
        public static float ElevacionLejana(float az)
        {
            float e = 8.4f + 2.8f * Gs(System.Math.Abs(az), 11f, 3.2f) + 1.5f * Gs(System.Math.Abs(az), 36f, 5f) + (Crestas(az * 0.3f, 8.2f) - 0.5f) * 1.2f;
            return e - 6f * S((System.Math.Abs(az) - 46f) / 14f);
        }

        public static float AlturaLejana(float x, float z, out float rel)
        {
            Polar(x, z, out float az, out float r);
            rel = 0f;
            if (System.Math.Abs(az) > 66f) return BASE;
            float R = 3600f + 180f * (float)System.Math.Sin(az * 0.09f);
            float H = CY + R * (float)System.Math.Tan(ElevacionLejana(az) * RAD);
            float t = r <= R ? (R - r) / 520f : (r - R) / 520f;
            float f = (float)System.Math.Pow(System.Math.Max(0f, 1f - S(t)), 0.8f);
            float h = BASE + (H - BASE) * f;
            h += (Crestas(x * 0.005f, z * 0.005f) - 0.5f) * 50f * f;
            rel = Clamp01((h - BASE) / System.Math.Max(1f, H - BASE));
            return h;
        }
    }

    /// <summary>
    /// Genera "=== GLACIAR HUAYTAPALLANA (generado) ===" con <see cref="CampoGlaciar"/>: macizo con nieve, hielo,
    /// grietas, hielo sucio, morrenas y roca oscura/parda; cauces de deshielo; cordillera lejana atmosférica.
    /// Mientras está activo, desactiva (reversible) la raíz de la versión anterior y los renderizadores de la
    /// cordillera original de PUNA, cuyos conos asomarían por encima. "Volver a la cordillera anterior" lo deshace.
    /// </summary>
    public static class GlaciarHuaytapallana
    {
        const string RAIZ = "=== GLACIAR HUAYTAPALLANA (generado) ===";
        const string ANTERIOR = "=== CORDILLERA MEJORADA (generado) ===";
        const string PUNA = "=== PUNA (generado) ===";
        const string ORIGINAL = "Cordillera_Huaytapallana";
        const string ESCENA = "Carlos_Sandbox";
        const string DIR = "Assets/_Proyecto/Ambientacion/CordilleraMejorada/Glaciar";
        const string U = "Generar glaciar Huaytapallana";
        const float OCULTO = 36f;   // por debajo, el altiplano lejano (38 m) tapa la malla: no se generan esas caras

        enum T { Pajonal, RocaParda, RocaOscura, Morrena, HieloSucio, Hielo, Grieta, Nieve }
        const int NT = 8;

        [MenuItem("Guardianes/Ambientación/★ Generar glaciar Huaytapallana", priority = 7)]
        public static void Generar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA &&
                !EditorUtility.DisplayDialog("Glaciar",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿Continuar igual?",
                    "Sí", "Cancelar"))
                return;
            try
            {
                Carpeta(DIR + "/Mallas"); Carpeta(DIR + "/Materiales");
                var mats = new[]
                {
                    Mat("Glaciar_Pajonal", new Color(0.52f, 0.45f, 0.29f), 0.05f),
                    Mat("Glaciar_RocaParda", new Color(0.33f, 0.25f, 0.19f), 0.10f),
                    Mat("Glaciar_RocaOscura", new Color(0.21f, 0.21f, 0.23f), 0.10f),
                    Mat("Glaciar_Morrena", new Color(0.50f, 0.47f, 0.42f), 0.05f),
                    Mat("Glaciar_HieloSucio", new Color(0.60f, 0.61f, 0.60f), 0.20f),
                    Mat("Glaciar_Hielo", new Color(0.72f, 0.86f, 0.95f), 0.55f),
                    Mat("Glaciar_Grieta", new Color(0.40f, 0.56f, 0.68f), 0.45f),
                    Mat("Glaciar_Nieve", new Color(0.94f, 0.96f, 0.99f), 0.30f),
                };
                var agua = Mat("Glaciar_Agua", new Color(0.22f, 0.60f, 0.64f), 0.85f);
                var lejos = new[]
                {
                    Mat("Glaciar_LejanaRoca", new Color(0.40f, 0.44f, 0.53f), 0.05f),
                    Mat("Glaciar_LejanaHielo", new Color(0.74f, 0.84f, 0.94f), 0.40f),
                    Mat("Glaciar_LejanaNieve", new Color(0.86f, 0.91f, 0.97f), 0.30f),
                };

                // raíz propia: se reutiliza y se vacía (las copias sobrantes se eliminan)
                GameObject raiz = null;
                foreach (var go in escena.GetRootGameObjects())
                {
                    if (go.name != RAIZ) continue;
                    if (raiz == null) raiz = go; else Undo.DestroyObjectImmediate(go);
                }
                if (raiz == null) { raiz = new GameObject(RAIZ); Undo.RegisterCreatedObjectUndo(raiz, U); }
                for (int i = raiz.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);
                Undo.RecordObject(raiz.transform, U);
                raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                raiz.transform.localScale = Vector3.one;
                if (!raiz.activeSelf) { Undo.RecordObject(raiz, U); raiz.SetActive(true); }

                var cuenta = new int[NT];
                EditorUtility.DisplayProgressBar("Glaciar", "Macizo y glaciar…", 0.2f);
                var sup = new Superficie();
                var macizo = Macizo(sup, cuenta);
                int tris = Objeto(raiz.transform, "Macizo_Glaciar", macizo, mats);

                EditorUtility.DisplayProgressBar("Glaciar", "Cauces de deshielo…", 0.6f);
                var cauces = Cauces(sup, out int ncauces);
                if (cauces != null) tris += Objeto(raiz.transform, "Cauces_Deshielo", cauces, new[] { agua });

                EditorUtility.DisplayProgressBar("Glaciar", "Cordillera lejana…", 0.8f);
                tris += Objeto(raiz.transform, "Cordillera_Lejana", Lejana(), lejos);

                // lo que asomaría: la versión anterior y los conos originales (reversible)
                int ocultos = 0;
                foreach (var go in escena.GetRootGameObjects())
                    if (go.name == ANTERIOR && go.activeSelf) { Undo.RecordObject(go, U); go.SetActive(false); }
                foreach (var mr in Originales()) if (mr.enabled) { Undo.RecordObject(mr, U); mr.enabled = false; EditorUtility.SetDirty(mr); ocultos++; }

                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = raiz;
                float tm = 0; foreach (var c in cuenta) tm += c; tm = Mathf.Max(1f, tm);
                int P(params T[] ts) { float s = 0; foreach (var t in ts) s += cuenta[(int)t]; return Mathf.RoundToInt(100f * s / tm); }
                Debug.Log("[Glaciar] Listo: " + tris + " triángulos, " + ncauces + " cauces. Macizo: nieve " + P(T.Nieve) + " %, hielo " +
                          P(T.Hielo, T.Grieta) + " %, hielo sucio/morrena " + P(T.HieloSucio, T.Morrena) + " %, roca " + P(T.RocaOscura, T.RocaParda) +
                          " %, pajonal " + P(T.Pajonal) + " %. Ocultos (reversible): versión anterior y " + ocultos + " conos originales.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Guardianes/Ambientación/Volver a la cordillera anterior", priority = 8)]
        public static void Volver()
        {
            var escena = EditorSceneManager.GetActiveScene();
            foreach (var go in escena.GetRootGameObjects())
            {
                if (go.name == RAIZ) Undo.DestroyObjectImmediate(go);
                else if (go.name == ANTERIOR && !go.activeSelf) { Undo.RecordObject(go, U); go.SetActive(true); }
            }
            int n = 0;
            foreach (var mr in Originales()) if (!mr.enabled) { Undo.RecordObject(mr, U); mr.enabled = true; EditorUtility.SetDirty(mr); n++; }
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Debug.Log("[Glaciar] Quitado. Versión anterior reactivada y " + n + " conos originales visibles otra vez.");
        }

        static MeshRenderer[] Originales()
        {
            var puna = GameObject.Find(PUNA);
            var t = puna != null ? puna.transform.Find(ORIGINAL) : null;
            return t != null ? t.GetComponentsInChildren<MeshRenderer>(true) : new MeshRenderer[0];
        }

        // ------------------------------------------------------------------ macizo
        static Mesh Macizo(Superficie sup, int[] cuenta)
        {
            const float X0 = -3000f, X1 = 3000f, Z0 = 550f, Z1 = 3300f, CEL = 45f;
            int nx = Mathf.RoundToInt((X1 - X0) / CEL), nz = Mathf.RoundToInt((Z1 - Z0) / CEL);
            var r = new System.Random(5557);
            var px = new float[nx + 1, nz + 1]; var pz = new float[nx + 1, nz + 1]; var h = new float[nx + 1, nz + 1];
            var g = new float[nx + 1, nz + 1]; var va = new float[nx + 1, nz + 1]; var uu = new float[nx + 1, nz + 1];
            var rr = new float[nx + 1, nz + 1];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = X0 + i * CEL, z = Z0 + j * CEL;
                    float jx = (float)(r.NextDouble() - 0.5) * 0.5f, jz = (float)(r.NextDouble() - 0.5) * 0.5f;
                    if (i > 0 && i < nx) x += jx * CEL;
                    if (j > 0 && j < nz) z += jz * CEL;
                    float a = CampoGlaciar.Altura(x, z, out float u, out float az, out float rad, out float valle, out float lomo);
                    px[i, j] = x; pz[i, j] = z; h[i, j] = a; uu[i, j] = u; va[i, j] = valle; rr[i, j] = rad;
                    g[i, j] = CampoGlaciar.Glaciar(a, u, valle, lomo, az, x, z);
                }

            // el hielo rellena y alisa la roca que cubre (y le da algo de espesor); la arista de la cresta no se alisa
            var hb = Desenfocar(Desenfocar(h, nx, nz), nx, nz);
            for (int j = 1; j < nz; j++)
                for (int i = 1; i < nx; i++)
                {
                    float k = 0.55f * g[i, j] * CampoGlaciar.S((uu[i, j] - 0.05f) / 0.1f);
                    h[i, j] = Mathf.Lerp(h[i, j], hb[i, j], k) + 6f * g[i, j];
                }

            var listas = new List<Vector3>[NT];
            for (int k = 0; k < NT; k++) listas[k] = new List<Vector3>();
            Vector3 V(int i, int j) => new Vector3(px[i, j], h[i, j], pz[i, j]);
            void Tri(int ia, int ja, int ib, int jb, int ic, int jc)
            {
                Vector3 a = V(ia, ja), b = V(ib, jb), c = V(ic, jc);
                if (a.y < OCULTO && b.y < OCULTO && c.y < OCULTO) return;      // bajo el altiplano: no se ve
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-6f) return;
                if (n.y < 0f) { var t = b; b = c; c = t; n = -n; }             // siempre hacia arriba
                float pend = Vector3.Angle(n, Vector3.up);
                float gm = (g[ia, ja] + g[ib, jb] + g[ic, jc]) / 3f;           // campo suave: superficies continuas
                float vm = (va[ia, ja] + va[ib, jb] + va[ic, jc]) / 3f;
                float rm = (rr[ia, ja] + rr[ib, jb] + rr[ic, jc]) / 3f;
                var cen = (a + b + c) / 3f;
                int tp = (int)Tipo(cen.y, pend, gm, vm, rm, cen.x, cen.z);
                cuenta[tp]++;
                listas[tp].Add(a); listas[tp].Add(b); listas[tp].Add(c);
                sup.Agregar(a, b, c);
            }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    if (h[i, j] + h[i + 1, j + 1] >= h[i + 1, j] + h[i, j + 1]) { Tri(i, j, i, j + 1, i + 1, j + 1); Tri(i, j, i + 1, j + 1, i + 1, j); }
                    else { Tri(i, j, i, j + 1, i + 1, j); Tri(i + 1, j, i, j + 1, i + 1, j + 1); }
                }
            return Construir("Glaciar_Macizo", listas);
        }

        static T Tipo(float h, float p, float g, float valle, float r, float x, float z)
        {
            float n = CampoGlaciar.Ruido(x * 0.004f + 7f, z * 0.004f + 3f);
            if (g > 0.5f)
            {
                if (p > 60f) return T.RocaOscura;                                   // paredes y aristas
                if (g < 0.62f) return T.HieloSucio;                                 // borde del glaciar en retroceso
                if (valle > 0.3f && p > 20f && p < 50f &&
                    Mathf.Sin(r * 0.055f + 4f * n) > 0.55f) return T.Grieta;      // grietas transversales en las lenguas
                if (h > CampoGlaciar.NIEVE + 110f + 60f * (n - 0.5f) || p < 18f) return n > 0.68f ? T.Hielo : T.Nieve;
                return n < 0.32f ? T.Nieve : T.Hielo;                               // zona de ablación: hielo azul
            }
            if (g > 0.3f && (valle > 0.15f || h > CampoGlaciar.NIEVE - 60f)) return T.Morrena;
            float n2 = CampoGlaciar.Ruido(x * 0.005f + 1f, z * 0.005f + 8f);
            if (p > 40f || h > 260f) return n2 > 0.45f ? T.RocaOscura : T.RocaParda;
            return h > 110f ? T.RocaParda : T.Pajonal;
        }

        static float[,] Desenfocar(float[,] a, int nx, int nz)
        {
            var b = (float[,])a.Clone();
            for (int j = 1; j < nz; j++)
                for (int i = 1; i < nx; i++)
                {
                    float s = 0f;
                    for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) s += a[i + di, j + dj];
                    b[i, j] = s / 9f;
                }
            return b;
        }

        // ------------------------------------------------------------------ cauces de deshielo
        // Desde el frente de cada lengua glaciar, por el fondo del valle hasta el pie; siguen las facetas reales.
        static Mesh Cauces(Superficie sup, out int n)
        {
            n = 0;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int k = 0; k < CampoGlaciar.VAZ.Length; k++)
            {
                if (CampoGlaciar.VH[k] < 85f) continue;
                float az = CampoGlaciar.VAZ[k];
                CampoGlaciar.Direccion(az, out float dx, out float dz);
                float R = CampoGlaciar.RadioCresta(az), L = CampoGlaciar.LargoFrente(az);
                float r0 = -1f, r1 = R - 0.97f * L;
                for (float s = R - 0.1f * L; s > r1; s -= 10f)
                {
                    float x = CampoGlaciar.CX + dx * s, z = CampoGlaciar.CZ + dz * s;
                    float a = CampoGlaciar.Altura(x, z, out float u, out float a2, out _, out float va, out float lo);
                    if (CampoGlaciar.Glaciar(a, u, va, lo, a2, x, z) < 0.45f) { r0 = s; break; }
                }
                if (r0 < 0f || r0 - r1 < 60f) continue;
                int inicio = v.Count;
                for (float s = r0; s >= r1; s -= 12f)
                {
                    float f = (r0 - s) / (r0 - r1);
                    float m = 10f * Mathf.Sin(s * 0.025f + k * 1.7f) * CampoGlaciar.S(f / 0.15f);   // meandros
                    float w = Mathf.Lerp(12f, 22f, f) * CampoGlaciar.S(f / 0.05f + 0.2f);
                    float cx = CampoGlaciar.CX + dx * s + dz * m, cz = CampoGlaciar.CZ + dz * s - dx * m;
                    v.Add(Sobre(sup, cx + dz * w * 0.5f, cz - dx * w * 0.5f));
                    v.Add(Sobre(sup, cx - dz * w * 0.5f, cz + dx * w * 0.5f));
                }
                for (int q = inicio; q + 3 < v.Count; q += 2)
                {
                    Cara(v, t, q, q + 2, q + 1);
                    Cara(v, t, q + 1, q + 2, q + 3);
                }
                n++;
            }
            if (t.Count == 0) return null;
            var mesh = new Mesh { name = "Glaciar_Cauces", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return Reutilizar(mesh, DIR + "/Mallas/Glaciar_Cauces.asset");
        }

        static Vector3 Sobre(Superficie sup, float x, float z)
        {
            float y = sup.Altura(x, z);
            if (y == float.MinValue) y = CampoGlaciar.BASE;
            return new Vector3(x, y + 1.6f, z);
        }

        static void Cara(List<Vector3> v, List<int> t, int a, int b, int c)
        {
            if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y < 0f) { int s = b; b = c; c = s; }
            t.Add(a); t.Add(b); t.Add(c);
        }

        // ------------------------------------------------------------------ cordillera lejana
        static Mesh Lejana()
        {
            const float X0 = -5200f, X1 = 5200f, Z0 = 2600f, Z1 = 4600f, CEL = 100f;
            int nx = Mathf.RoundToInt((X1 - X0) / CEL), nz = Mathf.RoundToInt((Z1 - Z0) / CEL);
            var r = new System.Random(4600);
            var P = new Vector3[nx + 1, nz + 1]; var rel = new float[nx + 1, nz + 1];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = X0 + i * CEL, z = Z0 + j * CEL;
                    if (i > 0 && i < nx) x += (float)(r.NextDouble() - 0.5) * 0.5f * CEL;
                    if (j > 0 && j < nz) z += (float)(r.NextDouble() - 0.5) * 0.5f * CEL;
                    P[i, j] = new Vector3(x, CampoGlaciar.AlturaLejana(x, z, out float q), z);
                    rel[i, j] = q;
                }
            var listas = new List<Vector3>[3];
            for (int k = 0; k < 3; k++) listas[k] = new List<Vector3>();
            void Tri(int ia, int ja, int ib, int jb, int ic, int jc)
            {
                Vector3 a = P[ia, ja], b = P[ib, jb], c = P[ic, jc];
                if (a.y < OCULTO && b.y < OCULTO && c.y < OCULTO) return;
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-6f) return;
                if (n.y < 0f) { var s = b; b = c; c = s; n = -n; }
                float p = Vector3.Angle(n, Vector3.up);
                float q = (rel[ia, ja] + rel[ib, jb] + rel[ic, jc]) / 3f;
                int k = p > 58f || q < 0.45f ? 0 : q < 0.55f ? 1 : 2;
                listas[k].Add(a); listas[k].Add(b); listas[k].Add(c);
            }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    if (P[i, j].y + P[i + 1, j + 1].y >= P[i + 1, j].y + P[i, j + 1].y) { Tri(i, j, i, j + 1, i + 1, j + 1); Tri(i, j, i + 1, j + 1, i + 1, j); }
                    else { Tri(i, j, i, j + 1, i + 1, j); Tri(i + 1, j, i, j + 1, i + 1, j + 1); }
                }
            return Construir("Glaciar_Lejana", listas);
        }

        // ------------------------------------------------------------------ utilidades
        static Mesh Construir(string nombre, List<Vector3>[] listas)
        {
            var v = new List<Vector3>();
            var m = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
            var subs = new List<int>[listas.Length];
            for (int k = 0; k < listas.Length; k++)
            {
                subs[k] = new List<int>(listas[k].Count);
                foreach (var p in listas[k]) { subs[k].Add(v.Count); v.Add(p); }
            }
            m.SetVertices(v);
            m.subMeshCount = listas.Length;
            for (int k = 0; k < listas.Length; k++) m.SetTriangles(subs[k], k);
            m.RecalculateNormals();   // vértices sin compartir → caras planas
            m.RecalculateBounds();
            return Reutilizar(m, DIR + "/Mallas/" + nombre + ".asset");
        }

        static int Objeto(Transform padre, string nombre, Mesh malla, Material[] mats)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return malla.triangles.Length / 3;
        }

        /// <summary>Altura exacta de la malla generada (para apoyar los cauces sobre las facetas).</summary>
        class Superficie
        {
            const float CELDA = 100f;
            readonly List<Vector3> v = new List<Vector3>();
            readonly Dictionary<long, List<int>> cubos = new Dictionary<long, List<int>>();
            static long K(int i, int j) => ((long)i << 32) ^ (uint)j;
            static int Ce(float a) => Mathf.FloorToInt(a / CELDA);

            public void Agregar(Vector3 a, Vector3 b, Vector3 c)
            {
                int id = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                int i0 = Ce(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), i1 = Ce(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
                int j0 = Ce(Mathf.Min(a.z, Mathf.Min(b.z, c.z))), j1 = Ce(Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        if (!cubos.TryGetValue(K(i, j), out var l)) cubos[K(i, j)] = l = new List<int>();
                        l.Add(id);
                    }
            }

            public float Altura(float x, float z)
            {
                float h = float.MinValue;
                if (!cubos.TryGetValue(K(Ce(x), Ce(z)), out var l)) return h;
                foreach (int id in l)
                {
                    Vector3 a = v[id], b = v[id + 1], c = v[id + 2];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-6f) continue;
                    float w1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                    float w2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                    float w3 = 1f - w1 - w2;
                    if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
                    h = Mathf.Max(h, w1 * a.y + w2 * b.y + w3 * c.y);
                }
                return h;
            }
        }

        static Material Mat(string nombre, Color c, float liso)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", liso);
            return Reutilizar(m, DIR + "/Materiales/" + nombre + ".mat");
        }

        static TA Reutilizar<TA>(TA nuevo, string ruta) where TA : Object
        {
            var existente = AssetDatabase.LoadAssetAtPath<TA>(ruta);
            if (existente == null) { AssetDatabase.CreateAsset(nuevo, ruta); return nuevo; }
            string nombre = existente.name;
            EditorUtility.CopySerialized(nuevo, existente);
            existente.name = nombre;
            EditorUtility.SetDirty(existente);
            Object.DestroyImmediate(nuevo);
            return existente;
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }
    }
}
