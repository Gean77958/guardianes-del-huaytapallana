using System;
using UnityEngine;
using UnityEngine.UI;
using Guardianes.Audio;

namespace Guardianes.UI
{
    /// <summary>
    /// Ventana de Ajustes armada por código (sirve en el menú y en la pausa): volumen general, música,
    /// ambiente y efectos, pantalla completa y calidad gráfica. Todo se guarda en PlayerPrefs.
    /// Uso: PanelAjustes.Abrir();
    /// </summary>
    public static class PanelAjustes
    {
        static GameObject abierto;
        static readonly Color Oro = new Color(0.95f, 0.75f, 0.2f);
        static readonly Color Fondo = new Color(0.04f, 0.05f, 0.08f, 0.97f);

        public static bool EstaAbierto => abierto != null;

        public static void Abrir(Action alCerrar = null)
        {
            if (abierto != null) return;
            var cv = new GameObject("UI_Ajustes", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 80;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            abierto = cv;

            var velo = Caja(cv.transform, "Velo", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, 0.55f));
            var p = Caja(cv.transform, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 800), Fondo);
            Caja(p, "Franja", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(760, 10), Oro);
            Texto(p, "AJUSTES", 54, true, Oro, new Vector2(0, -40), new Vector2(700, 70), TextAnchor.MiddleCenter);

            float y = -140;
            Deslizador(p, "Volumen general", y, GestorAudio.VolGeneral, v => GestorAudio.VolGeneral = v); y -= 86;
            Deslizador(p, "Música", y, GestorAudio.VolMusica, v => GestorAudio.VolMusica = v); y -= 86;
            Deslizador(p, "Ambiente", y, GestorAudio.VolAmbiente, v => GestorAudio.VolAmbiente = v); y -= 86;
            Deslizador(p, "Efectos", y, GestorAudio.VolEfectos, v => { GestorAudio.VolEfectos = v; GestorAudio.Sfx("ui_hover", 0.8f, 0f); }); y -= 100;

            Text tPantalla = null, tCalidad = null;
            tPantalla = Boton(p, Pantalla(), new Vector2(-185, y), new Vector2(340, 64), new Color(0.75f, 0.88f, 1f), () =>
            {
                Screen.fullScreen = !Screen.fullScreen;
                tPantalla.text = Screen.fullScreen ? "VENTANA" : "PANTALLA COMPLETA";
            });
            tCalidad = Boton(p, Calidad(), new Vector2(185, y), new Vector2(340, 64), new Color(0.75f, 0.88f, 1f), () =>
            {
                int n = QualitySettings.names.Length;
                QualitySettings.SetQualityLevel((QualitySettings.GetQualityLevel() + 1) % Mathf.Max(1, n), true);
                PlayerPrefs.SetInt("calidad", QualitySettings.GetQualityLevel());
                tCalidad.text = Calidad();
            });
            Text tDif = null;
            tDif = Boton(p, "DIFICULTAD: " + Dificultad.Nombre, new Vector2(0, y - 80), new Vector2(710, 64), new Color(0.75f, 0.88f, 1f), () =>
            {
                Dificultad.Experto = !Dificultad.Experto;
                tDif.text = "DIFICULTAD: " + Dificultad.Nombre;
            });
            Texto(p, "Experto: el aliento dura menos, los errores restan el doble, cargas menos residuos\ny hay que acercarse más a cada lugar. Se aplica al entrar a la siguiente zona.",
                  16, false, new Color(1, 1, 1, 0.5f), new Vector2(0, y - 150), new Vector2(700, 44), TextAnchor.MiddleCenter);
            Boton(p, "VOLVER", new Vector2(0, -704), new Vector2(360, 62), Oro, () => Cerrar(alCerrar));
            Texto(p, "Los cambios se guardan solos", 18, false, new Color(1, 1, 1, 0.45f), new Vector2(0, -772), new Vector2(700, 24), TextAnchor.MiddleCenter);

            var anim = p.gameObject.AddComponent<AparecerUI>();
            anim.desde = new Vector2(0, -40);
        }

        public static void Cerrar(Action alCerrar = null)
        {
            if (abierto != null) UnityEngine.Object.Destroy(abierto);
            abierto = null;
            PlayerPrefs.Save();
            alCerrar?.Invoke();
        }

