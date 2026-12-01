using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Mecanicas;

namespace Guardianes.UI
{
    /// <summary>
    /// Presentación del índice de salud y del estilo del HUD en la Puna de prueba (solo Carlos_ArtTest).
    /// No crea otro HUD: retoca los paneles que ya existen después de que <see cref="GestorHUD"/> los ordena.
    ///
    /// · Salud («Pulso del Huaytapallana»): el panel de HUDMecanicas se queda con su barra y su valor, pero se lee como
    ///   un estado del ecosistema: «Frágil · 40 / 100», barra fina en colores de la Puna (arcilla → ocre → ichu →
    ///   bofedal) y marcas tenues en 25, 50 y 75, que son los cambios de estado. Al cambiar el índice, una flecha
    ///   ▲/▼ durante 2,5 s y un pulso suave sobre la barra; el destello rojo de pantalla completa de PopupIndice (que
    ///   la penalización automática de la laguna repetía cada medio minuto) no se muestra en esta escena.
    /// · El panel va en la columna izquierda de GestorHUD (título / estado + valor / barra) sobre una veladura
    ///   difuminada (<see cref="EstiloExpedicion.Velo"/>); el resto de paneles los retoca <see cref="AcabadoExpedicion"/>.
    /// · Emblema del nevado a la izquierda: la roca toma el color del estado y el casquete de nieve se vuelve más opaco
    ///   cuanto más sano está el ecosistema (se lee como «el Huaytapallana», no como la vida de un personaje).
    /// · Estela: el tramo de barra que se acaba de ganar (ichu) o perder (arcilla) queda marcado ~1,5 s; un +3 o un −0,5
    ///   se ven aunque la barra apenas se mueva.
    /// · Cruce de umbral (25, 50, 75): la cabecera anuncia 4 s «MEJORA · EN RECUPERACIÓN» o «SE DEBILITA · FRÁGIL» y el
    ///   emblema hace un pequeño pulso. En el mundo, EfectoBofedal ya tiñe la laguna y el bofedal con el mismo índice.
    /// · Motivo con la paleta (ichu / arcilla) en lugar del verde y rojo saturados.
    ///
    /// Solo lee el índice (Valor y OnMotivo): no cambia fórmulas, valores ni eventos. El valor se trunca a un decimal
    /// igual que HUDMecanicas («70» solo con el índice en 70, umbral de FinalJuego). HUDMecanicas reescribe el valor y
    /// el color en cada Update; este componente los vuelve a poner en LateUpdate (orden 100, después de GestorHUD).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class PulsoHuaytapallana : MonoBehaviour
    {
        public const string Escena = "Carlos_ArtTest";

        // los cuatro estados del ecosistema con la paleta de la expedición
        public static readonly Color FondoTierra = EstiloExpedicion.Tierra;
        public static readonly Color Papel = EstiloExpedicion.Crema;
        public static readonly Color Degradado = EstiloExpedicion.Arcilla;
        public static readonly Color Fragil = EstiloExpedicion.Ocre;
        public static readonly Color Recuperacion = EstiloExpedicion.Ichu;
        public static readonly Color Sano = EstiloExpedicion.Bofedal;
        static readonly string[] Estados = { "Degradado", "Frágil", "En recuperación", "Sano" };
        static readonly Color[] ColoresEstado = { Degradado, Fragil, Recuperacion, Sano };

        // columna izquierda de GestorHUD (400 × 76): título, estado + valor y barra en tres filas
        // columna izquierda de GestorHUD (400 × 76): emblema del nevado a la izquierda; título, estado + valor y barra
        const float AnchoPanel = 400f, AltoPanel = GestorHUD.AltoSalud, XTexto = 74f, AnchoBarra = 310f, AltoBarra = 8f;

        RectTransform salud;
        Text tValor, titulo, tMotivo;
        Image relleno, pulso;

        // emblema: el nevado toma el color del estado y su casquete de nieve se vuelve más opaco con el índice
        Image emblema, nieve;
        float popEmblema = 1f;
        // estela: el tramo de barra que acaba de ganarse (ichu) o perderse (arcilla), visible ~1,5 s
        RectTransform trozo; Image imTrozo; float alfaTrozo;
        // cambio de estado (cruce de 25, 50 o 75): la cabecera lo anuncia unos segundos
        int estadoPrevio = -1; float finCambioEstado; string tituloOriginal = "";
        /// <summary>Texto de la cabecera tal como se ve (para las pruebas).</summary>
        public string TextoCabecera => titulo != null ? titulo.text : "";
        /// <summary>Ancho (px) y opacidad del tramo de estela que se muestra (para las pruebas).</summary>
        public Vector2 Estela => trozo != null ? new Vector2(trozo.sizeDelta.x, alfaTrozo) : Vector2.zero;
        IndiceSalud indice;
        bool listo;
        float proximaBusqueda, finTendencia, alfaPulso;
        bool sube;
        int decimasVistas = int.MinValue, estadoVisto = -1, tendenciaVista = -1;
        string textoValor = "";
        Image destello;

        /// <summary>Estado y texto que se muestran (para las pruebas).</summary>
        public string TextoSalud => textoValor;
        public float RellenoMostrado => relleno != null ? relleno.fillAmount : -1f;

        // ------------------------------------------------------------------ arranque (solo Carlos_ArtTest)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            if (SceneManager.GetActiveScene().name != Escena) return;
            if (FindFirstObjectByType<PulsoHuaytapallana>() != null) return;
            new GameObject("PulsoHuaytapallana (runtime)").AddComponent<PulsoHuaytapallana>();
        }

