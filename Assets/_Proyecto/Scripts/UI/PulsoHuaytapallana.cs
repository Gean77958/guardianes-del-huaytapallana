using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Mecanicas;

namespace Guardianes.UI
{
    /// <summary>
    /// Presentación del «PUNTAJE DE CONSERVACIÓN» en las escenas con <see cref="EstiloExpedicion.Capacidad.Indicador"/>.
    /// No crea otro HUD: retoca el panel que ya existe (HUDMecanicas) después de que <see cref="GestorHUD"/> lo ordena.
    ///
    /// El puntaje es la puntuación de progreso del jugador, no una medición del estado real del ecosistema. Por eso el
    /// indicador NO interpreta el valor: sin estados («frágil», «sano»…), sin anuncios de mejora o debilitamiento, sin
    /// umbrales ni marcas en la barra, y sin colores que pasen de rojo a verde.
    ///
    /// · Una línea con el nombre, el valor sobre 100 y, unos segundos después de un cambio, la variación en puntos («+3»,
    ///   «−0,5»). El motivo del cambio lo sigue mostrando el panel «Motivo» de HUDMecanicas, justo debajo.
    /// · Barra fina y neutra (ocre de <see cref="EstiloExpedicion"/>), siempre del mismo color. Al cambiar el puntaje, un
    ///   halo breve y una estela sobre el tramo ganado (ocre) o perdido (crema): se distinguen por la posición y el signo,
    ///   no por rojo y verde. El destello de pantalla completa de PopupIndice no se muestra donde hay indicador.
    /// · Emblema del nevado: aspecto fijo (roca y casquete de nieve siempre iguales); es una marca, no un medidor.
    /// · Veladura difuminada (<see cref="EstiloExpedicion.Velo"/>) en la columna izquierda de GestorHUD.
    ///
    /// Solo lee el puntaje (Valor y OnMotivo): no cambia fórmulas, valores ni eventos. El valor se trunca a un decimal
    /// igual que HUDMecanicas («70» solo con el puntaje en 70, umbral de FinalJuego). HUDMecanicas reescribe el valor y
    /// el color de la barra en cada Update; este componente los vuelve a poner en LateUpdate (orden 100, después de
    /// GestorHUD). Si el panel no existe en la escena, se desactiva sin tocar nada.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class PulsoHuaytapallana : MonoBehaviour
    {
        /// <summary>Obsoleta: ya no decide dónde se crea el indicador (ver <see cref="EstiloExpedicion.Admite"/>). Se conserva por compatibilidad.</summary>
        public const string Escena = "Carlos_ArtTest";

        /// <summary>Nombre visible oficial del indicador.</summary>
        public const string Titulo = "PUNTAJE DE CONSERVACIÓN";

        public static readonly Color FondoTierra = EstiloExpedicion.Tierra;
        public static readonly Color Papel = EstiloExpedicion.Crema;
        // paleta neutral, fija: ocre para la barra y las ganancias, crema para las pérdidas, roca para el emblema
        static readonly Color ColorBarra = EstiloExpedicion.Ocre;
        static readonly Color ColorGana = EstiloExpedicion.Ocre;
        static readonly Color ColorPierde = EstiloExpedicion.Crema;
        static readonly Color ColorRoca = Color.Lerp(EstiloExpedicion.Crema, EstiloExpedicion.Tinta, 0.45f);

        // columna izquierda de GestorHUD (400 × 76): emblema del nevado a la izquierda; título, valor y barra
        const float AnchoPanel = 400f, AltoPanel = GestorHUD.AltoSalud, XTexto = 74f, AnchoBarra = 310f, AltoBarra = 8f;

        RectTransform salud;
        Text tValor, titulo;
        Image relleno, pulso;

        // emblema: aspecto fijo
        Image emblema, nieve;
        // estela: el tramo de barra que acaba de ganarse o perderse, visible ~1,5 s
        RectTransform trozo; Image imTrozo; float alfaTrozo;
        /// <summary>Texto de la cabecera tal como se ve (para las pruebas).</summary>
        public string TextoCabecera => titulo != null ? titulo.text : "";
        /// <summary>Ancho (px) y opacidad del tramo de estela que se muestra (para las pruebas).</summary>
        public Vector2 Estela => trozo != null ? new Vector2(trozo.sizeDelta.x, alfaTrozo) : Vector2.zero;
        IndiceSalud indice;
        bool listo, rendido;
        float proximaBusqueda, finTendencia, alfaPulso, cambioUltimo;
        bool sube;
        int decimasVistas = int.MinValue, tendenciaVista = -1;
        float cambioVisto;
        string textoValor = "";
        Image destello;

        /// <summary>El indicador está dibujando su variación («+3») junto al valor: el motivo no necesita repetir la cifra.</summary>
        public static bool MuestraVariacion { get; private set; }

        /// <summary>Texto de valor que se muestra (para las pruebas).</summary>
        public string TextoSalud => textoValor;
        public float RellenoMostrado => relleno != null ? relleno.fillAmount : -1f;

        // ------------------------------------------------------------------ arranque (escenas con Capacidad.Indicador)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            if (!EstiloExpedicion.Admite(SceneManager.GetActiveScene().name, EstiloExpedicion.Capacidad.Indicador)) return;
            if (FindFirstObjectByType<PulsoHuaytapallana>() != null) return;
            new GameObject("PulsoHuaytapallana (runtime)").AddComponent<PulsoHuaytapallana>();
        }

