using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Guardado automático durante toda la partida. Al empezar cada zona se guarda cómo llegó el Guardián y,
    /// mientras juega, <see cref="AutoGuardado"/> guarda cada pocos segundos y tras cada avance (lugar descubierto,
    /// depósito, sector, misión, hallazgo): posición, lugares, residuos que ya no están, mochila, guía, misión,
    /// sectores y hallazgos, además del índice, el tiempo, el Reto ODS, las especies y la bitácora.
    /// CONTINUAR en el menú vuelve exactamente a ese punto. Las partidas guardadas con la versión anterior
    /// (solo al inicio de zona) se siguen cargando igual. Se borra al terminar el juego o con una partida nueva.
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

            // desde la versión 2: guardado dentro de la zona (los campos faltan en partidas antiguas)
            public int version;
            public bool enZona;
            public float px, py, pz, yaw;
            public List<string> hitos = new List<string>();
            public List<string> residuosFuera = new List<string>();
            public List<string> carga = new List<string>();
            public bool guiaHablo, deshielo;
            public string mision;
            public List<string> sectores = new List<string>();
            public List<string> hallazgos = new List<string>();
            public int rango;
            public List<string> secundarias = new List<string>();
        }

        /// <summary>Partida que se está restaurando (la aplica AutoGuardado al cargar su escena).</summary>
        public static Datos Pendiente { get; private set; }
        public static void LimpiarPendiente() => Pendiente = null;

        static bool sucio;
        /// <summary>Pide guardar en cuanto se pueda (lo llaman los sistemas tras un avance).</summary>
        public static void Marcar() => sucio = true;
        public static bool Sucio { get => sucio; set => sucio = value; }

        /// <summary>Guarda ya el estado completo de la zona actual.</summary>
        public static void GuardarAhora()
        {
            sucio = false;
            string escena = SceneManager.GetActiveScene().name;
            if (!escena.StartsWith("Zona")) return;
            if (Pendiente != null && Pendiente.escena == escena) return;   // aún se está restaurando
            if (GameObject.Find("UI_Final") != null) return;
            var ind = Guardianes.Mecanicas.IndiceSalud.Instancia;
            ContinuidadPartida.Totales(out int rec, out int bien, out int mal);
            var d = new Datos
            {
                escena = escena,
                indice = ind != null ? ind.Valor : 40f,
                recogidos = rec, bien = bien, mal = mal,
                zonasCompletas = ContinuidadPartida.ZonasCompletas,
                tiempo = ContinuidadPartida.InicioPartida >= 0f ? Time.time - ContinuidadPartida.InicioPartida : 0f,
                experto = Guardianes.UI.Dificultad.Experto,
                fecha = DateTime.Now.ToString("dd/MM HH:mm"),
                bitacora = Guardianes.UI.Bitacora.Exportar(),
                version = 2, enZona = true,
            };
            Guardianes.UI.RetoODS.Exportar(d.retoCompletados, out d.retoAciertos, out d.retoRespondidas);
            GuiaEspecies.Exportar(d.especies);
            AutoGuardado.Llenar(d);
            PlayerPrefs.SetString(Clave, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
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

        /// <summary>Texto corto para el botón del menú: "Zona 2 · Laderas · Puntaje de conservación 52".</summary>
        public static string Resumen()
        {
            var d = Leer();
            if (d == null) return "";
            return NombreZona(d.escena) + "  ·  Puntaje de conservación " + d.indice.ToString("0");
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
            if (Pendiente != null && Pendiente.escena == escena) return;   // se está restaurando una partida a mitad de zona
            if (!escena.StartsWith("Zona")) return;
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
            Guardianes.Integracion.Exploracion.Importar(d.hallazgos);
            Guardianes.UI.Rangos.Importar(d.rango);
            Guardianes.Integracion.MisionesSecundarias.Importar(d.secundarias);
            Pendiente = d.enZona ? d : null;
            Guardianes.UI.PantallaCarga.Cargar(d.escena);
            return true;
        }

        public static void Borrar()
        {
            Pendiente = null; Guardianes.Integracion.Exploracion.Reiniciar(); Guardianes.UI.Rangos.Importar(0); Guardianes.Integracion.MisionesSecundarias.Reiniciar();
            PlayerPrefs.DeleteKey(Clave);
            PlayerPrefs.Save();
        }
    }
}