        static string Pantalla() => Screen.fullScreen ? "VENTANA" : "PANTALLA COMPLETA";
        static string Calidad()
        {
            var n = QualitySettings.names;
            int q = QualitySettings.GetQualityLevel();
            return "CALIDAD: " + (q >= 0 && q < n.Length ? n[q].ToUpperInvariant() : q.ToString());
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AplicarGuardado()
        {
            if (PlayerPrefs.HasKey("calidad"))
            {
                int q = PlayerPrefs.GetInt("calidad");
                if (q >= 0 && q < QualitySettings.names.Length) QualitySettings.SetQualityLevel(q, true);
            }
        }

        // ------------------------------------------------------------------ piezas
        static void Deslizador(Transform p, string etiqueta, float y, float valor, Action<float> alCambiar)
        {
            Texto(p, etiqueta, 26, true, Color.white, new Vector2(-300, y), new Vector2(260, 40), TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f));
            var tVal = Texto(p, Mathf.RoundToInt(valor * 100) + " %", 24, false, new Color(1, 1, 1, 0.75f), new Vector2(330, y), new Vector2(90, 40), TextAnchor.MiddleRight, new Vector2(0.5f, 1f), new Vector2(1f, 0.5f));

            var raiz = new GameObject("Slider_" + etiqueta, typeof(RectTransform));
            var r = (RectTransform)raiz.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f); r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(70, y); r.sizeDelta = new Vector2(340, 24);

            var fondo = Caja(r, "Fondo", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340, 10), new Color(1, 1, 1, 0.18f));
            fondo.anchorMin = new Vector2(0, 0.5f); fondo.anchorMax = new Vector2(1, 0.5f); fondo.sizeDelta = new Vector2(0, 10);

            var area = new GameObject("Relleno_Area", typeof(RectTransform)); var ra = (RectTransform)area.transform; ra.SetParent(r, false);
            ra.anchorMin = new Vector2(0, 0.5f); ra.anchorMax = new Vector2(1, 0.5f); ra.sizeDelta = new Vector2(0, 10); ra.anchoredPosition = Vector2.zero;
            var relleno = Caja(ra, "Relleno", new Vector2(0, 0.5f), Vector2.zero, Vector2.zero, Oro);
            relleno.anchorMin = new Vector2(0, 0); relleno.anchorMax = new Vector2(0, 1); relleno.sizeDelta = Vector2.zero;

            var areaM = new GameObject("Manija_Area", typeof(RectTransform)); var rm = (RectTransform)areaM.transform; rm.SetParent(r, false);
            rm.anchorMin = Vector2.zero; rm.anchorMax = Vector2.one; rm.offsetMin = new Vector2(12, 0); rm.offsetMax = new Vector2(-12, 0);
            var manija = Caja(rm, "Manija", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26), Color.white);
            manija.anchorMin = manija.anchorMax = new Vector2(0, 0.5f);

            var s = raiz.AddComponent<Slider>();
            s.fillRect = relleno; s.handleRect = manija; s.targetGraphic = manija.GetComponent<Image>();
            s.direction = Slider.Direction.LeftToRight; s.minValue = 0; s.maxValue = 1; s.value = valor;
            s.onValueChanged.AddListener(v => { alCambiar(v); tVal.text = Mathf.RoundToInt(v * 100) + " %"; });
        }

        static RectTransform Caja(Transform padre, string n, Vector2 ancla, Vector2 pos, Vector2 tam, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; go.GetComponent<Image>().color = c; return r;
        }

        static Text Texto(Transform padre, string s, int tam, bool negrita, Color c, Vector2 pos, Vector2 caja, TextAnchor al,
                          Vector2? ancla = null, Vector2? pivote = null)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = ancla ?? new Vector2(0.5f, 1f); r.pivot = pivote ?? new Vector2(0.5f, 1f);
            r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = GestorFuente.Fuente(negrita); t.text = s; t.fontSize = tam; t.color = c; t.alignment = al;
            t.fontStyle = GestorFuente.TieneNegrita || !negrita ? FontStyle.Normal : FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        static Text Boton(Transform padre, string s, Vector2 pos, Vector2 tam, Color c, UnityEngine.Events.UnityAction accion)
        {
            var go = new GameObject("Boton_" + s, typeof(RectTransform), typeof(Image), typeof(Button)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f); r.anchoredPosition = pos; r.sizeDelta = tam;
            go.GetComponent<Image>().color = c; go.GetComponent<Button>().onClick.AddListener(accion);
            go.AddComponent<SonidoBoton>();
            var t = Texto(r, s, 24, true, new Color(0.06f, 0.07f, 0.1f), Vector2.zero, tam, TextAnchor.MiddleCenter);
            return t;
        }
    }
}
