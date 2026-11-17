using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Lleva a Zona1_Puna el arte que Carlos hizo en su prueba (Carlos_ArtTest), sin tocar su escena:
    ///  · Terreno estilizado (misma forma y colisiones que Terreno_Puna, con capas de paja, puna verde, tierra ocre y sendero).
    ///  · Macizo glaciar low-poly del Huaytapallana y cordillera mejorada (copias de sus raíces generadas),
    ///    ocultando las piezas de la Puna original que él también ocultó.
    ///  · Iluminación: sol, cielo, luz ambiente, niebla y volumen de post-procesado.
    /// No copia lo que depende del paquete Holotna (no está en el repositorio). Repetible: borra las copias anteriores.
    /// </summary>
    public static class ArteCarlosEnZonas
    {
        const string PRUEBA = "Assets/_Proyecto/Escenas/Pruebas/Carlos_ArtTest.unity";
        const string ZONA1 = "Assets/_Proyecto/Escenas/Zona1_Puna.unity";
        const string PUNA = "=== PUNA (generado) ===";
        const string MARCA = " [arte Carlos]";
        static readonly string[] RAICES =
        {
            "=== GLACIAR HUAYTAPALLANA (generado) ===", "=== CORDILLERA MEJORADA (generado) ===", "=== PULIDO (generado) ===",
        };

        [MenuItem("Guardianes/Arte/★ Llevar arte de Carlos a Zona 1", priority = 20)]
        public static void Llevar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var zona = EditorSceneManager.OpenScene(ZONA1, OpenSceneMode.Single);
            var prueba = EditorSceneManager.OpenScene(PRUEBA, OpenSceneMode.Additive);
            var log = new List<string>();
            try
            {
                // ---------- raíces generadas
                foreach (var go in zona.GetRootGameObjects())
                    if (go.name.EndsWith(MARCA)) Object.DestroyImmediate(go);
                foreach (var nombre in RAICES)
                {
                    var src = Raiz(prueba, nombre);
                    if (src == null) { log.Add("No está en la prueba: " + nombre); continue; }
                    var copia = Object.Instantiate(src);
                    copia.name = nombre + MARCA;
                    SceneManager.MoveGameObjectToScene(copia, zona);
                    // el volumen del pulido sí; cualquier luz extra de la raíz no (se ajusta el sol de la zona)
                    foreach (var l in copia.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
                    log.Add("Copiado: " + nombre);
                }

                // ---------- piezas de la Puna que Carlos ocultó (mismo camino en la jerarquía)
                var punaP = Raiz(prueba, PUNA); var punaZ = Raiz(zona, PUNA);
                int ocultos = 0;
                if (punaP != null && punaZ != null)
                    foreach (var t in punaP.GetComponentsInChildren<Transform>(true))
                    {
                        var tz = punaZ.transform.Find(Camino(t, punaP.transform));
                        if (tz == null || t == punaP.transform) continue;
                        if (!t.gameObject.activeSelf && tz.gameObject.activeSelf) { tz.gameObject.SetActive(false); ocultos++; }
                        var rp = t.GetComponent<Renderer>(); var rz = tz.GetComponent<Renderer>();
                        if (rp != null && rz != null && !rp.enabled && rz.enabled) { rz.enabled = false; ocultos++; }
                        // mallas corregidas (fondo lejano) y materiales de la prueba
                        var mp = t.GetComponent<MeshFilter>(); var mz = tz.GetComponent<MeshFilter>();
                        if (mp != null && mz != null && mp.sharedMesh != null && mz.sharedMesh != mp.sharedMesh) mz.sharedMesh = mp.sharedMesh;
                    }
                log.Add("Piezas originales ocultas/ajustadas: " + ocultos);

                // ---------- terreno estilizado
                var tp = Terreno(prueba); var tzr = Terreno(zona);
                if (tp != null && tzr != null && tp.terrainData != null)
                {
                    tzr.terrainData = tp.terrainData;
                    tzr.materialTemplate = tp.materialTemplate;
                    var col = tzr.GetComponent<TerrainCollider>(); if (col != null) col.terrainData = tp.terrainData;
                    log.Add("Terreno: " + tp.terrainData.name);
                }

                // ---------- sol
                var sp = Sol(prueba); var sz = Sol(zona);
                if (sp != null && sz != null)
                {
                    sz.transform.rotation = sp.transform.rotation; sz.color = sp.color; sz.intensity = sp.intensity;
                    sz.shadows = sp.shadows; sz.shadowStrength = sp.shadowStrength;
                    log.Add("Sol ajustado");
                }

                // ---------- cielo, ambiente y niebla (se leen con la prueba activa y se aplican con la zona activa)
                SceneManager.SetActiveScene(prueba);
                var sky = RenderSettings.skybox; var am = RenderSettings.ambientMode;
                Color aS = RenderSettings.ambientSkyColor, aE = RenderSettings.ambientEquatorColor, aG = RenderSettings.ambientGroundColor;
                bool fog = RenderSettings.fog; var fm = RenderSettings.fogMode; float fs = RenderSettings.fogStartDistance, fe = RenderSettings.fogEndDistance, fd = RenderSettings.fogDensity;
                Color fc = RenderSettings.fogColor;
                SceneManager.SetActiveScene(zona);
                RenderSettings.skybox = sky; RenderSettings.ambientMode = am;
                RenderSettings.ambientSkyColor = aS; RenderSettings.ambientEquatorColor = aE; RenderSettings.ambientGroundColor = aG;
                RenderSettings.fog = fog; RenderSettings.fogMode = fm; RenderSettings.fogStartDistance = fs; RenderSettings.fogEndDistance = fe;
                RenderSettings.fogDensity = fd; RenderSettings.fogColor = fc;
                if (sz != null) RenderSettings.sun = sz;
                log.Add("Cielo, ambiente y niebla copiados");

                EditorSceneManager.MarkSceneDirty(zona);
                EditorSceneManager.SaveScene(zona);
            }
            finally
            {
                EditorSceneManager.CloseScene(prueba, true);
            }
            string msg = string.Join("\n", log);
            Debug.Log("[Arte Carlos] " + msg.Replace("\n", " | "));
            EditorUtility.DisplayDialog("Arte de Carlos en Zona 1", msg, "OK");
        }

        static GameObject Raiz(Scene s, string nombre)
        {
            foreach (var go in s.GetRootGameObjects()) if (go.name == nombre) return go;
            return null;
        }

        static Terrain Terreno(Scene s)
        {
            foreach (var go in s.GetRootGameObjects()) { var t = go.GetComponentInChildren<Terrain>(true); if (t != null) return t; }
            return null;
        }

        static Light Sol(Scene s)
        {
            foreach (var go in s.GetRootGameObjects())
                foreach (var l in go.GetComponentsInChildren<Light>(true))
                    if (l.type == LightType.Directional && !go.name.EndsWith(MARCA)) return l;
            return null;
        }

        static string Camino(Transform t, Transform raiz)
        {
            var partes = new List<string>();
            for (var x = t; x != null && x != raiz; x = x.parent) partes.Insert(0, x.name);
            return string.Join("/", partes);
        }
    }
}
