using System.Collections.Generic;
using UnityEngine;

namespace Guardianes.Mecanicas
{
    /// <summary>Contenedor de una categoría. El <see cref="RecolectorResiduos"/> deposita aquí con Interact.</summary>
    public class Contenedor : MonoBehaviour
    {
        public static readonly List<Contenedor> Todos = new List<Contenedor>();

        public CategoriaResiduo categoria;

        [Tooltip("Si está desactivado, el contenedor se ve pero no recibe residuos (acopio bloqueado). " +
                 "Lo controla su EstacionAcopio; los contenedores sueltos siempre están activos.")]
        public bool activo = true;

        EstacionAcopio estacion; bool buscada;
        /// <summary>Estación de acopio a la que pertenece (null para los contenedores del inicio).</summary>
        public EstacionAcopio Estacion
        {
            get { if (!buscada) { estacion = GetComponentInParent<EstacionAcopio>(true); buscada = true; } return estacion; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => Todos.Clear();

        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() => Todos.Remove(this);
    }
}
