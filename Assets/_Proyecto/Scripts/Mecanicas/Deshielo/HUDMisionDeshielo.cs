using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Jugador;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// HUD de «El secreto del deshielo»: panel de objetivos con la barra de investigación (izquierda, media altura,
    /// el hueco que usa HUDSectores en otras escenas), indicación de E / Y con barra de progreso, visor para observar
    /// vizcachas, aviso «registrado en la bitácora» y una ventana para las fichas de campo y la decisión final.
    /// Lo crea <see cref="MisionDeshielo"/>.
    /// </summary>
    public class HUDMisionDeshielo : MonoBehaviour
    {
        public class Modal
        {
            public string cabecera, titulo, cuerpo, pie;
            public Color color = new Color(0.45f, 0.78f, 1f);
            public string[] opciones;
            public bool[] tachadas;
            public PuntoInvestigacion lecturas;
            public Action<int> alElegir;   // −1 = continuar (sin opciones)
        }

        static readonly Color Ambar = new Color(0.95f, 0.75f, 0.2f), Celeste = new Color(0.45f, 0.78f, 1f), Verde = new Color(0.5f, 0.84f, 0.48f);

        Font fuente, negrita;
        Text tTitulo, tLineas, tProgreso, tIndicacion, tToast;
        Image barraInv, barraIndicacion;
        CanvasGroup gPanel, gIndicacion, gToast, gVisor, gModal;
        RectTransform visor;
        float finToast;
        public string TextoPanel => tTitulo != null ? tTitulo.text + "\n" + tLineas.text + "\n" + tProgreso.text : "";
        public string TextoIndicacion => gIndicacion != null && gIndicacion.alpha > 0.5f ? tIndicacion.text : "";

        // modal
        Modal modal; float abiertoEn, inicioTexto;
        Text mCabecera, mTitulo, mCuerpo, mPie;
        Image mFranja;
        RectTransform mLecturas, mOpcionesRaiz;
        Image lTermo; Text lTemp, lAgua, lSed; Image lSwatch; readonly List<Image> lGranos = new List<Image>();
        readonly List<Button> botones = new List<Button>();
        readonly List<Text> textosBoton = new List<Text>();
        GuardianJugador guardian; bool podiaMoverse; CursorLockMode cursorPrevio; bool cursorVisiblePrevio;
        static Sprite circulo, blanco;

        public bool ModalAbierto => modal != null;
        public string TextoModal => modal != null ? modal.titulo + " | " + mCuerpo.text : "";

        void Awake()
        {
            fuente = Guardianes.UI.GestorFuente.Fuente(false);
            negrita = Guardianes.UI.GestorFuente.Fuente(true);
            if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (negrita == null) negrita = fuente;
            if (blanco == null) blanco = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            if (circulo == null) circulo = CrearCirculo();
            Construir();
        }

        // ------------------------------------------------------------------ API
        public void Panel(string titulo, string lineas, float progreso, string pie)
        {
            tTitulo.text = titulo; tLineas.text = lineas; tProgreso.text = pie;
            barraInv.fillAmount = Mathf.MoveTowards(barraInv.fillAmount, progreso, Time.unscaledDeltaTime * 0.6f);
        }

        public void Indicacion(string texto, float progreso)
        {
            bool ver = !string.IsNullOrEmpty(texto) && modal == null;
            gIndicacion.alpha = ver ? 1f : 0f;
            if (ver) tIndicacion.text = texto;
            barraIndicacion.transform.parent.gameObject.SetActive(progreso > 0f);
            barraIndicacion.fillAmount = progreso;
        }

        /// <summary>Visor de observación: 0 = oculto; 0–1 = se cierra sobre el centro mientras se observa.</summary>
        public void Visor(bool ver, float progreso)
        {
            gVisor.alpha = Mathf.MoveTowards(gVisor.alpha, ver ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            float s = Mathf.Lerp(1f, 0.55f, progreso);
            visor.localScale = new Vector3(s, s, 1f);
        }

        public void Toast(string texto, float seg = 4f) { tToast.text = texto; finToast = Time.unscaledTime + seg; }

        public void Mostrar(bool panel) { gPanel.alpha = panel ? 1f : 0f; }

        public void AbrirModal(Modal m)
        {
            bool estabaAbierto = modal != null;
            modal = m; abiertoEn = Time.unscaledTime; inicioTexto = Time.unscaledTime;
            gModal.gameObject.SetActive(true);
            mCabecera.text = m.cabecera; mCabecera.color = m.color; mFranja.color = m.color;
            mTitulo.text = m.titulo; mCuerpo.text = ""; mPie.text = "";
            bool conLecturas = m.lecturas != null;
            mLecturas.gameObject.SetActive(conLecturas);
            float x = conLecturas ? 460f : 50f, ancho = conLecturas ? 740f : 1140f;
            ((RectTransform)mCuerpo.transform).anchoredPosition = new Vector2(x, -128); ((RectTransform)mCuerpo.transform).sizeDelta = new Vector2(ancho, 220);
            ((RectTransform)mTitulo.transform).anchoredPosition = new Vector2(50, -60);
            mOpcionesRaiz.anchoredPosition = new Vector2(x, 50);
            int n = m.opciones != null ? m.opciones.Length : 0;
            for (int i = 0; i < botones.Count; i++)
            {
                bool ver = i < n;
                botones[i].gameObject.SetActive(ver);
                if (!ver) continue;
                var rt = (RectTransform)botones[i].transform; rt.sizeDelta = new Vector2(ancho, 66);
                ((RectTransform)textosBoton[i].transform).sizeDelta = new Vector2(ancho - 30, 66);
                bool tachada = m.tachadas != null && i < m.tachadas.Length && m.tachadas[i];
                textosBoton[i].text = "<b>" + (i + 1) + "</b>   " + m.opciones[i] + (tachada ? "   <i>(ya la pensaste)</i>" : "");
                textosBoton[i].color = tachada ? new Color(1, 1, 1, 0.35f) : Color.white;
                botones[i].interactable = !tachada;
                botones[i].GetComponent<Image>().color = new Color(1, 1, 1, tachada ? 0.03f : 0.08f);
            }
            if (!estabaAbierto)
            {
                guardian = FindFirstObjectByType<GuardianJugador>();
                if (guardian != null) { podiaMoverse = guardian.puedeMoverse; guardian.puedeMoverse = false; }
                cursorPrevio = Cursor.lockState; cursorVisiblePrevio = Cursor.visible;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                Guardianes.Audio.GestorAudio.Sfx("dialogo_abrir", 0.6f, 0f);
            }
        }

        public void CerrarModal()
        {
            if (modal == null) return;
            modal = null;
            gModal.gameObject.SetActive(false);
            if (guardian != null) guardian.puedeMoverse = podiaMoverse;
            Cursor.lockState = cursorPrevio; Cursor.visible = cursorVisiblePrevio;
            Guardianes.Audio.GestorAudio.Sfx("dialogo_cerrar", 0.5f, 0f);
        }

        /// <summary>Elige una opción como si se pulsara (lo usan las pruebas en Play). −1 = continuar.</summary>
        public void Elegir(int i)
        {
            if (modal == null) return;
            var m = modal;
            int n = m.opciones != null ? m.opciones.Length : 0;
            if (n > 0 && (i < 0 || i >= n)) return;
            if (n > 0 && m.tachadas != null && i < m.tachadas.Length && m.tachadas[i]) return;
            Guardianes.Audio.GestorAudio.Sfx("ui_click", 0.6f, 0f);
            CerrarModal();
            m.alElegir?.Invoke(n > 0 ? i : -1);
        }

        // ------------------------------------------------------------------ bucle
        void Update()
        {
            gToast.alpha = Mathf.MoveTowards(gToast.alpha, Time.unscaledTime < finToast ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (modal == null || Time.timeScale == 0f) return;

            // texto letra por letra y lecturas animadas
            float t = Time.unscaledTime - inicioTexto;
            int letras = Mathf.Min(modal.cuerpo.Length, Mathf.FloorToInt(t * 110f));
            mCuerpo.text = modal.cuerpo.Substring(0, letras);
            bool escrito = letras >= modal.cuerpo.Length;
            if (modal.lecturas != null) AnimarLecturas(modal.lecturas, t);
            int n = modal.opciones != null ? modal.opciones.Length : 0;
            mOpcionesRaiz.gameObject.SetActive(escrito);
            mPie.text = !escrito ? "" : !string.IsNullOrEmpty(modal.pie) ? modal.pie
                      : n > 0 ? (Mando.Conectado ? "Elige con X · A · B  o con el ratón" : "Elige con 1 · 2 · 3  o con el ratón")
                      : (Mando.Conectado ? "A / Y · continuar" : "E / Enter · continuar");
            if (Time.unscaledTime - abiertoEn < 0.35f) return;   // que la E que abrió la ventana no la cierre

            if (!escrito) { if (Continuar() || OpcionPulsada() >= 0) inicioTexto -= 100f; return; }
            if (n == 0) { if (Continuar()) Elegir(-1); return; }
            int o = OpcionPulsada();
            if (o >= 0) Elegir(o);
        }

        void AnimarLecturas(PuntoInvestigacion p, float t)
        {
            float k = Mathf.Clamp01(t / 1.6f);
            float temp = Mathf.Lerp(0f, p.temperatura, k);
            lTemp.text = "Temperatura   <b>" + temp.ToString("0.0") + " °C</b>";
            lTermo.fillAmount = Mathf.Clamp01(temp / 15f);
            lTermo.color = Color.Lerp(new Color(0.4f, 0.75f, 1f), new Color(1f, 0.6f, 0.3f), Mathf.Clamp01(temp / 15f));
            float k2 = Mathf.Clamp01((t - 1f) / 0.8f);
            lSwatch.color = Color.Lerp(new Color(1, 1, 1, 0.1f), p.colorAgua, k2);
            lAgua.text = k2 > 0.3f ? "Agua   <b>" + p.descripcionAgua + "</b>" : "Agua   …";
            float k3 = Mathf.Clamp01((t - 1.8f) / 1f);
            lSed.text = k3 > 0.2f ? "Sedimento   <b>" + p.sedimento + "</b>" : "Sedimento   …";
            for (int i = 0; i < lGranos.Count; i++)
            {
                float s = Mathf.Lerp(10f, 34f, p.granoSedimento) * (0.75f + 0.5f * ((i * 37) % 10) / 10f);
                var rt = (RectTransform)lGranos[i].transform;
                rt.sizeDelta = Vector2.one * s * Mathf.Clamp01(k3 * 6f - i * 0.6f);
                lGranos[i].sprite = p.anguloso ? blanco : circulo;
                rt.localRotation = Quaternion.Euler(0, 0, p.anguloso ? 17f * i : 0f);
            }
        }

        // ------------------------------------------------------------------ entrada
        static bool Continuar()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
            var g = Gamepad.current;
            if (g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame)) return true;
#endif
            return false;
        }

        static int OpcionPulsada()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) return 0;
                if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) return 1;
                if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) return 2;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                if (g.buttonWest.wasPressedThisFrame) return 0;
                if (g.buttonSouth.wasPressedThisFrame) return 1;
                if (g.buttonEast.wasPressedThisFrame) return 2;
            }
