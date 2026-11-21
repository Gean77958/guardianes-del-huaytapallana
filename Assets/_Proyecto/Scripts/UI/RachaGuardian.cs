using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Mecanicas;

namespace Guardianes.UI
{
    /// Racha de limpieza: recoger y clasificar seguido (sin dejar pasar 25 s) sube un multiplicador que da puntos
    /// de rango y salud extra. Se ve como un contador que late en pantalla.
    public class RachaGuardian : MonoBehaviour
    {
        static RachaGuardian inst;
        public static int Racha { get; private set; }
        public static int Mejor { get; private set; }
        const float Ventana = 25f;
        float vence, pulso;
        Canvas cv; CanvasGroup grupo; Text tNum, tTxt; Image barra;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Instalar()
        {
            if (inst != null) return;
            var go = new GameObject("RachaGuardian"); DontDestroyOnLoad(go);
            inst = go.AddComponent<RachaGuardian>();
            SceneManager.sceneLoaded += (s, m) => { Racha = 0; inst.Construir(s.name); };
            inst.Construir(SceneManager.GetActiveScene().name);
        }

        public static void Accion(bool clasifico)
        {
            if (inst == null) return;
            if (Time.time > inst.vence) Racha = 0;
            Racha++; Mejor = Mathf.Max(Mejor, Racha);
            inst.vence = Time.time + Ventana; inst.pulso = 1f;
            int mult = Multiplicador;
            if (clasifico && mult > 1)
            {
                Rangos.Sumar(3 * (mult - 1));
                if (IndiceSalud.Instancia != null) IndiceSalud.Instancia.Sumar(0.5f * (mult - 1), "Racha de limpieza x" + mult);
            }
            if (Racha == 5 || Racha == 10 || Racha == 15)
            {
                Guardianes.Audio.GestorAudio.SfxClip(Guardianes.Audio.SintesisAudio.Campanita(), 0.6f, 1f + Racha * 0.02f);
                if (Guardianes.Recorrido.RecorridoHUD.Instancia != null)
                    Guardianes.Recorrido.RecorridoHUD.Instancia.MostrarAviso("¡Racha x" + mult + "! Sigue limpiando el camino sin parar.", 3.5f);
            }
            if (Racha >= 10) Logros.Desbloquear("racha");
        }
        public static int Multiplicador => Racha >= 15 ? 4 : Racha >= 10 ? 3 : Racha >= 5 ? 2 : 1;

        void Construir(string escena)
        {
            if (cv != null) Destroy(cv.gameObject);
            if (!escena.StartsWith("Zona")) return;
            var go = new GameObject("UI_Racha", typeof(Canvas), typeof(CanvasScaler)); go.transform.SetParent(transform, false);
            cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 9;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            grupo = go.AddComponent<CanvasGroup>(); grupo.alpha = 0f; grupo.blocksRaycasts = false;
            var p = new GameObject("Racha", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); p.SetParent(go.transform, false);
            p.anchorMin = p.anchorMax = p.pivot = new Vector2(0.5f, 0f); p.anchoredPosition = new Vector2(0f, 150f); p.sizeDelta = new Vector2(220f, 70f);
            var im = p.GetComponent<Image>(); im.sprite = EstiloHUD.Redondo; im.type = Image.Type.Sliced; im.color = new Color(0.05f, 0.08f, 0.11f, 0.8f);
            tNum = T(p, 34, new Vector2(-50f, 4f), new Vector2(110f, 50f), new Color(0.95f, 0.75f, 0.2f));
            tTxt = T(p, 15, new Vector2(50f, 4f), new Vector2(120f, 50f), Color.white);
            var b = new GameObject("Tiempo", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); b.SetParent(p, false);
            b.anchorMin = b.anchorMax = b.pivot = new Vector2(0f, 0f); b.anchoredPosition = new Vector2(14f, 8f); b.sizeDelta = new Vector2(192f, 4f);
            barra = b.GetComponent<Image>(); barra.color = new Color(0.95f, 0.75f, 0.2f);
        }

        static Text T(RectTransform p, int tam, Vector2 pos, Vector2 caja, Color c)
        {
            var r = new GameObject("T", typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>(); r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = r.GetComponent<Text>(); t.font = GestorFuente.Fuente(true); t.fontSize = tam; t.color = c; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            return t;
        }

        void Update()
        {
            if (cv == null) return;
            if (Racha > 0 && Time.time > vence) Racha = 0;
            bool ver = Racha >= 2;
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, ver ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (!ver) return;
            tNum.text = "x" + Multiplicador;
            tTxt.text = "RACHA\n" + Racha;
            barra.rectTransform.localScale = new Vector3(Mathf.Clamp01((vence - Time.time) / Ventana), 1f, 1f);
            pulso = Mathf.MoveTowards(pulso, 0f, Time.deltaTime * 2.5f);
            tNum.rectTransform.localScale = Vector3.one * (1f + 0.35f * pulso);
        }
    }
}
