using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Guardado automático por zona. Al empezar la Zona 2 o la Zona 3 se guarda cómo llegó el Guardián
    /// (índice de salud, residuos, tiempo, Reto ODS, especies y bitácora). Desde el menú, CONTINUAR
    /// vuelve al inicio de esa zona con todo lo anterior. Se borra al terminar el juego o al empezar
    /// una partida nueva. Se guarda en PlayerPrefs ("partida_guardada"), sin tocar las escenas.
    /// </summary>
    public static class PartidaGuardada
    {
        const string Clave = "partida_guardada";

        [Serializable]
        public class Datos
        {
            public string escena;
            public float indice;
            public int recogidos, bien, mal, zonasCompletas;
            public float tiempo;
            public bool experto;
            public string fecha;
            public List<string> retoCompletados = new List<string>();
            public int retoAciertos, retoRespondidas;
            public List<string> especies = new List<string>();
            public string bitacora;
        }

        /// <summary>Hay una partida a medias que se puede continuar (Zona 2 o Zona 3).</summary>
        public static bool Hay
        {
            get
            {
                var d = Leer();
                return d != null && !string.IsNullOrEmpty(d.escena) && Application.CanStreamedLevelBeLoaded(d.escena);
            }
        }

        public static Datos Leer()
        {
            string json = PlayerPrefs.GetString(Clave, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Datos>(json); }
            catch (Exception) { return null; }
        }

        /// <summary>Texto corto para el botón del menú: "Zona 2 · Laderas · índice 52".</summary>
        public static string Resumen()
        {
            var d = Leer();
            if (d == null) return "";
            return NombreZona(d.escena) + "  ·  índice " + d.indice.ToString("0");
        }

        public static string NombreZona(string escena)
        {
            if (string.IsNullOrEmpty(escena)) return "";
            if (escena.StartsWith("Zona2")) return "Zona 2 · Laderas";
            if (escena.StartsWith("Zona3")) return "Zona 3 · Glaciar";
            return "Zona 1 · Puna";
        }

        /// <summary>Lo llama ContinuidadPartida cuando ya ajustó el índice al empezar la zona.</summary>
        public static void GuardarInicioDeZona(float indice)
        {
            string escena = SceneManager.GetActiveScene().name;
            if (!escena.StartsWith("Zona2") && !escena.StartsWith("Zona3")) return;   // la Zona 1 es el inicio de la partida
            var d = new Datos
            {
                escena = escena,
                indice = indice,
                recogidos = ContinuidadPartida.Recogidos,
                bien = ContinuidadPartida.Bien,
                mal = ContinuidadPartida.Mal,
                zonasCompletas = ContinuidadPartida.ZonasCompletas,
                tiempo = ContinuidadPartida.InicioPartida >= 0f ? Time.time - ContinuidadPartida.InicioPartida : 0f,
                experto = Guardianes.UI.Dificultad.Experto,
                fecha = DateTime.Now.ToString("dd/MM HH:mm"),
                bitacora = Guardianes.UI.Bitacora.Exportar(),
            };
            Guardianes.UI.RetoODS.Exportar(d.retoCompletados, out d.retoAciertos, out d.retoRespondidas);
            GuiaEspecies.Exportar(d.especies);
            PlayerPrefs.SetString(Clave, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }

        /// <summary>Restaura el estado y carga la zona guardada (botón CONTINUAR del menú).</summary>
        public static bool Continuar()
        {
            var d = Leer();
            if (d == null || !Application.CanStreamedLevelBeLoaded(d.escena)) return false;
            ContinuidadPartida.Reiniciar();
            ContinuidadPartida.Restaurar(d.indice, d.recogidos, d.bien, d.mal, d.zonasCompletas, d.tiempo);
            Guardianes.UI.Bitacora.Importar(d.bitacora);
            Guardianes.UI.RetoODS.Importar(d.retoCompletados, d.retoAciertos, d.retoRespondidas);
            GuiaEspecies.Importar(d.especies);
            Guardianes.UI.Dificultad.Experto = d.experto;
            Guardianes.UI.PantallaCarga.Cargar(d.escena);
            return true;
        }

        public static void Borrar()
        {
            PlayerPrefs.DeleteKey(Clave);
            PlayerPrefs.Save();
        }
    }
}
