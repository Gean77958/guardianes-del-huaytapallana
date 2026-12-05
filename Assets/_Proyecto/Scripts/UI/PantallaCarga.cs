using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using F = Guardianes.UI.EstiloLibro.F;
using M = Guardianes.UI.EstiloMenus;

namespace Guardianes.UI
{
    /// <summary>
    /// Pantalla de carga entre zonas: panorámica de la zona de destino (captura del propio juego), su nombre, un dato
    /// verificado del Huaytapallana ("¿Sabías que…?") afín a la zona y una barra con el progreso REAL de la carga.
    /// Carga la escena en segundo plano (allowSceneActivation) y se desvanece al terminar.
    /// La barra nunca adelanta al progreso que informa Unity: mientras la escena espera su activación marca ese valor
    /// real (90 %) y llega al 100 % solo cuando la carga terminó. El tiempo mínimo de lectura no toca el porcentaje.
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
        // Datos afines a cada zona (índices de Datos).
        static readonly int[] DatosPuna = { 1, 2, 7 }, DatosLaderas = { 3, 4, 5 }, DatosGlaciar = { 0, 3, 6 };
        const float LecturaMinima = 3.2f;   // segundos para leer el dato (no afecta al porcentaje)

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

        CanvasGroup grupo; RectTransform relleno, foto, brujula; TextMeshProUGUI tPorcentaje, tEstado; float anchoBarra;

        IEnumerator Rutina(string escena, int indice)
        {
            Cargando = true;
            string destino = escena;
            if (string.IsNullOrEmpty(destino) && indice >= 0)
            {
                string ruta = SceneUtility.GetScenePathByBuildIndex(indice);
                destino = System.IO.Path.GetFileNameWithoutExtension(ruta);
            }
            Construir(destino ?? "");

            // aparece sobre el fundido a negro
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.35f) { grupo.alpha = t; Animar(); yield return null; }
            grupo.alpha = 1f;

