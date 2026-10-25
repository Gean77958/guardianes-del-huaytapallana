using UnityEngine;
using UnityEngine.Audio;
using Guardianes.Ambiente;

namespace Guardianes.Audio
{
    /// <summary>
    /// Envía el viento de la Puna (<see cref="VientoPuna"/>) al grupo "Ambiente" del mezclador.
    /// Solo cambia la salida del AudioSource: el viento se genera y suena igual que antes.
    /// Lo coloca el menú "Guardianes/Pulido/★ Configurar audio ambiente" en "=== AUDIO (generado) ===".
    /// </summary>
    public class AudioAmbientePuna : MonoBehaviour
    {
        [Tooltip("Grupo Master/Ambiente de Mezcla_Puna.mixer.")]
        public AudioMixerGroup ambiente;

        // Awake: la salida queda asignada antes de que VientoPuna.Start empiece a reproducir.
        void Awake()
        {
            if (ambiente == null)
            {
                Debug.LogWarning("[AudioAmbiente] No hay grupo de mezclador asignado; el viento sale directo.", this);
                return;
            }
            var viento = FindFirstObjectByType<VientoPuna>();
            if (viento == null)
            {
                Debug.LogWarning("[AudioAmbiente] No se encontró VientoPuna en la escena.", this);
                return;
            }
            var fuente = viento.GetComponent<AudioSource>();
            if (fuente != null) fuente.outputAudioMixerGroup = ambiente;
        }
    }
}
