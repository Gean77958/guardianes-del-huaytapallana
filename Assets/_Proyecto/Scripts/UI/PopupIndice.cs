using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Guardianes.Mecanicas;

namespace Guardianes.UI
{
    /// <summary>
    /// Números flotantes bajo la barra de salud cada vez que el índice cambia (+3 verde, −2 rojo)
    /// y un pequeño pulso de la pantalla en el color del cambio. Escucha IndiceSalud.OnMotivo.
    /// </summary>
    public class PopupIndice : MonoBehaviour
    {
        struct Pop { public RectTransform r; public Text t; public float t0; }
        readonly List<Pop> pops = new List<Pop>();
        IndiceSalud indice; Transform raiz; Image destello; float alfaDestello;

        void Start()
        {
            var cv = new GameObject("UI_PopupIndice", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 35;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            raiz = cv.transform;
            var d = new GameObject("Destello", typeof(RectTransform), typeof(Image)); var rd = (RectTransform)d.transform; rd.SetParent(raiz, false);
            rd.anchorMin = Vector2.zero; rd.anchorMax = Vector2.one; rd.offsetMin = rd.offsetMax = Vector2.zero;
            destello = d.GetComponent<Image>(); destello.raycastTarget = false; destello.color = Color.clear;
        }

        void OnDestroy() { if (indice != null) indice.OnMotivo -= AlCambiar; }

        void Update()
        {
            if (indice != IndiceSalud.Instancia)
            {
                if (indice != null) indice.OnMotivo -= AlCambiar;
                indice = IndiceSalud.Instancia;
                if (indice != null) indice.OnMotivo += AlCambiar;
            }
            float dt = Time.unscaledDeltaTime;
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                float u = (Time.unscaledTime - p.t0) / 1.4f;
                if (u >= 1f) { Destroy(p.r.gameObject); pops.RemoveAt(i); continue; }
                float e = 1f - Mathf.Pow(1f - u, 3f);
                p.r.anchoredPosition = new Vector2(p.r.anchoredPosition.x, -150f + 70f * e);
                p.r.localScale = Vector3.one * (u < 0.15f ? Mathf.Lerp(0.6f, 1.15f, u / 0.15f) : Mathf.Lerp(1.15f, 1f, (u - 0.15f) * 3f));
                var col = p.t.color; col.a = u < 0.7f ? 1f : 1f - (u - 0.7f) / 0.3f; p.t.color = col;
            }
            if (destello != null)
            {
                alfaDestello = Mathf.MoveTowards(alfaDestello, 0f, dt * 0.6f);
                var c = destello.color; c.a = alfaDestello; destello.color = c;
            }
        }

        void AlCambiar(float cambio, string motivo)
        {
            if (raiz == null || Mathf.Approximately(cambio, 0f)) return;
            bool sube = cambio > 0f;
            var go = new GameObject("Pop", typeof(RectTransform), typeof(Text));
            var r = (RectTransform)go.transform; r.SetParent(raiz, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(Random.Range(-120f, 120f), -150f); r.sizeDelta = new Vector2(300, 60);
            var t = go.GetComponent<Text>();
            t.font = GestorFuente.Fuente(true); t.fontSize = 44; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.text = (sube ? "+" : "−") + Mathf.Abs(cambio).ToString("0.#");
            t.color = sube ? new Color(0.45f, 0.95f, 0.5f) : new Color(1f, 0.42f, 0.35f);
            var sh = go.AddComponent<Outline>(); sh.effectColor = new Color(0, 0, 0, 0.7f); sh.effectDistance = new Vector2(2, -2);
            pops.Add(new Pop { r = r, t = t, t0 = Time.unscaledTime });
            destello.color = sube ? new Color(0.3f, 1f, 0.4f, 0f) : new Color(1f, 0.2f, 0.15f, 0f);
            alfaDestello = sube ? 0.08f : 0.16f;
        }
    }
}
