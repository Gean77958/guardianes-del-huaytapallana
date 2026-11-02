using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Guardianes.Jugador
{
    /// <summary>
    /// Con mando conectado, cuando hay una pantalla con botones (menú, pausa, ajustes, reto ODS, final)
    /// y nada está seleccionado, selecciona el primer botón visible: así se navega con cruceta/stick y A.
    /// En pleno juego (cursor bloqueado) no selecciona nada, para que A solo sirva para saltar.
    /// </summary>
    public class SeleccionMando : MonoBehaviour
    {
        float proxima;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if (FindFirstObjectByType<SeleccionMando>() != null) return;
            var go = new GameObject("SeleccionMando");
            DontDestroyOnLoad(go);
            go.AddComponent<SeleccionMando>();
        }

        void Update()
        {
            if (!Mando.Conectado || Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 0.25f;
            var es = EventSystem.current;
            if (es == null) return;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                if (es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);
                return;
            }
            var sel = es.currentSelectedGameObject;
            if (sel != null && sel.activeInHierarchy) return;

            Button mejor = null; float alto = float.MinValue;
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (!b.isActiveAndEnabled || !b.interactable) continue;
                var cg = b.GetComponentInParent<CanvasGroup>();
                if (cg != null && (cg.alpha < 0.5f || !cg.interactable)) continue;
                var c = b.GetComponentInParent<Canvas>();
                float orden = (c != null ? c.sortingOrder * 10000f : 0f) + b.transform.position.y; // canvas de encima y botón más arriba
                if (orden > alto) { alto = orden; mejor = b; }
            }
            if (mejor != null) es.SetSelectedGameObject(mejor.gameObject);
        }
    }
}
