using UnityEngine;
using Guardianes.Mecanicas;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Lleva el índice de salud y los KPIs de una zona a la siguiente sin tocar los sistemas de Mecánicas:
    /// guarda los valores cada frame y, al empezar la nueva zona, ajusta el índice al valor con el que terminó
    /// la anterior. Lo agrega RecorridoHUD automáticamente. MenuInicio llama a Reiniciar() al pulsar Jugar.
    /// </summary>
    public class ContinuidadPartida : MonoBehaviour
    {
        static bool hayIndice; static float indice;
        public static int Recogidos, Bien, Mal;          // acumulados de las zonas anteriores
        public static float InicioPartida = -1f;
        public static int ZonasCompletas;
        int zRec, zBien, zMal; bool ajustado;

        public static void Reiniciar() { hayIndice = false; Recogidos = Bien = Mal = 0; InicioPartida = -1f; ZonasCompletas = 0; }

        void Update()
        {
            if (InicioPartida < 0f) InicioPartida = Time.time;
            var ind = IndiceSalud.Instancia;
            if (ind != null)
            {
                if (!ajustado && Time.frameCount > 2)
                {
                    ajustado = true;
                    if (hayIndice)
                    {
                        float dif = indice - ind.Valor;
                        if (dif > 0.01f) ind.Sumar(dif, "Así dejaste al apu en la zona anterior");
                        else if (dif < -0.01f) ind.Restar(-dif, "Así dejaste al apu en la zona anterior");
                    }
                }
                if (ajustado) { hayIndice = true; indice = ind.Valor; }
            }
            var k = KPIsPartida.Instancia;
            if (k != null) { zRec = k.Recogidos; zBien = k.Bien; zMal = k.Mal; }
        }

        void OnDestroy() { Recogidos += zRec; Bien += zBien; Mal += zMal; }

        /// <summary>Totales de toda la partida (zonas anteriores + la actual).</summary>
        public static void Totales(out int rec, out int bien, out int mal)
        {
            var k = KPIsPartida.Instancia;
            rec = Recogidos + (k != null ? k.Recogidos : 0);
            bien = Bien + (k != null ? k.Bien : 0);
            mal = Mal + (k != null ? k.Mal : 0);
        }
    }
}
