using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Prueba visual con el paquete Holotna "Mountain - Stylized Fantasy Environment" (URP).
    /// Copia Carlos_Sandbox en Carlos_ArtTest (solo la primera vez) y, dentro de la copia,
    /// coloca rocas, piedras, pasto, flores y arbustos a ambos lados del primer tramo del sendero,
    /// y dos Tree01 como árbol secundario (genérico, no nativo confirmado).
    /// Todo queda bajo una raíz propia: se puede borrar o regenerar sin tocar nada más.
    /// No modifica el sandbox original ni los assets de Holotna.
    /// </summary>
    public static class CrearPruebaArteHolotna
    {
        const string SANDBOX = "Assets/_Proyecto/Escenas/Pruebas/Carlos_Sandbox.unity";
        internal const string PRUEBA = "Assets/_Proyecto/Escenas/Pruebas/Carlos_ArtTest.unity";
        internal const string RAIZ = "=== PRUEBA ARTÍSTICA HOLOTNA (generado) ===";
        const string PREF = "Assets/Holotna/Mountain/Prefabs/";
        const int SEMILLA = 2026;

        // Mismo sendero y laguna que AmbientarPuna (Zona 1). Se usan los dos primeros tramos,
        // que son los que se ven al empezar.
        internal static readonly Vector2[] SENDERO =
        {
            new Vector2(140, -300), new Vector2(95, -200), new Vector2(70, -90), new Vector2(40, 0),
            new Vector2(55, 90), new Vector2(20, 200), new Vector2(0, 330)
        };
        const int TRAMOS = 2;
        internal static readonly Vector2 LAGO = new Vector2(-90f, 60f);
        internal const float LAGO_R = 55f;

        // Raíces cuyos objetos (hitos, residuos, Guardián) no se deben tapar.
        internal static readonly string[] PROTEGIDOS =
        {
            "=== RECORRIDO (generado) ===", "=== MECANICAS (generado) ===", "=== PERSONAJE (generado) ===",
        };

        class Tipo
        {
            public string grupo; public string[] prefabs; public int cantidad;
            public float distMin, distMax, altoMin, altoMax, separacion, hundir, alinear;
            public bool porAncho, alto; // alto: puede tapar la vista, se aleja del inicio
            public int racimo = 1; public float radioRacimo;
        }

        static readonly Tipo[] TIPOS =
        {
            // Rocas y piedras más espaciadas (sin amontonamientos); verdes genéricos al mínimo.
            new Tipo { grupo = "Rocas_Rock01", prefabs = new[] { "Rock01" }, cantidad = 10,
                distMin = 6f, distMax = 22f, altoMin = 1.2f, altoMax = 2.6f, separacion = 9f, hundir = 0.18f, alinear = 0.5f, alto = true },
            new Tipo { grupo = "Rocas_Rock02", prefabs = new[] { "Rock02" }, cantidad = 10,
                distMin = 5f, distMax = 20f, altoMin = 0.7f, altoMax = 1.6f, separacion = 7f, hundir = 0.15f, alinear = 0.6f, alto = true },
            new Tipo { grupo = "Arbustos_Bush01", prefabs = new[] { "Bush01" }, cantidad = 2,
                distMin = 6f, distMax = 16f, altoMin = 0.6f, altoMax = 1.0f, separacion = 6f, hundir = 0.08f, alinear = 0.4f, alto = true },
            new Tipo { grupo = "Piedras_Pebbles01", prefabs = new[] { "Pebbles01" }, cantidad = 12,
                distMin = 2.5f, distMax = 14f, altoMin = 1.0f, altoMax = 1.8f, separacion = 5f, hundir = 0.1f, alinear = 1f, porAncho = true },
            new Tipo { grupo = "Pasto_Grass01", prefabs = new[] { "Grass01A", "Grass01B", "Grass01C" }, cantidad = 6,
                distMin = 2.2f, distMax = 14f, altoMin = 0.3f, altoMax = 0.5f, separacion = 1.5f, hundir = 0.04f, alinear = 1f,
                racimo = 2, radioRacimo = 1.0f },
            new Tipo { grupo = "Flores_Flower01", prefabs = new[] { "Flower01A", "Flower01B", "Flowers01A", "Flowers01B" }, cantidad = 4,
                distMin = 2.2f, distMax = 12f, altoMin = 0.25f, altoMax = 0.4f, separacion = 1.5f, hundir = 0.03f, alinear = 1f },
        };

        [MenuItem("Guardianes/Arte/★ Crear prueba visual Holotna", priority = 1)]
        public static void Crear() { Generar(true); }

        /// Regenera Holotna y luego la flora andina (que evita los objetos Holotna). Cada menú borra
        /// solo su propia raíz antes de crearla, así no quedan duplicados.
        [MenuItem("Guardianes/Arte/★ Regenerar composición completa (Holotna + flora andina)", priority = 0)]
        public static void RegenerarTodo()
        {
            if (Generar(false)) CrearFloraAndinaPrueba.Crear();
        }

        /// interactivo = false: sin diálogos de confirmación ni resumen (lo usa "Regenerar composición").
        internal static bool Generar(bool interactivo)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SANDBOX) == null)
            {
                EditorUtility.DisplayDialog("Prueba Holotna", "No se encontró " + SANDBOX + ".", "OK");
                return false;
            }
            if (!AssetDatabase.IsValidFolder("Assets/Holotna/Mountain/Prefabs"))
            {
                EditorUtility.DisplayDialog("Prueba Holotna", "Falta el paquete Holotna en Assets/Holotna/Mountain.", "OK");
                return false;
            }

            // El sandbox original debe estar guardado: la copia se hace desde el archivo en disco.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.path == SANDBOX && s.isDirty)
                {
                    EditorUtility.DisplayDialog("Prueba Holotna",
                        "Carlos_Sandbox tiene cambios sin guardar. Guárdalo o descártalo y vuelve a ejecutar el menú.", "OK");
                    return false;
                }
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            bool existia = AssetDatabase.LoadAssetAtPath<SceneAsset>(PRUEBA) != null;
            if (!existia && !AssetDatabase.CopyAsset(SANDBOX, PRUEBA))
            {
                EditorUtility.DisplayDialog("Prueba Holotna", "No se pudo copiar el sandbox a " + PRUEBA + ".", "OK");
                return false;
            }

            var escena = EditorSceneManager.OpenScene(PRUEBA, OpenSceneMode.Single);

            if (existia)
            {
                // Revisar el contenido antes de tocar nada: solo se regenera la raíz propia.
                var raices = escena.GetRootGameObjects();
                bool tieneRaiz = false, pareceCopia = false;
                foreach (var r in raices)
                {
                    if (r.name == RAIZ) tieneRaiz = true;
                    if (r.name == "=== PUNA (generado) ===") pareceCopia = true;
                }
                string msg = "Carlos_ArtTest ya existe (" + raices.Length + " objetos raíz" +
                             (pareceCopia ? ", copia del sandbox" : ", NO parece una copia del sandbox") +
                             (tieneRaiz ? ", con prueba Holotna anterior" : "") + ").\n\n" +
                             "Solo se " + (tieneRaiz ? "regenerará" : "añadirá") + " la raíz '" + RAIZ + "'. El resto de la escena no se toca.";
                if (!interactivo && !pareceCopia)
                {
                    EditorUtility.DisplayDialog("Prueba Holotna", msg + "\n\nNo se regeneró: revisa la escena.", "OK");
                    return false;
                }
                if (interactivo && !EditorUtility.DisplayDialog("Prueba Holotna", msg, "Continuar", "Cancelar")) return false;
            }

            var terreno = BuscarTerreno();
            if (terreno == null)
            {
                EditorUtility.DisplayDialog("Prueba Holotna", "La escena no tiene terreno (Terreno_Puna).", "OK");
                return false;
            }

            var viejo = BuscarRaiz(escena, RAIZ);
            if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);
            SceneManager.MoveGameObjectToScene(raiz, escena);

            Vector2 inicio = SENDERO[0];
            var ini = GameObject.Find("Inicio_Jugador");
            if (ini == null) ini = GameObject.Find("Guardian");
            if (ini != null) inicio = new Vector2(ini.transform.position.x, ini.transform.position.z);

            var protegidos = new List<Vector2>();
            foreach (var n in PROTEGIDOS)
            {
                var go = BuscarRaiz(escena, n);
                if (go == null) continue;
                foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                    if (tr != go.transform) protegidos.Add(new Vector2(tr.position.x, tr.position.z));
            }
            var punaRaiz = BuscarRaiz(escena, "=== PUNA (generado) ===");
            var apachetas = punaRaiz != null ? punaRaiz.transform.Find("Apachetas") : null;
            if (apachetas != null)
                foreach (Transform a in apachetas) protegidos.Add(new Vector2(a.position.x, a.position.z));

            var r0 = new System.Random(SEMILLA);
            var colocados = new List<Vector3>(); // x, z, radio
            int total = 0;
            var faltan = new List<string>();

            var gCamino = new GameObject("Bordes_Sendero").transform;
            gCamino.SetParent(raiz.transform, false);

            foreach (var tipo in TIPOS)
            {
                var prefabs = Cargar(tipo.prefabs, faltan);
                if (prefabs.Count == 0) continue;
                var g = new GameObject(tipo.grupo).transform;
                g.SetParent(gCamino, false);

                int hechos = 0;
                for (int intento = 0; intento < tipo.cantidad * 40 && hechos < tipo.cantidad; intento++)
                {
                    Vector2 centro;
                    if (!PuntoJunto(r0, tipo, inicio, protegidos, colocados, terreno, tipo.distMin, tipo.distMax, tipo.alto ? 12f : 2.5f, out centro))
                        continue;
                    hechos++;
                    for (int k = 0; k < tipo.racimo; k++)
                    {
                        Vector2 p = centro;
                        if (k > 0)
                        {
                            float an = (float)r0.NextDouble() * Mathf.PI * 2f;
                            p += new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * (0.4f + (float)r0.NextDouble() * tipo.radioRacimo);
                            if (!Valido(p, tipo, inicio, protegidos, colocados, terreno, tipo.distMin * 0.8f, 2.5f)) continue;
                        }
                        float h = Rf(r0, tipo.altoMin, tipo.altoMax);
                        var go = Poner(prefabs[r0.Next(prefabs.Count)], g, terreno, p, h, tipo, r0);
                        if (go == null) continue;
                        colocados.Add(new Vector3(p.x, p.y, tipo.separacion * 0.5f));
                        total++;
                    }
                }
            }

            // ---------- Tree01: árbol secundario y escaso (genérico de Holotna, no es una especie nativa confirmada).
            // El árbol protagonista es el queñual de "=== FLORA ANDINA (prueba) ===".
            var arboles = Cargar(new[] { "Tree01A", "Tree01B" }, faltan);
            if (arboles.Count > 0)
            {
                var gA = new GameObject("Tree01_Secundario (genérico, no nativo confirmado)").transform;
                gA.SetParent(raiz.transform, false);
                var tArbol = new Tipo { alinear = 0f, hundir = 0.05f, separacion = 12f, alto = true };
                // (tramo, avance 0–1, lado, distancia al camino)
                Vector4[] sitios = { new Vector4(0, 0.85f, 1f, 27f), new Vector4(1, 0.6f, -1f, 30f) };
                for (int i = 0; i < sitios.Length; i++)
                {
                    Vector2 a = SENDERO[(int)sitios[i].x], b = SENDERO[(int)sitios[i].x + 1];
                    Vector2 dir = (b - a).normalized, izq = new Vector2(-dir.y, dir.x);
                    for (int intento = 0; intento < 10; intento++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, sitios[i].y) + dir * (intento * 4f) + izq * sitios[i].z * sitios[i].w;
                        if (!Valido(p, tArbol, inicio, protegidos, colocados, terreno, 20f, 20f)) continue;
                        var go = Poner(arboles[i % arboles.Count], gA, terreno, p, i == 0 ? 5f : 4.2f, tArbol, r0);
                        if (go == null) break;
                        colocados.Add(new Vector3(p.x, p.y, 6f));
                        total++;
                        break;
                    }
                }
            }

            // ---------- revisión de materiales y shaders
            int malos = 0;
            var listaMalos = new HashSet<string>();
            foreach (var rend in raiz.GetComponentsInChildren<Renderer>(true))
                foreach (var m in rend.sharedMaterials)
                {
                    bool mal = m == null || m.shader == null || !m.shader.isSupported ||
                               m.shader.name == "Hidden/InternalErrorShader" || ShaderUtil.ShaderHasError(m.shader);
                    if (!mal) continue;
                    malos++;
                    listaMalos.Add(m == null ? "(material vacío) en " + rend.name : m.name + " → " + (m.shader != null ? m.shader.name : "sin shader"));
                }

            EditorSceneManager.MarkSceneDirty(escena);
            if (escena.path == PRUEBA) EditorSceneManager.SaveScene(escena);
            Selection.activeGameObject = raiz;

            string resumen = "Prueba Holotna lista en Carlos_ArtTest: " + total + " objetos colocados.";
            if (faltan.Count > 0) resumen += "\nPrefabs no encontrados: " + string.Join(", ", faltan);
            if (malos > 0) resumen += "\nMateriales con problema (" + malos + "): " + string.Join("; ", listaMalos);
            else resumen += "\nMateriales y shaders URP: sin problemas.";
            Debug.Log("[Prueba Holotna] " + resumen);
            if (interactivo)
                EditorUtility.DisplayDialog("Prueba Holotna", resumen +
                    "\n\nPara comparar: activa y desactiva la raíz '" + RAIZ + "'.", "OK");
            return true;
        }

        // ------------------------------------------------------------------ colocación
        static bool PuntoJunto(System.Random r, Tipo tipo, Vector2 inicio, List<Vector2> protegidos, List<Vector3> colocados,
                               Terrain t, float dMin, float dMax, float libreInicio, out Vector2 p)
        {
            // Punto a lo largo de los primeros tramos, con más densidad cerca del inicio.
            float largo = 0f;
            for (int i = 0; i < TRAMOS; i++) largo += Vector2.Distance(SENDERO[i], SENDERO[i + 1]);
            float s = Mathf.Pow((float)r.NextDouble(), 1.3f) * largo;
            int tr = 0;
            while (tr < TRAMOS - 1 && s > Vector2.Distance(SENDERO[tr], SENDERO[tr + 1]))
            {
                s -= Vector2.Distance(SENDERO[tr], SENDERO[tr + 1]); tr++;
            }
            Vector2 a = SENDERO[tr], b = SENDERO[tr + 1];
            Vector2 dir = (b - a).normalized, normal = new Vector2(-dir.y, dir.x);
            float lado = r.NextDouble() < 0.5 ? -1f : 1f;
            p = a + dir * s + normal * lado * Rf(r, dMin, dMax);
            return Valido(p, tipo, inicio, protegidos, colocados, t, dMin, libreInicio);
        }

        static bool Valido(Vector2 p, Tipo tipo, Vector2 inicio, List<Vector2> protegidos, List<Vector3> colocados,
                           Terrain t, float dMin, float libreInicio)
        {
            if (DistSendero(p) < dMin) return false;
            if (Vector2.Distance(p, inicio) < libreInicio) return false;
            if (Vector2.Distance(p, LAGO) < LAGO_R * 1.3f) return false;

            var td = t.terrainData; var o = t.transform.position;
            float u = (p.x - o.x) / td.size.x, v = (p.y - o.z) / td.size.z;
            if (u < 0.02f || u > 0.98f || v < 0.02f || v > 0.98f) return false;
            if (td.GetSteepness(u, v) > 32f) return false;

            float libre = tipo.alto ? 4f : 2.5f;
            foreach (var q in protegidos)
                if ((q - p).sqrMagnitude < libre * libre) return false;
            float sep = tipo.separacion * 0.5f;
            foreach (var c in colocados)
            {
                float d = sep + c.z;
                if ((new Vector2(c.x, c.y) - p).sqrMagnitude < d * d) return false;
            }
            return true;
        }

        static GameObject Poner(GameObject prefab, Transform padre, Terrain t, Vector2 p, float alto, Tipo tipo, System.Random r)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            if (go == null) return null;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;

            var b = Limites(go);
            float medida = tipo.porAncho ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
            if (medida < 0.001f) { Object.DestroyImmediate(go); return null; }
            go.transform.localScale = Vector3.one * (alto / medida);

            var td = t.terrainData; var o = t.transform.position;
            Vector3 normal = td.GetInterpolatedNormal((p.x - o.x) / td.size.x, (p.y - o.z) / td.size.z);
            Vector3 arriba = Vector3.Slerp(Vector3.up, normal, tipo.alinear);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, arriba) *
                                    Quaternion.Euler(Rf(r, -4f, 4f), Rf(r, 0f, 360f), Rf(r, -4f, 4f));

            Vector3 suelo = new Vector3(p.x, t.SampleHeight(new Vector3(p.x, 0f, p.y)) + o.y, p.y);
            go.transform.position = suelo;
            b = Limites(go);
            go.transform.position += Vector3.up * (suelo.y - b.min.y - tipo.hundir * b.size.y);
            go.isStatic = true;
            return go;
        }

        // ------------------------------------------------------------------ utilidades
        static List<GameObject> Cargar(string[] nombres, List<string> faltan)
        {
            var l = new List<GameObject>();
            foreach (var n in nombres)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(PREF + n + ".prefab");
                if (go != null) l.Add(go); else faltan.Add(n);
            }
            return l;
        }

        internal static Terrain BuscarTerreno()
        {
            var g = GameObject.Find("Terreno_Puna");
            if (g != null && g.TryGetComponent(out Terrain t)) return t;
            return Object.FindFirstObjectByType<Terrain>();
        }

        internal static GameObject BuscarRaiz(Scene escena, string nombre)
        {
            foreach (var r in escena.GetRootGameObjects()) if (r.name == nombre) return r;
            return null;
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        internal static float DistSendero(Vector2 p)
        {
            float m = 1e9f;
            for (int i = 0; i < SENDERO.Length - 1; i++)
            {
                Vector2 a = SENDERO[i], ab = SENDERO[i + 1] - a;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                m = Mathf.Min(m, Vector2.Distance(p, a + ab * k));
            }
            return m;
        }

        internal static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
}
