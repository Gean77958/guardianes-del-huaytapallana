using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.EditorTools
{
    public static partial class AmbientarPunaPrueba
    {
        /// Revisión en edición (no cambia nada). «baseQuenua/baseIchu»: recuento de ejemplares de especie antes de ambientar.
        public static string Verificar(int baseQuenua, int baseIchu)
        {
            var esc = SceneManager.GetActiveScene();
            var raiz = CrearPruebaArteHolotna.BuscarRaiz(esc, RAIZ);
            var sb = new StringBuilder(); int fallos = 0;
            void Ok(bool c, string m) { sb.AppendLine((c ? "OK    " : "FALLO ") + m); if (!c) fallos++; }

            // terreno propio
            var t = Terrain.activeTerrain; var tc = t.GetComponent<TerrainCollider>();
            Ok(AssetDatabase.GetAssetPath(t.terrainData) == TD_COPIA && AssetDatabase.GetAssetPath(tc.terrainData) == TD_COPIA, "Terrain y TerrainCollider usan la copia " + TD_COPIA);
            Ok(t.terrainData.terrainLayers.All(l => l != null && !AssetDatabase.GetAssetPath(l.diffuseTexture).StartsWith("Assets/Holotna")), "ninguna capa del terreno usa texturas de Holotna");

            // nombres y misiones
            var todos = raiz.GetComponentsInChildren<Transform>(true);
            int prohibidos = todos.Count(x => x.name.StartsWith("Quenua") || x.name.StartsWith("Ichu") || x.name.StartsWith("_ichu"));
            Ok(prohibidos == 0, "ningún objeto nuevo empieza por «Quenua», «Ichu» ni «_ichu» (" + prohibidos + ")");
            int q = 0, i = 0;
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (mr.name.StartsWith("Quenua")) q++; if (mr.name.StartsWith("Ichu")) i++; }
            Ok(q == baseQuenua && i == baseIchu, "ejemplares que ven SectoresZona/GuiaEspecies sin cambios: Quenua " + q + "/" + baseQuenua + ", Ichu " + i + "/" + baseIchu);

            // reglas de distancia (lo sustituido de Holotna conserva su sitio original, junto al sendero)
            var hitos = Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None);
            var sust = raiz.transform.Find("Sustitutos_Holotna");
            float dSend = float.MaxValue, dHitoAlto = float.MaxValue; string peorS = "", peorH = "";
            int colliders = 0, colCerca = 0, flotan = 0;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>())
            {
                if (sust != null && r.transform.IsChildOf(sust)) continue;
                var b = r.bounds; var c = new Vector2(b.center.x, b.center.z); float rad = Mathf.Max(b.extents.x, b.extents.z);
                float ds = CrearPruebaArteHolotna.DistSendero(c) - rad;
                if (ds < dSend) { dSend = ds; peorS = r.name; }
                if (b.size.y > 1.2f) foreach (var h in hitos) { float d = Vector2.Distance(c, new Vector2(h.transform.position.x, h.transform.position.z)) - rad; if (d < dHitoAlto) { dHitoAlto = d; peorH = r.name + "→" + h.name; } }
                float suelo = Alto(b.center.x, b.center.z);
                if (b.min.y > suelo + 0.15f && !r.name.StartsWith("Decor_OjoAgua")) flotan++;
            }
            foreach (var col in raiz.GetComponentsInChildren<Collider>())
            {
                colliders++;
                if (CrearPruebaArteHolotna.DistSendero(new Vector2(col.bounds.center.x, col.bounds.center.z)) - Mathf.Max(col.bounds.extents.x, col.bounds.extents.z) < 3.5f) colCerca++;
            }
            Ok(dSend >= 3.9f, "nada nuevo pisa el sendero (más cercano a " + dSend.ToString("0.0") + " m: " + peorS + ")");
            Ok(dHitoAlto >= 11.5f, "lo alto (> 1,2 m) queda fuera del radio de los hitos (más cercano a " + dHitoAlto.ToString("0.0") + " m: " + peorH + ")");
            Ok(colCerca == 0, colliders + " colliders (rocas grandes y arbolitos), ninguno junto al sendero (" + colCerca + ")");
            Ok(flotan == 0, "nada flota sobre el terreno (" + flotan + ")");

            // líneas de vista (mismas que al colocar)
            var cam = Camera.main; var vistas = new List<(string n, Vector3 a, Vector3 b)>();
            var cumbres = new[] { ("nevado", new Vector3(-26f, 840f, 1796f)), ("cumbre glaciar", new Vector3(-935f, 420f, 1844f)) };
            foreach (var h in hitos) vistas.Add(("cámara→" + h.name, cam.transform.position, h.transform.position + Vector3.up * 1.2f));
            foreach (var (n, p) in cumbres) vistas.Add(("cámara→" + n, cam.transform.position, p));
            var orden = hitos.OrderBy(h => h.name).ToArray();
            for (int k = 0; k + 1 < orden.Length; k++) vistas.Add((orden[k].name + "→" + orden[k + 1].name, orden[k].transform.position + Vector3.up * 2.7f, orden[k + 1].transform.position + Vector3.up * 1.2f));
            var mir = orden.First(h => h.name.StartsWith("Hito_7"));
            foreach (var (n, p) in cumbres) vistas.Add(("mirador→" + n, mir.transform.position + Vector3.up * 2.7f, p));
            int tapadas = 0;
            foreach (var (n, a, b) in vistas)
            {
                var d = b - a; float L = d.magnitude;
                foreach (var r in raiz.GetComponentsInChildren<Renderer>())
                {
                    if (r.bounds.size.y < 0.9f) continue;
                    if (r.bounds.IntersectRay(new Ray(a, d / L), out float tt) && tt < L - 1f) { tapadas++; sb.AppendLine("      tapa " + n + ": " + r.name); break; }
                }
            }
            Ok(tapadas == 0, vistas.Count + " líneas de vista libres (" + tapadas + " tapadas)");

            // sistemas intactos
            var est = Object.FindObjectsByType<EstacionAcopio>(FindObjectsSortMode.None);
            Ok(est.Length == 2 && est.All(e => e.hito != null && e.soloCerrado.All(g => g != null && g.transform.parent.name == PrepararAcopiosKenney.DECORADO)), "acopios Kenney intactos (2, con sus banderas y cinta)");
            Ok(Object.FindFirstObjectByType<SectoresZona>() != null && Object.FindFirstObjectByType<SectoresZona>().sectores.Length > 0, "SectoresZona presente con " + Object.FindFirstObjectByType<SectoresZona>().sectores.Length + " sectores");
            Ok(Object.FindObjectsByType<LimiteRecorrido>(FindObjectsSortMode.None).All(l => !l.enabled), "recorrido libre conservado (ningún LimiteRecorrido activo)");

            // Holotna que queda
            int activos = 0, inactivos = 0; var grupos = new Dictionary<string, int>();
            foreach (var root in esc.GetRootGameObjects())
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!PrefabUtility.IsAnyPrefabInstanceRoot(tr.gameObject)) continue;
                    var o = PrefabUtility.GetCorrespondingObjectFromOriginalSource(tr.gameObject);
                    if (o == null || !AssetDatabase.GetAssetPath(o).StartsWith("Assets/Holotna/")) continue;
                    if (tr.gameObject.activeInHierarchy) activos++; else inactivos++;
                    string g = root.name + "/" + (tr.parent != null ? tr.parent.name : "");
                    grupos[g] = grupos.TryGetValue(g, out int v) ? v + 1 : 1;
                }
            Ok(activos == 0, "ningún objeto de Holotna visible (" + activos + " activos, " + inactivos + " desactivados que siguen referenciados en la escena)");
            foreach (var kv in grupos) sb.AppendLine("      Holotna desactivado: " + kv.Key + " ×" + kv.Value);

            // recuento
            int Contar(string pref) => todos.Count(x => x.name.StartsWith(pref));
            sb.AppendLine("      piezas nuevas: " + Contar("Decor_Pajonal") + " matas de ichu, " + Contar("Decor_Arbolito") + " queñuales, " + Contar("Decor_Cojin") + " cojines, " +
                          (Contar("Decor_Piedra") + Contar("Decor_Roca") + Contar("Decor_Losa") + Contar("Decor_Penasco") + Contar("Decor_Pinaculo") + Contar("Decor_LajaMirador")) + " rocas y piedras, " + Contar("Decor_OjoAgua") + " ojos de agua · " +
                          raiz.GetComponentsInChildren<Renderer>().Length + " renderers");
            sb.Insert(0, (fallos == 0 ? "VERIFICACIÓN PUNA: OK" : "VERIFICACIÓN PUNA: " + fallos + " FALLOS") + "\n");
            return sb.ToString();
        }
    }
}
