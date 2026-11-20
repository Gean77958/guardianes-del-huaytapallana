using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Viste las Zonas 2 y 3 con los packs 3D low-poly (Assets/_Proyecto/Externos):
    ///  · "Lowpoly Forest Pack": rocas, arbustos y árboles (los árboles hacen de bosquecillos de QUEÑUAL
    ///    en las laderas, como los relictos de Polylepis que hay bajo el nevado).
    ///  · "Hill Rock Mountain Terrain": grupos de rocas grandes (bloques erráticos y morrenas).
    /// Zona 2 Laderas: queñuales en la franja media, arbustos y bloques erráticos.
    /// Zona 3 Glaciar: solo roca (morrenas y afloramientos), nada de árboles: a esa altura no crecen.
    /// Respeta el recorrido: no pone nada a menos de 7 m de hitos, residuos, guía, paneles ni personaje,
    /// ni bajo el nivel de la laguna. Repetible (borra su raíz y la vuelve a armar con la misma semilla).
    /// Convierte los materiales de los packs a URP (si no, salen rosados).
    /// </summary>
    public static class AssetsExternosZonas
    {
        const string EXT = "Assets/_Proyecto/Externos";
        const string URP_DIR = EXT + "/_URP";
        static readonly string[] RAICES_EVITAR = {
            "=== RECORRIDO LADERAS (generado) ===", "=== RECORRIDO GLACIAR (generado) ===", "=== RECORRIDO (generado) ===",
            "=== MECANICAS (generado) ===", "=== GUIA (generado) ===", "=== PANELES (generado) ===",
            "=== RESIDUOS ZONA (generado) ===", "=== PERSONAJE (generado) ===" };

        [MenuItem("Guardianes/Arte/★ Assets 3D – Zona 2 Laderas (queñuales y rocas)", priority = 40)]
        public static void Laderas()
        {
            Vestir("Assets/_Proyecto/Escenas/Zona2_Laderas.unity", "=== ASSETS 3D LADERAS (generado) ===", false, 2611);
        }

        [MenuItem("Guardianes/Arte/★ Assets 3D – Zona 3 Glaciar (morrenas)", priority = 41)]
        public static void Glaciar()
        {
            Vestir("Assets/_Proyecto/Escenas/Zona3_Glaciar.unity", "=== ASSETS 3D GLACIAR (generado) ===", true, 3733);
        }

        static void Vestir(string ruta, string nombreRaiz, bool glaciar, int semilla)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene esc = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            Terrain t = Terrain.activeTerrain;
            if (t == null) { EditorUtility.DisplayDialog("Assets 3D", "La escena no tiene terreno.", "OK"); return; }

            foreach (GameObject g in esc.GetRootGameObjects()) if (g.name == nombreRaiz) Object.DestroyImmediate(g);
            GameObject raiz = new GameObject(nombreRaiz);

            // Puntos a respetar (recorrido, residuos, guía, paneles, jugador).
            List<Vector3> evitar = new List<Vector3>();
            foreach (GameObject g in esc.GetRootGameObjects())
                foreach (string n in RAICES_EVITAR)
                    if (g.name == n) foreach (Transform tr in g.GetComponentsInChildren<Transform>(true)) evitar.Add(tr.position);
            GameObject lag = GameObject.Find("Laguna_Glaciar");
            float nivelAgua = lag != null ? lag.transform.position.y + 0.6f : float.MinValue;

            GameObject[] rocasChicas = Cargar("Lowpoly Forest Pack/Prefabs/Rock01", "Lowpoly Forest Pack/Prefabs/Rock02", "Lowpoly Forest Pack/Prefabs/Rock03");
            GameObject[] rocasGrandes = Cargar("Hill Rock Mountain Terrain/Prefab/rock_set_01", "Hill Rock Mountain Terrain/Prefab/rock_set_02",
                                               "Hill Rock Mountain Terrain/Prefab/rock_set_03", "Hill Rock Mountain Terrain/Prefab/rock_set_04");
            GameObject[] arbustos = Cargar("Lowpoly Forest Pack/Prefabs/Bush01", "Lowpoly Forest Pack/Prefabs/Bush02", "Lowpoly Forest Pack/Prefabs/Bush03");
            GameObject[] arboles = Cargar("Lowpoly Forest Pack/Prefabs/Tree01", "Lowpoly Forest Pack/Prefabs/Tree02", "Lowpoly Forest Pack/Prefabs/Tree03",
                                          "Lowpoly Forest Pack/Prefabs/Tree04", "Lowpoly Forest Pack/Prefabs/Tree05");

            System.Random r = new System.Random(semilla);
            TerrainData td = t.terrainData;
            Vector3 o = t.transform.position, s = td.size;
            int puestos = 0, intentos = 0;

            // Helper de colocación.
            System.Func<float, float, float, float, Vector3?> Punto = (minAlt01, maxAlt01, maxPend, sep) =>
            {
                for (int k = 0; k < 40; k++)
                {
                    intentos++;
                    float u = 0.06f + (float)r.NextDouble() * 0.88f, v = 0.06f + (float)r.NextDouble() * 0.88f;
                    float h = td.GetInterpolatedHeight(u, v);
                    float alt01 = h / Mathf.Max(1f, s.y);
                    if (alt01 < minAlt01 || alt01 > maxAlt01) continue;
                    if (td.GetSteepness(u, v) > maxPend) continue;
                    Vector3 p = new Vector3(o.x + u * s.x, o.y + h, o.z + v * s.z);
                    if (p.y < nivelAgua) continue;
                    bool cerca = false;
                    foreach (Vector3 e in evitar) { Vector3 d = e - p; d.y = 0f; if (d.sqrMagnitude < sep * sep) { cerca = true; break; } }
                    if (!cerca) return p;
                }
                return null;
            };

            try
            {
                if (!glaciar)
                {
                    // Bosquecillos de queñual en la franja media de la ladera.
                    GameObject grupo = Grupo(raiz, "Queñuales");
                    for (int b = 0; b < 16; b++)
                    {
                        Vector3? c = Punto(0.18f, 0.62f, 30f, 9f);
                        if (c == null) continue;
                        int n = 3 + r.Next(4);
                        for (int i = 0; i < n; i++)
                        {
                            Vector3 p = c.Value + new Vector3((float)(r.NextDouble() * 2 - 1) * 5f, 0f, (float)(r.NextDouble() * 2 - 1) * 5f);
                            p.y = t.SampleHeight(p) + o.y;
                            Poner(arboles[r.Next(arboles.Length)], grupo.transform, p, Rango(r, 0.8f, 1.4f), r, t, 0.0f, 0.15f);
                            puestos++;
                        }
                    }
                    GameObject g2 = Grupo(raiz, "Arbustos");
                    for (int i = 0; i < 70; i++) { Vector3? p = Punto(0.05f, 0.7f, 35f, 6f); if (p != null) { Poner(arbustos[r.Next(arbustos.Length)], g2.transform, p.Value, Rango(r, 1.0f, 2.0f), r, t, 0.5f, 0.1f); puestos++; } }
                    GameObject g3 = Grupo(raiz, "Bloques erraticos");
                    for (int i = 0; i < 26; i++) { Vector3? p = Punto(0.05f, 0.9f, 40f, 8f); if (p != null) { Poner(rocasGrandes[r.Next(rocasGrandes.Length)], g3.transform, p.Value, Rango(r, 0.6f, 1.4f), r, t, 0.7f, 0.25f); puestos++; } }
                    GameObject g4 = Grupo(raiz, "Rocas");
                    for (int i = 0; i < 130; i++) { Vector3? p = Punto(0.0f, 1f, 45f, 6f); if (p != null) { Poner(rocasChicas[r.Next(rocasChicas.Length)], g4.transform, p.Value, Rango(r, 1.2f, 3.2f), r, t, 0.8f, 0.2f); puestos++; } }
                }
                else
                {
                    // Glaciar: morrenas (bloques grandes) en la parte baja y afloramientos de roca.
                    GameObject g1 = Grupo(raiz, "Morrenas");
                    for (int i = 0; i < 70; i++) { Vector3? p = Punto(0.0f, 0.45f, 38f, 8f); if (p != null) { Poner(rocasGrandes[r.Next(rocasGrandes.Length)], g1.transform, p.Value, Rango(r, 0.7f, 1.6f), r, t, 0.8f, 0.25f); puestos++; } }
                    GameObject g2 = Grupo(raiz, "Afloramientos");
                    for (int i = 0; i < 160; i++) { Vector3? p = Punto(0.0f, 0.85f, 50f, 6f); if (p != null) { Poner(rocasChicas[r.Next(rocasChicas.Length)], g2.transform, p.Value, Rango(r, 1.5f, 4f), r, t, 0.9f, 0.3f); puestos++; } }
                }
                ConvertirURP(raiz, glaciar);
                foreach (Transform tr in raiz.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }
            finally { EditorUtility.ClearProgressBar(); }

            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            Debug.Log("[Assets 3D] " + nombreRaiz + ": " + puestos + " objetos colocados (" + intentos + " intentos).");
            EditorUtility.DisplayDialog("Assets 3D", puestos + " objetos colocados en " + esc.name + ".\nSe guardó la escena.", "OK");
        }

        // ------------------------------------------------------------------ utilidades

        static GameObject[] Cargar(params string[] rutas)
        {
            List<GameObject> l = new List<GameObject>();
            foreach (string r in rutas)
            {
                GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(EXT + "/" + r + ".prefab");
                if (g != null) l.Add(g); else Debug.LogWarning("[Assets 3D] No se encontró " + r);
            }
            return l.ToArray();
        }

        static GameObject Grupo(GameObject raiz, string n)
        {
            GameObject g = new GameObject(n);
            g.transform.SetParent(raiz.transform, false);
            return g;
        }

        static float Rango(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        /// <summary>Instancia sobre el terreno: giro al azar, inclinado según la pendiente y hundido un poco.</summary>
        static void Poner(GameObject prefab, Transform padre, Vector3 p, float escala, System.Random r, Terrain t, float alinear, float hundir)
        {
            if (prefab == null) return;
            GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            TerrainData td = t.terrainData;
            Vector3 n = td.GetInterpolatedNormal((p.x - t.transform.position.x) / td.size.x, (p.z - t.transform.position.z) / td.size.z);
            Quaternion inclin = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, n, alinear));
            g.transform.rotation = inclin * Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f);
            g.transform.localScale = Vector3.one * escala;
            Bounds b = Limites(g);
            g.transform.position = p - Vector3.up * (b.size.y * hundir);
        }

        static Bounds Limites(GameObject g)
        {
            Renderer[] rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>Copia URP de cada material que no sea URP (si no, se ven rosados). En el glaciar la roca se aclara un poco (escarcha).</summary>
        static void ConvertirURP(GameObject raiz, bool glaciar)
        {
            if (!AssetDatabase.IsValidFolder(URP_DIR)) AssetDatabase.CreateFolder(EXT, "_URP");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return;
            Dictionary<Material, Material> hechos = new Dictionary<Material, Material>();
            foreach (Renderer rd in raiz.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = rd.sharedMaterials;
                bool cambio = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    Material m = ms[i];
                    if (m == null || m.shader.name.StartsWith("Universal Render Pipeline")) continue;
                    if (!hechos.TryGetValue(m, out Material u))
                    {
                        string ru = URP_DIR + "/" + m.name + (glaciar ? "_Glaciar" : "") + "_URP.mat";
                        u = AssetDatabase.LoadAssetAtPath<Material>(ru);
                        if (u == null)
                        {
                            u = new Material(lit);
                            Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                            Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                            if (glaciar) col = Color.Lerp(col, new Color(0.86f, 0.9f, 0.96f), 0.18f);
                            if (tex != null) u.SetTexture("_BaseMap", tex);
                            u.SetColor("_BaseColor", col);
                            if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null)
                            { u.SetTexture("_BumpMap", m.GetTexture("_BumpMap")); u.EnableKeyword("_NORMALMAP"); }
                            u.SetFloat("_Smoothness", glaciar ? 0.25f : 0.12f);
                            AssetDatabase.CreateAsset(u, ru);
                        }
                        hechos[m] = u;
                    }
                    ms[i] = u; cambio = true;
                }
                if (cambio) rd.sharedMaterials = ms;
            }
            AssetDatabase.SaveAssets();
        }
    }
}
