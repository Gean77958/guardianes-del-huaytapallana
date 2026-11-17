using System;
using UnityEngine;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Índice de salud del Huaytapallana (0–100). Las buenas acciones lo suben y las malas lo bajan.
    /// Singleton simple: cualquier zona lo usa con
    /// <c>IndiceSalud.Instancia?.Sumar(3f, "motivo")</c> o <c>Restar(2f, "motivo")</c>.
    /// </summary>
    public class IndiceSalud : MonoBehaviour
    {
        public const float Minimo = 0f, Maximo = 100f;

        public static IndiceSalud Instancia { get; private set; }

        [Tooltip("Valor con el que empieza la partida.")]
        [Range(Minimo, Maximo)] public float inicial = 40f;

        /// <summary>Valor actual, entre 0 y 100.</summary>
        public float Valor { get; private set; }
        /// <summary>Valor entre 0 y 1 (para barras, colores y efectos).</summary>
        public float Normalizado => Valor / Maximo;
        /// <summary>Texto del último cambio (para el HUD).</summary>
        public string UltimoMotivo { get; private set; } = "";
        /// <summary>Cantidad pedida en el último cambio, con signo (+3, −2…).</summary>
        public float UltimoCambio { get; private set; }

        /// <summary>Se dispara cuando el valor cambia. Recibe el valor nuevo (0–100).</summary>
        public event Action<float> OnIndiceCambio;
        /// <summary>Se dispara en cada Sumar/Restar, aunque el valor esté en el tope. Recibe (cambio con signo, motivo).</summary>
        public event Action<float, string> OnMotivo;

        void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Debug.LogWarning("[IndiceSalud] Ya hay un índice en la escena; se ignora el de '" + name + "'.");
                enabled = false;
                return;
            }
            Instancia = this;
            Valor = Mathf.Clamp(inicial, Minimo, Maximo);
        }

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        [Tooltip("Ganancia decreciente: cada subida vale base × (100 − índice) / 60. Con 40 vale entera, con 70 la mitad y " +
                 "con 90 un sexto; las bajadas no cambian. Desactivado por defecto: hoy solo lo usa Carlos_ArtTest " +
                 "(ContinuidadPartida usa Sumar para llevar el índice entre zonas y necesitaría un ajuste antes de activarlo allí).")]
        public bool gananciaDecreciente = false;

        /// <summary>Divisor de la ganancia decreciente: con el índice en 40 la ganancia es la base.</summary>
        public const float BaseDecreciente = 60f;

        /// <summary>Lo que sumaría de verdad una ganancia <paramref name="base0"/> con el índice en <paramref name="valor"/>.</summary>
        public static float GananciaReal(float base0, float valor) => Mathf.Abs(base0) * Mathf.Max(0f, Maximo - valor) / BaseDecreciente;

        /// <summary>
        /// Sube el índice. Se usa el valor absoluto de <paramref name="cantidad"/>. Con <see cref="gananciaDecreciente"/>
        /// se aplica <see cref="GananciaReal"/> sin redondear (las ganancias pequeñas se conservan).
        /// </summary>
        public void Sumar(float cantidad, string motivo) =>
            Cambiar(gananciaDecreciente ? GananciaReal(cantidad, Valor) : Mathf.Abs(cantidad), motivo);

        /// <summary>Baja el índice. Se usa el valor absoluto de <paramref name="cantidad"/>.</summary>
        public void Restar(float cantidad, string motivo) => Cambiar(-Mathf.Abs(cantidad), motivo);

        void Cambiar(float cambio, string motivo)
        {
            float antes = Valor;
            Valor = Mathf.Clamp(Valor + cambio, Minimo, Maximo);
            UltimoCambio = cambio;
            UltimoMotivo = motivo ?? "";
            OnMotivo?.Invoke(cambio, UltimoMotivo);
            if (!Mathf.Approximately(antes, Valor)) OnIndiceCambio?.Invoke(Valor);
        }
    }
}
