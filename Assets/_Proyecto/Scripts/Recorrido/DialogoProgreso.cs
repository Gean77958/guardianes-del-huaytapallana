using System.Collections.Generic;
using UnityEngine;
using Guardianes.Mecanicas;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Lo que dice un guía cuando el Guardián vuelve a hablarle (T / X): cambia según cómo va la partida
    /// (lugares que faltan, la misión del deshielo, la basura del camino, el índice del apu, los sectores y el
    /// Reto ODS) y cierra con un dato distinto cada vez. Los datos son los mismos que el juego ya cita con fuente.
    /// </summary>
    public static class DialogoProgreso
    {
        static readonly Dictionary<string, int> turno = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => turno.Clear();

        static readonly string[] SaludoMateo = { "¡Otra vez por aquí, Guardián! Mis alpacas ya te reconocen.", "¿Ya te acostumbraste al aire de la puna? Camina sin apuro.", "Dime, ¿qué tal va el recorrido?" };
        static readonly string[] SaludoRosa = { "¿Cómo va la subida? Aquí el valle cambia cada año.", "Hola de nuevo. Te estaba viendo desde la morrena.", "¿Necesitas una pista, Guardián?" };
        static readonly string[] SaludoAna = { "Aquí arriba cada paso cuenta: mira bien dónde pisas.", "Mis instrumentos siguen midiendo. ¿Y tú, qué encontraste?", "Qué bueno verte entero. El hielo no perdona." };

        static readonly string[] DatosMateo = {
            "De las lagunas del apu nace el río Shullcas, que lleva agua a las casas de Huancayo.",
            "Desde 2011 esto es Área de Conservación Regional: 22 406 hectáreas para cuidar el agua.",
            "Entre 1976 y 2006 el glaciar pasó de 35,6 km² a 14,5 km². Yo lo vi achicarse desde aquí.",
            "El ichu sujeta el suelo de la puna; sin él, la lluvia se lleva la tierra." };
        static readonly string[] DatosRosa = {
            "Entre la línea del hielo de 1976 y la de 2006 hay 548 metros: eso retrocedió el frente en 30 años.",
            "En 1990 un aluvión bajó por el Shullcas. Por eso vigilamos el dique de la laguna.",
            "El hollín de la quema de pastizales y del humo de los carros se pega al hielo y lo derrite más rápido.",
            "El Perú tiene 8 466 lagunas de origen glaciar, y aparecen más a medida que el hielo se retira." };
        static readonly string[] DatosAna = {
            "La cumbre del Huaytapallana mide unos 5 557 metros sobre el nivel del mar.",
            "Según el INAIGEM y el gobierno regional, el nevado perdió cerca del 70 % de su masa glaciar.",
            "En 2025 se cerró el acceso al nevado por el riesgo de aludes sobre la laguna Lasuntay.",
            "Tras las fiestas de 2024 se sacaron más de 80 toneladas de basura del apu." };

        public static string[] Lineas(DialogoGuia g)
        {
            var l = new List<string>();
            string n = g.nombre ?? "";
            bool mateo = n.Contains("Mateo"), rosa = n.Contains("Rosa"), ana = n.Contains("Ana");
            int k = Siguiente(n);
            l.Add(Elegir(mateo ? SaludoMateo : rosa ? SaludoRosa : SaludoAna, k));

            var hud = RecorridoHUD.Instancia;
            int faltan = hud != null ? Mathf.Max(0, hud.Total - hud.Vistos) : 0;
            var rec = RecolectorResiduos.Instancia;
            int carga = rec != null ? rec.Carga.Count : 0;
            int quedan = Residuo.Activos.Count;
            var mision = MisionDeshielo.Instancia;
            string zona = Guardianes.UI.RetoODS.ZonaActual();
            bool reto = Guardianes.UI.RetoODS.Completado(zona);

            if (carga > 0)
                l.Add("Llevas " + carga + (carga == 1 ? " residuo" : " residuos") + " en la mochila. Cada uno va al contenedor de su color: si aciertas, el apu lo agradece.");
            if (faltan > 0)
                l.Add(faltan == 1 ? "Te falta un solo lugar por descubrir. Sigue la flecha de arriba a la izquierda." :
                                    "Aún te faltan " + faltan + " lugares por descubrir. Sigue la flecha de arriba a la izquierda o abre el mapa con M.");
            else if (mision != null && mision.EtapaActual != MisionDeshielo.Etapa.Completa)
                l.Add(mision.EtapaActual == MisionDeshielo.Etapa.Conclusion
                    ? "Ya tienes todas las pruebas. Ven a la orilla de la laguna y cuéntame qué descubriste."
                    : "La investigación va " + mision.Hallazgos + " de " + mision.TotalHallazgos + ". " + (string.IsNullOrEmpty(mision.Objetivo) ? "" : mision.Objetivo + "."));
            else if (quedan > 0)
                l.Add("Ya conoces todos los lugares, pero quedan " + quedan + " residuos en el camino. Si los recoges, el apu llega más sano al final.");
            else if (!reto)
                l.Add("Hiciste todo lo que había que hacer aquí. Al llegar al portal te espera el Reto ODS.");
            else
                l.Add("Esta zona quedó como debe. Sigue subiendo, Guardián.");

            var sz = SectoresZona.Instancia;
            if (sz != null && sz.Actual != null && !sz.Actual.completo && Random.value < 0.6f)
                l.Add("En el sector " + sz.Actual.nombre + " todavía hay trabajo: lugares " + sz.Actual.HitosVistos + " de " + sz.Actual.HitosTotal +
                      ", residuos bien clasificados " + sz.Actual.ResiduosBien + " de " + sz.Actual.ResiduosTotal + ".");

            var ind = IndiceSalud.Instancia;
            if (ind != null)
            {
                if (ind.Valor >= 75f) l.Add("Se nota: tu Puntaje de conservación está en " + ind.Valor.ToString("0") + ". Así da gusto subir.");
                else if (ind.Valor < 35f) l.Add("Ojo: tu Puntaje de conservación bajó a " + ind.Valor.ToString("0") + ". Cada residuo bien separado suma.");
            }

            l.Add(Elegir(mateo ? DatosMateo : rosa ? DatosRosa : DatosAna, k));
            return l.ToArray();
        }

        static int Siguiente(string n)
        {
            turno.TryGetValue(n, out int k);
            turno[n] = k + 1;
            return k;
        }

        static string Elegir(string[] a, int k) => a[k % a.Length];
    }
}
