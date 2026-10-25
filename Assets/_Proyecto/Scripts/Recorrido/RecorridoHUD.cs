using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Guardianes.Jugador;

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

        void Awake() { Instancia = this; UltimoPunto = null; }

        void Start()
        {
            guardian = FindFirstObjectByType<GuardianJugador>();
            if (guardian != null) Jugador = guardian.transform;
            puntos = FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None);
            System.Array.Sort(puntos, (a, b) => string.CompareOrdinal(a.name, b.name));
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Construir();
            finControles = Time.time + 12f;
        }

        // ------------------------------------------------------------------ lógica
        public void Descubrir(PuntoInfo p)
        {
            UltimoPunto = p.transform;
            vistos++;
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
            if (cola.Count > 0 && Time.time > finTarjeta - 0.5f) SiguienteTarjeta();

            Fundir(gTarjeta, Time.time < finTarjeta);
            Fundir(gControles, Time.time < finControles);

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
                Aviso(string.IsNullOrEmpty(mensajeFinal) ? "¡RECORRIDO COMPLETO!  Ya sabes por qué hay que cuidar el Huaytapallana." : mensajeFinal, 10f);
            }
            Fundir(gAviso, Time.time < finAviso);
        }

        void Aviso(string texto, float seg) { tAviso.text = texto; finAviso = Time.time + seg; }

        /// <summary>Muestra un aviso arriba al centro (lo usan otros sistemas, p. ej. SalidaZona).</summary>
        public void MostrarAviso(string texto, float seg = 5f) { if (tAviso != null) Aviso(texto, seg); }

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
            tControles = Texto(ct, "WASD moverse  ·  Shift correr  ·  Espacio saltar  ·  Mouse mirar  ·  Rueda acercar  ·  Esc soltar cursor",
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
