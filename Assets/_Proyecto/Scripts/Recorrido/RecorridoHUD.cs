using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Jugador;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Guardianes.Recorrido
{
    /// <summary>
    /// HUD de los recorridos (Zona 1 – Puna, Zona 2 – Laderas…), armado por código (no necesita prefabs):
    /// nombre de la zona, contador de lugares descubiertos, barra de aliento,
    /// tarjeta de dato al descubrir un hito y aviso final.
    /// </summary>
    public class RecorridoHUD : MonoBehaviour
    {
        public static RecorridoHUD Instancia { get; private set; }
        public static Transform Jugador { get; private set; }
        /// <summary>Último hito descubierto (lo usan las grietas para devolver al Guardián).</summary>
        public static Transform UltimoPunto { get; private set; }

        public string zona = "ZONA 1 · PUNA";
        public string altitud = "≈ 4 400 m s. n. m.";
        public float duracionTarjeta = 9f;
        [TextArea] public string mensajeFinal = "";

        GuardianJugador guardian;
        PuntoInfo[] puntos;
        int vistos;
        Font fuente;

        Text tContador, tCifra, tTitulo, tTexto, tFuente, tAviso, tControles;
        Image franja; Image barraAliento;
        CanvasGroup gTarjeta, gAliento, gAviso, gControles;
        readonly List<Image> puntitos = new List<Image>();
        float finTarjeta, finAviso, finControles;
        bool avisoAire, completo;
        readonly Queue<PuntoInfo> cola = new Queue<PuntoInfo>();
        // título de zona, fundido, brújula y pausa
        Text tTituloZona, tSubZona, tBrujula; RectTransform flecha; CanvasGroup gTitulo, gBrujula; Image negro;
        float finTitulo, alfaNegro = 1f, metaNegro; GameObject panelPausa; bool pausado, ayudaMando;

        void Awake() { Instancia = this; UltimoPunto = null; }

        void Start()
        {
            guardian = FindFirstObjectByType<GuardianJugador>();
            if (guardian != null) Jugador = guardian.transform;
            puntos = FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None);
            System.Array.Sort(puntos, (a, b) => string.CompareOrdinal(a.name, b.name));
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Construir();
            ConstruirExtras();
            finControles = Time.time + 12f;
            finTitulo = Time.time + 4.5f;
            if (GetComponent<ContinuidadPartida>() == null) gameObject.AddComponent<ContinuidadPartida>();
        }

        // ------------------------------------------------------------------ lógica
        /// <summary>Cuenta un lugar ya descubierto en una partida guardada (sin tarjeta).</summary>
        public void RestaurarDescubierto(PuntoInfo p)
        {
            if (p == null || p.descubierto) return;
            p.MarcarDescubierto();
            UltimoPunto = p.transform;
            vistos++;
            ActualizarContador();
        }

        /// <summary>Lugares de la zona (los hitos del recorrido).</summary>
        public PuntoInfo[] Puntos => puntos;

        public void Descubrir(PuntoInfo p)
        {
            Guardianes.Recorrido.PartidaGuardada.Marcar();
            UltimoPunto = p.transform;
            vistos++;
            Guardianes.UI.Rangos.Sumar(10);
            ActualizarContador();
            cola.Enqueue(p);
            if (Time.time > finTarjeta - duracionTarjeta + 2.5f) SiguienteTarjeta();
            finControles = Mathf.Min(finControles, Time.time);
        }

        void SiguienteTarjeta()
        {
            if (cola.Count == 0) return;
            var p = cola.Dequeue();
            tCifra.text = p.cifra; tCifra.color = p.color;
            tTitulo.text = p.titulo; tTexto.text = p.texto;
            tFuente.text = string.IsNullOrEmpty(p.fuente) ? "" : "Fuente: " + p.fuente;
            franja.color = p.color;
            finTarjeta = Time.time + duracionTarjeta;
        }

        void Update()
        {
            if (pausado) { ActualizarExtras(); return; }
            if (cola.Count > 0 && Time.time > finTarjeta - 0.5f) SiguienteTarjeta();

            Fundir(gTarjeta, Time.time < finTarjeta);
            Fundir(gControles, Time.time < finControles);
            if (tControles != null && Mando.Conectado != ayudaMando)
            {
                ayudaMando = Mando.Conectado;
                tControles.text = ayudaMando
                    ? "Stick izq. moverse · L3/LT correr · A saltar · Stick der. mirar · Y recoger · X hablar · Start pausa · Mantén RT: HUD completo"
                    : "WASD moverse  ·  Shift correr  ·  Espacio saltar  ·  Mouse mirar  ·  Rueda acercar  ·  Esc cursor  ·  Mantén F1: HUD completo";
            }

            if (guardian != null)
            {
                barraAliento.fillAmount = guardian.aliento;
                barraAliento.color = guardian.Agotado ? new Color(0.95f, 0.45f, 0.35f) : new Color(0.55f, 0.85f, 1f);
                Fundir(gAliento, guardian.aliento < 0.995f);
                if (guardian.Agotado && !avisoAire)
                {
                    avisoAire = true;
                    Aviso("¡Te falta el aire! A más de 4 000 m el aire tiene menos oxígeno: camina y respira.", 6f);
                }
            }

            if (!completo && puntos.Length > 0 && vistos >= puntos.Length && Time.time > finTarjeta)
            {
                completo = true;
                Mostrar(string.IsNullOrEmpty(mensajeFinal) ? "¡RECORRIDO COMPLETO!  Ya sabes por qué hay que cuidar el Huaytapallana." : mensajeFinal, 10f, PrioImportante);
            }
            AdministrarAvisos();
            Fundir(gAviso, Time.time < finAviso);
            ActualizarExtras();
        }

        // ------------------------------------------------------------------ avisos con prioridad
        // Hay un solo lugar para avisos (bajo el instrumento de rumbo). Política:
        //  · Cada aviso trae una prioridad. Uno de mayor prioridad desplaza al actual (que vuelve al frente de la cola con
        //    el tiempo que le quedaba); uno igual o menor espera su turno; los ambientales se descartan si hay algo en pantalla.
        //  · La duración de un aviso cuenta desde que SE MUESTRA, no mientras espera.
        //  · Mientras GestorHUD está en modo diálogo (diálogo, cuaderno o ventana de misión) los avisos no se ven: el que
        //    está en pantalla congela su tiempo y no sale ninguno nuevo de la cola; al cerrar, siguen con su duración.
        //  · Los importantes NO caducan en la cola; los normales caducan a los 12 s (evita mensajes viejos).
        //  · Cola de 6; si se llena se sacrifica primero el normal más antiguo. Los importantes pueden pasar de 6 hasta 10
        //    y solo si la cola es toda de importantes y está en 10 se descarta el más antiguo (con un aviso en consola).
        //  · La misma frase no se apila (ni en la cola ni respecto a la que está en pantalla).
        //  · La cola pertenece a esta instancia: al cambiar de escena se reinicia (los avisos de la zona anterior no aplican).
        //  · Con Time.timeScale = 0 (pausa) Time.time y Time.deltaTime no avanzan: nada caduca ni se congela dos veces.
        public const int PrioAmbiente = 0, PrioNormal = 1, PrioImportante = 2;
        const int CapacidadCola = 6, CapacidadMaxima = 10;
        const float VigenciaNormal = 12f;
        struct AvisoPendiente { public string texto; public float seg, caduca; public int prioridad; }
        readonly List<AvisoPendiente> colaAvisos = new List<AvisoPendiente>();
        int prioridadActual = PrioNormal;

        static bool EnModoDialogo => Guardianes.UI.GestorHUD.Instancia != null && Guardianes.UI.GestorHUD.Instancia.ModoDialogo;
        static float Caduca(int prioridad) => prioridad >= PrioImportante ? float.PositiveInfinity : Time.time + VigenciaNormal;

        void Aviso(string texto, float seg) { Mostrar(texto, seg, PrioNormal); }

        void Mostrar(string texto, float seg, int prioridad)
        {
            bool ocupado = Time.time < finAviso && !string.IsNullOrEmpty(tAviso.text);
            if (ocupado && tAviso.text == texto)
            {   // la misma frase no se apila: se renueva (y sube de prioridad si llega con más)
                finAviso = Mathf.Max(finAviso, Time.time + seg);
                prioridadActual = Mathf.Max(prioridadActual, prioridad);
                return;
            }
            if (ocupado && prioridad <= prioridadActual)
            {
                if (prioridad == PrioAmbiente) return;   // lo ambiental nunca espera: si no cabe ahora, se pierde
                Encolar(texto, seg, prioridad, false);
                return;
            }
            if (ocupado && prioridadActual >= PrioNormal)
                Encolar(tAviso.text, Mathf.Max(2f, finAviso - Time.time), prioridadActual, true);   // el desplazado vuelve a salir
            Presentar(texto, seg, prioridad);
        }

        void Presentar(string texto, float seg, int prioridad)
        {
            colaAvisos.RemoveAll(x => x.texto == texto);   // si la misma frase esperaba en la cola, ya no hace falta
            Guardianes.Audio.GestorAudio.Sfx("aviso", 0.45f, 0f);
            tAviso.text = texto; finAviso = Time.time + seg; prioridadActual = prioridad;
        }

        void Encolar(string texto, float seg, int prioridad, bool alFrente)
        {
            for (int i = 0; i < colaAvisos.Count; i++)
            {
                if (colaAvisos[i].texto != texto) continue;
                if (colaAvisos[i].prioridad < prioridad)
                {   // la misma frase con más prioridad: se promueve (y deja de caducar si pasa a importante)
                    var a = colaAvisos[i]; a.prioridad = prioridad; a.caduca = Caduca(prioridad); colaAvisos[i] = a;
                }
                return;
            }
            if (!HacerSitio(prioridad)) return;
            var p = new AvisoPendiente { texto = texto, seg = seg, prioridad = prioridad, caduca = Caduca(prioridad) };
            if (alFrente) colaAvisos.Insert(0, p); else colaAvisos.Add(p);
        }

        /// Deja un hueco en la cola para un aviso de esa prioridad. Falso: el aviso nuevo se descarta (solo puede ser normal).
        bool HacerSitio(int prioridad)
        {
            if (colaAvisos.Count < CapacidadCola) return true;
            for (int i = 0; i < colaAvisos.Count; i++)   // primero se sacrifica el normal más antiguo
                if (colaAvisos[i].prioridad < PrioImportante) { colaAvisos.RemoveAt(i); return true; }
            if (prioridad < PrioImportante) return false;   // cola de importantes: el normal nuevo espera mejor suerte
            if (colaAvisos.Count < CapacidadMaxima) return true;
            Debug.LogWarning("[RecorridoHUD] Cola de avisos importantes llena (" + CapacidadMaxima + "): se descarta el más antiguo: " + colaAvisos[0].texto);
            colaAvisos.RemoveAt(0);
            return true;
        }

        /// Congela el aviso en pantalla mientras no se ve y, al terminar el actual, saca el siguiente: primero los de mayor
        /// prioridad y, entre iguales, el más antiguo. Se ejecuta una vez por Update.
        void AdministrarAvisos()
        {
            bool dialogo = EnModoDialogo;
            if (dialogo && Time.time < finAviso) finAviso += Time.deltaTime;   // no se ve: no corre su tiempo
            for (int i = colaAvisos.Count - 1; i >= 0; i--)
                if (Time.time > colaAvisos[i].caduca) colaAvisos.RemoveAt(i);   // solo los normales (los importantes no caducan)
            if (dialogo || colaAvisos.Count == 0 || Time.time < finAviso) return;
            int mejor = 0;
            for (int i = 1; i < colaAvisos.Count; i++) if (colaAvisos[i].prioridad > colaAvisos[mejor].prioridad) mejor = i;
            var a = colaAvisos[mejor]; colaAvisos.RemoveAt(mejor);
            Presentar(a.texto, a.seg, a.prioridad);
        }

        /// <summary>
        /// Muestra un aviso arriba al centro (lo usan otros sistemas, p. ej. SalidaZona). La prioridad decide qué pasa si
        /// ya hay otro en pantalla: PrioImportante (síntesis registrada, sector restaurado, misiones) desplaza y no se
        /// pierde; PrioNormal espera su turno; PrioAmbiente (eventos de ambiente) se descarta si hay algo en pantalla.
        /// </summary>
        public void MostrarAviso(string texto, float seg = 5f, int prioridad = PrioNormal) { if (tAviso != null) Mostrar(texto, seg, prioridad); }

        public int Vistos => vistos;
        public int Total => puntos != null ? puntos.Length : 0;

        static void Fundir(CanvasGroup g, bool visible)
        {
            if (g == null) return;
            g.alpha = Mathf.MoveTowards(g.alpha, visible ? 1f : 0f, Time.deltaTime * 3f);
        }

        void ActualizarContador()
        {
            tContador.text = "LUGARES  " + vistos + " / " + puntos.Length;
            int i = 0;
            foreach (var p in puntos)
            {
                if (i >= puntitos.Count) break;
                puntitos[i].color = p.descubierto ? p.color : new Color(1f, 1f, 1f, 0.25f);
                i++;
            }
        }


        // ------------------------------------------------------------------ título, fundido, brújula y pausa
        /// <summary>Oscurece la pantalla (lo usa SalidaZona antes de cambiar de escena).</summary>
        public void FundirANegro() { metaNegro = 1f; }

        void ActualizarExtras()
        {
            float dt = Time.unscaledDeltaTime;
            alfaNegro = Mathf.MoveTowards(alfaNegro, metaNegro, dt * 1.2f);
            if (negro != null) { negro.color = new Color(0, 0, 0, alfaNegro); negro.raycastTarget = alfaNegro > 0.9f; }
            if (gTitulo != null) gTitulo.alpha = Mathf.MoveTowards(gTitulo.alpha, Time.time < finTitulo && Time.time > 0.6f ? 1f : 0f, dt * 1.5f);

            // brújula al lugar más cercano sin descubrir
            PuntoInfo mejor = null; float dm = float.MaxValue;
            if (Jugador != null && puntos != null)
                foreach (var p in puntos)
                {
                    if (p == null || p.descubierto) continue;
                    float d = (p.transform.position - Jugador.position).sqrMagnitude;
                    if (d < dm) { dm = d; mejor = p; }
                }
            if (gBrujula != null) gBrujula.alpha = Mathf.MoveTowards(gBrujula.alpha, mejor != null ? 1f : 0f, dt * 2f);
            if (mejor != null && flecha != null)
            {
                var cam = Camera.main;
                var dir = mejor.transform.position - Jugador.position; dir.y = 0;
                float ang = 0f;
                if (cam != null) { var f = cam.transform.forward; f.y = 0; ang = Vector3.SignedAngle(f, dir, Vector3.up); }
                flecha.localRotation = Quaternion.Euler(0, 0, -ang);
                tBrujula.text = "PRÓXIMO LUGAR  ·  " + Mathf.RoundToInt(Mathf.Sqrt(dm)) + " m";
            }

            // pausa con Esc
            bool esc = Entrada.Pausa;
            if (esc && Guardianes.UI.PanelAjustes.EstaAbierto) { Guardianes.UI.PanelAjustes.Cerrar(); return; }
            if (esc && FindFirstObjectByType<Canvas>() != null) Pausar(!pausado);
        }

        void Pausar(bool p)
        {
            if (panelPausa == null) return;
            if (!p && Guardianes.UI.PanelAjustes.EstaAbierto) Guardianes.UI.PanelAjustes.Cerrar();
            pausado = p; panelPausa.SetActive(p); Time.timeScale = p ? 0f : 1f;
            if (p) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (p && Mando.Conectado && EventSystem.current != null)
            {
                var b = panelPausa.GetComponentInChildren<Button>();
                if (b != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
            }
        }

        void OnDestroy() { if (pausado) Time.timeScale = 1f; }

        void ConstruirExtras()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
            var cv = new GameObject("Canvas_Extras", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cv.transform.SetParent(transform, false);
            var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var esc = cv.GetComponent<CanvasScaler>(); esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920, 1080); esc.matchWidthOrHeight = 0.5f;
            var raiz = cv.transform;

            // brújula (debajo del nombre de la zona)
            var b = Panel(raiz, "Brujula", new Vector2(0, 1), new Vector2(40, -140), new Vector2(430, 58), new Color(0, 0, 0, 0.45f));
            gBrujula = b.gameObject.AddComponent<CanvasGroup>(); gBrujula.alpha = 0;
            var fl = Texto(b, "▲", 34, FontStyle.Bold, new Color(0.95f, 0.75f, 0.2f), TextAnchor.MiddleCenter, new Vector2(8, -6), new Vector2(46, 46));
            fl.alignment = TextAnchor.MiddleCenter; flecha = (RectTransform)fl.transform; flecha.pivot = new Vector2(0.5f, 0.5f);
            flecha.anchorMin = flecha.anchorMax = new Vector2(0, 1); flecha.anchoredPosition = new Vector2(31, -29);
            tBrujula = Texto(b, "", 21, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(62, -16), new Vector2(360, 30));

            // título de la zona
            var tz = new GameObject("TituloZona", typeof(RectTransform)); var rtz = (RectTransform)tz.transform; rtz.SetParent(raiz, false);
            rtz.anchorMin = rtz.anchorMax = rtz.pivot = new Vector2(0.5f, 0.5f); rtz.anchoredPosition = new Vector2(0, 160); rtz.sizeDelta = new Vector2(1400, 220);
            gTitulo = tz.AddComponent<CanvasGroup>(); gTitulo.alpha = 0; gTitulo.blocksRaycasts = false;
            tTituloZona = Texto(rtz, zona, 96, FontStyle.Bold, Color.white, TextAnchor.UpperCenter, new Vector2(0, 0), new Vector2(1400, 120));
            tSubZona = Texto(rtz, altitud, 34, FontStyle.Italic, new Color(1, 1, 1, 0.85f), TextAnchor.UpperCenter, new Vector2(0, -120), new Vector2(1400, 50));

            // pantalla negra para los fundidos
            var n = new GameObject("Fundido", typeof(RectTransform), typeof(Image)); var rn = (RectTransform)n.transform; rn.SetParent(raiz, false);
            rn.anchorMin = Vector2.zero; rn.anchorMax = Vector2.one; rn.offsetMin = rn.offsetMax = Vector2.zero;
            negro = n.GetComponent<Image>(); negro.color = Color.black;

            // pausa: presentación de mapa de expedición (Guardianes.UI.PausaExpedicion). Mismas acciones que antes
            // (Continuar, Menú principal, Ajustes, Salir) y Cuaderno, que abre la bitácora/cuaderno existente como la tecla J.
            panelPausa = Guardianes.UI.PausaExpedicion.Construir(raiz, SceneManager.GetActiveScene().name,
                () => Pausar(false),
                () => { Pausar(false); Guardianes.UI.Bitacora.AbrirDesdePausa(); },
                () => { Time.timeScale = 1f; SceneManager.LoadScene(0); },
                () => Guardianes.UI.PanelAjustes.Abrir(() =>
                {
                    var b = panelPausa != null ? panelPausa.GetComponentInChildren<Button>() : null;
                    if (b != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
                }),
                () => Application.Quit());
            panelPausa.SetActive(false);
        }

        void Boton(Transform padre, string s, Vector2 pos, Color c, UnityEngine.Events.UnityAction accion)
        {
            var go = new GameObject("Boton_" + s, typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(360, 72);
            go.GetComponent<Image>().color = c; go.GetComponent<Button>().onClick.AddListener(accion);
            var t = Texto(rt, s, 28, FontStyle.Bold, new Color(0.06f, 0.07f, 0.1f), TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(360, 72));
            var sh = t.GetComponent<Shadow>(); if (sh != null) sh.enabled = false;
        }

        // ------------------------------------------------------------------ construcción de la UI
        void Construir()
        {
            var cv = new GameObject("Canvas_Recorrido", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var esc = cv.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920, 1080); esc.matchWidthOrHeight = 0.5f;
            var raiz = cv.transform;

            // zona (arriba izquierda)
            var z = Panel(raiz, "Zona", new Vector2(0, 1), new Vector2(40, -36), new Vector2(430, 92), new Color(0, 0, 0, 0.45f));
            Barra(z, new Vector2(0, 0), new Vector2(8, 92), new Color(0.95f, 0.75f, 0.2f));
            Texto(z, zona, 34, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(26, -10), new Vector2(400, 44));
            Texto(z, altitud, 22, FontStyle.Normal, new Color(1, 1, 1, 0.75f), TextAnchor.UpperLeft, new Vector2(26, -52), new Vector2(400, 30));

            // contador (arriba derecha)
            var c = Panel(raiz, "Contador", new Vector2(1, 1), new Vector2(-40, -36), new Vector2(360, 92), new Color(0, 0, 0, 0.45f));
            tContador = Texto(c, "", 28, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(22, -10), new Vector2(330, 40));
            for (int i = 0; i < puntos.Length; i++)
            {
                var d = new GameObject("Punto" + i, typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)d.transform; rt.SetParent(c, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(24 + i * 44, -56); rt.sizeDelta = new Vector2(30, 18);
                puntitos.Add(d.GetComponent<Image>());
            }
            ActualizarContador();

            // aliento (abajo izquierda)
            var a = Panel(raiz, "Aliento", new Vector2(0, 0), new Vector2(40, 40), new Vector2(340, 62), new Color(0, 0, 0, 0.45f));
            gAliento = a.gameObject.AddComponent<CanvasGroup>(); gAliento.alpha = 0;
            Texto(a, "ALIENTO", 20, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(18, -6), new Vector2(200, 26));
            Barra(a, new Vector2(18, 12), new Vector2(304, 16), new Color(1, 1, 1, 0.15f));
            barraAliento = Barra(a, new Vector2(18, 12), new Vector2(304, 16), new Color(0.55f, 0.85f, 1f));
            barraAliento.type = Image.Type.Filled; barraAliento.fillMethod = Image.FillMethod.Horizontal;
            barraAliento.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);

            // tarjeta de dato (abajo centro)
            var t = Panel(raiz, "Tarjeta", new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(1000, 190), new Color(0.05f, 0.06f, 0.08f, 0.82f));
            gTarjeta = t.gameObject.AddComponent<CanvasGroup>(); gTarjeta.alpha = 0;
            franja = Barra(t, new Vector2(0, 0), new Vector2(14, 190), Color.white);
            tCifra = Texto(t, "", 58, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 0), new Vector2(290, 190));
            tCifra.resizeTextMaxSize = 58; tCifra.resizeTextMinSize = 26; tCifra.resizeTextForBestFit = true;
            tTitulo = Texto(t, "", 32, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(330, -18), new Vector2(650, 42));
            tTexto = Texto(t, "", 24, FontStyle.Normal, new Color(1, 1, 1, 0.92f), TextAnchor.UpperLeft, new Vector2(330, -64), new Vector2(650, 84));
            tFuente = Texto(t, "", 17, FontStyle.Italic, new Color(1, 1, 1, 0.55f), TextAnchor.LowerLeft, new Vector2(330, -150), new Vector2(650, 28));

            // aviso (centro arriba)
            var av = Panel(raiz, "Aviso", new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1100, 70), new Color(0.6f, 0.12f, 0.1f, 0.85f));
            gAviso = av.gameObject.AddComponent<CanvasGroup>(); gAviso.alpha = 0;
            tAviso = Texto(av, "", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, new Vector2(20, 0), new Vector2(1060, 70));

            // controles (abajo centro, al inicio)
            var ct = Panel(raiz, "Controles", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1000, 50), new Color(0, 0, 0, 0.45f));
            gControles = ct.gameObject.AddComponent<CanvasGroup>();
            tControles = Texto(ct, "WASD moverse  ·  Shift correr  ·  Espacio saltar  ·  Mouse mirar  ·  Rueda acercar  ·  Esc cursor  ·  Mantén F1: HUD completo",
                20, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(10, 0), new Vector2(980, 50));
        }

        static RectTransform Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color fondo)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = ancla; rt.pivot = ancla;
            rt.anchoredPosition = pos; rt.sizeDelta = tam;
            go.GetComponent<Image>().color = fondo;
            return rt;
        }

        static Image Barra(Transform padre, Vector2 pos, Vector2 tam, Color col)
        {
            var go = new GameObject("Barra", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = pos; rt.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = col; return im;
        }

        Text Texto(Transform padre, string s, int tam, FontStyle estilo, Color col, TextAnchor al, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            if (al == TextAnchor.MiddleCenter && caja.y >= 50) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0.5f); pos.y = 0; }
            rt.anchoredPosition = pos; rt.sizeDelta = caja;
            var t = go.GetComponent<Text>();
            t.font = fuente; t.text = s; t.fontSize = tam; t.fontStyle = estilo; t.color = col; t.alignment = al;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sombra = go.AddComponent<Shadow>(); sombra.effectColor = new Color(0, 0, 0, 0.6f); sombra.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}
