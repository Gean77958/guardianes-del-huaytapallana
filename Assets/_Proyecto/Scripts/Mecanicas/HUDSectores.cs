using UnityEngine;
using UnityEngine.UI;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Panel de misiones del sector donde está el Guardián (a la izquierda, a media altura: zona libre del HUD).
    /// Lo crea <see cref="SectoresZona"/>. Texto con la fuente por defecto: GestorFuente lo cambia a Inter.
    /// </summary>
    public class HUDSectores : MonoBehaviour
    {
        Text tTitulo, tLineas, tPie, tObservar;
        CanvasGroup grupo, gObservar;
        RectTransform barraObservar;
        /// <summary>Rectángulo de la indicación «Mantén E · Observar…» (para comprobar superposiciones).</summary>
        public RectTransform PanelObservar { get; private set; }
        /// <summary>Texto y progreso de la indicación de observación tal como se muestran (para las pruebas).</summary>
        public string TextoObservar => gObservar != null && gObservar.alpha > 0.5f ? tObservar.text : "";
        public float ProgresoMostrado => barraObservar != null ? barraObservar.anchorMax.x : 0f;
        /// <summary>Rectángulo del panel (para comprobar que no se superpone con el resto del HUD).</summary>
        public RectTransform Panel { get; private set; }
        float proximo;
        public string TextoActual { get; private set; } = "";

        static readonly string Verde = "#7FD67A", Gris = "#C9CDD2", Ambar = "#F2C14E";

        void Start()
        {
            var cv = new GameObject("Canvas_Sectores", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 12;
            var esc = cv.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920, 1080); esc.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel_Sector", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            panel.transform.SetParent(cv.transform, false);
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            // a media altura, a la izquierda: libre del mensaje de clasificación (abajo al centro, desde x = 460 px) y de la brújula (arriba)
            rt.anchoredPosition = new Vector2(40f, 90f); rt.sizeDelta = new Vector2(410f, 206f);
            Panel = rt;
            panel.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.72f);   // legible sobre la pampa clara
            grupo = panel.GetComponent<CanvasGroup>();

            var franja = new GameObject("Franja", typeof(RectTransform), typeof(Image));
            franja.transform.SetParent(panel.transform, false);
            var rf = (RectTransform)franja.transform;
            rf.anchorMin = new Vector2(0f, 0f); rf.anchorMax = new Vector2(0f, 1f); rf.pivot = new Vector2(0f, 0.5f);
            rf.anchoredPosition = Vector2.zero; rf.sizeDelta = new Vector2(6f, 0f);
            franja.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.2f);

            tTitulo = Texto(panel.transform, 23, FontStyle.Bold, new Vector2(22, -12), new Vector2(380, 30));
            tLineas = Texto(panel.transform, 21, FontStyle.Normal, new Vector2(22, -48), new Vector2(380, 116));
            tPie = Texto(panel.transform, 21, FontStyle.Bold, new Vector2(22, -168), new Vector2(380, 28));

            // indicación de observación (cóndor): abajo al centro, encima de la indicación del recolector (y 492–544)
            var ob = new GameObject("Panel_Observar", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            ob.transform.SetParent(cv.transform, false);
            var ro = (RectTransform)ob.transform;
            ro.anchorMin = ro.anchorMax = ro.pivot = new Vector2(0.5f, 0f);
            ro.anchoredPosition = new Vector2(0f, 566f); ro.sizeDelta = new Vector2(560f, 62f);
            ob.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.78f);
            gObservar = ob.GetComponent<CanvasGroup>(); gObservar.alpha = 0f;
            PanelObservar = ro;
            tObservar = Texto(ob.transform, 22, FontStyle.Bold, new Vector2(0, -8), new Vector2(560, 30));
            tObservar.alignment = TextAnchor.UpperCenter;
            var fondoB = new GameObject("Barra_Fondo", typeof(RectTransform), typeof(Image));
            fondoB.transform.SetParent(ob.transform, false);
            var rb = (RectTransform)fondoB.transform;
            rb.anchorMin = new Vector2(0.06f, 0f); rb.anchorMax = new Vector2(0.94f, 0f); rb.pivot = new Vector2(0.5f, 0f);
            rb.anchoredPosition = new Vector2(0f, 10f); rb.sizeDelta = new Vector2(0f, 10f);
            fondoB.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);
            var relleno = new GameObject("Barra_Progreso", typeof(RectTransform), typeof(Image));
            relleno.transform.SetParent(fondoB.transform, false);
            barraObservar = (RectTransform)relleno.transform;
            barraObservar.anchorMin = Vector2.zero; barraObservar.anchorMax = new Vector2(0f, 1f);
            barraObservar.offsetMin = barraObservar.offsetMax = Vector2.zero;
            relleno.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.2f);
        }

        static Text Texto(Transform padre, int tam, FontStyle estilo, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = pos; rt.sizeDelta = caja;
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = tam; t.fontStyle = estilo; t.color = Color.white; t.supportRichText = true;
            t.alignment = TextAnchor.UpperLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            go.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static string Linea(bool ok, string texto) =>
            "<color=" + (ok ? Verde : Gris) + ">" + (ok ? "✓ " : "○ ") + texto + "</color>";

        void Update()
        {
            if (tTitulo == null) return;
            // la indicación de observación se actualiza cada frame (barra fluida)
            var zo = SectoresZona.Instancia;
            string io = zo != null ? zo.IndicacionObservar : "";
            gObservar.alpha = string.IsNullOrEmpty(io) ? 0f : 1f;
            if (!string.IsNullOrEmpty(io)) tObservar.text = io;
            barraObservar.anchorMax = new Vector2(zo != null ? Mathf.Clamp01(zo.ProgresoObservar) : 0f, 1f);
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 0.25f;
            var z = SectoresZona.Instancia;
            var s = z != null ? z.Actual : null;
            grupo.alpha = s != null ? 1f : 0f;
            if (s == null) return;
            tTitulo.text = "<color=" + (s.completo ? Verde : Ambar) + ">SECTOR · " + s.nombre.ToUpperInvariant() + (s.completo ? "  ✓" : "") + "</color>";
            tLineas.text = Linea(s.HitosOk, "Lugares descubiertos: " + s.HitosVistos + "/" + s.HitosTotal) + "\n" +
                           Linea(s.ResiduosRecogidos >= s.ResiduosTotal, "Residuos recogidos: " + s.ResiduosRecogidos + "/" + s.ResiduosTotal) + "\n" +
                           Linea(s.ResiduosOk, "Bien clasificados: " + s.ResiduosBien + "/" + s.ResiduosTotal) + "\n" +
                           // pendiente el cóndor: pista corta («Cóndor andino (míralo en el cielo)» se salía del panel)
                           Linea(s.EspecieOk, "Observar: " + (s.especie == EspecieSector.Condor && !s.EspecieOk ? "Cóndor en el cielo" : SectoresZona.Nombre(s.especie)));
            string puntos = "";
            for (int i = 0; i < z.sectores.Length; i++) puntos += i < z.Completos ? "●" : "○";
            tPie.text = "Sectores restaurados: " + z.Completos + "/" + z.sectores.Length + "  <color=" + Verde + ">" + puntos + "</color>";
            TextoActual = tTitulo.text + "\n" + tLineas.text + "\n" + tPie.text;
        }
    }
}