            var op = !string.IsNullOrEmpty(escena) ? SceneManager.LoadSceneAsync(escena) : SceneManager.LoadSceneAsync(indice);
            if (op == null) { Cargando = false; Destroy(gameObject); yield break; }
            op.allowSceneActivation = false;
            float inicio = Time.unscaledTime, mostrado = 0f;
            while (op.progress < 0.9f || Time.unscaledTime - inicio < LecturaMinima)
            {
                mostrado = Mathf.MoveTowards(mostrado, op.progress, Time.unscaledDeltaTime * 1.5f);   // nunca por encima del real
                Mostrar(mostrado); Animar();
                yield return null;
            }
            Mostrar(op.progress);
            op.allowSceneActivation = true;
            while (!op.isDone) { Animar(); yield return null; }
            Mostrar(1f);
            tEstado.text = "En marcha";
            yield return null;
            for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime / 0.6f) { grupo.alpha = t; Animar(); yield return null; }
            Cargando = false;
            Destroy(gameObject);
        }

        void Mostrar(float p)
        {
            p = Mathf.Clamp01(p);
            relleno.sizeDelta = new Vector2(Mathf.Max(28f, anchoBarra * p), relleno.sizeDelta.y);
            relleno.GetComponent<Image>().enabled = p > 0.005f;
            tPorcentaje.text = Mathf.FloorToInt(p * 100f) + " %";
        }

        float tAnim;
        void Animar()
        {
            tAnim += Time.unscaledDeltaTime;
            if (foto != null) foto.localScale = Vector3.one * (1.02f + 0.03f * Mathf.Clamp01(tAnim / 8f));
            if (brujula != null) brujula.localRotation = Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(tAnim * 0.9f));
        }

        // ------------------------------------------------------------------ composición
        void Construir(string escena)
        {
            string numero, nombre, sub, fondo, ilus; int[] datos;
            if (escena.StartsWith("Zona1")) { numero = "ZONA 1"; nombre = "Puna"; sub = "≈ 4 400 m s. n. m."; fondo = "Fondos/Zona1_Puna"; ilus = "Ilus/Ichu"; datos = DatosPuna; }
            else if (escena.StartsWith("Zona2")) { numero = "ZONA 2"; nombre = "Laderas"; sub = "Morrenas al pie del glaciar"; fondo = "Fondos/Zona2_Laderas"; ilus = "Ilus/Rama"; datos = DatosLaderas; }
            else if (escena.StartsWith("Zona3")) { numero = "ZONA 3"; nombre = "Glaciar"; sub = "Área cerrada desde 2025 · sigue los banderines"; fondo = "Fondos/Zona3_Glaciar"; ilus = "Ilus/Montanas"; datos = DatosGlaciar; }
            else { numero = ""; nombre = "Guardianes del Huaytapallana"; sub = ""; fondo = "Fondos/Menu"; ilus = "Ilus/Brujula"; datos = null; }
            string dato = datos != null ? Datos[datos[Random.Range(0, datos.Length)]] : Datos[Random.Range(0, Datos.Length)];
            string icono = escena.StartsWith("Zona1") ? "Ico/Puna" : escena.StartsWith("Zona2") ? "Ico/Laderas" : escena.StartsWith("Zona3") ? "Ico/Glaciar" : "Ico/Brujula";

            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 200;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            grupo = gameObject.AddComponent<CanvasGroup>(); grupo.alpha = 0f; grupo.blocksRaycasts = true;
            var raiz = transform;

            var negro = M.Pleno(raiz, "Negro").gameObject.AddComponent<Image>(); negro.color = new Color(0.03f, 0.05f, 0.07f, 1f);
            var tex = Resources.Load<Texture2D>(fondo);
            if (tex != null) foto = M.Cubrir(raiz, tex).rectTransform;
            M.Vineta(raiz, 0.5f);
            M.DegradadoInferior(raiz, 340f, 0.8f);

            // nombre de la zona
            var cab = M.Caja(raiz, "Zona", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 240f), new Vector2(0.5f, 1f));
            if (numero != "")
            {
                M.Img(cab, EstiloExpedicion.Velo, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(220f, 40f), new Color(0.03f, 0.1f, 0.12f, 0.75f), true);
                var tn = M.Texto(cab, numero, F.SansNegrita, 24f, M.Oro, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(400f, 32f));
                tn.characterSpacing = 12f;
            }
            M.Img(cab, M.S("CintaTitulo"), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(numero != "" ? 820f : 1300f, 170f), Color.white);
            var nom = M.Texto(cab, nombre, F.Grabado, numero != "" ? 76f : 54f, Color.white, new Vector2(0.5f, 1f), new Vector2(36f, -108f), new Vector2(1200f, 96f));
            nom.enableWordWrapping = false; nom.enableVertexGradient = true;
            nom.colorGradient = new VertexGradient(new Color(1f, 0.97f, 0.88f), new Color(1f, 0.97f, 0.88f), M.Oro, M.Oro);
            nom.ForceMeshUpdate();
            var ic = M.Img(cab, EstiloLibro.S(icono), new Vector2(0.5f, 1f), new Vector2(-nom.preferredWidth * 0.5f - 20f, -108f), new Vector2(56f, 56f), M.Oro); ic.preserveAspect = true;
            if (sub != "")
            {
                M.Img(cab, EstiloExpedicion.Velo, new Vector2(0.5f, 1f), new Vector2(0f, -225f), new Vector2(640f, 46f), new Color(0.03f, 0.1f, 0.12f, 0.6f), true);
                var ts = M.Texto(cab, sub, F.Cursiva, 24f, M.Crema, new Vector2(0.5f, 1f), new Vector2(0f, -208f), new Vector2(900f, 34f));
                ts.enableWordWrapping = false;
            }
            cab.gameObject.AddComponent<EntradaSuave>().desde = new Vector2(0f, 24f);

            // tarjeta "¿Sabías que…?"
            var tarjeta = M.Caja(raiz, "Dato", new Vector2(1f, 0f), new Vector2(-370f, 300f), new Vector2(640f, 250f));
            tarjeta.localRotation = Quaternion.Euler(0f, 0f, 1.5f);
            var papel = M.Img(tarjeta, EstiloLibro.S("Libro/Ficha"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 250f), Color.white, true, 2.2f);
            var lt = EstiloLibro.S(ilus);
            if (lt != null) { var il = M.Img(tarjeta, lt, new Vector2(1f, 0.5f), new Vector2(-82f, -6f), new Vector2(130f, 170f), M.A(EstiloLibro.Sepia, 0.75f)); il.preserveAspect = true; }
            var tq = M.Texto(tarjeta, "¿Sabías que…?", F.Cursiva, 30f, EstiloLibro.OcreTinta, new Vector2(0f, 1f), new Vector2(46f, -40f), new Vector2(440f, 40f), TextAlignmentOptions.MidlineLeft);
            tq.rectTransform.pivot = new Vector2(0f, 0.5f);
            EstiloExpedicion.LineaTinta(tarjeta, new Vector2(46f, -64f), 180f, M.A(EstiloLibro.OcreTinta, 0.6f));
            var td = M.Texto(tarjeta, dato, F.Texto, 23f, EstiloLibro.Tinta, new Vector2(0f, 1f), new Vector2(46f, -84f), new Vector2(430f, 150f), TextAlignmentOptions.TopLeft);
            td.lineSpacing = 4f;
            var et = tarjeta.gameObject.AddComponent<EntradaSuave>(); et.desde = new Vector2(40f, 0f); et.retraso = 0.2f;

            // barra de progreso real
            var barra = M.Caja(raiz, "Barra", new Vector2(0f, 0f), new Vector2(150f, 92f), new Vector2(1040f, 90f), new Vector2(0f, 0.5f));
            var br = EstiloLibro.S("Ilus/Brujula");
            if (br != null) { var bi = M.Img(raiz, br, new Vector2(0f, 0f), new Vector2(92f, 92f), new Vector2(96f, 96f), M.A(M.Crema, 0.85f)); brujula = bi.rectTransform; }
            tEstado = M.Texto(barra, "Preparando la expedición…", F.Cursiva, 24f, M.Crema, new Vector2(0f, 0.5f), new Vector2(0f, 26f), new Vector2(700f, 34f), TextAlignmentOptions.MidlineLeft);
            tEstado.rectTransform.pivot = new Vector2(0f, 0.5f);
            anchoBarra = 900f;
            var pista = M.Img(barra, M.S("Pista"), new Vector2(0f, 0.5f), new Vector2(anchoBarra * 0.5f, -14f), new Vector2(anchoBarra + 8f, 26f), new Color(0f, 0f, 0f, 1f), true, 1.4f);
            var rel = M.Img(barra, M.S("RellenoOro"), new Vector2(0f, 0.5f), new Vector2(4f, -14f), new Vector2(28f, 18f), Color.white, true, 1.6f);
            relleno = rel.rectTransform; relleno.pivot = new Vector2(0f, 0.5f);
            tPorcentaje = M.Texto(barra, "0 %", F.SansNegrita, 26f, M.Crema, new Vector2(0f, 0.5f), new Vector2(anchoBarra + 28f, -14f), new Vector2(110f, 34f), TextAlignmentOptions.MidlineLeft);
            tPorcentaje.rectTransform.pivot = new Vector2(0f, 0.5f);
            Mostrar(0f);
        }
    }
}
