using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Corrige los fondos lejanos planos ("Altiplano_Lejano" de la Puna y "Valle_Lejano" de Laderas y Glaciar):
    /// discos de 4 km que tapaban el terreno y al Guardián cuando la cámara quedaba por encima de su altura.
    /// A cada uno le asigna una malla propia en forma de corona: borde exterior circular (mismo radio que el disco
    /// original) y hueco central con la forma exacta del terreno, para que solo cubra el vacío fuera del terreno.
    /// No toca las mallas originales ni los scripts que las generan. Actúa sobre la escena activa; repetible y reversible.
    /// </summary>
    public static class CorregirAltiplanoLejano
    {
        const string DIR = "Assets/_Proyecto/Ambientacion/AltiplanoCorregido";
        const int SEGMENTOS = 128;   // del borde exterior (los discos originales tienen 48)
        const string U = "Corregir fondo lejano";
        static readonly string[] ESCENAS = { "Carlos_Sandbox", "Zona1_Puna", "Zona2_Laderas", "Zona3_Glaciar" };

        /// <summary>Objeto de escena + malla original que lo identifica + malla corregida propia.</summary>
        class Objetivo
        {
            public readonly string objeto, original, corona;
            public Objetivo(string objeto, string original, string corona) { this.objeto = objeto; this.original = original; this.corona = corona; }
            public string NombreCorona => Path.GetFileNameWithoutExtension(corona);
        }

        static readonly Objetivo[] OBJETIVOS =
        {
            new Objetivo("Altiplano_Lejano", "Assets/_Proyecto/Ambientacion/Puna/Mallas/Malla_Altiplano.asset", DIR + "/Malla_Altiplano_Corona.asset"),
            new Objetivo("Valle_Lejano", "Assets/_Proyecto/Ambientacion/Laderas/Mallas/Malla_Valle.asset", DIR + "/Malla_Valle_Laderas_Corona.asset"),
            new Objetivo("Valle_Lejano", "Assets/_Proyecto/Ambientacion/Glaciar/Mallas/Malla_Valle.asset", DIR + "/Malla_Valle_Glaciar_Corona.asset"),
        };

        [MenuItem("Guardianes/Ambientación/★ Corregir fondo lejano (Altiplano y Valle)", priority = 9)]
        public static void Corregir()
        {
            if (!EscenaAdecuada("Corregir")) return;
            var escena = EditorSceneManager.GetActiveScene();
            var hallados = Buscar(escena);
            if (hallados.Count == 0) return;
            if (!RectanguloTerreno(escena, out Rect terrenoMundo)) return;

            int cambiados = 0;
            var hechas = new Dictionary<Objetivo, Rect>();   // corona ya generada en esta pasada → hueco usado
            foreach (var (mf, obj) in hallados)
            {
                var t = mf.transform;
                var actual = mf.sharedMesh;
                Debug.Log("[FondoLejano] " + Ruta(t) + ": malla '" + (actual != null ? actual.name : "ninguna") + "' (" +
                          (actual != null ? actual.vertexCount + " vértices, límites " + actual.bounds : "-") +
                          "), posición " + t.position + ", rotación " + t.eulerAngles + ", escala " + t.lossyScale + ".");

                // dimensiones del disco original de ESTE objeto (no se asume que todos sean iguales)
                var original = AssetDatabase.LoadAssetAtPath<Mesh>(obj.original);
                if (original == null) { Debug.LogError("[FondoLejano] Falta la malla original " + obj.original + "; no se toca " + Ruta(t) + "."); continue; }
                var b = original.bounds;
                float radio = Mathf.Max(b.extents.x, b.extents.z);
                var centro = new Vector2(b.center.x, b.center.z);
                if (radio < 1f) { Debug.LogError("[FondoLejano] " + obj.original + " no tiene tamaño válido."); continue; }
                if (Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.x, 0f)) > 0.01f || Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.z, 0f)) > 0.01f)
                    Debug.LogWarning("[FondoLejano] " + Ruta(t) + " está inclinado; el hueco se calcula en su plano local.");

                var hueco = ALocal(terrenoMundo, t);
                if (!DentroDelCirculo(hueco, centro, radio))
                {
                    Debug.LogError("[FondoLejano] El terreno (" + hueco + ") no cabe dentro del disco de radio " + radio + " m de " + Ruta(t) + ". No se cambia.");
                    continue;
                }
                if (hechas.TryGetValue(obj, out Rect previo) && previo != hueco)
                {
                    Debug.LogError("[FondoLejano] Hay otro " + obj.objeto + " con la misma malla original pero otra posición; " + Ruta(t) + " no se cambia.");
                    continue;
                }

                // malla propia (se reutiliza el asset para conservar su GUID)
                Mesh corona;
                if (hechas.ContainsKey(obj)) corona = AssetDatabase.LoadAssetAtPath<Mesh>(obj.corona);
                else
                {
                    Carpeta(DIR);
                    corona = Reutilizar(Corona(centro, radio, hueco, obj.NombreCorona), obj.corona);
                    hechas[obj] = hueco;
                }

                if (mf.sharedMesh != corona)
                {
                    Undo.RecordObject(mf, U);
                    mf.sharedMesh = corona;
                    EditorUtility.SetDirty(mf);
                }
                cambiados++;
                Debug.Log("[FondoLejano] Listo " + Ruta(t) + ": corona '" + corona.name + "' de radio " + radio + " m con hueco del terreno " +
                          "(x " + hueco.xMin + "…" + hueco.xMax + ", z " + hueco.yMin + "…" + hueco.yMax + ", locales), " + corona.vertexCount + " vértices.");
            }

            AssetDatabase.SaveAssets();
            if (cambiados > 0)
            {
                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
            }
            Debug.Log("[FondoLejano] " + cambiados + " objeto(s) corregido(s) en " + escena.name +
                      ". Mallas originales intactas; para volver: 'Restaurar fondo lejano original'.");
        }

        [MenuItem("Guardianes/Ambientación/Restaurar fondo lejano original", priority = 10)]
        public static void Restaurar()
        {
            if (!EscenaAdecuada("Restaurar")) return;
            var escena = EditorSceneManager.GetActiveScene();
            int n = 0;
            foreach (var (mf, obj) in Buscar(escena))
            {
                var original = AssetDatabase.LoadAssetAtPath<Mesh>(obj.original);
                if (original == null) { Debug.LogError("[FondoLejano] Falta la malla original " + obj.original + "."); continue; }
                if (mf.sharedMesh == original) continue;
                Undo.RecordObject(mf, "Restaurar fondo lejano");
                mf.sharedMesh = original;
                EditorUtility.SetDirty(mf);
                n++;
            }
            if (n > 0) { EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena); }
            Debug.Log("[FondoLejano] " + n + " objeto(s) restaurado(s) al disco original en " + escena.name + ".");
        }

        // ------------------------------------------------------------------ búsqueda
        static bool EscenaAdecuada(string accion)
        {
            var escena = EditorSceneManager.GetActiveScene();
            return System.Array.IndexOf(ESCENAS, escena.name) >= 0 || EditorUtility.DisplayDialog("Fondo lejano",
                "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + string.Join(", ", ESCENAS) + ". ¿" + accion + " igual?",
                "Sí", "Cancelar");
        }

        /// <summary>
        /// Objetos de la escena (también inactivos) con nombre conocido cuya malla es la original o la corona de un
        /// objetivo. Los que tienen otra malla no se tocan.
        /// </summary>
        static List<(MeshFilter, Objetivo)> Buscar(UnityEngine.SceneManagement.Scene escena)
        {
            var res = new List<(MeshFilter, Objetivo)>();
            var nombres = new HashSet<string>();
            foreach (var o in OBJETIVOS) nombres.Add(o.objeto);
            foreach (var raiz in escena.GetRootGameObjects())
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!nombres.Contains(mf.name)) continue;
                    string ruta = mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "";
                    Objetivo elegido = null;
                    foreach (var o in OBJETIVOS)
                        if (o.objeto == mf.name && (ruta == o.original || ruta == o.corona)) { elegido = o; break; }
                    if (elegido != null) res.Add((mf, elegido));
                    else Debug.LogWarning("[FondoLejano] " + Ruta(mf.transform) + " usa una malla desconocida ('" + ruta + "'); no se toca.");
                }
            if (res.Count == 0) Debug.LogError("[FondoLejano] No hay Altiplano_Lejano ni Valle_Lejano reconocibles en " + escena.name + ".");
            return res;
        }

        /// <summary>Rectángulo en el plano XZ del mundo que ocupan todos los terrenos de la escena.</summary>
        static bool RectanguloTerreno(UnityEngine.SceneManagement.Scene escena, out Rect r)
        {
            r = default;
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            int n = 0;
            foreach (var raiz in escena.GetRootGameObjects())
                foreach (var t in raiz.GetComponentsInChildren<Terrain>(true))
                {
                    if (t.terrainData == null) continue;
                    var p = t.transform.position; var s = t.terrainData.size;
                    Debug.Log("[FondoLejano] Terreno '" + t.name + "': origen " + p + ", tamaño " + s + ".");
                    x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x + s.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z + s.z);
                    n++;
                }
            if (n == 0) { Debug.LogError("[FondoLejano] No se encontró ningún Terrain en la escena; no se cambia nada."); return false; }
            r = Rect.MinMaxRect(x0, z0, x1, z1);
            return true;
        }

        /// <summary>El rectángulo del terreno en el plano XZ local del objeto (tiene en cuenta posición, giro y escala).</summary>
        static Rect ALocal(Rect mundo, Transform t)
        {
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var w in new[] { new Vector3(mundo.xMin, 0, mundo.yMin), new Vector3(mundo.xMax, 0, mundo.yMin),
                                      new Vector3(mundo.xMin, 0, mundo.yMax), new Vector3(mundo.xMax, 0, mundo.yMax) })
            {
                var l = t.InverseTransformPoint(new Vector3(w.x, t.position.y, w.z));
                x0 = Mathf.Min(x0, l.x); x1 = Mathf.Max(x1, l.x); z0 = Mathf.Min(z0, l.z); z1 = Mathf.Max(z1, l.z);
            }
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }

        static bool DentroDelCirculo(Rect r, Vector2 c, float radio)
        {
            foreach (var p in new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax) })
                if ((p - c).magnitude >= radio * 0.99f) return false;
            return true;
        }

        static string Ruta(Transform t) => t.parent != null ? t.parent.name + "/" + t.name : t.name;

        // ------------------------------------------------------------------ malla
        /// <summary>
        /// Corona plana (y = 0 local): por cada dirección desde el centro del hueco, un vértice en el borde del
        /// rectángulo y otro en el círculo exterior. Las esquinas del rectángulo se incluyen exactamente.
        /// </summary>
        static Mesh Corona(Vector2 centro, float radio, Rect hueco, string nombre)
        {
            var o = hueco.center;
            var angulos = new List<float>();
            for (int i = 0; i < SEGMENTOS; i++) angulos.Add(i * 2f * Mathf.PI / SEGMENTOS);
            foreach (var esq in new[] { new Vector2(hueco.xMax, hueco.yMax), new Vector2(hueco.xMin, hueco.yMax),
                                        new Vector2(hueco.xMin, hueco.yMin), new Vector2(hueco.xMax, hueco.yMin) })
            {
                float a = Mathf.Atan2(esq.y - o.y, esq.x - o.x);
                angulos.Add(a < 0f ? a + 2f * Mathf.PI : a);
            }
            angulos.Sort();
            for (int i = angulos.Count - 1; i > 0; i--) if (angulos[i] - angulos[i - 1] < 1e-5f) angulos.RemoveAt(i);

            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var a in angulos)
            {
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var dentro = o + d * DistanciaAlBorde(hueco, o, d);
                var fuera = o + d * DistanciaAlCirculo(o - centro, d, radio);
                v.Add(new Vector3(dentro.x, 0f, dentro.y)); uv.Add(dentro / radio);
                v.Add(new Vector3(fuera.x, 0f, fuera.y)); uv.Add(fuera / radio);
            }
            int n = angulos.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                int ai = 2 * i, bi = 2 * i + 1, aj = 2 * j, bj = 2 * j + 1;
                Tri(v, t, ai, bi, bj);
                Tri(v, t, ai, bj, aj);
            }
            var m = new Mesh { name = nombre };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // cara siempre hacia arriba, como los discos originales
        static void Tri(List<Vector3> v, List<int> t, int a, int b, int c)
        {
            if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y < 0f) { int s = b; b = c; c = s; }
            t.Add(a); t.Add(b); t.Add(c);
        }

        static float DistanciaAlBorde(Rect r, Vector2 o, Vector2 d)
        {
            float tx = Mathf.Abs(d.x) < 1e-6f ? float.MaxValue : ((d.x > 0f ? r.xMax : r.xMin) - o.x) / d.x;
            float tz = Mathf.Abs(d.y) < 1e-6f ? float.MaxValue : ((d.y > 0f ? r.yMax : r.yMin) - o.y) / d.y;
            return Mathf.Min(tx, tz);
        }

        // distancia desde un punto p (relativo al centro del círculo) hasta el círculo, en la dirección d
        static float DistanciaAlCirculo(Vector2 p, Vector2 d, float radio)
        {
            float bq = Vector2.Dot(p, d), cq = p.sqrMagnitude - radio * radio;
            return -bq + Mathf.Sqrt(Mathf.Max(0f, bq * bq - cq));
        }

        // ------------------------------------------------------------------ utilidades
        static Mesh Reutilizar(Mesh nueva, string ruta)
        {
            var existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente == null) { AssetDatabase.CreateAsset(nueva, ruta); return nueva; }
            string nombre = nueva.name;
            EditorUtility.CopySerialized(nueva, existente);
            existente.name = nombre;
            EditorUtility.SetDirty(existente);
            Object.DestroyImmediate(nueva);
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
