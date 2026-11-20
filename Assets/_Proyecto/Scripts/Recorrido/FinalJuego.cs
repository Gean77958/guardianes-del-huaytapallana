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
    /// final: estado del apu según el índice de salud, resumen de la partida y 3 acciones reales para cuidar
    /// el agua. Botones para volver al inicio o salir.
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
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var cam = FindFirstObjectByType<CamaraTerceraPersona>(); if (cam != null) cam.enabled = false;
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

            float indice = IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor : -1f;
            string titulo, estado; Color col;
            if (indice < 0f) { titulo = "¡Llegaste al mirador del apu!"; estado = "Recorriste la puna, las laderas y el glaciar del Huaytapallana."; col = new Color(0.55f, 0.85f, 1f); }
            else if (indice >= 70f) { titulo = "¡El apu respira mejor!"; estado = "Dejaste el camino limpio: el índice de salud terminó en " + indice.ToString("0") + " / 100."; col = new Color(0.45f, 0.9f, 0.5f); }
            else if (indice >= 40f) { titulo = "El apu resiste"; estado = "El índice de salud terminó en " + indice.ToString("0") + " / 100. Aún quedó basura en el camino."; col = new Color(1f, 0.82f, 0.35f); }
            else { titulo = "El apu está en peligro"; estado = "El índice de salud terminó en " + indice.ToString("0") + " / 100. La basura y los errores lo dañaron."; col = new Color(1f, 0.45f, 0.35f); }

            ContinuidadPartida.Totales(out int rec, out int bien, out int mal);
            float seg = Time.time - (ContinuidadPartida.InicioPartida >= 0f ? ContinuidadPartida.InicioPartida : 0f);
            int dep = bien + mal;
            string resumen = "Residuos recogidos: " + rec + "   ·   bien clasificados: " + bien + (dep > 0 ? "   ·   acierto: " + (100f * bien / dep).ToString("0") + " %" : "") +
                             "   ·   tiempo total: " + KPIsPartida.FormatoTiempo(seg) +
                             (Guardianes.UI.RetoODS.Respondidas > 0 ? "   ·   Reto ODS: " + Guardianes.UI.RetoODS.Aciertos + "/" + Guardianes.UI.RetoODS.Respondidas : "");

            var cv = new GameObject("UI_Final", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 50;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var fondo = Caja(cv.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080), new Color(0.02f, 0.05f, 0.09f, 0.78f));
            var p = Caja(fondo, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 760), new Color(0.07f, 0.09f, 0.12f, 0.96f));
            Caja(p, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1240, 14), col);
            Txt(p, titulo, 58, FontStyle.Bold, col, new Vector2(0, -50), new Vector2(1160, 80), TextAnchor.MiddleCenter);
            Txt(p, estado, 28, FontStyle.Normal, Color.white, new Vector2(0, -140), new Vector2(1100, 80), TextAnchor.MiddleCenter);
            if (resumen != "") Txt(p, resumen, 22, FontStyle.Italic, new Color(1, 1, 1, 0.75f), new Vector2(0, -215), new Vector2(1160, 40), TextAnchor.MiddleCenter);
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