        void OnDestroy() { if (indice != null) indice.OnMotivo -= AlMotivo; }

        // ------------------------------------------------------------------ bucle
        void LateUpdate()
        {
            if (!listo)
            {
                if (Time.unscaledTime < proximaBusqueda) return;
                proximaBusqueda = Time.unscaledTime + 0.5f;
                Preparar();
                if (!listo) return;
            }

            if (indice == null) { indice = IndiceSalud.Instancia; if (indice != null) indice.OnMotivo += AlMotivo; }
            if (indice == null) return;

            // barra: HUDMecanicas anima fillAmount hacia el valor real; aquí solo el color, según lo que se ve
            float mostrado = relleno.fillAmount * IndiceSalud.Maximo;
            relleno.color = ColorDe(mostrado);

            // texto: se rehace solo si cambia algo (sin asignaciones en cada frame)
            int decimas = Mathf.FloorToInt(indice.Valor * 10f);
            int estado = Estado(indice.Valor);
            int tendencia = Time.unscaledTime < finTendencia ? (sube ? 1 : 0) : -1;
            if (decimas != decimasVistas || estado != estadoVisto || tendencia != tendenciaVista)
            {
                decimasVistas = decimas; estadoVisto = estado; tendenciaVista = tendencia;
                textoValor = "<color=#" + ColorUtility.ToHtmlStringRGB(ColoresEstado[estado]) + ">" + Estados[estado] + "</color>" +
                             "   " + (decimas / 10f).ToString("0.#") + " / 100" +
                             (tendencia < 0 ? "" : tendencia == 1 ? "  <color=#" + ColorUtility.ToHtmlStringRGB(Sano) + ">▲</color>"
                                                                  : "  <color=#" + ColorUtility.ToHtmlStringRGB(Degradado) + ">▼</color>");
            }
            tValor.text = textoValor;   // HUDMecanicas lo reescribe en su Update

            // pulso breve sobre la barra (en lugar del destello de pantalla completa)
            float dt = Time.unscaledDeltaTime;
            alfaPulso = Mathf.MoveTowards(alfaPulso, 0f, dt * 0.7f);
            var cp = sube ? Sano : Degradado; cp.a = alfaPulso; pulso.color = cp;

            // estela del cambio: el tramo ganado o perdido se ve y se desvanece
            alfaTrozo = Mathf.MoveTowards(alfaTrozo, 0f, dt * 0.65f);
            var ct = imTrozo.color; ct.a = alfaTrozo; imTrozo.color = ct;

            // emblema: color del estado (algo oscurecido, es roca) y nieve según el índice
            emblema.color = Color.Lerp(ColorDe(mostrado), EstiloExpedicion.Tinta, 0.2f);
            var cn = EstiloExpedicion.Crema; cn.a = Mathf.Lerp(0.25f, 1f, relleno.fillAmount); nieve.color = cn;
            popEmblema = Mathf.MoveTowards(popEmblema, 1f, dt / 0.5f);
            emblema.rectTransform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(popEmblema * Mathf.PI));

