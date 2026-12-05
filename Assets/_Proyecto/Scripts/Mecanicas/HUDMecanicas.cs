using System.Text;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// HUD de las mecánicas, armado por código y aparte de RecorridoHUD (que no se toca):
    /// barra "Puntaje de conservación" (arriba al centro) con el último motivo, carga del Guardián
    /// (abajo a la derecha), indicación de la tecla E, mensaje de cada depósito y panel de KPIs (Tab).
    /// </summary>
    public class HUDMecanicas : MonoBehaviour
    {
        public float duracionMensaje = 9f;
        public float duracionMotivo = 6f;

        Font fuente;
        Text tValor, tMotivo, tCarga, tIndicacion, tMsgTitulo, tMsgTexto, tKPIs;
        Image barra, franjaMsg;
        CanvasGroup gMotivo, gIndicacion, gMensaje, gKPIs;
        float finMensaje, finMotivo, mostrado = -1f;
        bool verKPIs;

        IndiceSalud indice;
        RecolectorResiduos recolector;

        void Start()
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Construir();
            indice = IndiceSalud.Instancia;
            recolector = RecolectorResiduos.Instancia;
            if (indice != null) indice.OnMotivo += AlMotivo;
            if (recolector != null)
            {
                recolector.OnCargaCambio += ActualizarCarga;
                recolector.OnDeposito += AlDeposito;
            }
            ActualizarCarga();
        }

        void OnDestroy()
        {
            if (indice != null) indice.OnMotivo -= AlMotivo;
            if (recolector != null)
            {
                recolector.OnCargaCambio -= ActualizarCarga;
                recolector.OnDeposito -= AlDeposito;
            }
        }

        // ------------------------------------------------------------------ eventos
        void AlMotivo(float cambio, string motivo)
        {
            // el indicador del puntaje ya muestra «+3» junto al valor: aquí solo el motivo (si el indicador no está, la cifra sigue)
            string signo = cambio >= 0f ? "+" : "−";
            tMotivo.text = Guardianes.UI.PulsoHuaytapallana.MuestraVariacion ? motivo : signo + Mathf.Abs(cambio).ToString("0.#") + "  ·  " + motivo;
            tMotivo.color = Guardianes.UI.EstiloExpedicion.Crema;   // el signo ya dice si sube o baja: sin verde ni rojo
            finMotivo = Time.time + duracionMotivo;
        }

        void AlDeposito(string titulo, string texto, bool correcto)
        {
            tMsgTitulo.text = titulo;
            tMsgTexto.text = texto;
            var c = correcto ? new Color(0.35f, 0.8f, 0.4f) : new Color(0.95f, 0.45f, 0.3f);
            franjaMsg.color = c; tMsgTitulo.color = c;
            finMensaje = Time.time + duracionMensaje;
        }

        void ActualizarCarga()
        {
            var sb = new StringBuilder();
            int n = recolector != null ? recolector.Carga.Count : 0;
            int cap = recolector != null ? recolector.capacidad : 3;
            sb.Append("LLEVAS  ").Append(n).Append(" / ").Append(cap).Append('\n');
            for (int i = 0; i < n; i++)
            {
                var t = recolector.Carga[i];
                bool sel = i == recolector.Seleccion;
                sb.Append(sel ? "> " : "   ").Append(t != null ? t.nombre : "?");
                if (t != null) sb.Append("  (").Append(Categorias.Nombre(t.categoria)).Append(')');
                sb.Append('\n');
            }
            if (n == 0) sb.Append("   (nada)\n");
            tCarga.text = sb.ToString().TrimEnd('\n');
        }

        // ------------------------------------------------------------------ cada frame
        void Update()
        {
            if (Guardianes.Jugador.Entrada.KPIs) verKPIs = !verKPIs;
            if (indice == null) indice = IndiceSalud.Instancia;
            if (indice != null)
            {
                float t = indice.Normalizado;
                mostrado = mostrado < 0f ? t : Mathf.MoveTowards(mostrado, t, Time.deltaTime * 0.5f);
                barra.fillAmount = mostrado;
                barra.color = Guardianes.UI.EstiloExpedicion.Ocre; // neutra y constante: el puntaje no es un estado del ecosistema
                // truncado a un decimal (no redondeado): «70» solo aparece si el índice llega a 70, igual que el
                // umbral de la segunda estrella en FinalJuego (índice ≥ 70); con 69,96 se ve «69,9»
                tValor.text = (Mathf.Floor(indice.Valor * 10f) / 10f).ToString("0.#") + " / 100";
            }

            string ind = recolector != null ? recolector.Indicacion : "";
            if (!string.IsNullOrEmpty(ind)) tIndicacion.text = ind;
            Fundir(gIndicacion, !string.IsNullOrEmpty(ind));
            Fundir(gMotivo, Time.time < finMotivo);
            Fundir(gMensaje, Time.time < finMensaje);
            Fundir(gKPIs, verKPIs);
            if (verKPIs) tKPIs.text = TextoKPIs();
        }

        static string TextoKPIs()
        {
            var k = KPIsPartida.Instancia;
            if (k == null) return "Sin datos de partida.";
            var i = IndiceSalud.Instancia;
            var sb = new StringBuilder();
            sb.Append("Tiempo de partida:   ").Append(KPIsPartida.FormatoTiempo(k.Tiempo)).Append('\n');
            sb.Append("Residuos recogidos:   ").Append(k.Recogidos).Append(" de ").Append(k.TotalResiduos).Append('\n');
            sb.Append("Quedan en la Puna:   ").Append(Residuo.Activos.Count).Append('\n');
            sb.Append("Depositados bien:   ").Append(k.Bien).Append('\n');
            sb.Append("Depositados mal:   ").Append(k.Mal).Append('\n');
            sb.Append("Acierto:   ").Append(k.Depositados == 0 ? "—" : k.PorcentajeAcierto.ToString("0") + " %").Append('\n');
            if (k.Mal > 0)
            {
                sb.Append("Errores (iban en):   ");
                bool primero = true;
                foreach (CategoriaResiduo c in System.Enum.GetValues(typeof(CategoriaResiduo)))
                {
                    if (k.Errores(c) == 0) continue;
                    if (!primero) sb.Append(" · ");
                    sb.Append(Categorias.Nombre(c)).Append(' ').Append(k.Errores(c));
                    primero = false;
                }
                sb.Append('\n');
            }
            if (i != null) sb.Append("Puntaje de conservación:   ").Append(Mathf.RoundToInt(k.IndiceInicial)).Append(" → ").Append(Mathf.RoundToInt(i.Valor));
            return sb.ToString();
        }

        static void Fundir(CanvasGroup g, bool visible)
        {
            if (g == null) return;
            g.alpha = Mathf.MoveTowards(g.alpha, visible ? 1f : 0f, Time.deltaTime * 4f);
        }

        // ------------------------------------------------------------------ construcción
        void Construir()
        {
            var cv = new GameObject("Canvas_Mecanicas", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 11;
            var esc = cv.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920, 1080); esc.matchWidthOrHeight = 0.5f;
            var raiz = cv.transform;
            var blanco = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);

            // salud (arriba al centro; RecorridoHUD usa las esquinas y su aviso empieza en y = −150)
            var s = Panel(raiz, "Salud", new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(620, 84), new Color(0, 0, 0, 0.45f));
            Texto(s, "PUNTAJE DE CONSERVACIÓN", 22, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(20, -8), new Vector2(420, 30));
            tValor = Texto(s, "", 22, FontStyle.Bold, Color.white, TextAnchor.UpperRight, new Vector2(420, -8), new Vector2(180, 30));
            Barra(s, new Vector2(20, 16), new Vector2(580, 22), new Color(1, 1, 1, 0.15f));
            barra = Barra(s, new Vector2(20, 16), new Vector2(580, 22), Color.white);
            barra.type = Image.Type.Filled; barra.fillMethod = Image.FillMethod.Horizontal; barra.sprite = blanco;

            var m = Panel(raiz, "Motivo", new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(620, 34), new Color(0, 0, 0, 0.35f));
            gMotivo = m.gameObject.AddComponent<CanvasGroup>(); gMotivo.alpha = 0;
            tMotivo = Texto(m, "", 19, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(16, -2), new Vector2(590, 30));

            // carga (abajo a la derecha)
            var c = Panel(raiz, "Carga", new Vector2(1, 0), new Vector2(-40, 40), new Vector2(420, 176), new Color(0, 0, 0, 0.45f));
            Barra(c, new Vector2(0, 0), new Vector2(8, 176), new Color(0.95f, 0.75f, 0.2f));
            tCarga = Texto(c, "", 21, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(24, -10), new Vector2(380, 120));
            Texto(c, "E recoger / depositar  ·  1 / 2 elegir  ·  Tab resultados", 15, FontStyle.Normal,
                new Color(1, 1, 1, 0.7f), TextAnchor.UpperLeft, new Vector2(24, -146), new Vector2(390, 24));

            // indicación de la tecla E (justo encima del mensaje de depósito, que ocupa y = 330–480)
            var ind = Panel(raiz, "Indicacion", new Vector2(0.5f, 0), new Vector2(0, 492), new Vector2(720, 52), new Color(0, 0, 0, 0.55f));
            gIndicacion = ind.gameObject.AddComponent<CanvasGroup>(); gIndicacion.alpha = 0;
            tIndicacion = Texto(ind, "", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, new Vector2(10, 0), new Vector2(700, 52));

            // mensaje de depósito (encima de la tarjeta de datos de RecorridoHUD, que ocupa y = 120–310)
            var msg = Panel(raiz, "Mensaje", new Vector2(0.5f, 0), new Vector2(0, 330), new Vector2(1000, 150), new Color(0.05f, 0.06f, 0.08f, 0.85f));
            gMensaje = msg.gameObject.AddComponent<CanvasGroup>(); gMensaje.alpha = 0;
            franjaMsg = Barra(msg, new Vector2(0, 0), new Vector2(14, 150), Color.white);
            tMsgTitulo = Texto(msg, "", 27, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(34, -14), new Vector2(950, 36));
            tMsgTexto = Texto(msg, "", 21, FontStyle.Normal, new Color(1, 1, 1, 0.92f), TextAnchor.UpperLeft, new Vector2(34, -56), new Vector2(950, 90));

            // KPIs (Tab)
            var k = Panel(raiz, "KPIs", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(720, 420), new Color(0.04f, 0.05f, 0.07f, 0.92f));
            gKPIs = k.gameObject.AddComponent<CanvasGroup>(); gKPIs.alpha = 0;
            Texto(k, "RESULTADOS DE LA PARTIDA", 30, FontStyle.Bold, new Color(0.95f, 0.75f, 0.2f), TextAnchor.UpperLeft, new Vector2(36, -24), new Vector2(650, 40));
            tKPIs = Texto(k, "", 23, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, new Vector2(36, -82), new Vector2(650, 300));
            Texto(k, "Tab para cerrar", 16, FontStyle.Italic, new Color(1, 1, 1, 0.55f), TextAnchor.UpperLeft, new Vector2(36, -384), new Vector2(650, 24));
        }

        static RectTransform Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color fondo)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = ancla; rt.pivot = ancla;
            rt.anchoredPosition = pos; rt.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = fondo; im.raycastTarget = false;
            return rt;
        }

        static Image Barra(Transform padre, Vector2 pos, Vector2 tam, Color col)
        {
            var go = new GameObject("Barra", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = pos; rt.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = col; im.raycastTarget = false; return im;
        }

        Text Texto(Transform padre, string s, int tam, FontStyle estilo, Color col, TextAnchor al, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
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
