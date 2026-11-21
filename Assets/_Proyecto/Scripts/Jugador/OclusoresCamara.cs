using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.Jugador
{
    /// <summary>
    /// Da a la cámara algo con qué chocar en todo lo que se ve sólido y no tiene collider (rocas, seracs, bloques,
    /// copas de árboles, paneles, carteles). Crea un hijo "OclusorCamara" con una caja ajustada a la malla en una capa
    /// que no choca con nada: el Guardián, la fauna y las físicas no lo notan; solo el barrido de la cámara lo ve.
    /// Se arma solo al cargar cada zona, repartido en varios frames.
    /// </summary>
    public class OclusoresCamara : MonoBehaviour
    {
        /// <summary>Capa sin nombre que el proyecto no usa; nada colisiona con ella.</summary>
        public const int Capa = 29;
        public static int Mascara => 1 << Capa;

        static readonly string[] Excluir = { "hallazgo", "npc_", "baliza", "recompensa",
            "agua", "laguna", "arroyo", "lecho", "espuma", "desague", "cauce", "ichu", "pasto", "paja", "nube", "cielo",
            "niebla", "nieve_cayendo", "copo", "terreno", "terrain", "sendero", "huella", "sombra", "luz", "halo", "destello",
            "marcador", "anillo", "particula", "mota", "suelo", "valle", "cordillera", "macizo", "lejan", "fondo", "glaciar_m",
            "nevado", "malla_nevado", "altiplano", "linea_hielo", "velo", "fantasma", "guardian", "guia_", "retrato", "ui_" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(Capa, i, true);
            SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (!s.name.StartsWith("Zona") && !s.name.StartsWith("Carlos_")) return;
            if (FindFirstObjectByType<OclusoresCamara>() != null) return;
            new GameObject("OclusoresCamara (runtime)").AddComponent<OclusoresCamara>();
        }

        IEnumerator Start()
        {
            yield return null;   // que los generadores de la escena (ichu, flora) terminen primero
            // Las cajas se hacen con el volumen que ocupa cada objeto en el mundo (Renderer.bounds): al dar Play Unity junta
            // las mallas estáticas en una sola («static batching») y la malla del MeshFilter deja de servir de medida.
            var raiz = new GameObject("Cajas").transform; raiz.SetParent(transform, false);
            var rends = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int n = 0, hechos = 0;
            foreach (var r in rends)
            {
                if (++n % 300 == 0) yield return null;
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r.GetComponent<Collider>() != null) continue;
                var b = r.bounds;
                float mayor = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (mayor < 1.1f || mayor > 30f || b.size.y < 0.7f) continue;
                if (r.sharedMaterial != null && r.sharedMaterial.renderQueue >= 2500) continue;   // transparentes: agua, nieve, vidrio
                if (Excluido(r.transform)) continue;
                var go = new GameObject("Oclusor_" + r.name);
                go.layer = Capa;
                go.transform.SetParent(raiz, false);
                go.transform.position = b.center;
                var bc = go.AddComponent<BoxCollider>();
                // copas de árbol y arbustos: la caja se encoge más (follaje con huecos; bajo la copa se puede estar)
                bool follaje = r.name.ToLowerInvariant().Contains("leave") || r.name.ToLowerInvariant().Contains("copa") || r.name.ToLowerInvariant().Contains("bush");
                bc.size = b.size * (follaje ? 0.7f : 0.88f);
                hechos++;
            }
            Debug.Log("[OclusoresCamara] " + hechos + " objetos sólidos para la cámara en " + SceneManager.GetActiveScene().name + ".");
        }

        static bool Excluido(Transform t)
        {
            for (int i = 0; t != null && i < 6; i++, t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                foreach (var e in Excluir) if (n.Contains(e)) return true;
                if (t.GetComponent<GuardianJugador>() != null || t.GetComponent<Canvas>() != null) return true;
                // lo que se mueve no puede llevar una caja fija
                if (t.GetComponent<Guardianes.Ambiente.Vicuna>() != null || t.GetComponent<Guardianes.Ambiente.Vizcacha>() != null ||
                    t.GetComponent<Guardianes.Ambiente.Condor>() != null || t.GetComponent<Guardianes.Recorrido.DialogoGuia>() != null ||
                    t.GetComponent<Guardianes.Mecanicas.Residuo>() != null || t.GetComponent<Guardianes.Ambiente.FaunaRebano>() != null ||
                    t.GetComponent<Guardianes.Ambiente.FaunaPasajera>() != null) return true;
            }
            return false;
        }
    }
}
