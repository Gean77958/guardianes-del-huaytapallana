using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Guardianes.Audio
{
    /// <summary>
    /// Sonido y pequeña animación de los botones (pasar el mouse = crece un poco y suena; clic = suena).
    /// GestorAudio lo agrega solo a todos los botones de la escena; no hace falta ponerlo a mano.
    /// Usa tiempo sin escala para funcionar también en la pausa.
    /// </summary>
    public class SonidoBoton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        Vector3 escala0; float meta = 1f; Button boton;

        void Awake() { escala0 = transform.localScale; boton = GetComponent<Button>(); }

        void OnDisable() { meta = 1f; transform.localScale = escala0; }

        public void OnPointerEnter(PointerEventData e)
        {
            if (boton != null && !boton.interactable) return;
            meta = 1.06f;
            GestorAudio.Sfx("ui_hover", 0.5f, 0.02f);
        }

        public void OnPointerExit(PointerEventData e) { meta = 1f; }

        public void OnPointerClick(PointerEventData e)
        {
            if (boton != null && !boton.interactable) return;
            GestorAudio.Sfx("ui_click", 0.8f, 0.02f);
        }

        void Update()
        {
            var objetivo = escala0 * meta;
            transform.localScale = Vector3.Lerp(transform.localScale, objetivo, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
        }
    }
}
