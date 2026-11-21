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
            var cam = FindFirstObjectByType<CamaraTerceraPersona>(); if (cam != null) cam.enabled = false;
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            StartCoroutine(Consecuencias());
        }

        /// Antes del resumen, la montaña cambia según cómo la cuidó el jugador: agua, luz, plantas y fauna.
        IEnumerator Consecuencias()
        {
            float indice = IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor : 50f;
            int nivel = indice >= 70f ? 2 : indice >= 40f ? 1 : 0;
            if (Guardianes.Integracion.ClimaZona.Instancia != null) Guardianes.Integracion.ClimaZona.Instancia.enabled = false;
            var sol = RenderSettings.sun;
            if (sol == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sol = l; break; }
            float i0 = sol != null ? sol.intensity : 1f; Color c0 = sol != null ? sol.color : Color.white;
            float n0 = RenderSettings.fogDensity; Color f0 = RenderSettings.fogColor; Color a0 = RenderSettings.ambientLight;
            Color colSol = nivel == 2 ? new Color(1f, 0.9f, 0.74f) : nivel == 1 ? c0 : new Color(0.72f, 0.72f, 0.74f);
            float intSol = nivel == 2 ? i0 * 1.2f : nivel == 1 ? i0 : i0 * 0.65f;
            float niebla = nivel == 2 ? n0 * 0.4f : nivel == 1 ? n0 : Mathf.Max(n0 * 2.5f, 0.004f);
            Color colNiebla = nivel == 0 ? new Color(0.5f, 0.48f, 0.45f) : f0;
            Color colAgua = nivel == 2 ? new Color(0.25f, 0.62f, 0.78f, 0.85f) : nivel == 1 ? new Color(0.3f, 0.5f, 0.6f, 0.85f) : new Color(0.38f, 0.34f, 0.24f, 0.92f);
            Color tintePlanta = nivel == 2 ? new Color(0.85f, 1.1f, 0.8f) : nivel == 1 ? Color.white : new Color(0.85f, 0.72f, 0.5f);

            // agua: un material propio por renderer para no tocar los assets
            var aguas = new System.Collections.Generic.List<(Material m, Color de, string prop)>();
            foreach (var a in FindObjectsByType<Guardianes.Ambiente.AguaAnimada>(FindObjectsSortMode.None))
                foreach (var r in a.GetComponentsInChildren<Renderer>())
                {
                    var m = r.material; string prop = m.HasProperty("_BaseColor") ? "_BaseColor" : m.HasProperty("_Color") ? "_Color" : null;
                    if (prop != null) aguas.Add((m, m.GetColor(prop), prop));
                }
            // vegetación: un tinte por bloque de propiedades
            var plantas = new System.Collections.Generic.List<(Renderer r, Color c)>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                string nm = r.name.ToLowerInvariant();
                if (nm.Contains("ichu") || nm.Contains("planta") || nm.Contains("pasto") || nm.Contains("grass") || nm.Contains("bush") || nm.Contains("leave") || nm.Contains("copa") || nm.Contains("yareta") || nm.Contains("cojin"))
                {
                    var sm = r.sharedMaterial; if (sm == null || !sm.HasProperty("_BaseColor")) continue;
                    plantas.Add((r, sm.GetColor("_BaseColor")));
                }
            }
            var mpb = new MaterialPropertyBlock();
            // fauna: más con el apu sano, menos con el apu dañado
            if (nivel == 2)
            {
                var modelo = Guardianes.Ambiente.Condor.Todos.Count > 0 ? Guardianes.Ambiente.Condor.Todos[0] : null;
                for (int k = 0; modelo != null && k < 3; k++)
                {
                    var c = Instantiate(modelo.gameObject, modelo.transform.position + new Vector3(Random.Range(-60f, 60f), Random.Range(5f, 25f), Random.Range(-60f, 60f)), Quaternion.identity);
                    var cc = c.GetComponent<Guardianes.Ambiente.Condor>(); if (cc != null) cc.PasarSobre(transform.position + Random.insideUnitSphere * 30f);
                }
                foreach (var c in Guardianes.Ambiente.Condor.Todos.ToArray()) c.PasarSobre(transform.position + Vector3.up * 20f);
            }
            else if (nivel == 0)
            {
                int k = 0;
                foreach (var v in Guardianes.Ambiente.Vicuna.Todas.ToArray()) if (k++ % 2 == 0) v.gameObject.SetActive(false);
                k = 0;
                foreach (var v in Guardianes.Ambiente.Vizcacha.Todas.ToArray()) if (k++ % 2 == 0) v.gameObject.SetActive(false);
                k = 0;
                foreach (var c in Guardianes.Ambiente.Condor.Todos.ToArray()) if (k++ > 0) c.gameObject.SetActive(false);
            }
            // leyenda en pantalla
            var cvL = new GameObject("UI_Consecuencias", typeof(Canvas), typeof(CanvasScaler));
            var cL = cvL.GetComponent<Canvas>(); cL.renderMode = RenderMode.ScreenSpaceOverlay; cL.sortingOrder = 49;
            var scL = cvL.GetComponent<CanvasScaler>(); scL.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scL.referenceResolution = new Vector2(1920, 1080); scL.matchWidthOrHeight = 0.5f;
            var gL = cvL.AddComponent<CanvasGroup>(); gL.alpha = 0f;
            Caja(cvL.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1920, 120), Color.black);
            var franja = Caja(cvL.transform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920, 170), Color.black);
            string[] frases = {
                "El agua de la laguna se volvió turbia y bajó la fauna. La basura y el hielo que se pierde dejan huella: el apu necesita más guardianes.",
                "El apu resiste. El agua sigue corriendo hacia el Shullcas, pero todavía queda trabajo por hacer en el camino.",
                "El agua corre clara, los cóndores vuelan sobre el nevado y el ichu está verde. Así se ve una montaña cuidada." };
            if (Guardianes.Integracion.MisionesSecundarias.Completas >= Guardianes.Integracion.MisionesSecundarias.Total)
                frases[nivel] += " Don Mamerto, Lucía y Julián saben que pueden contar contigo.";
            Color[] colores = { new Color(1f, 0.55f, 0.45f), new Color(1f, 0.85f, 0.45f), new Color(0.55f, 0.95f, 0.6f) };
            var tL = Txt(franja, frases[nivel], 30, FontStyle.Normal, colores[nivel], new Vector2(0, 85), new Vector2(1500, 120), TextAnchor.MiddleCenter);
            tL.rectTransform.anchorMin = tL.rectTransform.anchorMax = tL.rectTransform.pivot = new Vector2(0.5f, 0f); tL.rectTransform.anchoredPosition = new Vector2(0, 25);

            var camara = Camera.main;
            Vector3 centro = transform.position; Vector3 desde = camara != null ? camara.transform.position : centro;
            var hacia = desde - centro; hacia.y = 0f; if (hacia.sqrMagnitude < 1f) hacia = Vector3.back; hacia.Normalize();
            const float dur = 8f;
            for (float k = 0f; k < dur; k += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 3f));
                if (sol != null) { sol.intensity = Mathf.Lerp(i0, intSol, u); sol.color = Color.Lerp(c0, colSol, u); }
                RenderSettings.fogDensity = Mathf.Lerp(n0, niebla, u); RenderSettings.fogColor = Color.Lerp(f0, colNiebla, u);
                RenderSettings.ambientLight = Color.Lerp(a0, nivel == 0 ? a0 * 0.75f : nivel == 2 ? a0 * 1.15f : a0, u);
                foreach (var a in aguas) a.m.SetColor(a.prop, Color.Lerp(a.de, colAgua, u));
                if (k < 3.2f) foreach (var pl in plantas) { if (pl.r == null) continue; pl.r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", pl.c * Color.Lerp(Color.white, tintePlanta, u)); pl.r.SetPropertyBlock(mpb); }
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
            else if (indice >= 70f) { titulo = "¡El apu respira mejor!"; estado = "Dejaste el camino limpio: el índice de salud terminó en " + indice.ToString("0") + " / 100."; col = new Color(0.45f, 0.9f, 0.5f); }
            else if (indice >= 40f) { titulo = "El apu resiste"; estado = "El índice de salud terminó en " + indice.ToString("0") + " / 100. Aún quedó basura en el camino."; col = new Color(1f, 0.82f, 0.35f); }
            else { titulo = "El apu está en peligro"; estado = "El índice de salud terminó en " + indice.ToString("0") + " / 100. La basura y los errores lo dañaron."; col = new Color(1f, 0.45f, 0.35f); }

            int colTot = Guardianes.Integracion.Exploracion.TotalColeccion, colEnc = Guardianes.Integracion.Exploracion.EncontradosColeccion;
            int secund = Guardianes.Integracion.MisionesSecundarias.Completas;
            if (indice >= 90f && secund >= Guardianes.Integracion.MisionesSecundarias.Total && colEnc * 10 >= colTot * 7)
            { titulo = "¡Leyenda del Huaytapallana!"; estado = "Limpiaste, investigaste y ayudaste a toda la montaña. El índice terminó en " + indice.ToString("0") + " / 100."; col = new Color(0.95f, 0.78f, 0.25f); }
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
