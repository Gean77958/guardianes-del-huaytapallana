#if GUARDIANES_LOOKDEV_PRIVADO   // Requiere Guardianes.EditorTools.LookdevPuna01 (herramienta privada que no está en el repositorio). Sin esa clase el proyecto no compila.
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.Privado
{
    /// <summary>IteraciÃ³n 05: prueba de solo lectura del halo oscuro de la laguna. Cambia cosas en memoria, renderiza y lo deshace; no guarda.</summary>
    public static class PruebaHalo
    {
        [MenuItem("Guardianes/Arte/Microprototipo Ichu (privado)/14. ComposiciÃ³n: prueba del halo oscuro (no guarda)", priority = 43)]
        static void Probar()
        {
            string log = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Composicion/prueba_halo"));
            Directory.CreateDirectory(log);
            var esc = SceneManager.GetActiveScene();
            var lookdev = esc.GetRootGameObjects().First(r => r.name == "=== LOOKDEV PUNA 01 ===");
            var raiz = esc.GetRootGameObjects().First(r => r.name.StartsWith("=== COMPOSICION"));
            var cam = raiz.transform.Find("Camaras_Composicion/Vista_4_Panoramica").GetComponent<Camera>();
            var t = lookdev.GetComponentsInChildren<Terrain>(true).OrderBy(x => x.terrainData.size.x).First();
            var td = t.terrainData; var agua = lookdev.GetComponentsInChildren<Transform>(true).First(x => x.name == "Agua_Laguna").gameObject;
            float nivel = agua.transform.position.y;
            var sb = new StringBuilder("Prueba del halo\n");
            foreach (var p in new[] { new Vector2(15f, -8f), new Vector2(-25f, -12f), new Vector2(-12f, 5f), new Vector2(20f, -20f) })
            {
                float u = (p.x - t.transform.position.x) / td.size.x, v = (p.y - t.transform.position.z) / td.size.z;
                int ai = Mathf.RoundToInt(u * (td.alphamapResolution - 1)), aj = Mathf.RoundToInt(v * (td.alphamapResolution - 1));
                var a = td.GetAlphamaps(ai, aj, 1, 1);
                float hw = td.GetInterpolatedHeight(u, v) + t.transform.position.y - nivel;
                sb.AppendLine($"({p.x},{p.y}) hw={hw:F3} m, pesos: " + string.Join(", ", Enumerable.Range(0, td.terrainLayers.Length).Where(l => a[0, 0, l] > 0.02f).Select(l => $"{td.terrainLayers[l].name} {a[0, 0, l]:F2}")));
            }
            DiagnosticoComposicion.Render(cam, Path.Combine(log, "a_normal.png"), 960, 540);
            agua.SetActive(false);
            DiagnosticoComposicion.Render(cam, Path.Combine(log, "b_sin_agua.png"), 960, 540);
            agua.SetActive(true);
            var suav = td.terrainLayers.Select(l => l.smoothness).ToArray();
            foreach (var l in td.terrainLayers) l.smoothness = 0f;
            DiagnosticoComposicion.Render(cam, Path.Combine(log, "c_suavidad_0.png"), 960, 540);
            for (int l = 0; l < suav.Length; l++) td.terrainLayers[l].smoothness = suav[l];
            var sol = lookdev.GetComponentsInChildren<Light>(true).First(l => l.type == LightType.Directional && l.isActiveAndEnabled);
            var sombras = sol.shadows; sol.shadows = LightShadows.None;
            DiagnosticoComposicion.Render(cam, Path.Combine(log, "d_sin_sombras.png"), 960, 540);
            sol.shadows = sombras;
            File.WriteAllText(Path.Combine(log, "prueba_halo.txt"), sb.ToString());
            Debug.Log("[Composicion] PRUEBA_HALO_OK\n" + sb);
        }
    }
}

#endif
