using System.Collections.Generic;
using UnityEngine;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Residuo tirado en el mapa. El <see cref="RecolectorResiduos"/> lo recoge al pulsar Interact cerca.
    /// Si está cerca de la laguna, mientras siga tirado resta <see cref="penalizacion"/> al índice
    /// cada <see cref="intervalo"/> segundos (una sola penalización activa por residuo).
    /// </summary>
    public class Residuo : MonoBehaviour
    {
        /// <summary>Residuos que siguen tirados en la escena.</summary>
        public static readonly List<Residuo> Activos = new List<Residuo>();

        public TipoResiduo tipo;
        [Tooltip("Marcado por el menú si quedó cerca de la laguna o del bofedal.")]
        public bool cercaLaguna;
        public float intervalo = 30f;
        public float penalizacion = 0.5f;

        float proxima;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => Activos.Clear();

        void OnEnable()
        {
            if (!Activos.Contains(this)) Activos.Add(this);
            // pequeño desfase para que varios residuos no avisen en el mismo instante
            proxima = Time.time + intervalo + Random.Range(0f, 4f);
        }

        void OnDisable() => Activos.Remove(this);

        void Update()
        {
            if (!cercaLaguna || Time.time < proxima) return;
            proxima = Time.time + intervalo;
            var indice = IndiceSalud.Instancia;
            if (indice != null)
                indice.Restar(penalizacion, (tipo != null ? tipo.nombre : "Un residuo") + " sigue tirado junto a la laguna");
        }

        /// <summary>Lo saca del mapa (deja de penalizar).</summary>
        public void Recoger() => gameObject.SetActive(false);
    }
}
