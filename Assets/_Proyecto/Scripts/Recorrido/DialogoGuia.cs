using UnityEngine;
using UnityEngine.UI;
using Guardianes.Jugador;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Personaje guía con conversación. La primera vez que el Guardián se acerca empieza a hablar solo;
    /// después se puede volver a hablar con T. Enter / clic / Espacio avanza (el texto aparece letra por letra).
    /// Mientras habla, el Guardián no se mueve y el guía lo mira. Muestra un retrato en vivo del guía
    /// (una cámara pequeña que lo enfoca), su nombre y su rol.
    /// </summary>
    public class DialogoGuia : MonoBehaviour
    {
        public string nombre = "Guía";
        public string rol = "";
        [TextArea(2, 4)] public string[] lineas;
        public Color color = new Color(0.95f, 0.75f, 0.2f);
        public float radio = 6f;
        public Transform cabeza;
        public float letrasPorSegundo = 45f;
        [Tooltip("Tono del sonido de las letras (0 = automático según el guía).")]
        public float tonoVoz = 0f;

        /// <summary>El guía está en plena conversación (lo usa AnimacionGuia).</summary>
        public bool Hablando => hablando;
        /// <summary>Ya habló al menos una vez con el Guardián (lo usa ObjetivosZona).</summary>
        public bool YaHablo => yaHablo;
        /// <summary>Todavía están apareciendo letras de la línea actual (mueve la boca).</summary>
        public bool Escribiendo { get; private set; }

        static DialogoGuia activo;
        /// <summary>Guías de la escena (sin buscarlos cada frame).</summary>
        public static readonly System.Collections.Generic.List<DialogoGuia> Todos = new System.Collections.Generic.List<DialogoGuia>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarLista() { Todos.Clear(); activo = null; }
        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); if (activo == this) activo = null; }
        /// <summary>Hay un guía hablando ahora mismo.</summary>
        public static bool AlguienHabla => activo != null && activo.hablando;
        bool yaHablo, hablando;
        int idx, letrasPrevias; float t0;
        string[] actuales;

        /// <summary>Da por hecha la primera conversación (partida guardada).</summary>
        public void MarcarHablado() { yaHablo = true; }
        GuardianJugador jugador;
        Camera camRetrato; RenderTexture rt;
        GameObject ui; Text tNombre, tRol, tTexto, tAyuda, tPista; CanvasGroup gPista;

        void Start()
        {
            jugador = FindFirstObjectByType<GuardianJugador>();
            ConstruirUI();
            ui.SetActive(false);
        }

        void OnDestroy() { if (rt != null) rt.Release(); }

        void Update()
        {
            if (jugador == null) { jugador = FindFirstObjectByType<GuardianJugador>(); if (jugador == null) return; }
            float d2 = (jugador.transform.position - transform.position).sqrMagnitude;
            bool cerca = d2 < radio * radio;

            if (!hablando)
            {
                if (cerca && activo == null)
                {
                    if (!yaHablo || PresionoHablar()) Empezar();
                }
                if (gPista != null) gPista.alpha = Mathf.MoveTowards(gPista.alpha, cerca && yaHablo && activo == null ? 1f : 0f, Time.deltaTime * 3f);
                Escribiendo = false;
                return;
            }

            // mirar al Guardián
            var dir = jugador.transform.position - transform.position; dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);

            string linea = actuales[idx];
            int n = Mathf.Min(linea.Length, Mathf.FloorToInt((Time.time - t0) * letrasPorSegundo));
            tTexto.text = linea.Substring(0, n);
            tAyuda.text = n < linea.Length ? "" : (idx < actuales.Length - 1 ? (Mando.Conectado ? "A  →" : "Enter / clic  →") : (Mando.Conectado ? "A: terminar" : "Enter / clic: terminar"));
            Escribiendo = n < linea.Length;
            // "voz": un sonido corto cada dos letras, con el tono propio del guía
            if (n > letrasPrevias && n % 2 == 0 && n <= linea.Length && !char.IsWhiteSpace(linea[n - 1]))
                Guardianes.Audio.GestorAudio.SfxTono("dialogo_letra", 0.45f, Tono() * Random.Range(0.94f, 1.06f));
            letrasPrevias = n;

            if (PresionoAvanzar() && Time.time - t0 > 0.15f)
            {
                if (n < linea.Length) t0 = -999f;          // mostrar la línea completa
                else if (idx < actuales.Length - 1) { idx++; t0 = Time.time; letrasPrevias = 0; Guardianes.Audio.GestorAudio.Sfx("dialogo_avanzar", 0.6f); }
                else Terminar();
            }
            if (!cerca && d2 > radio * radio * 4f) Terminar();
        }

        void Empezar()
        {
            if (lineas == null || lineas.Length == 0) return;
            // la primera vez cuenta su historia; después responde según cómo va la partida
            actuales = yaHablo ? DialogoProgreso.Lineas(this) : lineas;
            if (actuales == null || actuales.Length == 0) actuales = lineas;
            activo = this; hablando = true; yaHablo = true; idx = 0; t0 = Time.time; letrasPrevias = 0;
            jugador.puedeMoverse = false;
            ui.SetActive(true);
            Guardianes.Audio.GestorAudio.Sfx("dialogo_abrir", 0.7f, 0f);
            if (camRetrato != null) camRetrato.enabled = true;
        }

        void Terminar()
        {
            if (hablando) Guardianes.Audio.GestorAudio.Sfx("dialogo_cerrar", 0.6f, 0f);
            hablando = false; Escribiendo = false; if (activo == this) activo = null;
            if (jugador != null) jugador.puedeMoverse = true;
            ui.SetActive(false);
            if (camRetrato != null) camRetrato.enabled = false;
        }

        /// <summary>Tono de voz: Don Mateo más grave; Rosa y Ana más agudas.</summary>
        float Tono()
        {
            if (tonoVoz > 0f) return tonoVoz;
            if (nombre.Contains("Mateo")) return 0.78f;
            if (nombre.Contains("Rosa")) return 1.08f;
            if (nombre.Contains("Ana")) return 1.2f;
            return 1f;
        }

        static bool PresionoAvanzar() => Entrada.Avanzar;

        static bool PresionoHablar() => Entrada.Hablar;

        // ------------------------------------------------------------------ UI (por código)
        void ConstruirUI()
        {
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ui = new GameObject("UI_Dialogo_" + nombre, typeof(Canvas), typeof(CanvasScaler));
            var cv = ui.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 30;
            var es = ui.GetComponent<CanvasScaler>(); es.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; es.referenceResolution = new Vector2(1920, 1080); es.matchWidthOrHeight = 0.5f;

            var panel = Rect(ui.transform, "Panel", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1240, 250));
            panel.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.09f, 0.92f);
            panel.gameObject.AddComponent<Guardianes.UI.AparecerUI>().desde = new Vector2(0, -90);   // entra deslizándose
            var franja = Rect(panel, "Franja", new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(12, 250));
            franja.gameObject.AddComponent<Image>().color = color;

            // retrato en vivo
            var marco = Rect(panel, "Marco", new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(206, 206));
            marco.gameObject.AddComponent<Image>().color = color;
            var foto = Rect(marco, "Retrato", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(196, 196));
            var raw = foto.gameObject.AddComponent<RawImage>();
            if (cabeza != null)
            {
                rt = new RenderTexture(256, 256, 16) { antiAliasing = 2 };
                var go = new GameObject("CamRetrato"); go.transform.SetParent(cabeza, false);
                go.transform.localPosition = new Vector3(0f, 0.02f, 0.95f);
                go.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
                camRetrato = go.AddComponent<Camera>();
                camRetrato.fieldOfView = 32f; camRetrato.nearClipPlane = 0.05f; camRetrato.farClipPlane = 400f;
                camRetrato.targetTexture = rt; camRetrato.enabled = false; camRetrato.depth = -5;
                raw.texture = rt;
            }
            else raw.color = color;

            tNombre = Texto(panel, nombre, 34, FontStyle.Bold, color, new Vector2(270, -22), new Vector2(900, 44), fuente);
            tRol = Texto(panel, rol, 20, FontStyle.Italic, new Color(1, 1, 1, 0.6f), new Vector2(270, -64), new Vector2(900, 28), fuente);
            tTexto = Texto(panel, "", 27, FontStyle.Normal, Color.white, new Vector2(270, -100), new Vector2(930, 120), fuente);
            tAyuda = Texto(panel, "", 18, FontStyle.Bold, new Color(1, 1, 1, 0.55f), new Vector2(970, -210), new Vector2(250, 28), fuente);
            tAyuda.alignment = TextAnchor.UpperRight;

            // pista "T para hablar" (fuera del panel, siempre activa)
            var cvP = new GameObject("UI_Pista_" + nombre, typeof(Canvas), typeof(CanvasScaler));
            var c2 = cvP.GetComponent<Canvas>(); c2.renderMode = RenderMode.ScreenSpaceOverlay; c2.sortingOrder = 29;
            var e2 = cvP.GetComponent<CanvasScaler>(); e2.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; e2.referenceResolution = new Vector2(1920, 1080); e2.matchWidthOrHeight = 0.5f;
            var pp = Rect(cvP.transform, "Pista", new Vector2(0.5f, 0), new Vector2(0, 320), new Vector2(460, 54));
            pp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.55f);
            gPista = pp.gameObject.AddComponent<CanvasGroup>(); gPista.alpha = 0;
            tPista = Texto(pp, (Mando.Conectado ? "X" : "T") + "  ·  hablar con " + nombre, 24, FontStyle.Bold, Color.white, new Vector2(0, 0), new Vector2(460, 54), fuente);
            tPista.alignment = TextAnchor.MiddleCenter;
            var rp = (RectTransform)tPista.transform; rp.anchorMin = rp.anchorMax = rp.pivot = new Vector2(0, 1); rp.anchoredPosition = Vector2.zero;
        }

        static RectTransform Rect(Transform padre, string n, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; return r;
        }

        static Text Texto(Transform padre, string s, int tam, FontStyle st, Color c, Vector2 pos, Vector2 caja, Font f)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = f; t.text = s; t.fontSize = tam; t.fontStyle = st; t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}
