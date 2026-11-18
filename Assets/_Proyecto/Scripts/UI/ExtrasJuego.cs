using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// <summary>
    /// Agrega a cada zona jugable (las que tienen RecorridoHUD) el minimapa, la bitácora de datos,
    /// los puntos flotantes del índice y aplica la dificultad elegida en Ajustes.
    /// Se ejecuta solo al cargar la escena: no hay que tocar las escenas.
    /// </summary>
    public static class ExtrasJuego
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar;
            SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene escena, LoadSceneMode modo)
        {
            if (escena.name.StartsWith("Menu")) { Bitacora.Reiniciar(); RetoODS.Reiniciar(); }
            if (Object.FindFirstObjectByType<RecorridoHUD>() == null) return;
            if (GameObject.Find("=== EXTRAS (runtime) ===") != null) return;
            var go = new GameObject("=== EXTRAS (runtime) ===");
            go.AddComponent<MiniMapa>();
            go.AddComponent<Bitacora>();
            go.AddComponent<PopupIndice>();
            go.AddComponent<ObjetivosZona>();
            AplicarDificultad();
        }

        /// <summary>Modo Experto: menos aliento, más castigo por errores, menos carga y hitos que hay que pisar de cerca.</summary>
        static void AplicarDificultad()
        {
            if (!Dificultad.Experto) return;
            foreach (var g in Object.FindObjectsByType<GuardianJugador>(FindObjectsSortMode.None))
            { g.gastoCorrer *= 1.6f; g.recuperacion *= 0.7f; }
            foreach (var r in Object.FindObjectsByType<RecolectorResiduos>(FindObjectsSortMode.None))
            { r.puntosIncorrecto *= 2f; r.capacidad = Mathf.Max(1, r.capacidad - 1); }
            foreach (var p in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None))
                p.radio *= 0.6f;
        }
    }

    /// <summary>Dificultad guardada en PlayerPrefs ("dificultad": 0 normal, 1 experto).</summary>
    public static class Dificultad
    {
        public static bool Experto
        {
            get => PlayerPrefs.GetInt("dificultad", 0) == 1;
            set { PlayerPrefs.SetInt("dificultad", value ? 1 : 0); PlayerPrefs.Save(); }
        }
        public static string Nombre => Experto ? "EXPERTO" : "NORMAL";
    }
}
