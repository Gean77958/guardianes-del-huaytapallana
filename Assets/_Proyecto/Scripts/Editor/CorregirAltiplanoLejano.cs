using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Corrige "Altiplano_Lejano" (disco de 4 km a 38 m de altura que tapaba el terreno y al Guardián cuando la
    /// cámara supera esa altura). Le asigna una malla propia en forma de corona: borde exterior circular (mismo
    /// radio que el disco original) y hueco central con la forma exacta del terreno, para que solo cubra el vacío
    /// fuera del terreno. No toca la malla original ni AmbientarPuna.cs. Repetible y reversible.
    /// </summary>
    public static class CorregirAltiplanoLejano
    {
        const string OBJETO = "Altiplano_Lejano";
        const string PUNA = "=== PUNA (generado) ===";
        const string ESCENA = "Carlos_Sandbox";
        const string MALLA_ORIGINAL = "Assets/_Proyecto/Ambientacion/Puna/Mallas/Malla_Altiplano.asset";
        const string DIR = "Assets/_Proyecto/Ambientacion/AltiplanoCorregido";
        const string MALLA_CORONA = DIR + "/Malla_Altiplano_Corona.asset";
        const int SEGMENTOS = 128;   // del borde exterior (el disco original tenía 48)
        const string U = "Corregir Altiplano lejano";

        [MenuItem("Guardianes/Ambientación/★ Corregir Altiplano lejano", priority = 9)]
        public static void Corregir()
        {
            if (!EscenaAdecuada("Corregir")) return;
            var escena = EditorSceneManager.GetActiveScene();
            var obj = Buscar(escena);
            if (obj == null) return;

            var mf = obj.GetComponent<MeshFilter>();
            if (mf == null) { Debug.LogError("[Altiplano] " + OBJETO + " no tiene MeshFilter."); return; }

            // 1. Inspección de la malla actual y de la original
            var actual = mf.sharedMesh;
            var original = AssetDatabase.LoadAssetAtPath<Mesh>(MALLA_ORIGINAL);
            Debug.Log("[Altiplano] Antes: malla '" + (actual != null ? actual.name : "ninguna") + "' (" +
                      (actual != null ? actual.vertexCount + " vértices, límites " + actual.bounds : "-") +
                      "), posición " + obj.transform.position + ", rotación " + obj.transform.eulerAngles +
                      ", escala " + obj.transform.lossyScale + ".");

            // el disco de referencia: la original si existe; si no, la malla actual (si no es ya la corona)
            Mesh referencia = original != null ? original
                            : (actual != null && AssetDatabase.GetAssetPath(actual) != MALLA_CORONA ? actual : null);
            if (referencia == null) { Debug.LogError("[Altiplano] No se encontró la malla original (" + MALLA_ORIGINAL + ")."); return; }
            var b = referencia.bounds;
            float radio = Mathf.Max(b.extents.x, b.extents.z);
            var centro = new Vector2(b.center.x, b.center.z);
            if (radio < 1f) { Debug.LogError("[Altiplano] La malla de referencia no tiene tamaño válido."); return; }

            // 2. Terreno jugable en coordenadas locales del altiplano
            if (!RectanguloTerreno(escena, obj.transform, out Rect hueco)) return;
            if (Mathf.Abs(obj.transform.eulerAngles.x) > 0.01f || Mathf.Abs(obj.transform.eulerAngles.z) > 0.01f)
                Debug.LogWarning("[Altiplano] El objeto está inclinado; el hueco se calcula en su plano local.");
            if (!DentroDelCirculo(hueco, centro, radio))
            {
                Debug.LogError("[Altiplano] El terreno (" + hueco + ") no cabe dentro del disco de radio " + radio + " m. No se cambia nada.");
                return;
            }

            // 3. Malla propia (se reutiliza el asset para conservar su GUID)
            Carpeta(DIR);
            var corona = Reutilizar(Corona(centro, radio, hueco), MALLA_CORONA);

            Undo.RecordObject(mf, U);
            mf.sharedMesh = corona;
            EditorUtility.SetDirty(mf);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = obj;
            Debug.Log("[Altiplano] Listo: corona de radio exterior " + radio + " m con hueco del terreno " +
                      "(x " + hueco.xMin + "…" + hueco.xMax + ", z " + hueco.yMin + "…" + hueco.yMax + ", locales). " +
                      corona.vertexCount + " vértices. Malla original intacta; para volver: 'Restaurar Altiplano lejano original'.");
        }

        [MenuItem("Guardianes/Ambientación/Restaurar Altiplano lejano original", priority = 10)]
        public static void Restaurar()
        {
            if (!EscenaAdecuada("Restaurar")) return;
            var escena = EditorSceneManager.GetActiveScene();
            var obj = Buscar(escena);
            if (obj == null) return;
            var mf = obj.GetComponent<MeshFilter>();
            var original = AssetDatabase.LoadAssetAtPath<Mesh>(MALLA_ORIGINAL);
            if (mf == null || original == null) { Debug.LogError("[Altiplano] Falta el MeshFilter o la malla original."); return; }
            Undo.RecordObject(mf, "Restaurar Altiplano lejano");
            mf.sharedMesh = original;
            EditorUtility.SetDirty(mf);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Debug.Log("[Altiplano] Restaurado el disco original (" + MALLA_ORIGINAL + ").");
        }

        // ------------------------------------------------------------------ búsqueda
        static bool EscenaAdecuada(string accion)
        {
            var escena = EditorSceneManager.GetActiveScene();
            return escena.name == ESCENA || EditorUtility.DisplayDialog("Altiplano",
                "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿" + accion + " igual?",
                "Sí", "Cancelar");
        }

        /// <summary>Encuentra el Altiplano_Lejano existente (también inactivo); prefiere el que cuelga de la Puna.</summary>
        static GameObject Buscar(UnityEngine.SceneManagement.Scene escena)
        {
            var hallados = new List<Transform>();
            foreach (var raiz in escena.GetRootGameObjects())
                foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                    if (t.name == OBJETO) hallados.Add(t);
            if (hallados.Count == 0) { Debug.LogError("[Altiplano] No hay '" + OBJETO + "' en la escena " + escena.name + "."); return null; }
            var elegido = hallados[0];
            foreach (var t in hallados) if (t.parent != null && t.parent.name == PUNA) { elegido = t; break; }
            if (hallados.Count > 1)
                Debug.LogWarning("[Altiplano] Hay " + hallados.Count + " objetos '" + OBJETO + "'; se corrige el de " +
                                 (elegido.parent != null ? elegido.parent.name : "la raíz") + ".");
            return elegido.gameObject;
        }

        /// <summary>Rectángulo (en el plano XZ local del altiplano) que ocupan todos los terrenos de la escena.</summary>
        static bool RectanguloTerreno(UnityEngine.SceneManagement.Scene escena, Transform altiplano, out Rect r)
        {
            r = default;
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            int n = 0;
            foreach (var raiz in escena.GetRootGameObjects())
                foreach (var t in raiz.GetComponentsInChildren<Terrain>(true))
                {
                    if (t.terrainData == null) continue;
                    var p = t.transform.position; var s = t.terrainData.size;
                    Debug.Log("[Altiplano] Terreno '" + t.name + "': origen " + p + ", tamaño " + s + ".");
                    foreach (var w in new[] { p, p + new Vector3(s.x, 0, 0), p + new Vector3(0, 0, s.z), p + new Vector3(s.x, 0, s.z) })
                    {
                        var l = altiplano.InverseTransformPoint(w);
                        x0 = Mathf.Min(x0, l.x); x1 = Mathf.Max(x1, l.x); z0 = Mathf.Min(z0, l.z); z1 = Mathf.Max(z1, l.z);
                    }
                    n++;
                }
            if (n == 0) { Debug.LogError("[Altiplano] No se encontró ningún Terrain en la escena; no se cambia nada."); return false; }
            r = Rect.MinMaxRect(x0, z0, x1, z1);
            return true;
        }

        static bool DentroDelCirculo(Rect r, Vector2 c, float radio)
        {
            foreach (var p in new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax) })
                if ((p - c).magnitude >= radio * 0.99f) return false;
            return true;
        }

        // ------------------------------------------------------------------ malla
        /// <summary>
        /// Corona plana (y = 0 local): por cada dirección desde el centro del hueco, un vértice en el borde del
        /// rectángulo y otro en el círculo exterior. Las esquinas del rectángulo se incluyen exactamente.
        /// </summary>
        static Mesh Corona(Vector2 centro, float radio, Rect hueco)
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
            var m = new Mesh { name = "Malla_Altiplano_Corona" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // cara siempre hacia arriba, como el disco original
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
            EditorUtility.CopySerialized(nueva, existente);
            existente.name = "Malla_Altiplano_Corona";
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
