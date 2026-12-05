using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Jugador;
using Guardianes.Mecanicas;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Mirador final (Zona 3). Cuando el Guardián llega con todos los hitos descubiertos, muestra la pantalla
    /// final: el resultado de la expedición según el Puntaje de conservación (que mide el desempeño del jugador, no el
    /// estado ecológico del Huaytapallana), resumen de la partida y 3 acciones reales para cuidar el agua. El paisaje no
    /// cambia con el puntaje. Botones para volver al inicio o salir.
    /// </summary>
    public class FinalJuego : MonoBehaviour
    {
        public float radio = 7f;
        bool mostrado; float proximoAviso;
        Font fuente;

        void Update()
        {
            if (mostrado) return;
            var j = RecorridoHUD.Jugador;
            if (j == null || (j.position - transform.position).sqrMagnitude > radio * radio) return;
            int faltan = 0;
            var hudR = RecorridoHUD.Instancia;
            if (hudR != null && hudR.Total > 0) faltan = Mathf.Max(0, hudR.Total - hudR.Vistos);
            else foreach (var p in FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) if (!p.descubierto) faltan++;
            if (faltan > 0)
            {
                if (Time.time > proximoAviso && RecorridoHUD.Instancia != null)
                {
                    proximoAviso = Time.time + 6f;
                    RecorridoHUD.Instancia.MostrarAviso("Antes de mirar el apu, descubre " + faltan + (faltan == 1 ? " lugar más." : " lugares más."), 4f);
                }
                return;
            }
            // Reto ODS del glaciar antes de la pantalla final
            string z = Guardianes.UI.RetoODS.ZonaActual();
            if (!Guardianes.UI.RetoODS.Completado(z))
            {
                if (!Guardianes.UI.RetoODS.Activo) Guardianes.UI.RetoODS.Iniciar(z);
                return;
            }
            // Mirador del tiempo: 1976 → 2006 sobre el nevado, luego la pantalla final
            if (!tiempoVisto)
            {
                tiempoVisto = true; mostrado = true;
                MiradorTiempo.Iniciar(transform.position, () => { mostrado = false; Mostrar(); });
                return;
            }
            Mostrar();
        }
        bool tiempoVisto;

        void Mostrar()
        {
            mostrado = true;
            var g = FindFirstObjectByType<GuardianJugador>(); if (g != null) g.puedeMoverse = false;
            var cam = FindFirstObjectByType<CamaraTerceraPersona>(); if (cam != null) cam.enabled = false;
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            StartCoroutine(Consecuencias());
        }

        /// Cierre de la expedición antes del resumen: una órbita lenta de la cámara alrededor del mirador con una frase.
        /// No toca la luz, la niebla, el agua, la vegetación ni la fauna: el entorno queda como lo define la escena. El
        /// Puntaje de conservación mide el desempeño del jugador en el juego, no el estado ecológico del Huaytapallana,
        /// así que no cambia el paisaje (antes tiñó agua y plantas, cambió sol y niebla y añadió o apagó fauna según él).
        IEnumerator Consecuencias()
        {
            // leyenda en pantalla
            var cvL = new GameObject("UI_Consecuencias", typeof(Canvas), typeof(CanvasScaler));
            var cL = cvL.GetComponent<Canvas>(); cL.renderMode = RenderMode.ScreenSpaceOverlay; cL.sortingOrder = 49;
            var scL = cvL.GetComponent<CanvasScaler>(); scL.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scL.referenceResolution = new Vector2(1920, 1080); scL.matchWidthOrHeight = 0.5f;
            var gL = cvL.AddComponent<CanvasGroup>(); gL.alpha = 0f;
            Caja(cvL.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1920, 120), Color.black);
            var franja = Caja(cvL.transform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920, 170), Color.black);
            string frase = "Llegaste al final de la expedición.";
            if (Guardianes.Integracion.MisionesSecundarias.Completas >= Guardianes.Integracion.MisionesSecundarias.Total)
                frase += " Don Mamerto, Lucía y Julián saben que pueden contar contigo.";
            var tL = Txt(franja, frase, 30, FontStyle.Normal, new Color(0.95f, 0.92f, 0.84f), new Vector2(0, 85), new Vector2(1500, 120), TextAnchor.MiddleCenter);
            tL.rectTransform.anchorMin = tL.rectTransform.anchorMax = tL.rectTransform.pivot = new Vector2(0.5f, 0f); tL.rectTransform.anchoredPosition = new Vector2(0, 25);

            var camara = Camera.main;
            Vector3 centro = transform.position; Vector3 desde = camara != null ? camara.transform.position : centro;
            var hacia = desde - centro; hacia.y = 0f; if (hacia.sqrMagnitude < 1f) hacia = Vector3.back; hacia.Normalize();
            const float dur = 8f;
            for (float k = 0f; k < dur; k += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 3f));
                gL.alpha = Mathf.Clamp01(Mathf.Min(k * 1.2f, (dur - k) * 1.5f + 0.4f));
                if (camara != null)
                {
                    var dir = Quaternion.AngleAxis(k * 6f, Vector3.up) * hacia;
                    var pos = centro + dir * Mathf.Lerp(14f, 26f, k / dur) + Vector3.up * Mathf.Lerp(6f, 14f, k / dur);
                    camara.transform.position = Vector3.Lerp(desde, pos, u);
                    camara.transform.rotation = Quaternion.Slerp(camara.transform.rotation, Quaternion.LookRotation(centro + Vector3.up * 8f - camara.transform.position - dir * 10f), Time.deltaTime * 2f);
                }
                if (Guardianes.Jugador.Entrada.Continuar && k > 2f) k = Mathf.Max(k, dur - 0.5f);
                yield return null;
            }
            Destroy(cvL);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            ConstruirUI();
        }

        void ConstruirUI()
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

            float indice = IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor : -1f;
            string titulo, estado; Color col;
            if (indice < 0f) { titulo = "¡Llegaste al mirador del apu!"; estado = "Recorriste la puna, las laderas y el glaciar del Huaytapallana."; col = new Color(0.55f, 0.85f, 1f); }
            else if (indice >= 70f) { titulo = "Expedición destacada"; estado = "Tu Puntaje de conservación terminó en " + indice.ToString("0") + " / 100. Muy buen desempeño en la expedición."; col = Guardianes.UI.EstiloExpedicion.Ocre; }
            else if (indice >= 40f) { titulo = "Expedición completada"; estado = "Tu Puntaje de conservación terminó en " + indice.ToString("0") + " / 100. Puedes mejorarlo en otra expedición."; col = Guardianes.UI.EstiloExpedicion.Ocre; }
            else { titulo = "Expedición por mejorar"; estado = "Tu Puntaje de conservación terminó en " + indice.ToString("0") + " / 100. Los errores de clasificación y los residuos junto a la laguna restaron puntos."; col = Guardianes.UI.EstiloExpedicion.Ocre; }

            int colTot = Guardianes.Integracion.Exploracion.TotalColeccion, colEnc = Guardianes.Integracion.Exploracion.EncontradosColeccion;
            int secund = Guardianes.Integracion.MisionesSecundarias.Completas;
            if (indice >= 90f && secund >= Guardianes.Integracion.MisionesSecundarias.Total && colEnc * 10 >= colTot * 7)
            { titulo = "¡Leyenda del Huaytapallana!"; estado = "Clasificaste, investigaste y completaste todas las misiones. Tu Puntaje de conservación terminó en " + indice.ToString("0") + " / 100."; col = new Color(0.95f, 0.78f, 0.25f); }
            string estadisticas = "Colección " + colEnc + "/" + colTot + "   ·   misiones secundarias " + secund + "/" + Guardianes.Integracion.MisionesSecundarias.Total +
                                  "   ·   especies fotografiadas " + Guardianes.Integracion.MisionesSecundarias.Fotos + "   ·   mejor racha " + Guardianes.UI.RachaGuardian.Mejor;
            ContinuidadPartida.Totales(out int rec, out int bien, out int mal);
            float seg = Time.time - (ContinuidadPartida.InicioPartida >= 0f ? ContinuidadPartida.InicioPartida : 0f);
            int dep = bien + mal;
            string resumen = "Residuos recogidos: " + rec + "   ·   bien clasificados: " + bien + (dep > 0 ? "   ·   acierto: " + (100f * bien / dep).ToString("0") + " %" : "") +
                             "   ·   tiempo total: " + KPIsPartida.FormatoTiempo(seg) +
                             (Guardianes.UI.RetoODS.Respondidas > 0 ? "   ·   Reto ODS: " + Guardianes.UI.RetoODS.Aciertos + "/" + Guardianes.UI.RetoODS.Respondidas : "");

            var cv = new GameObject("UI_Final", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 50;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var fondo = Caja(cv.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080), new Color(0.02f, 0.05f, 0.09f, 0.45f));
            var p = Caja(fondo, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 760), new Color(0.07f, 0.09f, 0.12f, 0.96f));
            Caja(p, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1240, 14), col);
            Txt(p, titulo, 58, FontStyle.Bold, col, new Vector2(0, -50), new Vector2(1160, 80), TextAnchor.MiddleCenter);
            Txt(p, estado, 28, FontStyle.Normal, Color.white, new Vector2(0, -140), new Vector2(1100, 80), TextAnchor.MiddleCenter);
            if (resumen != "") Txt(p, resumen, 21, FontStyle.Italic, new Color(1, 1, 1, 0.75f), new Vector2(0, -205), new Vector2(1160, 34), TextAnchor.MiddleCenter);
            Txt(p, estadisticas, 19, FontStyle.Normal, new Color(0.95f, 0.8f, 0.4f, 0.85f), new Vector2(0, -238), new Vector2(1160, 30), TextAnchor.MiddleCenter);
            Txt(p, "Lo que sí puedes hacer", 32, FontStyle.Bold, Color.white, new Vector2(0, -280), new Vector2(1100, 44), TextAnchor.MiddleCenter);
            string[] acciones = {
                "1.  Si visitas la montaña, baja toda tu basura: tras las fiestas de 2024 se sacaron más de 80 toneladas del Huaytapallana.",
                "2.  Separa tus residuos por color (NTP 900.058:2019): menos basura en los botaderos y más reciclaje.",
                "3.  Cuida el agua: el Shullcas nace en las lagunas del apu y llega a las casas de Huancayo." };
            for (int i = 0; i < acciones.Length; i++)
                Txt(p, acciones[i], 23, FontStyle.Normal, new Color(1, 1, 1, 0.92f), new Vector2(0, -340 - i * 62), new Vector2(1080, 60), TextAnchor.MiddleLeft);
            Txt(p, "Fuentes: Diario Correo (01/10/2024); Inacal – NTP 900.058:2019; RPP (2013).", 16, FontStyle.Italic, new Color(1, 1, 1, 0.5f), new Vector2(0, -540), new Vector2(1080, 30), TextAnchor.MiddleCenter);
            // estrellas: 1 por llegar al mirador, +1 con índice ≥ 70, +1 con 80 % de acierto al clasificar
            int estrellas = 1 + (indice >= 70f ? 1 : 0) + (dep > 0 && bien >= 0.8f * dep ? 1 : 0);
            string oro = "<color=#F2C033>", gris = "<color=#FFFFFF33>";
            string est = oro + new string('★', estrellas) + "</color>" + gris + new string('★', 3 - estrellas) + "</color>";
            var tEst = Txt(p, est, 46, FontStyle.Normal, Color.white, new Vector2(0, -572), new Vector2(400, 56), TextAnchor.MiddleCenter);
            tEst.supportRichText = true;
            // rango alcanzado
            Txt(p, "Rango: " + Guardianes.UI.Rangos.Nombre + "  ·  " + Guardianes.UI.Rangos.Total + " pts", 22, FontStyle.Bold, new Color(0.95f, 0.75f, 0.2f),
                new Vector2(-400, -586), new Vector2(420, 30), TextAnchor.MiddleCenter);
            // récord guardado para el menú
            Guardianes.UI.Logros.AlTerminar(indice);
            Guardianes.Recorrido.PartidaGuardada.Borrar();   // partida terminada: ya no hay nada que continuar
            Txt(p, "Logros  " + Guardianes.UI.Logros.Conseguidos + " / " + Guardianes.UI.Logros.Todos.Length, 20, FontStyle.Bold, new Color(0.95f, 0.75f, 0.2f, 0.85f),
                new Vector2(400, -586), new Vector2(240, 30), TextAnchor.MiddleCenter);
            if (estrellas > PlayerPrefs.GetInt("record_estrellas", 0)) PlayerPrefs.SetInt("record_estrellas", estrellas);
            if (indice > PlayerPrefs.GetFloat("record_indice", -1f)) PlayerPrefs.SetFloat("record_indice", indice);
            PlayerPrefs.Save();
            Boton(p, "Volver al inicio", new Vector2(-180, -640), col, () => { Time.timeScale = 1f; SceneManager.LoadScene(0); });
            Boton(p, "Salir", new Vector2(180, -640), new Color(0.75f, 0.75f, 0.78f), () => { Application.Quit(); });
        }

        RectTransform Caja(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color c)
        {
            var go = new GameObject("Caja", typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; go.GetComponent<Image>().color = c; return r;
        }

        Text Txt(Transform padre, string s, int tam, FontStyle st, Color c, Vector2 pos, Vector2 caja, TextAnchor al)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = fuente; t.text = s; t.fontSize = tam; t.fontStyle = st; t.color = c; t.alignment = al;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        void Boton(Transform padre, string s, Vector2 pos, Color c, UnityEngine.Events.UnityAction accion)
        {
            var go = new GameObject("Boton_" + s, typeof(RectTransform), typeof(Image), typeof(Button)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f); r.anchoredPosition = pos; r.sizeDelta = new Vector2(300, 70);
            go.GetComponent<Image>().color = c; go.GetComponent<Button>().onClick.AddListener(accion);
            var t = Txt(r, s, 28, FontStyle.Bold, new Color(0.06f, 0.07f, 0.09f), new Vector2(0, 0), new Vector2(300, 70), TextAnchor.MiddleCenter);
        }
    }
}
