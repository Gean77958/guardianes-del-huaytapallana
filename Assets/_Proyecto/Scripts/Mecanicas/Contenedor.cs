using System.Collections.Generic;
using UnityEngine;

namespace Guardianes.Mecanicas
{
    /// <summary>Contenedor de una categoría. El <see cref="RecolectorResiduos"/> deposita aquí con Interact.</summary>
    public class Contenedor : MonoBehaviour
    {
        public static readonly List<Contenedor> Todos = new List<Contenedor>();

        public CategoriaResiduo categoria;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => Todos.Clear();

        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() => Todos.Remove(this);
    }
}