        void OnDestroy() { MuestraVariacion = false; if (indice != null) indice.OnMotivo -= AlMotivo; }

        // ------------------------------------------------------------------ bucle
        void LateUpdate()
        {
            if (rendido) return;
            if (!listo)
            {
                if (Time.unscaledTime < proximaBusqueda) return;
                proximaBusqueda = Time.unscaledTime + 0.5f;
                Preparar();
                if (!listo && Time.timeSinceLevelLoad > 40f)
                {   // sin el panel de HUDMecanicas (o con otra estructura) no hay nada que retocar: no se fuerza
                    rendido = true;
                    Debug.LogWarning("[Indicador] No se encontró el panel del puntaje de conservación de esta escena: se deja sin retocar.");
                }
                if (!listo) return;
            }

            if (indice == null) { indice = IndiceSalud.Instancia; if (indice != null) indice.OnMotivo += AlMotivo; }
            if (indice == null) return;

            // barra: HUDMecanicas anima fillAmount hacia el valor real; aquí solo el color, siempre el mismo
            relleno.color = ColorBarra;
            if (titulo.text != Titulo) titulo.text = Titulo;

            // texto: se rehace solo si cambia algo (sin asignaciones en cada frame)
            int decimas = Mathf.FloorToInt(indice.Valor * 10f);
            int tendencia = Time.unscaledTime < finTendencia ? (sube ? 1 : 0) : -1;
            if (decimas != decimasVistas || tendencia != tendenciaVista || (tendencia >= 0 && !Mathf.Approximately(cambioUltimo, cambioVisto)))
            {
                decimasVistas = decimas; tendenciaVista = tendencia; cambioVisto = cambioUltimo;
                textoValor = (decimas / 10f).ToString("0.#") + " / 100" +
                             (tendencia < 0 ? "" : "   <color=#" + ColorUtility.ToHtmlStringRGB(sube ? ColorGana : ColorPierde) + ">" +
                                                   (sube ? "+" : "−") + Mathf.Abs(cambioUltimo).ToString("0.#") + "</color>");
            }
            tValor.text = textoValor;   // HUDMecanicas lo reescribe en su Update

            // halo breve sobre la barra (en lugar del destello de pantalla completa)
            float dt = Time.unscaledDeltaTime;
            alfaPulso = Mathf.MoveTowards(alfaPulso, 0f, dt * 0.7f);
            var cp = sube ? ColorGana : ColorPierde; cp.a = alfaPulso; pulso.color = cp;

            // estela del cambio: el tramo ganado o perdido se ve y se desvanece
            alfaTrozo = Mathf.MoveTowards(alfaTrozo, 0f, dt * 0.65f);
            var ct = imTrozo.color; ct.a = alfaTrozo; imTrozo.color = ct;

            ApagarDestello();
        }

