using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Guardianes.UI
{
    /// <summary>
    /// Menú de inicio armado por código: título, botones Jugar / Cómo jugar / Salir y créditos.
    /// "Jugar" carga la escena 1 del Build Settings (Zona1_Puna).
    /// </summary>
    public class MenuInicio : MonoBehaviour
    {
        public string primeraEscena = "Zona1_Puna";
        Font fuente; GameObject panelAyuda;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Time.timeScale = 1f;
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
            var cv = new GameObject("UI_Menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            // fondo: cielo de altura → nevado → puna (degradado generado)
            var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(RawImage)); var rf = (RectTransform)fondo.transform; rf.SetParent(cv.transform, false);
            rf.anchorMin = Vector2.zero; rf.anchorMax = Vector2.one; rf.offsetMin = rf.offsetMax = Vector2.zero;
            fondo.AddComponent<FondoMenu>();   // paisaje pintado, acercamiento lento y nieve

            bool hayGuardada = Guardianes.Recorrido.PartidaGuardada.Hay;
            float alto = hayGuardada ? 880f : 800f;
            var caja = Caja(cv.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(980, alto), new Color(0.04f, 0.06f, 0.1f, 0.62f));
            caja.gameObject.AddComponent<AparecerUI>().desde = new Vector2(0, -50);
            Txt(caja, "GUARDIANES DEL\nHUAYTAPALLANA", 76, FontStyle.Bold, Color.white, new Vector2(0, -40), new Vector2(940, 200));
            Txt(caja, "Sube al apu de los huancas, descubre por qué se va su hielo y ayúdalo a respirar.", 26, FontStyle.Italic, new Color(1, 1, 1, 0.85f), new Vector2(0, -250), new Vector2(860, 70));

            float y = -330f; const float paso = 82f;
            if (hayGuardada)
            {
                Boton(caja, "CONTINUAR\n<size=18>" + Guardianes.Recorrido.PartidaGuardada.Resumen() + "</size>", new Vector2(0, y), new Color(0.45f, 0.85f, 0.5f),
                      () => Guardianes.Recorrido.PartidaGuardada.Continuar(), 520f);
                y -= paso;
            }
            Boton(caja, hayGuardada ? "NUEVA PARTIDA" : "JUGAR", new Vector2(0, y), new Color(0.95f, 0.75f, 0.2f), () =>
            {
                Guardianes.Recorrido.PartidaGuardada.Borrar();
                Guardianes.Recorrido.ContinuidadPartida.Reiniciar();
                PantallaCarga.Cargar(primeraEscena);
            }); y -= paso;
            Boton(caja, "CÓMO JUGAR", new Vector2(0, y), new Color(0.75f, 0.88f, 1f), () => panelAyuda.SetActive(!panelAyuda.activeSelf)); y -= paso;
            Boton(caja, "LOGROS  " + Logros.Conseguidos + "/" + Logros.Todos.Length, new Vector2(0, y), new Color(0.75f, 0.88f, 1f), () => Logros.AbrirPanel()); y -= paso;
            Boton(caja, "AJUSTES", new Vector2(0, y), new Color(0.75f, 0.88f, 1f), () => PanelAjustes.Abrir()); y -= paso;
            Boton(caja, "SALIR", new Vector2(0, y), new Color(0.8f, 0.8f, 0.82f), () => Application.Quit()); y -= paso;

            int recEst = PlayerPrefs.GetInt("record_estrellas", 0);
            if (recEst > 0)
            {
                float recInd = PlayerPrefs.GetFloat("record_indice", 0f);
                var tr = Txt(caja, "Récord:  <color=#F2C033>" + new string('★', recEst) + "</color><color=#FFFFFF44>" + new string('★', 3 - recEst) + "</color>   ·   índice " + recInd.ToString("0") + " / 100   ·   " + Dificultad.Nombre.ToLowerInvariant(),
                             22, FontStyle.Normal, new Color(1, 1, 1, 0.8f), new Vector2(0, y - 6f), new Vector2(860, 34));
                tr.supportRichText = true;
            }

            Txt(cv.transform, "Universidad Continental · Mandujano Coronel, Gean Carlos · Jumpa Fierro, Jhovani Salvador · ODS 13 Acción por el clima · Música y sonido originales · Tipografía Inter (OFL)",
                18, FontStyle.Normal, new Color(1, 1, 1, 0.8f), new Vector2(0, -1030), new Vector2(1800, 30));

            var ay = Caja(cv.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1000, 640), new Color(0.04f, 0.06f, 0.1f, 0.95f));
            panelAyuda = ay.gameObject;
            Txt(ay, "CÓMO JUGAR", 48, FontStyle.Bold, new Color(0.95f, 0.75f, 0.2f), new Vector2(0, -40), new Vector2(940, 70));
            Txt(ay, "W A S D  moverse   ·   Shift  correr   ·   Espacio  saltar\nMouse  mirar   ·   E  recoger / depositar residuos   ·   T  hablar   ·   Tab  KPIs\nM  minimapa   ·   J  bitácora de datos   ·   Esc  pausa y ajustes\n" +
                    "<color=#F2C033>Mando:</color> stick izq. moverse · A saltar · Y recoger · X hablar · Start pausa · Select bitácora\n\n" +
                    "• Habla con el guía de cada zona y descubre los 7 lugares: cada uno trae un dato real.\n" +
                    "• Recoge la basura y llévala al contenedor de su color: el índice de salud del apu sube.\n" +
                    "• Cuida tu aliento: a más de 4 000 m correr cansa.\n" +
                    "• Con los 7 lugares, el portal de piedra te deja subir: Puna → Laderas → Glaciar.",
                22, FontStyle.Normal, Color.white, new Vector2(0, -120), new Vector2(940, 400)).supportRichText = true;
            Boton(ay, "VOLVER", new Vector2(0, -540), new Color(0.95f, 0.75f, 0.2f), () => panelAyuda.SetActive(false));
            panelAyuda.SetActive(false);
        }

        static Texture2D Paisaje()
        {
            int w = 256, h = 144; var t = new Texture2D(w, h, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            var cielo0 = new Color(0.16f, 0.27f, 0.55f); var cielo1 = new Color(0.55f, 0.72f, 0.92f);
            var nieve = new Color(0.94f, 0.96f, 1f); var roca = new Color(0.45f, 0.45f, 0.5f); var puna = new Color(0.72f, 0.6f, 0.36f);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float cumbre = 0.48f + 0.22f * Mathf.Max(0, 1 - Mathf.Abs(u - 0.55f) * 3.2f) + 0.1f * Mathf.Max(0, 1 - Mathf.Abs(u - 0.2f) * 5f) + 0.06f * Mathf.PerlinNoise(u * 8f, 1f);
                float lineaNieve = cumbre - 0.08f;
                float suelo = 0.3f + 0.04f * Mathf.PerlinNoise(u * 5f, 3f);
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)h; Color c;
                    if (v > cumbre) c = Color.Lerp(cielo1, cielo0, (v - cumbre) / (1 - cumbre));
                    else if (v > lineaNieve) c = nieve;
                    else if (v > suelo) c = Color.Lerp(roca, nieve, Mathf.InverseLerp(suelo, lineaNieve, v) * 0.35f);
                    else c = puna * (0.85f + 0.3f * v);
                    t.SetPixel(x, y, c);
                }
            }
            t.Apply(); return t;
        }

        RectTransform Caja(Transform p, Vector2 ancla, Vector2 pos, Vector2 tam, Color c)
        {
            var go = new GameObject("Caja", typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; go.GetComponent<Image>().color = c; return r;
        }

        Text Txt(Transform p, string s, int tam, FontStyle st, Color c, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = fuente; t.text = s; t.fontSize = tam; t.fontStyle = st; t.color = c; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        void Boton(Transform p, string s, Vector2 pos, Color c, UnityEngine.Events.UnityAction a, float ancho = 360f)
        {
            var go = new GameObject("Boton_" + s, typeof(RectTransform), typeof(Image), typeof(Button)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f); r.anchoredPosition = pos; r.sizeDelta = new Vector2(ancho, 72);
            go.GetComponent<Image>().color = c; go.GetComponent<Button>().onClick.AddListener(a);
            var t = Txt(r, s, 30, FontStyle.Bold, new Color(0.06f, 0.07f, 0.1f), Vector2.zero, new Vector2(ancho, 72));
            t.supportRichText = true; t.lineSpacing = 0.85f;
            t.GetComponent<Shadow>().enabled = false;
        }
    }
}
