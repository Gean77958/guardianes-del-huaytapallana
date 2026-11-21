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
    ///   arriba izq.  zona + objetivo actual (fusiona «PRÓXIMO LUGAR» y el objetivo de la misión) y, debajo, la
    ///                lista de la misión un momento tras cada avance (o con F1)
    ///   arriba centro salud (barra delgada), motivo del último cambio y avisos
    ///   arriba der.  minimapa y debajo un panel compacto LUGARES · ESPECIES; luego la tarjeta de especie nueva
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

        RectTransform pObjetivo, pProgreso, flechaObj, barraMision, franjaObj; Image rellenoMision;
        Text tZona, tObjetivo, tMision, tLugares, tEspecies;
        CanvasGroup gObjetivo, gProgreso;
        IEstadoHUD estado; float proximaBusqueda, finLista; int versionVista = int.MinValue;
        Text tBrujula; RectTransform flechaBrujula; CanvasGroup gBrujula; CanvasGroup gControlesInterno;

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
            }

            bool f1 = F1();
            ModoDialogo = DialogoAbierto() || (estado != null && (estado as Object) != null && estado.VentanaAbierta);
            bool d = ModoDialogo;
            bool hayMision = estado != null && (estado as Object) != null;
            if (hayMision && estado.Version != versionVista)
            {
                if (versionVista != int.MinValue || !string.IsNullOrEmpty(estado.Progreso)) finLista = Time.unscaledTime + SegundosListaMision;
                versionVista = estado.Version;
            }

            // reemplazados por paneles propios: siempre ocultos
            Meta("zona", 0f); Meta("brujula", 0f); Meta("contador", 0f); Meta("especiesContador", 0f);
            // modo diálogo: solo el diálogo y la salud atenuada
            Meta("salud", d ? 0.4f : 1f);
            foreach (var k in new[] { "motivo", "aviso", "tarjeta", "mensaje", "aliento", "minimapa", "especiesTarjeta", "misionToast", "visor" })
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
            Meta("objetivosLista", !d && (Time.unscaledTime < finObjetivos || Time.timeSinceLevelLoad < 18f || f1) ? 1f : 0f);

            // al abrir un diálogo lo demás se oculta al instante (el diálogo entra deslizándose y no debe cruzarse con
            // nada); el resto de cambios se funden suavemente
            float dt = Time.unscaledDeltaTime * 4f;
            float Hacia(float a, float meta) => d && meta < a ? meta : Mathf.MoveTowards(a, meta, dt);
            foreach (var x in g.Values)
                if (x.envoltura != null) x.envoltura.alpha = Hacia(x.envoltura.alpha, x.meta);
            if (gObjetivo != null) gObjetivo.alpha = Hacia(gObjetivo.alpha, d ? 0f : 1f);
            if (gProgreso != null) gProgreso.alpha = Hacia(gProgreso.alpha, d ? 0f : 1f);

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

        /// Columna izquierda bajo el objetivo: lista de la misión, su aviso, checklist de la zona y panel del sector.
        void ApilarColumnaIzquierda()
        {
            float y = Margen + (pObjetivo != null ? pObjetivo.sizeDelta.y : 112f) + 12f;
            foreach (var k in new[] { "misionPanel", "misionToast", "objetivosLista", "sector" })
            {
                if (!g.TryGetValue(k, out var x) || x.panel == null) continue;
                var r = x.panel;
                var cgp = r.GetComponent<CanvasGroup>();
                float interna = cgp != null ? cgp.alpha : 1f;
                float externa = x.envoltura != null ? Mathf.Max(x.envoltura.alpha, x.meta) : 1f;
                if (interna * externa <= 0.05f || !r.gameObject.activeSelf) continue;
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

            // arriba al centro: salud delgada, motivo y avisos debajo
            Tomar("salud", Hijo("Canvas_Mecanicas", "Salud"), r =>
            {
                Poner(r, new Vector2(0.5f, 1f), new Vector2(0f, -Margen), new Vector2(560f, 52f));
                var hijos = Hijos(r);
                if (hijos.Count >= 4)
                {
                    Caja(hijos[0], new Vector2(16f, -6f), new Vector2(380f, 22f));
                    Caja(hijos[1], new Vector2(356f, -6f), new Vector2(188f, 22f));
                    Caja(hijos[2], new Vector2(16f, 10f), new Vector2(528f, 10f));
                    Caja(hijos[3], new Vector2(16f, 10f), new Vector2(528f, 10f));
                }
                Tamanos(r, TPequeno);
            });
            Tomar("motivo", Hijo("Canvas_Mecanicas", "Motivo"), r =>
            {
                Poner(r, new Vector2(0.5f, 1f), new Vector2(0f, -(Margen + 58f)), new Vector2(560f, 30f));
                foreach (var t in Textos(r)) Caja((RectTransform)t.transform, new Vector2(14f, -3f), new Vector2(532f, 24f));
                Tamanos(r, TPequeno);
            });
            Tomar("aviso", Hijo("Canvas_Recorrido", "Aviso"), r =>
            {
                Poner(r, new Vector2(0.5f, 1f), new Vector2(0f, -(Margen + 98f)), new Vector2(820f, 60f));
                foreach (var t in Textos(r)) ((RectTransform)t.transform).sizeDelta = new Vector2(780f, 60f);
                Tamanos(r, TMedio);
            });

            // arriba a la derecha: minimapa, progreso compacto (propio) y tarjeta de especie nueva
            Tomar("minimapa", Hijo("UI_Minimapa", "Borde"), r => r.anchoredPosition = new Vector2(-Margen, -Margen));
            Tomar("especiesTarjeta", Hijo("UI_GuiaEspecies", "Panel", 1), r =>
            {
                // 300 px de alto: el dato (22 px, hasta 4 líneas) y la fuente (16 px, hasta 2) ya no se pisan
                Poner(r, new Vector2(1f, 1f), new Vector2(-Margen, -(Margen + 260f + 44f + 72f + 16f)), new Vector2(560f, 300f));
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
            Tomar("sector", Hijo("Canvas_Sectores", "Panel_Sector"), r => Tamanos(r, 0));
            Tomar("observar", Hijo("Canvas_Sectores", "Panel_Observar"), null);
            // hallazgos opcionales: tarjeta a la derecha (bajo la tarjeta de especie) e indicación apilada abajo
            Tomar("indicacionHallazgo", Hijo("Canvas_Hallazgos", "Indicacion"), null);
            Tomar("hallazgoTarjeta", Hijo("Canvas_Hallazgos", "Tarjeta"), r => Tamanos(r, 0));

            // lista de la misión: bajo el panel de objetivo, solo un momento tras cada avance (o con F1)
            Tomar("misionPanel", Hijo("Canvas_MisionDeshielo", "Panel_Mision"), r =>
            {
                // con las líneas a 16 px basta un panel de 200 px: el pie sube y la franja se acorta
                Poner(r, new Vector2(0f, 1f), new Vector2(Margen, -(Margen + 112f + 12f)), new Vector2(480f, 200f));
                foreach (var h in Hijos(r))
                {
                    if (h.name == "Franja") h.sizeDelta = new Vector2(h.sizeDelta.x, 200f);
                    if (h.GetComponent<Text>() != null && h.anchoredPosition.y < -200f) h.anchoredPosition = new Vector2(h.anchoredPosition.x, -170f);
                }
            });
            Tomar("misionToast", Hijo("Canvas_MisionDeshielo", "Toast_Bitacora"), r =>
                Poner(r, new Vector2(0f, 1f), new Vector2(Margen, -(Margen + 112f + 12f + 200f + 8f)), new Vector2(480f, 40f)));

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

            // arriba a la izquierda: zona + objetivo
            pObjetivo = Panel(cv.transform, "Objetivo", new Vector2(0f, 1f), new Vector2(Margen, -Margen), new Vector2(480f, 112f));
            gObjetivo = pObjetivo.gameObject.AddComponent<CanvasGroup>();
            franjaObj = Panel(pObjetivo, "Franja", new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 112f));
            franjaObj.GetComponent<Image>().color = Ambar;
            tZona = Texto(pObjetivo, TPequeno, true, new Vector2(22f, -10f), new Vector2(440f, 22f));
            tZona.color = Ambar;
            tZona.text = hud != null ? (hud.zona + "   ·   " + hud.altitud).ToUpperInvariant() : "";
            flechaObj = (RectTransform)Texto(pObjetivo, TMedio, true, new Vector2(22f, -36f), new Vector2(28f, 30f)).transform;
            var tf = flechaObj.GetComponent<Text>(); tf.text = "▲"; tf.color = Ambar; tf.alignment = TextAnchor.MiddleCenter;
            flechaObj.anchorMin = flechaObj.anchorMax = new Vector2(0f, 1f); flechaObj.pivot = new Vector2(0.5f, 0.5f);
            flechaObj.anchoredPosition = new Vector2(36f, -51f);
            tObjetivo = Texto(pObjetivo, TMedio, true, new Vector2(56f, -36f), new Vector2(410f, 30f));
            tObjetivo.horizontalOverflow = HorizontalWrapMode.Wrap;
            tMision = Texto(pObjetivo, TPequeno, false, new Vector2(22f, -74f), new Vector2(440f, 20f));
            tMision.color = new Color(1f, 1f, 1f, 0.8f);
            barraMision = Panel(pObjetivo, "Barra", new Vector2(0f, 1f), new Vector2(22f, -98f), new Vector2(436f, 4f));
            barraMision.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
            var rr = Panel(barraMision, "Relleno", new Vector2(0f, 0f), Vector2.zero, new Vector2(436f, 4f));
            rellenoMision = rr.GetComponent<Image>(); rellenoMision.color = new Color(0.45f, 0.78f, 1f);
            rellenoMision.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            rellenoMision.type = Image.Type.Filled; rellenoMision.fillMethod = Image.FillMethod.Horizontal;

            // arriba a la derecha, bajo el minimapa (260 px + su leyenda de 44 px): LUGARES · ESPECIES
            pProgreso = Panel(cv.transform, "Progreso", new Vector2(1f, 1f), new Vector2(-Margen, -(Margen + 260f + 44f)), new Vector2(260f, 72f));
            gProgreso = pProgreso.gameObject.AddComponent<CanvasGroup>();
            tLugares = Texto(pProgreso, TPequeno, true, new Vector2(16f, -10f), new Vector2(230f, 24f));
            tEspecies = Texto(pProgreso, TPequeno, true, new Vector2(16f, -40f), new Vector2(230f, 24f));
        }

        void ActualizarObjetivo(bool hayMision)
        {
            if (tObjetivo == null) return;
            string obj = null; bool flecha = false; float giro = 0f;
            if (hayMision && !string.IsNullOrEmpty(estado.Objetivo))
            {
                obj = estado.Objetivo;
                if (estado.TieneDestino && RecorridoHUD.Jugador != null)
                {
                    var dir = estado.Destino - RecorridoHUD.Jugador.position; dir.y = 0f;
                    var cam = Camera.main != null ? Camera.main.transform : RecorridoHUD.Jugador;
                    var f = cam.forward; f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
                    giro = -Vector3.SignedAngle(f, dir, Vector3.up); flecha = true;
                    obj += "  ·  " + Mathf.RoundToInt(dir.magnitude) + " m";
                }
            }
            else if (tBrujula != null && gBrujula != null && gBrujula.alpha > 0.05f && !string.IsNullOrEmpty(tBrujula.text))
            {
                obj = tBrujula.text.Replace("PRÓXIMO LUGAR", "Próximo lugar").Replace("  ·  ", " · ");
                if (flechaBrujula != null) { giro = flechaBrujula.localEulerAngles.z; flecha = true; }
            }
            tObjetivo.text = obj ?? "Recorrido completo: sigue el sendero hacia la salida";
            flechaObj.gameObject.SetActive(flecha);
            flechaObj.localRotation = Quaternion.Euler(0f, 0f, giro);
            string prog = hayMision ? estado.Progreso : "";
            tMision.text = prog;
            bool conMision = !string.IsNullOrEmpty(prog);
            barraMision.gameObject.SetActive(conMision);
            float alto = conMision ? 112f : 80f;   // sin misión el panel no deja hueco
            pObjetivo.sizeDelta = new Vector2(480f, alto);
            franjaObj.sizeDelta = new Vector2(6f, alto);
            if (hayMision) rellenoMision.fillAmount = Mathf.MoveTowards(rellenoMision.fillAmount, estado.ProgresoNormalizado, Time.unscaledDeltaTime);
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

        static float proximoEscaneoEstado;
        static IEstadoHUD BuscarEstado()
        {
            if (MisionDeshielo.Instancia != null) return MisionDeshielo.Instancia;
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
