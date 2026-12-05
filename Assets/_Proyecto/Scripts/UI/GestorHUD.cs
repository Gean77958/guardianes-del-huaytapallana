using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// <summary>
    /// Lo que una misión le cuenta al HUD (objetivo actual, progreso y si tiene una ventana abierta).
    /// La implementa, por ejemplo, la misión de la Zona 2; el GestorHUD la busca sola.
    /// </summary>
    public interface IEstadoHUD
    {
        bool VentanaAbierta { get; }
        string Objetivo { get; }
        bool TieneDestino { get; }
        Vector3 Destino { get; }
        string Progreso { get; }
        float ProgresoNormalizado { get; }
        /// <summary>Cambia cada vez que hay un avance (para desplegar un momento la lista de la misión).</summary>
        int Version { get; }
    }

    /// <summary>
    /// Ordena el HUD de las zonas sin tocar los scripts que lo crean ni su lógica: cada panel queda dentro de un
    /// envoltorio propio (RectTransform a pantalla completa + CanvasGroup) y se le cambian anclas, tamaño y tamaño de
    /// letra. Los sistemas siguen escribiendo en sus textos y CanvasGroups como siempre.
    ///
    /// Distribución (referencia 1920×1080, margen seguro de 32 px, todo anclado a su esquina o borde):
    ///   HUD NORMAL (mínimo): la cinta de brújula con el destino en ámbar y, un momento, el nombre del objetivo; el
    ///                Puntaje de conservación al empezar y tras cada cambio; avisos y fichas cuando ocurre algo; todo lo
    ///                demás se recoge. HUD COMPLETO: mientras se mantiene F1 (teclado) o RT (mando), ambos en Entrada.Ayuda,
    ///                aparecen además la zona, el puntaje, los metros al objetivo de la misión, el minimapa (aunque M lo
    ///                haya soltado), LUGARES · ESPECIES, la lista de la misión,
    ///                la checklist de la zona, el panel del sector y los controles; al soltar F1 vuelve al mínimo.
    ///   arriba izq.  la expedición en una línea sin caja (zona · altitud, solo al empezar o con F1); debajo, el
    ///                Puntaje de conservación y su motivo; luego la parada (Puna) o la lista de la misión (Laderas, un
    ///                momento tras cada avance o F1)
    ///   arriba centro el instrumento de rumbo: cinta de brújula que gira con la cámara, el destino marcado en ella
    ///                (o una flecha en el borde si queda fuera de la vista) y la tarea con su icono y distancia
    ///                (fusiona «PRÓXIMO LUGAR» y el objetivo de la misión); los avisos, justo debajo
    ///   arriba der.  minimapa (al 84 %) y debajo un panel compacto LUGARES · ESPECIES; luego la tarjeta de especie
    /// Los paneles usan veladuras difuminadas (EstiloExpedicion.Velo), no cajas con borde.
    ///   abajo centro controles (solo los primeros 20 s o con F1), tarjeta de dato, mensaje de depósito e
    ///                indicaciones de tecla apiladas (nunca una encima de otra)
    ///   abajo der.   «LLEVAS» solo cuando se carga algo
    /// Con un diálogo o una ventana de misión abierta solo quedan el diálogo y la salud atenuada.
    /// Una sola familia (Inter, vía GestorFuente) y tres tamaños: 30, 22 y 16.
    /// Se activa en las tres zonas del juego y en las escenas de prueba de Gean (prefijo «Carlos_»).
    /// Columna izquierda: objetivo actual, lista de la misión, checklist de la zona (un momento tras cada cambio
    /// o con F1) y panel del sector; se apilan sin taparse según lo que esté visible.
    /// </summary>
    public class GestorHUD : MonoBehaviour
    {
        public static readonly string[] PrefijosEscena = { "Carlos_", "Zona" };
        public const float Margen = 32f;
        public const int TGrande = 30, TMedio = 22, TPequeno = 16;
        public const float SegundosControles = 20f, SegundosListaMision = 7f;
        /// <summary>HUD normal: cuánto se ve el nombre del objetivo bajo la brújula tras cambiar, el puntaje tras variar y
        /// la línea de zona al entrar.</summary>
        public const float SegundosNombreObjetivo = 10f, SegundosPuntaje = 7f, SegundosZona = 12f;
        /// <summary>Alto del instrumento de rumbo con solo la cinta (sin nombre del objetivo).</summary>
        public const float AltoCinta = 46f;
        /// <summary>El avance de la misión («2 / 3» y su barra) bajo el nombre del objetivo repetía la lista de la misión: no se dibuja.</summary>
        const bool ProgresoMisionEnRumbo = false;
        /// <summary>Se mantiene F1: HUD completo.</summary>
        public bool HudCompleto { get; private set; }

        public static GestorHUD Instancia { get; private set; }
        /// <summary>Hay un diálogo o una ventana de misión abierta (modo «solo diálogo»).</summary>
        public bool ModoDialogo { get; private set; }
        public string TextoObjetivo => tObjetivo != null ? tObjetivo.text : "";
        public string TextoProgreso => tLugares != null ? tLugares.text + " | " + tEspecies.text : "";

        static readonly Color Ambar = new Color(0.95f, 0.75f, 0.2f), Fondo = new Color(0.03f, 0.04f, 0.06f, 0.62f);

        class Gestionado
        {
            public string clave; public RectTransform panel; public CanvasGroup envoltura;
            public float meta = 1f; public bool listo;
        }
        readonly Dictionary<string, Gestionado> g = new Dictionary<string, Gestionado>();
        readonly HashSet<Text> textosAjustados = new HashSet<Text>();
        readonly List<RectTransform> avisosTecla = new List<RectTransform>();

        RectTransform pObjetivo, pProgreso, barraMision; Image rellenoMision;
        Text tZona, tObjetivo, tMision, tLugares, tEspecies;
        CanvasGroup gObjetivo, gProgreso;
        IEstadoHUD estado; float proximaBusqueda, finLista; int versionVista = int.MinValue;
        Text tBrujula; RectTransform flechaBrujula; CanvasGroup gBrujula; CanvasGroup gControlesInterno;
        float finNombre, finPuntaje, nombreAlfa = 1f, zonaAlfa = 1f; int decimasPuntaje = int.MinValue;

        // ------------------------------------------------------------------ arranque
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            if (!EscenaGestionada(SceneManager.GetActiveScene().name)) return;
            if (FindFirstObjectByType<RecorridoHUD>() == null || FindFirstObjectByType<GestorHUD>() != null) return;
            new GameObject("GestorHUD (runtime)").AddComponent<GestorHUD>();
        }

        public static bool EscenaGestionada(string escena)
        {
            foreach (var p in PrefijosEscena) if (escena.StartsWith(p)) return true;
            return false;
        }

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Start() { ConstruirPropios(); }

        // ------------------------------------------------------------------ bucle
        void LateUpdate()
        {
            if (Time.unscaledTime >= proximaBusqueda)
            {
                proximaBusqueda = Time.unscaledTime + 0.5f;
                Buscar();
                AjustarTextos();
                if (estado == null || (estado as Object) == null) estado = BuscarEstado();
                else if (!(estado is MisionDeshielo) && MisionDeshielo.Instancia != null) estado = MisionDeshielo.Instancia;   // la misión conserva su panel de progreso
            }

            bool f1 = F1();
            HudCompleto = f1;
            ModoDialogo = DialogoAbierto() || CuadernoExpedicion.AbiertoAhora || (estado != null && (estado as Object) != null && estado.VentanaAbierta);
            bool d = ModoDialogo;
            bool hayMision = estado != null && (estado as Object) != null;
            if (hayMision && estado.Version != versionVista)
            {
                if (versionVista != int.MinValue || !string.IsNullOrEmpty(estado.Progreso)) finLista = Time.unscaledTime + SegundosListaMision;
                versionVista = estado.Version;
            }

            // reemplazados por paneles propios: siempre ocultos
            Meta("zona", 0f); Meta("brujula", 0f); Meta("contador", 0f); Meta("especiesContador", 0f);
            // el Puntaje de conservación se ve al empezar y unos segundos tras cada variación (o con F1); modo diálogo: atenuado
            var puntaje = IndiceSalud.Instancia;
            if (puntaje != null)
            {
                int dec = Mathf.FloorToInt(puntaje.Valor * 10f);
                if (dec != decimasPuntaje) { if (decimasPuntaje != int.MinValue) finPuntaje = Time.unscaledTime + SegundosPuntaje; decimasPuntaje = dec; }
            }
            bool verPuntaje = f1 || Time.timeSinceLevelLoad < SegundosPuntaje + 3f || Time.unscaledTime < finPuntaje;
            // Fase UI: en el HUD normal el puntaje queda siempre a la vista en un tono neutro (más presente unos segundos tras
            // cada variación); con el cuaderno o un diálogo abiertos se oculta para no asomar por encima de ellos.
            Meta("salud", d ? 0f : (verPuntaje ? 1f : 0.8f));
            // el minimapa decide su propia visibilidad (MiniMapa.Visible: fijado con M o F1/RT mantenido): aquí solo se oculta en modo diálogo
            Meta("minimapa", !d && MiniMapa.Instancia != null && MiniMapa.Instancia.Visible ? 1f : 0f);
            foreach (var k in new[] { "motivo", "aviso", "tarjeta", "mensaje", "aliento", "especiesTarjeta", "misionToast", "visor" })
                Meta(k, d ? 0f : 1f);
            Meta("carga", !d && Cargando() ? 1f : 0f);
            bool controles = !d && (Time.timeSinceLevelLoad < SegundosControles || f1);
            Meta("controles", controles ? 1f : 0f);
            if (gControlesInterno != null && controles) gControlesInterno.alpha = 1f;   // RecorridoHUD la apaga a los 12 s
            Meta("misionPanel", !d && hayMision && !string.IsNullOrEmpty(estado.Progreso) && (Time.unscaledTime < finLista || f1) ? 1f : 0f);
            foreach (var k in new[] { "indicacionRecolector", "indicacionMision", "indicacionHallazgo", "pistaGuia", "observar", "hallazgoTarjeta" }) Meta(k, d ? 0f : 1f);
            // el panel del sector aparece cuando cambia (nuevo sector o avance) y se retira solo: pantalla limpia
            string firmaS = FirmaSector();
            if (firmaS != firmaSector) { firmaSector = firmaS; finSector = Time.unscaledTime + 9f; }
            Meta("sector", !d && (Time.unscaledTime < finSector || f1) ? 1f : 0f);
            string firma = FirmaObjetivos();
            if (firma != firmaObjetivos) { firmaObjetivos = firma; finObjetivos = Time.unscaledTime + SegundosObjetivos; }
            // Fase UI: el HUD normal ya no muestra la checklist completa; solo el objetivo actual en una línea
            // (IdentidadExpedicion). La checklist completa queda para el HUD completo (F1 / RT). La firma y su temporizador
            // se conservan: un cambio en la checklist resalta el objetivo actual unos segundos más.
            Meta("objetivosLista", !d && f1 ? 1f : 0f);
            Meta("objetivoActual", !d && !f1 ? (Time.unscaledTime < finObjetivos ? 1f : 0.82f) : 0f);

            // al abrir un diálogo lo demás se oculta al instante (el diálogo entra deslizándose y no debe cruzarse con
            // nada); el resto de cambios se funden suavemente
            float dt = Time.unscaledDeltaTime * 4f;
            float Hacia(float a, float meta) => d && meta < a ? meta : Mathf.MoveTowards(a, meta, dt);
            foreach (var x in g.Values)
                if (x.envoltura != null) x.envoltura.alpha = Hacia(x.envoltura.alpha, x.meta);
            if (gObjetivo != null) gObjetivo.alpha = Hacia(gObjetivo.alpha, d ? 0f : 1f);
            if (tZona != null && gObjetivo != null) tZona.canvasRenderer.SetAlpha(gObjetivo.alpha * zonaAlfa);   // la línea de zona se recoge con el rumbo
            if (gProgreso != null) gProgreso.alpha = Hacia(gProgreso.alpha, !d && f1 ? 1f : 0f);   // LUGARES · ESPECIES: solo HUD completo
            zonaAlfa = Mathf.MoveTowards(zonaAlfa, f1 || Time.timeSinceLevelLoad < SegundosZona ? 1f : 0f, Time.unscaledDeltaTime / 0.5f);

            OcultarNumerosFlotantes();
            ApilarAvisosDeTecla();
            ActualizarObjetivo(hayMision);
            ApilarColumnaIzquierda();
            ActualizarProgreso();
        }

        string firmaSector = ""; float finSector;
        string FirmaSector()
        {
            if (!g.TryGetValue("sector", out var x) || x.envoltura == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var t in x.envoltura.GetComponentsInChildren<UnityEngine.UI.Text>(true)) sb.Append(t.text).Append('|');
            return sb.ToString();
        }

        void Meta(string clave, float a) { if (g.TryGetValue(clave, out var x)) x.meta = a; }

        public const float SegundosObjetivos = 8f;
        string firmaObjetivos = ""; float finObjetivos;
        Text[] textosObjetivos;

        /// Cambia cuando la checklist de la zona cambia (se marca algo o cambia el objetivo actual).
        string FirmaObjetivos()
        {
            if (!g.TryGetValue("objetivosLista", out var x) || x.panel == null) return "";
            if (textosObjetivos == null || textosObjetivos.Length == 0) textosObjetivos = x.panel.GetComponentsInChildren<Text>(true);
            var sb = new System.Text.StringBuilder();
            foreach (var t in textosObjetivos) if (t != null && !t.text.Contains(" m.") && !t.text.Contains(" m ")) sb.Append(t.text.Length).Append(t.color.g > 0.8f && t.color.r < 0.6f ? 'v' : '.');
            return sb.ToString();
        }

        /// Un panel entra en la pila cuando su opacidad supera 0,05 y sale cuando baja de 0,01; entre ambos conserva su
        /// estado, así que el espacio no se reserva y libera a saltos mientras se funde.
        const float UmbralEntra = 0.05f, UmbralSale = 0.01f;
        readonly HashSet<string> columnaVisible = new HashSet<string>();

        /// Columna izquierda bajo la línea de zona: puntaje y su motivo, lista de la misión, su aviso, checklist de la zona
        /// y panel del sector. Solo ocupan sitio los visibles, así que ya no quedan huecos ni el motivo pisa a la lista.
        void ApilarColumnaIzquierda()
        {
            float y = Margen + 30f;
            foreach (var k in new[] { "salud", "motivo", "objetivoActual", "misionPanel", "misionToast", "objetivosLista", "sector" })
            {
                if (!g.TryGetValue(k, out var x) || x.panel == null) continue;
                var r = x.panel;
                var cgp = r.GetComponent<CanvasGroup>();
                float interna = cgp != null ? cgp.alpha : 1f;
                float externa = x.envoltura != null ? Mathf.Max(x.envoltura.alpha, x.meta) : 1f;
                float alfa = interna * externa;
                bool visible = columnaVisible.Contains(k);
                if (!r.gameObject.activeSelf) visible = false;
                else if (!visible && alfa > UmbralEntra) visible = true;
                else if (visible && alfa < UmbralSale) visible = false;
                if (visible) columnaVisible.Add(k); else columnaVisible.Remove(k);
                if (!visible) continue;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = new Vector2(Margen, -y);
                y += r.sizeDelta.y + 10f;
            }
        }

        // ------------------------------------------------------------------ búsqueda y distribución
        void Buscar()
        {
            Tomar("zona", Hijo("Canvas_Recorrido", "Zona"), null);
            Tomar("contador", Hijo("Canvas_Recorrido", "Contador"), null);
            Tomar("brujula", Hijo("Canvas_Extras", "Brujula"), r =>
            {
                gBrujula = r.GetComponent<CanvasGroup>();
                foreach (var t in r.GetComponentsInChildren<Text>(true)) { if (t.text == "▲") flechaBrujula = (RectTransform)t.transform; else tBrujula = t; }
            });
            Tomar("especiesContador", Hijo("UI_GuiaEspecies", "Panel", 0), null);

            // columna izquierda: el estado del ecosistema bajo la línea de la expedición, y el motivo debajo
            Tomar("salud", Hijo("Canvas_Mecanicas", "Salud"), r =>
            {
                Poner(r, new Vector2(0f, 1f), new Vector2(Margen, -YSalud), new Vector2(400f, AltoSalud));
                var hijos = Hijos(r);
                if (hijos.Count >= 4)
                {
                    Caja(hijos[0], new Vector2(16f, -8f), new Vector2(368f, 20f));
                    Caja(hijos[1], new Vector2(16f, -30f), new Vector2(368f, 24f));
                    Caja(hijos[2], new Vector2(16f, 12f), new Vector2(368f, 8f));
                    Caja(hijos[3], new Vector2(16f, 12f), new Vector2(368f, 8f));
                }
                EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.55f);
                Tamanos(r, TPequeno);
            });
            Tomar("motivo", Hijo("Canvas_Mecanicas", "Motivo"), r =>
            {
                // más ancho que la columna: los motivos largos («Restos de comida sigue tirado junto a la laguna») caben
                // en una línea y no bajan sobre la ficha de la parada
                Poner(r, new Vector2(0f, 1f), new Vector2(Margen, -YMotivo), new Vector2(600f, 30f));
                foreach (var t in Textos(r))
                {
                    Caja((RectTransform)t.transform, new Vector2(14f, -3f), new Vector2(572f, 24f));
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                EstiloExpedicion.Veladura(r.GetComponent<Image>(), 0.45f);
                Tamanos(r, TPequeno);
            });
            // avisos: centrados bajo el instrumento de rumbo (la «y» la fija ActualizarObjetivo)
            Tomar("aviso", Hijo("Canvas_Recorrido", "Aviso"), r =>
            {
                Poner(r, new Vector2(0.5f, 1f), new Vector2(0f, -(Margen + AltoRumbo + 6f)), new Vector2(760f, 56f));
                foreach (var t in Textos(r)) ((RectTransform)t.transform).sizeDelta = new Vector2(720f, 56f);
                Tamanos(r, TMedio);
            });

            // arriba a la derecha: minimapa algo más pequeño (no debe competir con el paisaje), progreso y especie nueva
            Tomar("minimapa", Hijo("UI_Minimapa", "Borde"), r => { r.anchoredPosition = new Vector2(-Margen, -Margen); r.localScale = Vector3.one * EscalaMinimapa; });
            Tomar("especiesTarjeta", Hijo("UI_GuiaEspecies", "Panel", 1), r =>
            {
                // 300 px de alto: el dato (22 px, hasta 4 líneas) y la fuente (16 px, hasta 2) ya no se pisan
                Poner(r, new Vector2(1f, 1f), new Vector2(-Margen, -(YProgreso + 72f + 16f)), new Vector2(560f, 300f));
                var ts = Textos(r);
                if (ts.Count >= 5) Caja((RectTransform)ts[4].transform, new Vector2(24f, -246f), new Vector2(520f, 44f));
                if (ts.Count >= 5) ts[4].alignment = TextAnchor.UpperLeft;
            });

            // abajo
            Tomar("controles", Hijo("Canvas_Recorrido", "Controles"), r =>
            {
                // 940 px de ancho: termina en x = 1430, antes de «LLEVAS» (desde x = 1448)
                Poner(r, new Vector2(0.5f, 0f), new Vector2(0f, Margen), new Vector2(940f, 46f));
                foreach (var t in Textos(r)) ((RectTransform)t.transform).sizeDelta = new Vector2(920f, 46f);
                gControlesInterno = r.GetComponent<CanvasGroup>();
                Tamanos(r, TPequeno);
                foreach (var t in Textos(r)) t.horizontalOverflow = HorizontalWrapMode.Overflow;   // una sola línea (antes partía «completo»)
            });
            Tomar("tarjeta", Hijo("Canvas_Recorrido", "Tarjeta"), r =>
            {
                Poner(r, new Vector2(0.5f, 0f), new Vector2(0f, Margen + 64f), new Vector2(940f, 190f));
                foreach (var t in Textos(r))
                {
                    t.resizeTextForBestFit = false;
                    var rt = (RectTransform)t.transform;
                    if (rt.anchoredPosition.x >= 300f) rt.sizeDelta = new Vector2(590f, rt.sizeDelta.y);   // título, texto y fuente
                }
            });
            Tomar("mensaje", Hijo("Canvas_Mecanicas", "Mensaje"), r => {
                Poner(r, new Vector2(0.5f, 0f), new Vector2(0f, Margen + 268f), new Vector2(940f, 150f));
                foreach (var t in Textos(r)) ((RectTransform)t.transform).sizeDelta = new Vector2(890f, ((RectTransform)t.transform).sizeDelta.y);
            });
            Tomar("aliento", Hijo("Canvas_Recorrido", "Aliento"), r => r.anchoredPosition = new Vector2(Margen, Margen));
            Tomar("carga", Hijo("Canvas_Mecanicas", "Carga"), r =>
            {
                Poner(r, new Vector2(1f, 0f), new Vector2(-Margen, Margen), new Vector2(440f, 176f));
                var ts = Textos(r);
                if (ts.Count >= 2) Caja((RectTransform)ts[ts.Count - 1].transform, new Vector2(24f, -132f), new Vector2(404f, 40f));   // ayuda: cabe en 2 líneas
                Tamanos(r, 0);
                if (ts.Count >= 2) ts[ts.Count - 1].fontSize = TPequeno;
            });

            // indicaciones de tecla: se apilan desde abajo, centradas
            Tomar("indicacionRecolector", Hijo("Canvas_Mecanicas", "Indicacion"), null);
            Tomar("indicacionMision", Hijo("Canvas_MisionDeshielo", "Indicacion_Mision"), null);
            Tomar("pistaGuia", HijoPorPrefijo("UI_Pista_", "Pista"), null);

            Tomar("visor", Hijo("Canvas_MisionDeshielo", "Visor"), r =>
            {
                Poner(r, new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), new Vector2(520f, 260f));
                foreach (var t in Textos(r)) t.enabled = false;   // «OBSERVANDO…» repetía la indicación de tecla
            });

            // checklist de la zona (ObjetivosZona) y misiones por sector (HUDSectores): columna izquierda
            Tomar("objetivosLista", Hijo("Canvas_Objetivos", "Objetivos"), r => { Tamanos(r, 0); textosObjetivos = null; });
            // (integracion) el panel del sector se apila en ApilarColumnaIzquierda (su tamaño lo pone HUDSectores) y la
            // indicación «Mantén E · Observar cóndor» es «observar», apilada con las indicaciones de tecla
            Tomar("sector", Hijo("Canvas_Sectores", "Panel_Sector"), r => Tamanos(r, 0));
            Tomar("objetivoActual", Hijo("UI_Identidad", "ObjetivoActual"), null);
            Tomar("observar", Hijo("Canvas_Sectores", "Panel_Observar"), null);
            // hallazgos opcionales: tarjeta a la derecha (bajo la tarjeta de especie) e indicación apilada abajo
            Tomar("indicacionHallazgo", Hijo("Canvas_Hallazgos", "Indicacion"), null);
            Tomar("hallazgoTarjeta", Hijo("Canvas_Hallazgos", "Tarjeta"), r => Tamanos(r, 0));

            // lista de la misión: bajo el panel de objetivo, solo un momento tras cada avance (o con F1)
            Tomar("misionPanel", Hijo("Canvas_MisionDeshielo", "Panel_Mision"), r =>
            {
                // con las líneas a 16 px basta un panel de 200 px: el pie sube y la franja se acorta
                Poner(r, new Vector2(0f, 1f), new Vector2(Margen, -YParada), new Vector2(480f, 200f));
                foreach (var h in Hijos(r))
                {
                    if (h.name == "Franja") h.sizeDelta = new Vector2(h.sizeDelta.x, 200f);
                    if (h.GetComponent<Text>() != null && h.anchoredPosition.y < -200f) h.anchoredPosition = new Vector2(h.anchoredPosition.x, -170f);
                }
            });
            Tomar("misionToast", Hijo("Canvas_MisionDeshielo", "Toast_Bitacora"), r =>
                Poner(r, new Vector2(0f, 1f), new Vector2(Margen, -(YParada + 200f + 8f)), new Vector2(480f, 40f)));

            // el diálogo se queda donde lo pone DialogoGuia (y = 40: ya dentro del margen); solo sus tamaños de letra
            var dlg = HijoPorPrefijo("UI_Dialogo_", "Panel");
            if (dlg != null) Tamanos(dlg, 0);
            // resultados (Tab): sigue en su sitio y con su lógica; solo se redondean sus tamaños de letra
            var kpis = Hijo("Canvas_Mecanicas", "KPIs");
            if (kpis != null) Tamanos(kpis, 0);
        }

        /// Envuelve un panel (una sola vez) y le aplica su distribución.
        void Tomar(string clave, RectTransform panel, System.Action<RectTransform> distribuir)
        {
            if (panel == null) return;
            if (g.TryGetValue(clave, out var x) && x.panel == panel && x.listo) return;
            x = new Gestionado { clave = clave, panel = panel };
            var env = new GameObject("GH_" + clave, typeof(RectTransform), typeof(CanvasGroup));
            var re = (RectTransform)env.transform;
            re.SetParent(panel.parent, false);
            re.SetSiblingIndex(panel.GetSiblingIndex());
            re.anchorMin = Vector2.zero; re.anchorMax = Vector2.one; re.offsetMin = re.offsetMax = Vector2.zero;
            panel.SetParent(re, false);
            x.envoltura = env.GetComponent<CanvasGroup>();
            x.envoltura.blocksRaycasts = false; x.envoltura.interactable = false;
            distribuir?.Invoke(panel);
            x.listo = true;
            g[clave] = x;
            if (clave.StartsWith("indicacion") || clave == "pistaGuia" || clave == "observar") avisosTecla.Add(panel);
        }

        /// Indicaciones de tecla (recolector, misión, «T · hablar»): las visibles se apilan sin taparse.
        void ApilarAvisosDeTecla()
        {
            float y = Margen + 268f + 150f + 12f;   // justo encima del mensaje de depósito
            foreach (var r in avisosTecla)
            {
                if (r == null) continue;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
                r.anchoredPosition = new Vector2(0f, y);
                if (AlfaEfectiva(r) > 0.05f) y += r.sizeDelta.y + 10f;
            }
        }

        /// Los números flotantes de PopupIndice («−0.5») suben hasta la barra de salud y la pisan; el panel «Motivo»,
        /// justo debajo de la barra, ya muestra el mismo cambio con su motivo. Se ocultan (el destello de pantalla queda).
        Transform lienzoPopups;
        void OcultarNumerosFlotantes()
        {
            if (lienzoPopups == null)
            {
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas && c.name == "UI_PopupIndice") { lienzoPopups = c.transform; break; }
                if (lienzoPopups == null) return;
            }
            foreach (Transform h in lienzoPopups)
            {
                if (h.name != "Pop") continue;
                var cg = h.GetComponent<CanvasGroup>(); if (cg == null) cg = h.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
            }
        }

        static float AlfaEfectiva(Transform t)
        {
            float a = 1f;
            for (; t != null; t = t.parent) { var cg = t.GetComponent<CanvasGroup>(); if (cg != null) a *= cg.alpha; if (!t.gameObject.activeSelf) return 0f; }
            return a;
        }

        // ------------------------------------------------------------------ paneles propios
        void ConstruirPropios()
        {
            var cv = new GameObject("Canvas_GestorHUD", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 14;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f); sc.matchWidthOrHeight = 0.5f;
            var hud = FindFirstObjectByType<RecorridoHUD>();

            // arriba a la izquierda: la expedición, en una línea sin caja (dato de contexto, no un panel)
            tZona = Texto(cv.transform, TPequeno, true, new Vector2(Margen, -Margen), new Vector2(520f, 22f));
            tZona.color = EstiloExpedicion.Ocre;
            tZona.text = hud != null ? (hud.zona + "   ·   " + hud.altitud).ToUpperInvariant() : "";

            // arriba al centro: el instrumento de rumbo (cinta de brújula + objetivo). Es el elemento de orientación
            // principal: la cinta gira con la cámara, el destino se marca sobre ella y debajo va la tarea con su icono.
            pObjetivo = Panel(cv.transform, "Rumbo", new Vector2(0.5f, 1f), new Vector2(0f, -(Margen - 8f)), new Vector2(AnchoRumbo, AltoRumbo));
            EstiloExpedicion.Veladura(pObjetivo.GetComponent<Image>(), 0.5f);
            gObjetivo = pObjetivo.gameObject.AddComponent<CanvasGroup>();
            ConstruirCinta(pObjetivo);

            lineaObjetivo = new GameObject("Linea_Objetivo", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            lineaObjetivo.SetParent(pObjetivo, false);
            lineaObjetivo.anchorMin = lineaObjetivo.anchorMax = lineaObjetivo.pivot = new Vector2(0.5f, 1f);
            lineaObjetivo.anchoredPosition = new Vector2(0f, -YLinea); lineaObjetivo.sizeDelta = new Vector2(AnchoRumbo, 32f);
            gLinea = lineaObjetivo.GetComponent<CanvasGroup>();
            iconoObjetivo = Icono(lineaObjetivo, "Punto", 26f, EstiloExpedicion.Ocre);
            tObjetivo = Texto(lineaObjetivo, TMedio, true, Vector2.zero, new Vector2(AnchoRumbo - 60f, 30f));
            tObjetivo.color = EstiloExpedicion.Crema;

            tMision = Texto(pObjetivo, TPequeno, false, new Vector2(0f, 0f), new Vector2(AnchoRumbo - 80f, 20f));
            tMision.rectTransform.anchorMin = tMision.rectTransform.anchorMax = tMision.rectTransform.pivot = new Vector2(0.5f, 1f);
            tMision.rectTransform.anchoredPosition = new Vector2(0f, -(YLinea + 36f));
            tMision.alignment = TextAnchor.UpperCenter; tMision.color = new Color(1f, 1f, 1f, 0.8f);
            barraMision = Panel(pObjetivo, "Barra", new Vector2(0.5f, 1f), new Vector2(0f, -(YLinea + 60f)), new Vector2(AnchoRumbo - 120f, 4f));
            barraMision.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
            var rr = Panel(barraMision, "Relleno", new Vector2(0f, 0f), Vector2.zero, new Vector2(AnchoRumbo - 120f, 4f));
            rellenoMision = rr.GetComponent<Image>(); rellenoMision.color = EstiloExpedicion.Glaciar;
            rellenoMision.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            rellenoMision.type = Image.Type.Filled; rellenoMision.fillMethod = Image.FillMethod.Horizontal;

            // arriba a la derecha, bajo el minimapa: LUGARES · ESPECIES
            pProgreso = Panel(cv.transform, "Progreso", new Vector2(1f, 1f), new Vector2(-Margen, -YProgreso), new Vector2(240f, 72f));
            EstiloExpedicion.Veladura(pProgreso.GetComponent<Image>(), 0.5f);
            gProgreso = pProgreso.gameObject.AddComponent<CanvasGroup>();
            tLugares = Texto(pProgreso, TPequeno, true, new Vector2(16f, -10f), new Vector2(210f, 24f));
            tEspecies = Texto(pProgreso, TPequeno, true, new Vector2(16f, -40f), new Vector2(210f, 24f));
        }

        // ------------------------------------------------------------------ instrumento de rumbo
        public const float AnchoRumbo = 560f, AltoRumbo = 92f, AnchoCinta = 480f, GradosCinta = 150f, YLinea = 46f;
        /// Columna izquierda: zona (32), salud (62, 76 de alto), motivo (144, 30) y parada o misión desde y = 182.
        public const float YSalud = Margen + 30f, AltoSalud = 76f, YMotivo = YSalud + AltoSalud + 6f, YParada = YMotivo + 38f;
        const float EscalaMinimapa = 0.84f;
        const float YProgreso = Margen + 260f * EscalaMinimapa + 40f;

        static readonly string[] Rumbos = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
        readonly List<(RectTransform r, float grados)> marcasCinta = new List<(RectTransform, float)>();
        RectTransform cinta, marcador, lineaObjetivo; Image iconoMarcador, iconoObjetivo; CanvasGroup gLinea;
        string objetivoVisto, textoBase, tipoVisto; int distanciaVista = int.MinValue; float entradaObjetivo = 1f;
        /// <summary>Ángulo del destino respecto a la cámara que marca la cinta (+ derecha), o NaN sin destino (pruebas).</summary>
        public float RumboMarcado { get; private set; } = float.NaN;

        /// Cinta con marcas cada 15° y los ocho rumbos; enmascarada para que solo se vean ±75°.
        void ConstruirCinta(RectTransform padre)
        {
            cinta = new GameObject("Cinta", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            cinta.SetParent(padre, false);
            cinta.anchorMin = cinta.anchorMax = cinta.pivot = new Vector2(0.5f, 1f);
            cinta.anchoredPosition = new Vector2(0f, -8f); cinta.sizeDelta = new Vector2(AnchoCinta, 30f);
            for (int g = 0; g < 360; g += 15)
            {
                bool rumbo = g % 45 == 0;
                if (rumbo)
                {
                    var t = Texto(cinta, TPequeno, true, Vector2.zero, new Vector2(40f, 20f));
                    t.text = Rumbos[g / 45]; t.alignment = TextAnchor.MiddleCenter;
                    t.color = g == 0 ? EstiloExpedicion.Ocre : new Color(EstiloExpedicion.Crema.r, EstiloExpedicion.Crema.g, EstiloExpedicion.Crema.b, g % 90 == 0 ? 0.95f : 0.6f);
                    var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    marcasCinta.Add((rt, g));
                }
                else
                {
                    var m = Panel(cinta, "Marca", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 8f));
                    m.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.35f);
                    marcasCinta.Add((m, g));
                }
            }
            // fiel: la dirección en que mira la cámara
            var fiel = Panel(padre, "Fiel", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(2f, 8f));
            fiel.GetComponent<Image>().color = EstiloExpedicion.Crema;
            // marcador del destino (fuera de la máscara para poder quedarse en el borde)
            marcador = new GameObject("Marcador", typeof(RectTransform)).GetComponent<RectTransform>();
            marcador.SetParent(padre, false);
            marcador.anchorMin = marcador.anchorMax = new Vector2(0.5f, 1f); marcador.pivot = new Vector2(0.5f, 0.5f);
            marcador.anchoredPosition = new Vector2(0f, -23f); marcador.sizeDelta = new Vector2(18f, 18f);
            iconoMarcador = Icono(marcador, "Lugar", 18f, EstiloExpedicion.Ocre);
        }

        static Image Icono(Transform padre, string nombre, float tam, Color c)
        {
            var go = new GameObject("Icono", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(tam, tam);
            var im = go.GetComponent<Image>(); im.sprite = EstiloExpedicion.Icono(nombre); im.color = c; im.raycastTarget = false; im.preserveAspect = true;
            return im;
        }

        /// Cinta y marcador. rel: ángulo del destino respecto a la cámara (+ derecha) o NaN si no hay destino.
        void ActualizarCinta(float rel, bool cerca)
        {
            var cam = Camera.main;
            if (cam == null || cinta == null) return;
            var f = cam.transform.forward; f.y = 0f;
            float rumboCam = f.sqrMagnitude < 1e-4f ? 0f : Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;   // 0 = norte (+Z)
            float pxGrado = AnchoCinta / GradosCinta;
            foreach (var (r, grados) in marcasCinta)
            {
                if (r == null) continue;
                float d = Mathf.DeltaAngle(rumboCam, grados);
                r.anchoredPosition = new Vector2(d * pxGrado, (grados % 45f == 0f) ? 3f : -8f);
            }
            RumboMarcado = rel;
            marcador.gameObject.SetActive(!float.IsNaN(rel));
            if (float.IsNaN(rel)) return;
            float x = rel * pxGrado, borde = AnchoCinta * 0.5f + 14f;
            bool fueraVista = Mathf.Abs(x) > AnchoCinta * 0.5f;
            marcador.anchoredPosition = new Vector2(fueraVista ? Mathf.Sign(x) * borde : x, -23f);
            iconoMarcador.sprite = EstiloExpedicion.Icono(fueraVista ? "Flecha" : (tipoVisto ?? "Punto"));   // el mismo icono que la tarea
            marcador.localRotation = Quaternion.Euler(0f, 0f, fueraVista && x < 0f ? 180f : 0f);
            float escala = cerca ? 1.3f : 1f;
            marcador.localScale = Vector3.one * Mathf.Lerp(escala, 1.6f, 1f - entradaObjetivo);   // un pequeño «pop» al cambiar
            iconoMarcador.color = cerca ? EstiloExpedicion.Crema : EstiloExpedicion.Ocre;
        }

        void ActualizarObjetivo(bool hayMision)
        {
            if (tObjetivo == null) return;
            string obj = null, tipo = null; float rel = float.NaN; int distancia = -1; bool cerca = false;
            var fuente = FuenteObjetivo();   // una sola orientación a la vez: la misión si tiene objetivo; si no, el rumbo
            if (fuente != null && !string.IsNullOrEmpty(fuente.Objetivo))
            {
                obj = fuente.Objetivo;
                var rumbo = fuente as RumboExpedicion;
                if (rumbo != null) { tipo = rumbo.Tipo; cerca = rumbo.Cerca; }
                if (fuente.TieneDestino && RecorridoHUD.Jugador != null)
                {
                    var dir = fuente.Destino - RecorridoHUD.Jugador.position; dir.y = 0f;
                    var cam = Camera.main != null ? Camera.main.transform : RecorridoHUD.Jugador;
                    var f = cam.forward; f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
                    rel = Vector3.SignedAngle(f, dir, Vector3.up);
                    if (rumbo == null && HudCompleto) distancia = Mathf.RoundToInt(dir.magnitude);   // el rumbo orienta con la brújula; los metros de la misión solo con F1
                }
            }
            else if (tBrujula != null && gBrujula != null && gBrujula.alpha > 0.05f && !string.IsNullOrEmpty(tBrujula.text))
            {
                // sin misión: el «PRÓXIMO LUGAR · 40 m» de RecorridoHUD (su flecha ya trae el ángulo respecto a la cámara)
                // «PRÓXIMO LUGAR  ·  40 m»: el nombre solo; los metros, con F1
                var partes = tBrujula.text.Replace("PRÓXIMO LUGAR", "Próximo lugar").Split(new[] { "  ·  " }, System.StringSplitOptions.None);
                obj = partes[0].Trim();
                if (HudCompleto && partes.Length > 1 && int.TryParse(partes[1].Replace("m", "").Trim(), out int metros)) distancia = metros;
                tipo = "Lugar";
                if (flechaBrujula != null) rel = -Mathf.DeltaAngle(0f, flechaBrujula.localEulerAngles.z);
            }
            if (obj == null) { obj = "Recorrido completo: sigue el sendero hacia la salida"; tipo = "Parada"; }

            // el texto y el icono se rehacen solo cuando cambian (no en cada frame)
            if (obj != objetivoVisto || distancia != distanciaVista)
            {
                if (obj != objetivoVisto) finNombre = Time.unscaledTime + SegundosNombreObjetivo;   // el nombre se ve un tiempo limitado
                if (obj != objetivoVisto && objetivoVisto != null) entradaObjetivo = 0f;   // tarea nueva: entra con un fundido
                objetivoVisto = obj; distanciaVista = distancia;
                tObjetivo.text = distancia >= 0 ? obj + "   ·   " + distancia + " m" : obj;
                if (textoBase != tObjetivo.text) { textoBase = tObjetivo.text; ColocarLinea(); }
            }
            string nombreIcono = string.IsNullOrEmpty(tipo) ? "Punto" : tipo;
            if (nombreIcono != tipoVisto) { tipoVisto = nombreIcono; iconoObjetivo.sprite = EstiloExpedicion.Icono(nombreIcono); }

            entradaObjetivo = Mathf.MoveTowards(entradaObjetivo, 1f, Time.unscaledDeltaTime / 0.35f);
            float e = 1f - Mathf.Pow(1f - entradaObjetivo, 3f);
            nombreAlfa = Mathf.MoveTowards(nombreAlfa, HudCompleto || Time.unscaledTime < finNombre ? 1f : 0f, Time.unscaledDeltaTime / 0.4f);
            gLinea.alpha = e * nombreAlfa;
            lineaObjetivo.anchoredPosition = new Vector2(0f, -YLinea - 8f * (1f - e));
            ActualizarCinta(rel, cerca);

            string prog = hayMision && ProgresoMisionEnRumbo ? estado.Progreso : "";
            if (tMision.text != prog) tMision.text = prog;
            bool conMision = !string.IsNullOrEmpty(prog);
            barraMision.gameObject.SetActive(conMision);
            float alto = Mathf.Lerp(AltoCinta, AltoRumbo, nombreAlfa) + (conMision ? 30f : 0f);   // sin nombre ni misión, solo la cinta
            pObjetivo.sizeDelta = new Vector2(AnchoRumbo, alto);
            // los avisos, justo debajo del instrumento
            if (g.TryGetValue("aviso", out var av) && av.panel != null) av.panel.anchoredPosition = new Vector2(0f, -(Margen + alto + 6f));
            if (hayMision) rellenoMision.fillAmount = Mathf.MoveTowards(rellenoMision.fillAmount, estado.ProgresoNormalizado, Time.unscaledDeltaTime);
        }

        /// Icono + texto centrados como un solo grupo.
        void ColocarLinea()
        {
            float w = Mathf.Min(tObjetivo.preferredWidth, AnchoRumbo - 60f), grupo = 26f + 10f + w;
            var ri = (RectTransform)iconoObjetivo.transform;
            ri.anchoredPosition = new Vector2(-grupo * 0.5f + 13f, 0f);
            var rt = tObjetivo.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(-grupo * 0.5f + 36f, 0f); rt.sizeDelta = new Vector2(w + 8f, 30f);
            tObjetivo.alignment = TextAnchor.MiddleLeft; tObjetivo.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void ActualizarProgreso()
        {
            if (tLugares == null) return;
            var hud = RecorridoHUD.Instancia;
            tLugares.text = "LUGARES   " + (hud != null ? hud.Vistos + " / " + hud.Total : "—");
            tEspecies.text = "ESPECIES   " + GuiaEspecies.Registradas + " / " + TotalEspecies();
        }

        static int totalEspecies = -1;
        static int TotalEspecies()
        {
            if (totalEspecies < 0)
            {   // solo se lee el tamaño de la lista de la Guía de especies (no se cambia nada)
                var f = typeof(GuiaEspecies).GetField("especies", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                totalEspecies = f != null && f.GetValue(null) is System.Collections.ICollection c ? c.Count : 5;
            }
            return totalEspecies;
        }

        // ------------------------------------------------------------------ estado del juego
        static bool DialogoAbierto() => DialogoGuia.AlguienHabla;

        static bool Cargando() => RecolectorResiduos.Instancia != null && RecolectorResiduos.Instancia.Carga.Count > 0;

        /// <summary>
        /// La misión del deshielo está en curso y tiene un objetivo que mostrar. Con el código real de la misión eso es
        /// «Etapa.Investigando o Etapa.Conclusion»: SinEmpezar y Completa devuelven un objetivo vacío. La misión no tiene
        /// estados de pausa ni cierre; sus ventanas abiertas se tratan aparte (VentanaAbierta).
        /// </summary>
        public static bool MisionManda
        {
            get
            {
                var m = MisionDeshielo.Instancia;
                return m != null && m.isActiveAndEnabled && !string.IsNullOrEmpty(m.Objetivo);
            }
        }

        /// Quién orienta ahora: la misión mientras tenga objetivo; después, el rumbo de expedición; si no, otro estado o nadie.
        IEstadoHUD FuenteObjetivo()
        {
            if (MisionManda) return MisionDeshielo.Instancia;
            var r = RumboExpedicion.Instancia;
            if (r != null && r.isActiveAndEnabled) return r;
            if (estado != null && (estado as Object) != null && !(estado is MisionDeshielo)) return estado;
            return null;
        }

        static float proximoEscaneoEstado;
        static IEstadoHUD BuscarEstado()
        {
            if (MisionDeshielo.Instancia != null) return MisionDeshielo.Instancia;
            if (RumboExpedicion.Instancia != null) return RumboExpedicion.Instancia;
            if (Time.unscaledTime < proximoEscaneoEstado) return null;
            proximoEscaneoEstado = Time.unscaledTime + 5f;   // recorrer todos los componentes es caro: rara vez
            foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (m is IEstadoHUD e) return e;
            return null;
        }

        static bool F1() => Entrada.Ayuda;

        // ------------------------------------------------------------------ tipografía: tres tamaños
        /// <summary>30 para títulos y cifras, 22 para texto, 16 para detalles.</summary>
        public static int Tamano(int t) => t >= 28 ? TGrande : t >= 20 ? TMedio : TPequeno;

        /// Textos de todos los paneles gestionados (los que ya tienen tamaño forzado se respetan).
        void AjustarTextos()
        {
            foreach (var x in g.Values) if (x.panel != null) Tamanos(x.panel, 0);
            if (pObjetivo != null) Tamanos(pObjetivo.parent as RectTransform, 0);
        }

        /// forzado = 0: se redondea cada texto a uno de los tres tamaños; si no, se usa ese tamaño.
        void Tamanos(RectTransform raiz, int forzado)
        {
            foreach (var t in raiz.GetComponentsInChildren<Text>(true))
            {
                if (forzado == 0 && textosAjustados.Contains(t)) continue;
                t.fontSize = forzado > 0 ? forzado : Tamano(t.fontSize);
                t.resizeTextForBestFit = false;
                if (t.font == null || t.font.name.StartsWith("LegacyRuntime")) t.font = GestorFuente.Fuente(t.fontStyle == FontStyle.Bold);
                textosAjustados.Add(t);
            }
        }

        // ------------------------------------------------------------------ utilidades
        static RectTransform Hijo(string lienzo, string nombre, int n = 0)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.name != lienzo) continue;
                var r = BuscarEn(c.transform, nombre, ref n);
                if (r != null) return r;
            }
            return null;
        }

        static RectTransform HijoPorPrefijo(string prefijoLienzo, string nombre)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || !c.name.StartsWith(prefijoLienzo)) continue;
                int n = 0; var r = BuscarEn(c.transform, nombre, ref n);
                if (r != null) return r;
            }
            return null;
        }

        /// Hijo directo del lienzo o dentro de un envoltorio GH_ ya creado (el n-ésimo con ese nombre).
        static RectTransform BuscarEn(Transform raiz, string nombre, ref int n)
        {
            foreach (Transform h in raiz)
            {
                if (h.name.StartsWith("GH_")) { foreach (Transform hh in h) if (hh.name == nombre && n-- == 0) return (RectTransform)hh; continue; }
                if (h.name == nombre && n-- == 0) return (RectTransform)h;
            }
            return null;
        }

        static List<RectTransform> Hijos(RectTransform r)
        {
            var l = new List<RectTransform>(); foreach (Transform h in r) l.Add((RectTransform)h); return l;
        }

        static List<Text> Textos(RectTransform r) => new List<Text>(r.GetComponentsInChildren<Text>(true));

        static void Poner(RectTransform r, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
        }

        static void Caja(RectTransform r, Vector2 pos, Vector2 tam) { r.anchoredPosition = pos; r.sizeDelta = tam; }

        static RectTransform Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            Poner(r, ancla, pos, tam);
            var im = go.GetComponent<Image>(); im.color = Fondo; im.raycastTarget = false;
            return r;
        }

        static Text Texto(Transform padre, int tam, bool negrita, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>();
            t.font = GestorFuente.Fuente(negrita); t.fontSize = tam; t.color = Color.white; t.supportRichText = true;
            t.fontStyle = negrita && !GestorFuente.TieneNegrita ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.UpperLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.55f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}