#endif
            return -1;
        }

        // ------------------------------------------------------------------ construcción
        void Construir()
        {
            var cv = Lienzo("Canvas_MisionDeshielo", 13, false);
            // panel de objetivos (izquierda, a media altura)
            var p = Caja(cv, "Panel_Mision", new Vector2(0, 0.5f), new Vector2(40, 40), new Vector2(470, 262), new Color(0.03f, 0.05f, 0.07f, 0.74f));
            gPanel = p.gameObject.AddComponent<CanvasGroup>();
            var fr = Caja(p, "Franja", new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 262), Celeste);
            tTitulo = Texto(p, 22, true, new Vector2(22, -12), new Vector2(440, 30));
            Caja(p, "Barra_Fondo", new Vector2(0, 1), new Vector2(22, -48), new Vector2(426, 12), new Color(1, 1, 1, 0.15f));
            barraInv = Caja(p, "Barra_Investigacion", new Vector2(0, 1), new Vector2(22, -48), new Vector2(426, 12), Celeste).GetComponent<Image>();
            barraInv.sprite = blanco; barraInv.type = Image.Type.Filled; barraInv.fillMethod = Image.FillMethod.Horizontal; barraInv.fillAmount = 0f;
            tLineas = Texto(p, 19, false, new Vector2(22, -70), new Vector2(440, 150));
            tProgreso = Texto(p, 17, false, new Vector2(22, -230), new Vector2(440, 26));
            tProgreso.color = new Color(1, 1, 1, 0.7f);

            // aviso «registrado en la bitácora» (bajo el panel)
            var ts = Caja(cv, "Toast_Bitacora", new Vector2(0, 0.5f), new Vector2(40, -116), new Vector2(470, 44), new Color(0.12f, 0.3f, 0.16f, 0.88f));
            gToast = ts.gameObject.AddComponent<CanvasGroup>(); gToast.alpha = 0f;
            tToast = Texto(ts, 18, true, new Vector2(16, -11), new Vector2(450, 26));

            // indicación E / Y (abajo al centro, bajo la del recolector —y 492–544— y bajo el visor; el mensaje de depósito
            // (y 330–480) solo se cruza un instante tras depositar, y entonces el recolector manda sobre E)
            var ind = Caja(cv, "Indicacion_Mision", new Vector2(0.5f, 0), new Vector2(0, 410), new Vector2(640, 66), new Color(0.03f, 0.05f, 0.07f, 0.8f));
            gIndicacion = ind.gameObject.AddComponent<CanvasGroup>(); gIndicacion.alpha = 0f;
            tIndicacion = Texto(ind, 23, true, new Vector2(0, -8), new Vector2(640, 30)); tIndicacion.alignment = TextAnchor.UpperCenter;
            var bf = Caja(ind, "Barra_Fondo", new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(560, 10), new Color(1, 1, 1, 0.18f));
            barraIndicacion = Caja(bf, "Barra", new Vector2(0, 0), Vector2.zero, new Vector2(560, 10), Celeste).GetComponent<Image>();
            barraIndicacion.sprite = blanco; barraIndicacion.type = Image.Type.Filled; barraIndicacion.fillMethod = Image.FillMethod.Horizontal;

            // visor de observación (esquinas alrededor del centro)
            visor = Caja(cv, "Visor", new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(560, 300), new Color(0, 0, 0, 0));
            gVisor = visor.gameObject.AddComponent<CanvasGroup>(); gVisor.alpha = 0f;
            foreach (var (ax, ay) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
            {
                var a = new Vector2(ax, ay);
                Caja(visor, "H", a, Vector2.zero, new Vector2(70, 6), Color.white);
                Caja(visor, "V", a, Vector2.zero, new Vector2(6, 70), Color.white);
            }
            var cruz = Texto(visor, 20, true, new Vector2(0, 0), new Vector2(560, 30));
            cruz.alignment = TextAnchor.UpperCenter; cruz.text = "OBSERVANDO…"; ((RectTransform)cruz.transform).anchoredPosition = new Vector2(0, -306);   // bajo el visor: no tapa al animal

            // ventana (fichas de campo y decisión)
            var cm = Lienzo("Canvas_MisionDeshielo_Ventana", 35, true);
            var fondo = Caja(cm, "Oscuro", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, 0.55f));
            gModal = fondo.gameObject.AddComponent<CanvasGroup>();
            var v = Caja(fondo, "Ventana", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 660), new Color(0.04f, 0.06f, 0.08f, 0.97f));
            v.gameObject.AddComponent<Guardianes.UI.AparecerUI>().desde = new Vector2(0, -30);
            mFranja = Caja(v, "Franja", new Vector2(0.5f, 1), Vector2.zero, new Vector2(1240, 10), Celeste).GetComponent<Image>();
            mCabecera = Texto(v, 19, true, new Vector2(50, -28), new Vector2(1140, 26));
            mTitulo = Texto(v, 36, true, new Vector2(50, -60), new Vector2(1140, 50));
            mCuerpo = Texto(v, 23, false, new Vector2(50, -128), new Vector2(1140, 250));
            mCuerpo.horizontalOverflow = HorizontalWrapMode.Wrap;
            mPie = Texto(v, 17, false, new Vector2(50, -620), new Vector2(1140, 26)); mPie.color = new Color(1, 1, 1, 0.55f);

            // lecturas de campo (columna izquierda)
            mLecturas = Caja(v, "Lecturas", new Vector2(0, 1), new Vector2(50, -128), new Vector2(370, 460), new Color(1, 1, 1, 0.05f));
            var lt = Texto(mLecturas, 17, true, new Vector2(18, -14), new Vector2(340, 24)); lt.text = "LECTURAS DE CAMPO"; lt.color = Celeste;
            lTemp = Texto(mLecturas, 20, false, new Vector2(18, -52), new Vector2(340, 28));
            Caja(mLecturas, "Termo_Fondo", new Vector2(0, 1), new Vector2(18, -86), new Vector2(334, 16), new Color(1, 1, 1, 0.12f));
            lTermo = Caja(mLecturas, "Termo", new Vector2(0, 1), new Vector2(18, -86), new Vector2(334, 16), Celeste).GetComponent<Image>();
            lTermo.sprite = blanco; lTermo.type = Image.Type.Filled; lTermo.fillMethod = Image.FillMethod.Horizontal;
            var esc = Texto(mLecturas, 13, false, new Vector2(18, -104), new Vector2(334, 18)); esc.text = "0 °C                                                     15 °C"; esc.color = new Color(1, 1, 1, 0.45f);
            lAgua = Texto(mLecturas, 20, false, new Vector2(18, -140), new Vector2(340, 60)); lAgua.horizontalOverflow = HorizontalWrapMode.Wrap;
            lSwatch = Caja(mLecturas, "Color_Agua", new Vector2(0, 1), new Vector2(18, -206), new Vector2(334, 46), Color.white).GetComponent<Image>();
            lSed = Texto(mLecturas, 20, false, new Vector2(18, -272), new Vector2(340, 60)); lSed.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (int i = 0; i < 7; i++)
            {
                var g = Caja(mLecturas, "Grano", new Vector2(0, 1), new Vector2(40 + i * 46, -380), new Vector2(20, 20), new Color(0.62f, 0.58f, 0.52f));
                g.pivot = new Vector2(0.5f, 0.5f);
                lGranos.Add(g.GetComponent<Image>());
            }

            // opciones (abajo)
            mOpcionesRaiz = Caja(v, "Opciones", new Vector2(0, 0), new Vector2(50, 0), new Vector2(1140, 240), new Color(0, 0, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = Caja(mOpcionesRaiz, "Opcion_" + (i + 1), new Vector2(0, 1), new Vector2(0, -i * 76), new Vector2(1140, 66), new Color(1, 1, 1, 0.08f));
                b.GetComponent<Image>().raycastTarget = true;
                var bt = b.gameObject.AddComponent<Button>(); bt.onClick.AddListener(() => Elegir(idx));
                var cb = bt.colors; cb.highlightedColor = new Color(1.6f, 1.4f, 0.8f); cb.selectedColor = cb.normalColor; bt.colors = cb;
                var tx = Texto(b, 21, false, new Vector2(18, 0), new Vector2(1110, 66)); tx.horizontalOverflow = HorizontalWrapMode.Wrap;
                tx.alignment = TextAnchor.MiddleLeft; tx.lineSpacing = 0.9f;
                botones.Add(bt); textosBoton.Add(tx);
            }
            mOpcionesRaiz.pivot = new Vector2(0, 0); mOpcionesRaiz.anchoredPosition = new Vector2(50, 50);
            gModal.gameObject.SetActive(false);
        }

        RectTransform Lienzo(string nombre, int orden, bool raycast)
        {
            var go = raycast ? new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
                             : new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = orden;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        static RectTransform Caja(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color col)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = ancla; rt.anchoredPosition = pos; rt.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = col; im.raycastTarget = tam.x > 3000;
            return rt;
        }

        Text Texto(Transform padre, int tam, bool bold, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = pos; rt.sizeDelta = caja;
            var t = go.GetComponent<Text>();
            t.font = bold ? negrita : fuente; t.fontSize = tam; t.color = Color.white; t.supportRichText = true;
            t.fontStyle = bold && !Guardianes.UI.GestorFuente.TieneNegrita ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.UpperLeft; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.55f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static Sprite CrearCirculo()
        {
            const int n = 32; var tx = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                tx.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - d)));
            }
            tx.Apply();
            return Sprite.Create(tx, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