        void AlMotivo(float cambio, string motivo)
        {
            if (Mathf.Abs(cambio) < 0.01f) return;
            sube = cambio > 0f; cambioUltimo = cambio;
            finTendencia = Time.unscaledTime + 2.5f;
            alfaPulso = Mathf.Abs(cambio) >= 1f ? 0.5f : 0.25f;   // las pérdidas pequeñas, más discretas

            // estela: del valor anterior al nuevo (Cambiar ya aplicó el cambio; en el tope no se mueve nada)
            if (indice == null || trozo == null) return;
            float nuevo = indice.Valor, antes = Mathf.Clamp(nuevo - cambio, IndiceSalud.Minimo, IndiceSalud.Maximo);
            if (Mathf.Approximately(antes, nuevo)) return;
            float x0 = Mathf.Min(antes, nuevo) / IndiceSalud.Maximo * AnchoBarra;
            float w = Mathf.Max(3f, Mathf.Abs(nuevo - antes) / IndiceSalud.Maximo * AnchoBarra);
            trozo.anchoredPosition = new Vector2(XTexto + x0, 10f - 2f);
            trozo.sizeDelta = new Vector2(w, AltoBarra + 4f);
            imTrozo.color = sube ? ColorGana : ColorPierde;
            alfaTrozo = Mathf.Abs(cambio) >= 1f ? 0.95f : 0.6f;
        }

        /// <summary>
        /// Color de la barra del puntaje en el cuaderno: neutro y constante. El parámetro se conserva por compatibilidad;
        /// el puntaje ya no tiene estados ni colores por tramo.
        /// </summary>
        public static Color ColorDe(float valor) => ColorBarra;

        // ------------------------------------------------------------------ preparación (una sola vez)
        /// El panel de HUDMecanicas, una vez que GestorHUD lo ha envuelto («GH_salud») y ordenado.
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
            titulo.text = Titulo;
            Caja(titulo.rectTransform, new Vector2(XTexto, -8f), new Vector2(AnchoPanel - XTexto - 12f, 20f));
            titulo.color = new Color(Papel.r, Papel.g, Papel.b, 0.7f);
            titulo.fontSize = GestorHUD.TPequeno;
            titulo.horizontalOverflow = HorizontalWrapMode.Overflow;
            Caja(tValor.rectTransform, new Vector2(XTexto, -25f), new Vector2(AnchoPanel - XTexto - 12f, 28f));
            tValor.alignment = TextAnchor.UpperLeft; tValor.supportRichText = true; tValor.color = Papel;
            tValor.fontSize = GestorHUD.TMedio;
            tValor.horizontalOverflow = HorizontalWrapMode.Overflow;

            // emblema del nevado (roca + casquete de nieve), centrado en la altura del panel; siempre con el mismo aspecto
            emblema = Imagen(salud, "Emblema_Nevado", new Vector2(14f, (AltoPanel - 48f) * 0.5f), new Vector2(48f, 48f), ColorRoca);
            emblema.sprite = EstiloExpedicion.Icono("Nevado"); emblema.preserveAspect = true;
            emblema.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            emblema.rectTransform.anchoredPosition = new Vector2(14f + 24f, AltoPanel * 0.5f);
            nieve = Imagen(emblema.transform, "Nieve", Vector2.zero, new Vector2(48f, 48f), EstiloExpedicion.Crema);
            nieve.sprite = EstiloExpedicion.Icono("Nieve"); nieve.preserveAspect = true;

            // barra fina con pista tenue y sin marcas: no hay umbrales que mostrar
            Caja(pista.rectTransform, new Vector2(XTexto, 10f), new Vector2(AnchoBarra, AltoBarra));
            pista.color = new Color(1f, 1f, 1f, 0.12f);
            Caja(relleno.rectTransform, new Vector2(XTexto, 10f), new Vector2(AnchoBarra, AltoBarra));
            pulso = Imagen(salud, "Pulso", new Vector2(XTexto - 4f, 6f), new Vector2(AnchoBarra + 8f, AltoBarra + 8f), Color.clear);
            pulso.transform.SetSiblingIndex(2);   // detrás de la barra: un halo, no un velo
            // estela del último cambio, por encima del relleno
            imTrozo = Imagen(salud, "Estela", new Vector2(XTexto, 8f), new Vector2(0f, AltoBarra + 4f), Color.clear);
            trozo = imTrozo.rectTransform;
            listo = true; MuestraVariacion = true;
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
