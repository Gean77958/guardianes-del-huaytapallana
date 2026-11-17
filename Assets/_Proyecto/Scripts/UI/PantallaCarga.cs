using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Guardianes.UI
{
    /// <summary>
    /// Pantalla de carga entre zonas: nombre de la zona que viene, un dato verificado del Huaytapallana
    /// ("¿Sabías que…?") y una barra de progreso. Carga la escena en segundo plano y se desvanece al terminar.
    /// Uso: PantallaCarga.Cargar("Zona2_Laderas") o PantallaCarga.Cargar(indiceBuild).
    /// </summary>
    public class PantallaCarga : MonoBehaviour
    {
        // Datos tomados de los diálogos y tarjetas del juego (mismas fuentes del GDD).
        static readonly string[] Datos =
        {
            "Entre 1976 y 2006 el glaciar del Huaytapallana perdió más de la mitad de su hielo.",
            "El río Shullcas nace en las lagunas del apu y lleva agua a las casas de Huancayo.",
            "El Área de Conservación Regional Huaytapallana se creó en 2011 y protege 22 406 hectáreas.",
            "En 30 años, el frente del glaciar retrocedió 548 metros.",
            "En 1990 un aluvión bajó por el Shullcas y dejó más de 3 000 damnificados.",
            "Tras las fiestas de 2024 se sacaron más de 80 toneladas de basura del Huaytapallana.",
            "La cumbre del Huaytapallana mide unos 5 557 metros sobre el nivel del mar.",
            "Separar los residuos por color (NTP 900.058:2019) permite reciclar más y botar menos.",
        };

        public static bool Cargando { get; private set; }

        public static void Cargar(string escena) => Iniciar(escena, -1);
        public static void Cargar(int indice) => Iniciar(null, indice);

        static void Iniciar(string escena, int indice)
        {
            if (Cargando) return;
            var go = new GameObject("=== PantallaCarga ===");
            DontDestroyOnLoad(go);
            go.AddComponent<PantallaCarga>().StartCoroutine(go.GetComponent<PantallaCarga>().Rutina(escena, indice));
        }

        CanvasGroup grupo; Image barra;

        IEnumerator Rutina(string escena, int indice)
        {
            Cargando = true;
            string destino = escena;
            if (string.IsNullOrEmpty(destino) && indice >= 0)
            {
                string ruta = SceneUtility.GetScenePathByBuildIndex(indice);
                destino = System.IO.Path.GetFileNameWithoutExtension(ruta);
            }
            Construir(Titulo(destino), Datos[Random.Range(0, Datos.Length)]);

            // aparece sobre el fundido a negro
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.35f) { grupo.alpha = t; yield return null; }
            grupo.alpha = 1f;

            var op = !string.IsNullOrEmpty(escena) ? SceneManager.LoadSceneAsync(escena) : SceneManager.LoadSceneAsync(indice);
            if (op == null) { Cargando = false; Destroy(gameObject); yield break; }
            op.allowSceneActivation = false;
            float inicio = Time.unscaledTime, mostrado = 0f;
            while (op.progress < 0.9f || Time.unscaledTime - inicio < 3.2f)   // tiempo mínimo para leer el dato
            {
                float real = Mathf.Clamp01(op.progress / 0.9f);
                float porTiempo = Mathf.Clamp01((Time.unscaledTime - inicio) / 3.2f);
                mostrado = Mathf.MoveTowards(mostrado, Mathf.Min(real, porTiempo), Time.unscaledDeltaTime * 1.5f);
                barra.fillAmount = mostrado;
                yield return null;
            }
            barra.fillAmount = 1f;
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            yield return null;
            for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime / 0.6f) { grupo.alpha = t; yield return null; }
            Cargando = false;
            Destroy(gameObject);
        }

        static string Titulo(string escena)
        {
            if (string.IsNullOrEmpty(escena)) return "";
            if (escena.StartsWith("Zona1")) return "ZONA 1 · PUNA";
            if (escena.StartsWith("Zona2")) return "ZONA 2 · LADERAS";
            if (escena.StartsWith("Zona3")) return "ZONA 3 · GLACIAR";
            if (escena.StartsWith("Menu")) return "GUARDIANES DEL HUAYTAPALLANA";
            return escena.ToUpperInvariant();
        }

        void Construir(string titulo, string dato)
        {
            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 200;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            grupo = gameObject.AddComponent<CanvasGroup>(); grupo.alpha = 0f; grupo.blocksRaycasts = true;
            var raiz = transform;

            var fondo = Caja(raiz, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), new Color(0.03f, 0.05f, 0.09f, 1f));
            Caja(raiz, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(120, 6), new Color(0.95f, 0.75f, 0.2f));
            Texto(raiz, titulo, 72, true, Color.white, new Vector2(0, 250), new Vector2(1600, 100));
            Texto(raiz, "¿SABÍAS QUE…?", 26, true, new Color(0.95f, 0.75f, 0.2f), new Vector2(0, 80), new Vector2(1400, 40));
            Texto(raiz, dato, 34, false, new Color(1, 1, 1, 0.92f), new Vector2(0, 20), new Vector2(1300, 120));

            Caja(raiz, new Vector2(0.5f, 0.5f), new Vector2(0, -260), new Vector2(700, 8), new Color(1, 1, 1, 0.15f));
            var b = Caja(raiz, new Vector2(0.5f, 0.5f), new Vector2(0, -260), new Vector2(700, 8), new Color(0.95f, 0.75f, 0.2f));
            barra = b.GetComponent<Image>();
            barra.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            barra.type = Image.Type.Filled; barra.fillMethod = Image.FillMethod.Horizontal; barra.fillAmount = 0f;
            Texto(raiz, "Subiendo al apu…", 22, false, new Color(1, 1, 1, 0.5f), new Vector2(0, -300), new Vector2(700, 34));
            fondo.SetAsFirstSibling();
        }

        static RectTransform Caja(Transform p, Vector2 ancla, Vector2 pos, Vector2 tam, Color c)
        {
            var go = new GameObject("Caja", typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; go.GetComponent<Image>().color = c; return r;
        }

        static void Texto(Transform p, string s, int tam, bool negrita, Color c, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = GestorFuente.Fuente(negrita); t.text = s; t.fontSize = tam; t.color = c;
            t.fontStyle = negrita && !GestorFuente.TieneNegrita ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
        }
    }
}
