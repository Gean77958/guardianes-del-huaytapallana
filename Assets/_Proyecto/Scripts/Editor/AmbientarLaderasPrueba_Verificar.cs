using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Ambiente;

namespace Guardianes.EditorTools
{
    /// <summary>Comprobaciones de la ambientación de Laderas (no cambia nada).</summary>
    public static partial class AmbientarLaderasPrueba
    {
        public static string Verificar()
        {
            var esc = SceneManager.GetActiveScene();
            if (esc.path != ESCENA) return "La escena activa no es Carlos_Laderas_ArtTest.";
            var raiz = BuscarRaiz(esc, RAIZ); if (raiz == null) return "No hay ambientación.";
            var sb = new StringBuilder();
            var t = T;
            sb.AppendLine("Terreno: " + AssetDatabase.GetAssetPath(t.terrainData) + " · collider " + AssetDatabase.GetAssetPath(t.GetComponent<TerrainCollider>().terrainData));

            // ---- agua: cada vértice y punto medio del eje con agua, frente al terreno
            var agua = raiz.transform.Find("Arroyo_Deshielo_A/Agua_Arroyo_A");
            var m = agua.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; int n = v.Length / 3;
            var tris = new HashSet<int>(m.triangles);
            float minC = 9f, maxC = -9f, maxBorde = -9f; int susp = 0, ent = 0, sube = 0, conAgua = 0, bordesAltos = 0;
            for (int i = 0; i < n; i++)
            {
                if (!tris.Contains(i * 3 + 1)) continue;
                conAgua++;
                var cen = v[i * 3 + 1];
                var muestras = new List<Vector3> { cen };
                if (i + 1 < n && tris.Contains(i * 3 + 4)) muestras.Add((cen + v[i * 3 + 4]) * 0.5f);
                foreach (var q in muestras)
                {
                    float dif = q.y - Alto(q.x, q.z);
                    minC = Mathf.Min(minC, dif); maxC = Mathf.Max(maxC, dif);
                    if (dif > 0.45f) susp++;
                    if (dif < 0.02f) ent++;
                }
                foreach (int lado in new[] { 0, 2 })
                {
                    var b = v[i * 3 + lado]; float dif = b.y - Alto(b.x, b.z);
                    maxBorde = Mathf.Max(maxBorde, dif); if (dif > 0.3f) bordesAltos++;
                }
                if (i > 0 && cen.y > v[(i - 1) * 3 + 1].y + 0.005f) sube++;
            }
            sb.AppendLine($"Arroyo A: {conAgua} perfiles con agua · superficie sobre el lecho {minC:0.00}–{maxC:0.00} m · suspendidos(>0,45) {susp} · enterrados(<0,02) {ent} · bordes >0,3 m sobre la orilla {bordesAltos} (máx {maxBorde:0.00}) · tramos que suben {sube}");
            var des = GameObject.Find(RAIZ_DISENO)?.transform.Find("Arroyos_Deshielo/Desague_Laguna");
            sb.AppendLine("Desagüe antiguo (lámina flotante): " + (des == null ? "no está" : des.gameObject.activeInHierarchy ? "ACTIVO" : "desactivado"));

            // ---- nuevos objetos
            var rends = raiz.GetComponentsInChildren<Renderer>().Where(r => r.GetComponentInParent<AguaAnimada>() == null).ToList();
            var malNombre = raiz.GetComponentsInChildren<Transform>().Where(x => x.name.StartsWith("Ichu") || x.name.StartsWith("Quenua") || x.name.StartsWith("_ichu")).Count();
            int decor = raiz.GetComponentsInChildren<Transform>().Count(x => x.name.StartsWith("Decor_") && (x.GetComponent<MeshRenderer>() || PrefabUtility.IsAnyPrefabInstanceRoot(x.gameObject)));
            int cols = raiz.GetComponentsInChildren<Collider>().Length;
            sb.AppendLine($"Objetos Decor_: {decor} · colliders {cols} · nombres que contarían como especie: {malNombre}");

            // ---- sendero libre
            int enSendero = 0, altosCerca = 0;
            foreach (var r in rends)
            {
                var c = XZ(r.bounds.center); float rad = Mathf.Max(r.bounds.extents.x, r.bounds.extents.z);
                float d = DistPoli(c, SENDERO) - rad;
                if (d < 1.6f) enSendero++;
                if (d < 4f && r.bounds.size.y > 1.2f) altosCerca++;
            }
            int colSendero = 0;
            foreach (var p in Remuestrear(SENDERO, 1f))
            {
                var pos = new Vector3(p.x, Alto(p) + 0.9f, p.y);
                foreach (var col in Physics.OverlapCapsule(pos, pos + Vector3.up * 0.8f, 1.1f))
                    if (col.transform.IsChildOf(raiz.transform)) colSendero++;
            }
            sb.AppendLine($"Sendero: piezas a <1,6 m del eje {enSendero} · piezas altas a <4 m {altosCerca} · colliders nuevos en el paso {colSendero}");

            // ---- vizcachas
            var altos = rends.Where(r => r.bounds.size.y > 0.6f).Select(r => r.bounds).ToList();
            bool Tapado(Vector3 a, Vector3 b)
            {
                var d = b - a; float L = d.magnitude; var ray = new Ray(a, d / L);
                foreach (var bb in altos) if (bb.IntersectRay(ray, out float tt) && tt < L - 0.5f) return true;
                return false;
            }
            foreach (var vz in Object.FindObjectsByType<Vizcacha>(FindObjectsSortMode.None).OrderBy(x => x.name))
            {
                var H = XZ(vz.transform.position);
                float minAlto = rends.Where(r => r.bounds.size.y > 0.7f).Select(r => Vector2.Distance(H, XZ(r.bounds.center)) - Mathf.Max(r.bounds.extents.x, r.bounds.extents.z)).DefaultIfEmpty(99f).Min();
                int colsCerca = raiz.GetComponentsInChildren<Collider>().Count(cc => Vector2.Distance(XZ(cc.bounds.center), H) - Mathf.Max(cc.bounds.extents.x, cc.bounds.extents.z) < 9.5f);
                var gRocas = raiz.transform.Find("Rocas_Kenney");
                int rocas = rends.Count(r => gRocas != null && r.transform.IsChildOf(gRocas) && Vector2.Distance(XZ(r.bounds.center), H) < 16f);
                var s = MasCercano(H, SENDERO);
                var ojo = new Vector3(s.x, Alto(s) + 1.7f, s.y); var obj = vz.transform.position + Vector3.up * 0.3f;
                bool tapaNuevo = Tapado(ojo, obj);
                bool tapaTerreno = t.GetComponent<TerrainCollider>().Raycast(new Ray(ojo, (obj - ojo).normalized), out _, (obj - ojo).magnitude - 0.5f);
                string visTxt = tapaNuevo ? "NO (lo nuevo)" : tapaTerreno ? "no, la tapa el relieve (igual que en el original)" : "sí";
                sb.AppendLine($"  {vz.name}: rocas en 16 m {rocas} · roca >0,7 m más cercana {minAlto:0.0} m · colliders en 9,5 m {colsCerca} · visible desde el sendero más cercano: {visTxt}");
            }

            // ---- hitos y glaciar
            var hitos = Object.FindObjectsByType<Guardianes.Recorrido.PuntoInfo>(FindObjectsSortMode.None).OrderBy(h => h.name).ToList();
            int hitosTapados = 0;
            foreach (var h in hitos)
            {
                var s = MasCercano(XZ(h.transform.position), SENDERO);
                if (Tapado(new Vector3(s.x, Alto(s) + 1.7f, s.y), h.transform.position + Vector3.up * 1.2f)) hitosTapados++;
            }
            sb.AppendLine($"Hitos tapados por lo nuevo desde el sendero: {hitosTapados}/{hitos.Count}");
            var glaciar = new[] { new Vector3(-150f, 175f, 432f), new Vector3(0f, 175f, 432f), new Vector3(150f, 175f, 432f), new Vector3(0f, 700f, 1150f) };
            var vis = Vistas(); var linea = new StringBuilder();
            for (int i = 0; i < vis.Length; i++)
            {
                int tap = glaciar.Count(g => Tapado(vis[i].pos, g));
                linea.Append(NOMBRES_VISTAS[i].Substring(0, 2) + ":" + (glaciar.Length - tap) + "/" + glaciar.Length + " ");
            }
            foreach (var h in hitos)
            {
                var o = h.transform.position + Vector3.up * 1.7f;
                int tap = glaciar.Count(g => Tapado(o, g));
                linea.Append(h.name.Substring(0, 6) + ":" + (glaciar.Length - tap) + "/" + glaciar.Length + " ");
            }
            sb.AppendLine("Glaciar visible (puntos del glaciar no tapados por lo nuevo): " + linea);
            return sb.ToString();
        }
    }
}
