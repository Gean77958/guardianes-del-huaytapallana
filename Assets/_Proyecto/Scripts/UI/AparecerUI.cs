using UnityEngine;

namespace Guardianes.UI
{
    /// <summary>Entrada suave de un panel (desliza y aparece). Funciona en pausa (tiempo sin escala).</summary>
    public class AparecerUI : MonoBehaviour
    {
        public Vector2 desde = new Vector2(0, -60);
        public float duracion = 0.35f;
        RectTransform r; CanvasGroup g; Vector2 destino; float t;

        void Awake()
        {
            r = (RectTransform)transform;
            g = GetComponent<CanvasGroup>(); if (g == null) g = gameObject.AddComponent<CanvasGroup>();
            destino = r.anchoredPosition;   // posición final: la que tiene al crearse
        }

        void OnEnable()
        {
            if (r == null) Awake();
            t = 0f; g.alpha = 0f;
            r.anchoredPosition = destino + desde;
        }

        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / duracion);
            float e = 1f - Mathf.Pow(1f - t, 3f);
            r.anchoredPosition = Vector2.LerpUnclamped(destino + desde, destino, e);
            g.alpha = e;
        }
    }
}
