using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Salida al final del sendero. Si el Guardián ya descubrió todos los hitos, pasa a la siguiente
    /// zona; si no, le avisa cuántos le faltan. Por defecto carga la escena siguiente del Build Settings.
    /// (Cuando Carlos tenga el sistema de misiones, puede reemplazar la condición en PuedePasar()).
    /// </summary>
    public class SalidaZona : MonoBehaviour
    {
        [Tooltip("Nombre de la escena a cargar. Vacío = siguiente escena en Build Settings.")]
        public string siguienteEscena = "";
        public float radio = 6f;
        public bool exigirTodosLosHitos = true;
        [TextArea] public string mensajeAlPasar = "Sigues subiendo…";
        public Transform anillo;

        float proximoAviso, cargarEn = -1f;

        bool PuedePasar(out int faltan)
        {
            faltan = 0;
            if (!exigirTodosLosHitos) return true;
            var hud = RecorridoHUD.Instancia;
            if (hud != null && hud.Total > 0) { faltan = Mathf.Max(0, hud.Total - hud.Vistos); return faltan == 0; }
            foreach (var p in FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) if (!p.descubierto) faltan++;
            return faltan == 0;
        }

        void Update()
        {
            if (anillo != null)
            {
                anillo.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
                bool listo = PuedePasar(out _);
                anillo.localScale = Vector3.Lerp(anillo.localScale, Vector3.one * (listo ? 1f + Mathf.Sin(Time.time * 3f) * 0.06f : 0.6f), Time.deltaTime * 4f);
            }

            if (cargarEn > 0f)
            {
                if (Time.time >= cargarEn) { cargarEn = -1f; Cargar(); }
                return;
            }

            var j = RecorridoHUD.Jugador;
            if (j == null || (j.position - transform.position).sqrMagnitude > radio * radio) return;

            var hud = RecorridoHUD.Instancia;
            if (PuedePasar(out int faltan))
            {
                // antes de subir: Reto ODS de la zona (una sola vez por partida)
                string z = Guardianes.UI.RetoODS.ZonaActual();
                if (!Guardianes.UI.RetoODS.Completado(z))
                {
                    if (!Guardianes.UI.RetoODS.Activo) Guardianes.UI.RetoODS.Iniciar(z);
                    return;
                }
                if (hud != null) { hud.MostrarAviso(mensajeAlPasar, 3f); hud.FundirANegro(); }
                ContinuidadPartida.ZonasCompletas++;
                cargarEn = Time.time + 2.2f;
            }
            else if (Time.time > proximoAviso)
            {
                proximoAviso = Time.time + 6f;
                if (hud != null) hud.MostrarAviso("Aún te faltan " + faltan + (faltan == 1 ? " lugar" : " lugares") + " por descubrir antes de seguir.", 4f);
            }
        }

        void Cargar()
        {
            if (!string.IsNullOrEmpty(siguienteEscena) && Application.CanStreamedLevelBeLoaded(siguienteEscena))
            {
                Guardianes.UI.PantallaCarga.Cargar(siguienteEscena);
                return;
            }
            int sig = SceneManager.GetActiveScene().buildIndex + 1;
            if (sig > 0 && sig < SceneManager.sceneCountInBuildSettings) Guardianes.UI.PantallaCarga.Cargar(sig);
            else Debug.Log("[SalidaZona] No hay siguiente escena en Build Settings.");
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.9f, 1f);
            Gizmos.DrawWireSphere(transform.position, radio);
        }
    }
}
