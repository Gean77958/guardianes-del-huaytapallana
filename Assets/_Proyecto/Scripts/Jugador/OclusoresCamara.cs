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

        static readonly string[] Excluir = {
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
            var filtros = FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            int n = 0, hechos = 0;
            foreach (var mf in filtros)
            {
                if (++n % 300 == 0) yield return null;
                if (mf == null || mf.sharedMesh == null) continue;
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled || !mf.gameObject.activeInHierarchy) continue;
                var ls = mf.transform.lossyScale;
                if (ls.x <= 0f || ls.y <= 0f || ls.z <= 0f) continue;   // las cajas no admiten escala negativa
                if (mf.GetComponent<Collider>() != null) continue;
                var b = r.bounds;
                float mayor = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (mayor < 1.1f || mayor > 45f || b.size.y < 0.7f) continue;
                if (r.sharedMaterial != null && r.sharedMaterial.renderQueue >= 2500) continue;   // transparentes: agua, nieve, vidrio
                if (Excluido(mf.transform)) continue;
                var go = new GameObject("OclusorCamara");
                go.layer = Capa;
                go.transform.SetParent(mf.transform, false);
                var bc = go.AddComponent<BoxCollider>();
                var lb = mf.sharedMesh.bounds;
                bc.center = lb.center; bc.size = lb.size * 0.92f;
                hechos++;
            }
            Debug.Log("[OclusoresCamara] " + hechos + " objetos sólidos para la cámara en " + SceneManager.GetActiveScene().name + ".");
        }

        static bool Excluido(Transform t)
        {
            for (int i = 0; t != null && i < 4; i++, t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                foreach (var e in Excluir) if (n.Contains(e)) return true;
                if (t.GetComponent<GuardianJugador>() != null || t.GetComponent<Canvas>() != null) return true;
            }
            return false;
        }
    }
}
