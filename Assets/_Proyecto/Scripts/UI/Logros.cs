using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Jugador;
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// <summary>
    /// Logros del Guardián. Se desbloquean jugando (aviso a la izquierda de la pantalla) y quedan guardados
    /// en PlayerPrefs ("logro_id"). En el menú, el botón LOGROS muestra cuáles faltan.
    /// Se crea solo al dar Play: no hay que tocar las escenas.
    /// </summary>
    public class Logros : MonoBehaviour
    {
        public struct Logro { public string id, nombre, descripcion; }

        public static readonly Logro[] Todos =
        {
            new Logro { id = "puna",         nombre = "Guardián de la Puna", descripcion = "Terminaste la Zona 1 y subiste a las laderas." },
            new Logro { id = "glaciar",      nombre = "Hasta el hielo",      descripcion = "Llegaste a la Zona 3, al pie del glaciar." },
            new Logro { id = "especies",     nombre = "Ojo de naturalista",  descripcion = "Registraste las especies andinas de la guía." },
            new Logro { id = "clasificador", nombre = "Buen clasificador",   descripcion = "Depositaste 10 residuos en su contenedor sin equivocarte ni una vez." },
            new Logro { id = "aliento",      nombre = "Paso de altura",      descripcion = "Cruzaste una zona entera sin quedarte sin aliento." },
            new Logro { id = "reto",         nombre = "Sabes del ODS",       descripcion = "Respondiste bien todas las preguntas del Reto ODS de las tres zonas." },
            new Logro { id = "apu",          nombre = "El apu respira",      descripcion = "Terminaste el juego con un Puntaje de conservación de 80 o más." },
            new Logro { id = "experto",      nombre = "Guardián experto",    descripcion = "Terminaste el juego en dificultad Experto." },
            new Logro { id = "explorador",   nombre = "Explorador del apu",  descripcion = "Encontraste todos los hallazgos y el mirador de una zona." },
            new Logro { id = "sectores",     nombre = "Restaurador",         descripcion = "Restauraste todos los sectores de una zona." },
            new Logro { id = "racha",        nombre = "Manos incansables",   descripcion = "Hiciste una racha de limpieza de 10 acciones seguidas." },
            new Logro { id = "ayudante",     nombre = "Amigo de la montaña", descripcion = "Completaste las tres misiones secundarias." },
            new Logro { id = "coleccion",    nombre = "Cronista del apu",    descripcion = "Completaste la colección de la bitácora." },
        };

        public static bool Tiene(string id) => PlayerPrefs.GetInt("logro_" + id, 0) == 1;

        public static int Conseguidos
        {
            get { int n = 0; foreach (var l in Todos) if (Tiene(l.id)) n++; return n; }
        }

        /// <summary>Desbloquea un logro (si es nuevo, muestra el aviso).</summary>
        public static void Desbloquear(string id)
        {
            if (Tiene(id)) return;
            PlayerPrefs.SetInt("logro_" + id, 1);
            PlayerPrefs.Save();
            foreach (var l in Todos) if (l.id == id && instancia != null) instancia.cola.Enqueue(l);
        }

        /// <summary>Lo llama FinalJuego al mostrar la pantalla final.</summary>
        public static void AlTerminar(float indice)
        {
            if (indice >= 80f) Desbloquear("apu");
            if (Dificultad.Experto) Desbloquear("experto");
            Revisar();
        }

        // ------------------------------------------------------------------ vigilancia durante la partida
        static Logros instancia;
        readonly Queue<Logro> cola = new Queue<Logro>();
        bool agotadoEnZona; int zonasAlEmpezar; float proximo, finAviso;
        GuardianJugador guardian;
        CanvasGroup gAviso; RectTransform rAviso; Text tNombre, tDescripcion;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Crear()
        {
            if (instancia != null) return;
            var go = new GameObject("=== Logros ===");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<Logros>();
        }

        void Awake()
        {
            SceneManager.sceneLoaded += AlCargarEscena;
            ConstruirAviso();
            AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        void OnDestroy() { SceneManager.sceneLoaded -= AlCargarEscena; if (instancia == this) instancia = null; }

        void AlCargarEscena(Scene s, LoadSceneMode m)
        {
            agotadoEnZona = false;
            zonasAlEmpezar = ContinuidadPartida.ZonasCompletas;
            guardian = null;
            if (s.name.StartsWith("Zona3")) Desbloquear("glaciar");
        }

        void Update()
        {
            if (guardian == null && RecorridoHUD.Jugador != null) guardian = RecorridoHUD.Jugador.GetComponent<GuardianJugador>();
            if (guardian != null && guardian.Agotado) agotadoEnZona = true;

            if (Time.unscaledTime >= proximo)
            {
                proximo = Time.unscaledTime + 0.5f;
                if (RecorridoHUD.Instancia != null)
                {
                    if (ContinuidadPartida.ZonasCompletas > zonasAlEmpezar)
                    {
                        zonasAlEmpezar = ContinuidadPartida.ZonasCompletas;
                        if (!agotadoEnZona) Desbloquear("aliento");
                    }
                    Revisar();
                }
            }

            // aviso
            if (cola.Count > 0 && !PantallaCarga.Cargando && Time.unscaledTime > finAviso + 0.4f) MostrarSiguiente();
            float meta = Time.unscaledTime < finAviso ? 1f : 0f;
            gAviso.alpha = Mathf.MoveTowards(gAviso.alpha, meta, Time.unscaledDeltaTime * 3f);
            rAviso.anchoredPosition = new Vector2(Mathf.Lerp(-480f, 40f, gAviso.alpha), -40f);
        }

        static void Revisar()
        {
            if (ContinuidadPartida.ZonasCompletas >= 1) Desbloquear("puna");
            if (GuiaEspecies.Total > 0 && GuiaEspecies.Registradas >= GuiaEspecies.Total) Desbloquear("especies");
            ContinuidadPartida.Totales(out _, out int bien, out int mal);
            if (bien >= 10 && mal == 0) Desbloquear("clasificador");
            var sz = Guardianes.Mecanicas.SectoresZona.Instancia;
            if (sz != null && sz.sectores != null && sz.sectores.Length > 0 && sz.Completos >= sz.sectores.Length) Desbloquear("sectores");
            if (RetoODS.Completado("Puna") && RetoODS.Completado("Laderas") && RetoODS.Completado("Glaciar")
                && RetoODS.Respondidas > 0 && RetoODS.Aciertos == RetoODS.Respondidas) Desbloquear("reto");
        }

        void MostrarSiguiente()
        {
            var l = cola.Dequeue();
            tNombre.text = l.nombre;
            tDescripcion.text = l.descripcion;
            finAviso = Time.unscaledTime + 5f;
            Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 0.5f, 0f);
        }

        void ConstruirAviso()
        {
            var cv = new GameObject("Canvas_Logros", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 70;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            rAviso = Caja(cv.transform, new Vector2(0, 0.5f), new Vector2(-480, -40), new Vector2(460, 118), new Color(0.05f, 0.06f, 0.09f, 0.9f));
            gAviso = rAviso.gameObject.AddComponent<CanvasGroup>(); gAviso.alpha = 0f; gAviso.blocksRaycasts = false;
            Caja(rAviso, new Vector2(0, 0.5f), Vector2.zero, new Vector2(8, 118), Oro);
            Texto(rAviso, "★", 52, false, Oro, new Vector2(18, -26), new Vector2(60, 64), TextAnchor.MiddleCenter);
            Texto(rAviso, "LOGRO DESBLOQUEADO", 16, true, new Color(1, 1, 1, 0.6f), new Vector2(86, -12), new Vector2(360, 24), TextAnchor.UpperLeft);
            tNombre = Texto(rAviso, "", 26, true, Oro, new Vector2(86, -34), new Vector2(360, 34), TextAnchor.UpperLeft);
            tDescripcion = Texto(rAviso, "", 18, false, Color.white, new Vector2(86, -70), new Vector2(360, 46), TextAnchor.UpperLeft);
        }

        // ------------------------------------------------------------------ panel del menú
        static GameObject panel;

        /// <summary>Panel con la lista de logros (botón LOGROS del menú de inicio).</summary>
        public static void AbrirPanel(System.Action alCerrar = null)
        {
            if (panel != null) return;
            panel = new GameObject("UI_Logros", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = panel.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 80;
            var sc = panel.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            var fondo = Caja(panel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080), new Color(0, 0, 0, 0.55f));
            fondo.GetComponent<Image>().raycastTarget = true;
            var p = Caja(panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1000, 820), new Color(0.04f, 0.06f, 0.1f, 0.97f));
            p.gameObject.AddComponent<AparecerUI>().desde = new Vector2(0, -40);
            Caja(p, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000, 10), Oro);
            Texto(p, "LOGROS", 48, true, Oro, new Vector2(0, -30), new Vector2(1000, 64), TextAnchor.UpperCenter);
            Texto(p, Conseguidos + " de " + Todos.Length + " conseguidos", 22, false, new Color(1, 1, 1, 0.7f), new Vector2(0, -92), new Vector2(1000, 30), TextAnchor.UpperCenter);

            for (int i = 0; i < Todos.Length; i++)
            {
                var l = Todos[i]; bool si = Tiene(l.id);
                int filas = (Todos.Length + 1) / 2;
                float x = i < filas ? -232f : 232f; int f = i % filas;
                var fila = Caja(p, new Vector2(0.5f, 1f), new Vector2(x, -140 - f * 112), new Vector2(448, 102), new Color(1, 1, 1, si ? 0.08f : 0.03f));
                Texto(fila, "★", 40, false, si ? Oro : new Color(1, 1, 1, 0.18f), new Vector2(8, -20), new Vector2(56, 58), TextAnchor.MiddleCenter);
                Texto(fila, l.nombre, 23, true, si ? Color.white : new Color(1, 1, 1, 0.45f), new Vector2(72, -8), new Vector2(366, 30), TextAnchor.UpperLeft);
                Texto(fila, l.descripcion, 17, false, new Color(1, 1, 1, si ? 0.8f : 0.4f), new Vector2(72, -40), new Vector2(366, 58), TextAnchor.UpperLeft);
            }

            var b = new GameObject("Boton_VOLVER", typeof(RectTransform), typeof(Image), typeof(Button));
            var rb = (RectTransform)b.transform; rb.SetParent(p, false);
            rb.anchorMin = rb.anchorMax = rb.pivot = new Vector2(0.5f, 1f); rb.anchoredPosition = new Vector2(0, -740); rb.sizeDelta = new Vector2(320, 64);
            b.GetComponent<Image>().color = Oro;
            b.GetComponent<Button>().onClick.AddListener(() => { CerrarPanel(); alCerrar?.Invoke(); });
            Texto(rb, "VOLVER", 28, true, new Color(0.06f, 0.07f, 0.1f), Vector2.zero, new Vector2(320, 64), TextAnchor.MiddleCenter);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b);
        }

        public static void CerrarPanel()
        {
            if (panel != null) Destroy(panel);
            panel = null;
        }

        public static bool PanelAbierto => panel != null;

        // ------------------------------------------------------------------ utilidades de UI
        static readonly Color Oro = new Color(0.95f, 0.75f, 0.2f);

        static RectTransform Caja(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color col)
        {
            var go = new GameObject("Caja", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = col; im.raycastTarget = false;
            return r;
        }

        static Text Texto(Transform padre, string s, int tam, bool negrita, Color col, Vector2 pos, Vector2 caja, TextAnchor al)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            if (al == TextAnchor.UpperCenter || (al == TextAnchor.MiddleCenter && pos == Vector2.zero))
            { r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1); r.sizeDelta = new Vector2(0, caja.y); }
            else r.sizeDelta = caja;
            r.anchoredPosition = pos;
            if (al == TextAnchor.MiddleCenter && pos == Vector2.zero) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
            var t = go.GetComponent<Text>();
            t.font = GestorFuente.Fuente(negrita); t.text = s; t.fontSize = tam; t.color = col; t.alignment = al;
            t.fontStyle = negrita && !GestorFuente.TieneNegrita ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }
    }
}
