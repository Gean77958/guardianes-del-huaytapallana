using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// <summary>
    /// Rango del Guardián. Cada buena acción da puntos de experiencia (hitos, sectores, especies, la misión del
    /// deshielo, residuos bien clasificados y hallazgos) y el índice de salud alto suma un extra. El rango se ve
    /// en el HUD, bajo el progreso, y en la pantalla final. Se guarda con la partida.
    /// </summary>
    public class Rangos : MonoBehaviour
    {
        public static readonly string[] Nombres =
            { "Aprendiz de la Montaña", "Protector del Huaytapallana", "Conservador Andino", "Guardián del Apu", "Defensor del Huaytapallana" };
        public static readonly int[] Umbrales = { 0, 150, 350, 600, 900 };

        static int puntos;
        static Rangos inst;
        public static int Puntos => puntos;

        /// <summary>Extra por cuidar el apu: con el índice en 50 o más suma 50 y con 70 o más, 100.</summary>
        public static int BonoIndice
        {
            get
            {
                var i = IndiceSalud.Instancia; if (i == null) return 0;
                return i.Valor >= 70f ? 100 : i.Valor >= 50f ? 50 : 0;
            }
        }
        public static int Total => puntos + BonoIndice;
        public static int Nivel { get { int n = 0; for (int k = 0; k < Umbrales.Length; k++) if (Total >= Umbrales[k]) n = k; return n; } }
        public static string Nombre => Nombres[Nivel];
        public static float ProgresoNivel
        {
            get
            {
                int n = Nivel; if (n >= Umbrales.Length - 1) return 1f;
                return Mathf.InverseLerp(Umbrales[n], Umbrales[n + 1], Total);
            }
        }

        public static void Sumar(int p) { if (p > 0) { puntos += p; PartidaGuardada.Marcar(); } }
        public static void Importar(int p) { puntos = Mathf.Max(0, p); if (inst != null) inst.nivelVisto = -1; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Instalar()
        {
            if (inst != null) return;
            var go = new GameObject("Rangos"); DontDestroyOnLoad(go);
            inst = go.AddComponent<Rangos>();
        }

        Canvas cv; CanvasGroup grupo; Text tNombre, tPuntos; Image barra; RectTransform panel;
        int nivelVisto = -1; float pulso;

        void Awake() { SceneManager.sceneLoaded += (s, m) => { nivelVisto = -1; Construir(s.name); }; Construir(SceneManager.GetActiveScene().name); }

        void Construir(string escena)
        {
            if (cv != null) Destroy(cv.gameObject);
            if (!escena.StartsWith("Zona")) return;
            var go = new GameObject("UI_Rango", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 9;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            grupo = go.AddComponent<CanvasGroup>(); grupo.blocksRaycasts = false; grupo.interactable = false;
            float m = GestorHUD.Margen;
            panel = Rect(go.transform, "Rango", new Vector2(1f, 1f), new Vector2(-m, -(m + 260f + 44f + 72f + 10f)), new Vector2(260f, 62f));
            var img = panel.gameObject.AddComponent<Image>(); img.sprite = EstiloHUD.Redondo; img.type = Image.Type.Sliced; img.color = new Color(0.05f, 0.08f, 0.11f, 0.82f);
            var ico = Rect(panel, "Insignia", new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(34f, 34f));
            ico.pivot = new Vector2(0f, 0.5f);
            var ii = ico.gameObject.AddComponent<Image>(); ii.sprite = EstiloHUD.Redondo; ii.color = new Color(0.95f, 0.75f, 0.2f);
            var est = Txt(ico, "★", 22, FontStyle.Bold, new Color(0.15f, 0.1f, 0.02f), Vector2.zero, new Vector2(34f, 34f), TextAnchor.MiddleCenter);
            est.rectTransform.anchorMin = est.rectTransform.anchorMax = est.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tNombre = Txt(panel, "", 17, FontStyle.Bold, Color.white, new Vector2(58f, -8f), new Vector2(196f, 24f), TextAnchor.MiddleLeft);
            tPuntos = Txt(panel, "", 13, FontStyle.Normal, new Color(1f, 1f, 1f, 0.7f), new Vector2(58f, -30f), new Vector2(196f, 18f), TextAnchor.MiddleLeft);
            var fondoB = Rect(panel, "BarraFondo", new Vector2(0f, 1f), new Vector2(58f, -50f), new Vector2(186f, 5f)); fondoB.pivot = new Vector2(0f, 1f);
            fondoB.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
            var rb = Rect(fondoB, "Barra", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(186f, 5f)); rb.pivot = new Vector2(0f, 0.5f);
            barra = rb.gameObject.AddComponent<Image>(); barra.color = new Color(0.95f, 0.75f, 0.2f);
        }

        void Update()
        {
            if (cv == null) return;
            var hud = GestorHUD.Instancia;
            bool ocultar = hud != null && hud.ModoDialogo;
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, ocultar ? 0f : 1f, Time.unscaledDeltaTime * 4f);
            int n = Nivel;
            if (n != nivelVisto)
            {
                if (nivelVisto >= 0 && n > nivelVisto)
                {
                    pulso = 1f;
                    if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso("¡Nuevo rango: " + Nombres[n] + "!", 5f);
                    Guardianes.Audio.GestorAudio.Sfx("logro", 0.8f, 0f);
                }
                nivelVisto = n;
                tNombre.text = Nombres[n];
            }
            tPuntos.text = n < Umbrales.Length - 1 ? Total + " / " + Umbrales[n + 1] + " pts" : Total + " pts  ·  rango máximo";
            var r = barra.rectTransform; r.localScale = new Vector3(Mathf.MoveTowards(r.localScale.x, ProgresoNivel, Time.unscaledDeltaTime), 1f, 1f);
            pulso = Mathf.MoveTowards(pulso, 0f, Time.unscaledDeltaTime * 0.8f);
            panel.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(pulso * Mathf.PI * 3f) * pulso);
        }

        static RectTransform Rect(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(nombre, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; return r;
        }

        static Text Txt(Transform padre, string s, int tam, FontStyle st, Color c, Vector2 pos, Vector2 caja, TextAnchor al)
        {
            var r = Rect(padre, "Texto", new Vector2(0f, 1f), pos, caja);
            var t = r.gameObject.AddComponent<Text>();
            t.font = GestorFuente.Fuente(st == FontStyle.Bold); t.text = s; t.fontSize = tam; t.fontStyle = st == FontStyle.Bold ? FontStyle.Normal : st;
            t.color = c; t.alignment = al; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }
    }
}
