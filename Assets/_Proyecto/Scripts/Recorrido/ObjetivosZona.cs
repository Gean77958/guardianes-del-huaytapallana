using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Jugador;
using Guardianes.Mecanicas;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Lista de objetivos de la zona (a la izquierda, debajo de la brújula). Marca lo que ya hizo el Guardián
    /// y, debajo del objetivo actual, da una pista corta con la tecla o el botón del mando que toca usar.
    /// Lee los sistemas que ya existen (guía, hitos, residuos, Reto ODS, portal y mirador), así que no hay
    /// que configurar nada. La tecla O la oculta o la muestra (se recuerda entre partidas).
    /// La agrega ExtrasJuego en las zonas jugables.
    /// </summary>
    public class ObjetivosZona : MonoBehaviour
    {
        class Objetivo
        {
            public string texto, pista; public bool hecho, opcional;
            public Image marca; public Text tTexto;
            public bool avisado;
        }

        readonly List<Objetivo> objetivos = new List<Objetivo>();
        DialogoGuia[] guias;
        SalidaZona salida; FinalJuego mirador;
        int totalResiduos = -1;
        bool visible = true, finalAbierto;
        float proximo;

        CanvasGroup grupo; RectTransform panel; Text tPista; RectTransform rPista;
        Font fuente;

        const float Ancho = 440f, AltoFila = 32f;
        static readonly Color Oro = new Color(0.95f, 0.75f, 0.2f);
        static readonly Color Verde = new Color(0.45f, 0.88f, 0.5f);

        void Start()
        {
            visible = PlayerPrefs.GetInt("objetivos_visibles", 1) == 1;
            guias = FindObjectsByType<DialogoGuia>(FindObjectsSortMode.None);
            salida = FindFirstObjectByType<SalidaZona>();
            mirador = FindFirstObjectByType<FinalJuego>();
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            string guia = guias.Length > 0 && !string.IsNullOrEmpty(guias[0].nombre) ? guias[0].nombre : "el guía";
            if (guias.Length > 0) oGuia = Agregar("Habla con " + guia, "");
            oLugares = Agregar("Descubre los lugares", "");
            if (FindFirstObjectByType<MisionDeshielo>() != null)
                oDeshielo = Agregar("Resuelve «El secreto del deshielo»", "");
            oResiduos = Agregar("Limpia el camino", "", true);
            if (FindFirstObjectByType<SectoresZona>() != null) oSectores = Agregar("Restaura los sectores", "", true);
            oReto = Agregar("Responde el Reto ODS", "Aparece al llegar al portal con todos los lugares descubiertos.");
            oMeta = Agregar(mirador != null ? "Llega al mirador del apu" : "Cruza el portal de piedra", "");
            Construir();
        }

        Objetivo oGuia, oLugares, oDeshielo, oResiduos, oSectores, oReto, oMeta;

        Objetivo Agregar(string texto, string pista, bool opcional = false)
        {
            var o = new Objetivo { texto = texto, pista = pista, opcional = opcional };
            objetivos.Add(o);
            return o;
        }

        void Update()
        {
            // mostrar / ocultar
            bool alternar = Entrada.Objetivos;
            if (alternar && Time.timeScale > 0f)
            {
                visible = !visible;
                PlayerPrefs.SetInt("objetivos_visibles", visible ? 1 : 0);
            }

            bool tapado = Time.timeScale == 0f || Guardianes.UI.RetoODS.Activo || AlguienHabla() || finalAbierto;
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, visible && !tapado ? 1f : 0f, Time.unscaledDeltaTime * 4f);

            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 0.25f;
            Actualizar();
        }

        bool AlguienHabla()
        {
            foreach (var g in guias) if (g != null && g.Hablando) return true;
            return false;
        }

        void Actualizar()
        {
            var hud = RecorridoHUD.Instancia;
            var rec = RecolectorResiduos.Instancia;
            bool mando = Mando.Conectado;
            finalAbierto = mirador != null && GameObject.Find("UI_Final") != null;
            // 1. guía
            if (oGuia != null)
            {
                var o = oGuia;
                bool hablo = false; foreach (var g in guias) if (g != null && g.YaHablo) hablo = true;
                o.hecho = hablo;
                o.pista = "Acércate a " + (guias[0] != null ? guias[0].nombre : "él") + ": empieza a hablar solo.";
            }

            // 2. lugares
            {
                var o = oLugares;
                int vistos = hud != null ? hud.Vistos : 0, total = hud != null ? hud.Total : 0;
                o.texto = "Descubre los lugares  " + vistos + " / " + total;
                o.hecho = total > 0 && vistos >= total;
                o.pista = "Sigue la flecha de PRÓXIMO LUGAR" + (mando ? " (cruceta ↑ abre el minimapa)." : " (M abre el minimapa).");
            }

            // misión de la zona (Laderas)
            if (oDeshielo != null)
            {
                var m = MisionDeshielo.Instancia;
                oDeshielo.hecho = m == null || m.EtapaActual == MisionDeshielo.Etapa.Completa;
                if (m != null && !oDeshielo.hecho)
                {
                    oDeshielo.texto = "Resuelve «El secreto del deshielo»  " + m.Hallazgos + " / " + m.TotalHallazgos;
                    oDeshielo.pista = string.IsNullOrEmpty(m.Objetivo) ? "Habla con la guía para empezar la investigación." : m.Objetivo + ".";
                }
            }

            // 3. residuos (opcional para avanzar, pero sube el índice del apu)
            {
                var o = oResiduos;
                int quedan = Residuo.Activos.Count;
                int cargando = rec != null ? rec.Carga.Count : 0;
                if (totalResiduos < 0 && Time.timeSinceLevelLoad > 0.5f) totalResiduos = quedan + cargando;
                int total = Mathf.Max(totalResiduos, 0);
                int listos = Mathf.Max(0, total - quedan - cargando);
                o.texto = total > 0 ? "Limpia el camino  " + listos + " / " + total : "Limpia el camino";
                o.hecho = total > 0 && quedan == 0 && cargando == 0;
                string tecla = mando ? "Y" : "E";
                o.pista = cargando > 0
                    ? "Llevas " + cargando + (cargando == 1 ? " residuo" : " residuos") + ": deposítalo en el contenedor de su color (" + tecla + ")."
                    : "Pulsa " + tecla + " junto a la basura para recogerla. Bien clasificada, suma al Puntaje de conservación.";
            }

            // sectores (opcional: cada uno suma al Puntaje de conservación)
            if (oSectores != null)
            {
                var sz = SectoresZona.Instancia;
                if (sz != null && sz.sectores != null && sz.sectores.Length > 0)
                {
                    oSectores.texto = "Restaura los sectores  " + sz.Completos + " / " + sz.sectores.Length;
                    oSectores.hecho = sz.Completos >= sz.sectores.Length;
                    var s0 = sz.Actual;
                    oSectores.pista = s0 != null && !s0.completo
                        ? "Sector " + s0.nombre + ": lugares " + s0.HitosVistos + "/" + s0.HitosTotal + ", residuos " + s0.ResiduosBien + "/" + s0.ResiduosTotal +
                          (s0.especie != EspecieSector.Ninguna ? ", " + SectoresZona.Nombre(s0.especie).ToLowerInvariant() + (s0.especieVista ? " ✓" : "") : "") + "."
                        : "Cada sector restaurado suma 5 al Puntaje de conservación.";
                }
                else { oSectores.hecho = true; oSectores.texto = "Restaura los sectores"; }
            }

            // 4. Reto ODS
            {
                var o = oReto;
                o.hecho = Guardianes.UI.RetoODS.Completado(Guardianes.UI.RetoODS.ZonaActual());
            }

            // 5. salida o mirador
            {
                var o = oMeta;
                o.hecho = mirador != null ? finalAbierto : ContinuidadPartida.ZonasCompletas > zonasAlEmpezar;
                Transform meta = mirador != null ? mirador.transform : (salida != null ? salida.transform : null);
                var j = RecorridoHUD.Jugador;
                string dist = meta != null && j != null ? "  ·  a " + Mathf.RoundToInt(Vector3.Distance(meta.position, j.position)) + " m" : "";
                o.pista = (mirador != null ? "Sube hasta el mirador al final del sendero" : "Camina hasta el anillo de piedra al final del sendero") + dist + ".";
            }

            // pintar y avisar
            Objetivo actual = null;
            foreach (var o in objetivos)
            {
                if (o.hecho && !o.avisado)
                {
                    o.avisado = true;
                    if (Time.timeSinceLevelLoad > 2f) Guardianes.Audio.GestorAudio.Sfx("seleccionar", 0.5f, 0f);
                }
                if (actual == null && !o.hecho && !o.opcional) actual = o;
                o.marca.color = o.hecho ? Verde : (o == actual ? Oro : new Color(1, 1, 1, 0.22f));
                o.tTexto.text = o.texto + (o.opcional && !o.hecho ? "  <size=15><color=#FFFFFF88>opcional</color></size>" : "");
                o.tTexto.color = o.hecho ? new Color(1, 1, 1, 0.45f) : (o == actual ? Color.white : new Color(1, 1, 1, 0.8f));
            }

            // pista: la del objetivo actual; si lleva residuos, primero esa
            var res = oResiduos;
            var conPista = rec != null && rec.Carga.Count > 0 && !res.hecho ? res : actual;
            tPista.text = conPista != null ? conPista.pista : "Zona completa. ¡Bien hecho, Guardián!";

            // colocar la pista debajo de su fila
            int fila = conPista != null ? objetivos.IndexOf(conPista) : objetivos.Count - 1;
            float y = -44f - (fila + 1) * AltoFila;
            for (int n = 0; n < objetivos.Count; n++)
            {
                float yy = -44f - n * AltoFila - (n > fila ? 46f : 0f);
                ((RectTransform)objetivos[n].marca.transform).anchoredPosition = new Vector2(18, yy - 8f);
                ((RectTransform)objetivos[n].tTexto.transform).anchoredPosition = new Vector2(44, yy);
            }
            rPista.anchoredPosition = new Vector2(44, y + 2f);
            panel.sizeDelta = new Vector2(Ancho, 44f + objetivos.Count * AltoFila + 46f + 10f);
        }

        int zonasAlEmpezar;
        void Awake() { zonasAlEmpezar = ContinuidadPartida.ZonasCompletas; }

        // ------------------------------------------------------------------ interfaz
        void Construir()
        {
            var cv = new GameObject("Canvas_Objetivos", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 12;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            var go = new GameObject("Objetivos", typeof(RectTransform), typeof(Image));
            panel = (RectTransform)go.transform; panel.SetParent(cv.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0, 1);
            panel.anchoredPosition = new Vector2(40, -228);
            panel.sizeDelta = new Vector2(Ancho, 250);
            var im = go.GetComponent<Image>(); im.color = new Color(0, 0, 0, 0.45f); im.raycastTarget = false;
            grupo = go.AddComponent<CanvasGroup>(); grupo.alpha = 0f; grupo.blocksRaycasts = false;

            var barra = new GameObject("Barra", typeof(RectTransform), typeof(Image));
            var rb = (RectTransform)barra.transform; rb.SetParent(panel, false);
            rb.anchorMin = new Vector2(0, 0); rb.anchorMax = new Vector2(0, 1); rb.pivot = new Vector2(0, 0.5f);
            rb.sizeDelta = new Vector2(6, 0); rb.anchoredPosition = Vector2.zero;
            var ib = barra.GetComponent<Image>(); ib.color = Oro; ib.raycastTarget = false;

            Texto("OBJETIVOS", 20, true, Oro, new Vector2(16, -10), new Vector2(240, 28));
            Texto(Mando.Conectado ? "" : "O  ocultar", 15, false, new Color(1, 1, 1, 0.45f), new Vector2(Ancho - 110, -14), new Vector2(100, 22));

            foreach (var o in objetivos)
            {
                var m = new GameObject("Marca", typeof(RectTransform), typeof(Image));
                var rm = (RectTransform)m.transform; rm.SetParent(panel, false);
                rm.anchorMin = rm.anchorMax = rm.pivot = new Vector2(0, 1); rm.sizeDelta = new Vector2(16, 16);
                o.marca = m.GetComponent<Image>(); o.marca.raycastTarget = false;
                o.tTexto = Texto(o.texto, 20, false, Color.white, new Vector2(44, 0), new Vector2(Ancho - 54, AltoFila));
                o.tTexto.supportRichText = true;
            }
            tPista = Texto("", 17, false, new Color(1f, 0.92f, 0.7f, 0.95f), new Vector2(44, 0), new Vector2(Ancho - 56, 44));
            tPista.fontStyle = FontStyle.Italic;
            rPista = (RectTransform)tPista.transform;
            Actualizar();
        }

        Text Texto(string s, int tam, bool negrita, Color col, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var r = (RectTransform)go.transform; r.SetParent(panel, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>();
            t.font = fuente; t.text = s; t.fontSize = tam; t.color = col;
            t.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.UpperLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}