            // cruce de umbral: la cabecera lo dice unos segundos («MEJORA · EN RECUPERACIÓN» / «SE DEBILITA · FRÁGIL»)
            if (estadoPrevio >= 0 && estado != estadoPrevio)
            {
                bool mejora = estado > estadoPrevio;
                titulo.text = (mejora ? "MEJORA  ·  " : "SE DEBILITA  ·  ") + Estados[estado].ToUpperInvariant();
                titulo.color = ColoresEstado[estado];
                finCambioEstado = Time.unscaledTime + 4f;
                popEmblema = 0f;
            }
            estadoPrevio = estado;
            if (finCambioEstado > 0f && Time.unscaledTime >= finCambioEstado)
            {
                finCambioEstado = 0f;
                titulo.text = tituloOriginal; titulo.color = new Color(Papel.r, Papel.g, Papel.b, 0.7f);
            }

            // motivo: los colores de la paleta (HUDMecanicas pone verde y rojo saturados al escribirlo)
            if (tMotivo != null)
            {
                var deseado = tMotivo.color.g >= tMotivo.color.r ? EstiloExpedicion.Ichu : EstiloExpedicion.Arcilla;
                deseado.a = tMotivo.color.a;
                if (tMotivo.color != deseado && (tMotivo.color.g > 0.9f || tMotivo.color.r > 0.9f)) tMotivo.color = deseado;
            }
            ApagarDestello();
        }

        void AlMotivo(float cambio, string motivo)
        {
            if (Mathf.Abs(cambio) < 0.01f) return;
            sube = cambio > 0f;
            finTendencia = Time.unscaledTime + 2.5f;
            alfaPulso = Mathf.Abs(cambio) >= 1f ? 0.5f : 0.25f;   // las penalizaciones pequeñas, más discretas

            // estela: del valor anterior al nuevo (Cambiar ya aplicó el cambio; en el tope no se mueve nada)
            if (indice == null || trozo == null) return;
            float nuevo = indice.Valor, antes = Mathf.Clamp(nuevo - cambio, IndiceSalud.Minimo, IndiceSalud.Maximo);
            if (Mathf.Approximately(antes, nuevo)) return;
            float x0 = Mathf.Min(antes, nuevo) / IndiceSalud.Maximo * AnchoBarra;
            float w = Mathf.Max(3f, Mathf.Abs(nuevo - antes) / IndiceSalud.Maximo * AnchoBarra);
            trozo.anchoredPosition = new Vector2(XTexto + x0, 10f - 2f);
            trozo.sizeDelta = new Vector2(w, AltoBarra + 4f);
            imTrozo.color = sube ? EstiloExpedicion.Ichu : EstiloExpedicion.Arcilla;
            alfaTrozo = Mathf.Abs(cambio) >= 1f ? 0.95f : 0.6f;
        }

        public static int Estado(float valor) => valor < 25f ? 0 : valor < 50f ? 1 : valor < 75f ? 2 : 3;
        public static string NombreEstado(float valor) => Estados[Estado(valor)];

        /// Color continuo: cada estado tiene su color en el centro de su tramo y se mezcla con el vecino.
        public static Color ColorDe(float valor)
        {
            float x = Mathf.Clamp(valor, 0f, 100f) / 25f - 0.5f;   // 0 = centro de «Degradado», 3 = centro de «Sano»
            int i = Mathf.Clamp(Mathf.FloorToInt(x), 0, 2);
            return Color.Lerp(ColoresEstado[i], ColoresEstado[i + 1], Mathf.Clamp01(x - i));
        }

        // ------------------------------------------------------------------ preparación (una sola vez)
        /// El panel de salud de HUDMecanicas, una vez que GestorHUD lo ha envuelto («GH_salud») y ordenado.
        void Preparar()
        {
            salud = Buscar("Canvas_Mecanicas", "GH_salud", "Salud");
            if (salud == null || salud.childCount < 4) return;
            titulo = salud.GetChild(0).GetComponent<Text>();
            tValor = salud.GetChild(1).GetComponent<Text>();
            var pista = salud.GetChild(2).GetComponent<Image>();
            relleno = salud.GetChild(3).GetComponent<Image>();
            if (titulo == null || tValor == null || pista == null || relleno == null) return;

            salud.sizeDelta = new Vector2(AnchoPanel, AltoPanel);
            EstiloExpedicion.Veladura(salud.GetComponent<Image>(), 0.55f);
            tituloOriginal = titulo.text;
            Caja(titulo.rectTransform, new Vector2(XTexto, -8f), new Vector2(AnchoPanel - XTexto - 12f, 20f));
            titulo.color = new Color(Papel.r, Papel.g, Papel.b, 0.7f);
            titulo.fontSize = GestorHUD.TPequeno;
            titulo.horizontalOverflow = HorizontalWrapMode.Overflow;
            Caja(tValor.rectTransform, new Vector2(XTexto, -25f), new Vector2(AnchoPanel - XTexto - 12f, 28f));
            tValor.alignment = TextAnchor.UpperLeft; tValor.supportRichText = true; tValor.color = Papel;
            tValor.fontSize = GestorHUD.TMedio;
            tValor.horizontalOverflow = HorizontalWrapMode.Overflow;

            // emblema del nevado (roca teñida por el estado + casquete de nieve), centrado en la altura del panel
            emblema = Imagen(salud, "Emblema_Nevado", new Vector2(14f, (AltoPanel - 48f) * 0.5f), new Vector2(48f, 48f), Color.white);
            emblema.sprite = EstiloExpedicion.Icono("Nevado"); emblema.preserveAspect = true;
            emblema.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            emblema.rectTransform.anchoredPosition = new Vector2(14f + 24f, AltoPanel * 0.5f);
            nieve = Imagen(emblema.transform, "Nieve", Vector2.zero, new Vector2(48f, 48f), EstiloExpedicion.Crema);
            nieve.sprite = EstiloExpedicion.Icono("Nieve"); nieve.preserveAspect = true;

            // barra fina con pista tenue y marcas en los cambios de estado (25, 50, 75)
            Caja(pista.rectTransform, new Vector2(XTexto, 10f), new Vector2(AnchoBarra, AltoBarra));
            pista.color = new Color(1f, 1f, 1f, 0.12f);
            Caja(relleno.rectTransform, new Vector2(XTexto, 10f), new Vector2(AnchoBarra, AltoBarra));
            pulso = Imagen(salud, "Pulso", new Vector2(XTexto - 4f, 6f), new Vector2(AnchoBarra + 8f, AltoBarra + 8f), Color.clear);
            pulso.transform.SetSiblingIndex(2);   // detrás de la barra: un halo, no un velo
            // estela del último cambio, por encima del relleno
            imTrozo = Imagen(salud, "Estela", new Vector2(XTexto, 8f), new Vector2(0f, AltoBarra + 4f), Color.clear);
            trozo = imTrozo.rectTransform;
            for (int k = 1; k <= 3; k++)
                Imagen(salud, "Marca", new Vector2(XTexto + AnchoBarra * k / 4f - 1f, 10f), new Vector2(2f, AltoBarra), new Color(0.09f, 0.08f, 0.06f, 0.7f));

            // el motivo lo coloca GestorHUD justo debajo; aquí solo sus colores
            var motivo = Buscar("Canvas_Mecanicas", "GH_motivo", "Motivo");
            if (motivo != null) tMotivo = motivo.GetComponentInChildren<Text>(true);
            listo = true;
        }

        void ApagarDestello()
        {
            if (destello == null)
            {
                var r = Buscar("UI_PopupIndice", null, "Destello");
                if (r == null) return;
                destello = r.GetComponent<Image>();
            }
            if (destello != null && destello.color.a > 0f) { var c = destello.color; c.a = 0f; destello.color = c; }
        }

        // ------------------------------------------------------------------ utilidades
        /// Hijo «nombre» de un lienzo raíz, directo o dentro del envoltorio que crea GestorHUD.
        public static RectTransform Buscar(string lienzo, string envoltorio, string nombre)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.name != lienzo) continue;
                var padre = envoltorio != null ? c.transform.Find(envoltorio) : c.transform;
                var t = padre != null ? padre.Find(nombre) : null;
                if (t != null) return (RectTransform)t;
            }
            return null;
        }

        static void Caja(RectTransform r, Vector2 pos, Vector2 tam) { r.anchoredPosition = pos; r.sizeDelta = tam; }

        static Image Imagen(Transform padre, string nombre, Vector2 pos, Vector2 tam, Color c)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.zero; r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = c; im.raycastTarget = false;
            return im;
        }
    }
}
