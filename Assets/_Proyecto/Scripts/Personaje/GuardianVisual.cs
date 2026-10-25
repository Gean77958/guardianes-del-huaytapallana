using System.Collections.Generic;
using UnityEngine;
using Guardianes.Jugador;

namespace Guardianes.Personaje
{
    /// <summary>
    /// Modelo visual del Guardián (solo apariencia). Vive fuera de "=== RECORRIDO (generado) ===" y
    /// copia cada frame la posición y rotación de <see cref="GuardianJugador.cuerpo"/> (incluye el
    /// balanceo del paso). No tiene colliders ni toca CharacterController, cámara ni movimiento.
    /// Lo genera el menú "Guardianes/Personaje/★ Mejorar modelo del Guardián".
    /// </summary>
    public class GuardianVisual : MonoBehaviour
    {
        public GuardianJugador guardian;
        [Tooltip("Oculta en Play los renderizadores del modelo original que sigan encendidos (p. ej. si se rearmó el recorrido).")]
        public bool ocultarOriginal = true;

        readonly List<Renderer> ocultados = new List<Renderer>();

        void OnEnable()
        {
            if (guardian == null) guardian = FindFirstObjectByType<GuardianJugador>();
            if (guardian == null) { Debug.LogWarning("[GuardianVisual] No se encontró GuardianJugador.", this); return; }
            if (ocultarOriginal)
                foreach (var r in Origen().GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) { r.enabled = false; ocultados.Add(r); }
            Seguir();
        }

        void OnDisable()
        {
            // devuelve solo lo que este componente ocultó en tiempo de ejecución
            foreach (var r in ocultados) if (r != null) r.enabled = true;
            ocultados.Clear();
        }

        void LateUpdate() => Seguir();

        Transform Origen() => guardian.cuerpo != null ? guardian.cuerpo : guardian.transform;

        void Seguir()
        {
            if (guardian == null) return;
            var o = Origen();
            transform.SetPositionAndRotation(o.position, o.rotation);
        }
    }
}
