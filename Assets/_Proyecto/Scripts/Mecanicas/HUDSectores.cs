using UnityEngine;
using UnityEngine.UI;
using Guardianes.UI;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Ficha de la parada activa (<see cref="SectoresZona.ParadaActiva"/>: fija hasta completarla, aunque el Guardián
    /// camine por otro sector). Columna izquierda del HUD, bajo la salud.
    ///
    /// En lugar de una lista de texto, cuatro «sellos» de progreso con su icono, según la modalidad del sector
    /// (<see cref="Sector.TieneSintesis"/>, por sus datos):
    ///  · Con síntesis: obligatorios los lugares (gema del hito) y la síntesis de hallazgos (pendiente, lista para registrar,
    ///    hecha); opcionales, más tenues y sin «pop», los residuos bien clasificados (contenedor) y la fauna (ojo).
    ///  · Sin síntesis: los cuatro requisitos de siempre, todos obligatorios: lugares, residuos recogidos, residuos bien
    ///    clasificados y la especie.
    /// Cada sello es un anillo que se llena con el avance: pendiente (solo la pista), en progreso (ocre) y completado (ichu).
    /// Debajo, la cifra y qué es. La cabecera dice qué parada es y su nombre. La dirección está en el instrumento de rumbo
    /// (GestorHUD + RumboExpedicion).
    /// Lo crea <see cref="SectoresZona"/>. Texto con la fuente por defecto: GestorFuente lo cambia a Inter.
    /// </summary>
    public class HUDSectores : MonoBehaviour
    {
        Text tTitulo, tParada, tPie, tObservar;
        CanvasGroup grupo, gObservar, gCabecera;
        RectTransform barraObservar;
        /// <summary>Rectángulo de la indicación «Mantén E · Observar…» (para comprobar superposiciones).</summary>
        public RectTransform PanelObservar { get; private set; }
        /// <summary>Texto y progreso de la indicación de observación tal como se muestran (para las pruebas).</summary>
        public string TextoObservar => gObservar != null && gObservar.alpha > 0.5f ? tObservar.text : "";
        public float ProgresoMostrado => barraObservar != null ? barraObservar.anchorMax.x : 0f;
        /// <summary>Rectángulo del panel (para comprobar que no se superpone con el resto del HUD).</summary>
        public RectTransform Panel { get; private set; }
        float proximo;
        public string TextoActual { get; private set; } = "";

        public const float Ancho = 400f, Alto = 190f, PasoSello = 94f;

        // sellos de progreso
        class Sello { public RectTransform raiz; public Image relleno, disco, icono; public Text cifra, que; public float meta, completoEn = -10f; }
        readonly Sello[] sellos = new Sello[4];
        // modalidad con síntesis: Lugar · Parada (síntesis) · Acopio · Observar. Sin síntesis: Lugar · Residuo · Acopio · Observar
        static string IconoSello(int i, bool conSintesis) => i == 0 ? "Lugar" : i == 1 ? (conSintesis ? "Parada" : "Residuo") : i == 2 ? "Acopio" : "Observar";
        bool conSintesis = true;   // modalidad del sector que se muestra (fija los iconos, los textos y qué sellos son opcionales)

        // resalte breve de la tarea recién completada y fundido de la cabecera al cambiar de parada
        readonly bool[] hechas = new bool[4];
        bool hechasIniciadas;
        int lineaResaltada = -1;
        float finResalte, entradaCabecera = 1f;
        Sector paradaVista;
        const float SegundosResalte = 2.5f;
        /// <summary>Índice (0–3) del requisito que se acaba de completar mientras se resalta; −1 si ninguno.</summary>
        public int LineaResaltada => Time.unscaledTime < finResalte ? lineaResaltada : -1;

        static readonly string Ocre = EstiloExpedicion.Hex(EstiloExpedicion.Ocre), Ichu = EstiloExpedicion.Hex(EstiloExpedicion.Ichu);

        // confirmación breve bajo la ficha cuando se completa una tarea («✓ Lugares de la parada descubiertos»)
        RectTransform rHecho; CanvasGroup gHecho; Text tHecho; float inicioHecho = -10f;
        const float SegundosHecho = 3.2f;
        /// <summary>Texto de la última confirmación mientras se ve (para las pruebas).</summary>
        public string TextoHecho => gHecho != null && gHecho.alpha > 0.05f ? tHecho.text : "";

        void Start()
        {
            var cv = new GameObject("Canvas_Sectores", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 12;
            var esc = cv.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920, 1080); esc.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel_Sector", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            panel.transform.SetParent(cv.transform, false);
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(32f, -182f); rt.sizeDelta = new Vector2(Ancho, Alto);   // GestorHUD la coloca en su columna
            Panel = rt;
            EstiloExpedicion.Veladura(panel.GetComponent<Image>(), 0.55f);
            grupo = panel.GetComponent<CanvasGroup>();

            // cabecera: montañas + «PARADA 1 DE 3» en ocre y el nombre en crema
            var cab = Hijo(panel.transform, "Cabecera", new Vector2(0f, 0f), new Vector2(Ancho, 56f));
            gCabecera = cab.gameObject.AddComponent<CanvasGroup>();
            Icono(cab, "Parada", new Vector2(30f, -28f), 28f, EstiloExpedicion.Ocre);
            tParada = Texto(cab, 16, FontStyle.Bold, new Vector2(54, -8), new Vector2(330, 20));
            tTitulo = Texto(cab, 22, FontStyle.Bold, new Vector2(54, -26), new Vector2(330, 30));

            // cuatro sellos
            for (int i = 0; i < 4; i++) sellos[i] = CrearSello(panel.transform, i);

            tPie = Texto(panel.transform, 16, FontStyle.Normal, new Vector2(16, -166), new Vector2(Ancho - 32, 20));
            tPie.color = new Color(1f, 1f, 1f, 0.65f);

            // confirmación de tarea: bajo la ficha, sobre su propia veladura
            rHecho = Hijo(panel.transform, "Tarea_Completada", new Vector2(0f, -(Alto + 6f)), new Vector2(Ancho, 40f));
            EstiloExpedicion.Veladura(rHecho.gameObject.AddComponent<Image>(), 0.6f);
            gHecho = rHecho.gameObject.AddComponent<CanvasGroup>(); gHecho.alpha = 0f;
            Icono(rHecho, "Lugar", new Vector2(30f, -20f), 22f, EstiloExpedicion.Ichu).name = "Icono_Hecho";
            tHecho = Texto(rHecho, 22, FontStyle.Bold, new Vector2(54, -8), new Vector2(Ancho - 64, 26));
            tHecho.color = EstiloExpedicion.Crema;

            // indicación de observación (cóndor): abajo al centro, encima de la indicación del recolector (y 492–544)
            var ob = new GameObject("Panel_Observar", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            ob.transform.SetParent(cv.transform, false);
            var ro = (RectTransform)ob.transform;
            ro.anchorMin = ro.anchorMax = ro.pivot = new Vector2(0.5f, 0f);
            ro.anchoredPosition = new Vector2(0f, 566f); ro.sizeDelta = new Vector2(560f, 62f);
            ob.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.78f);
            gObservar = ob.GetComponent<CanvasGroup>(); gObservar.alpha = 0f;
            PanelObservar = ro;
            tObservar = Texto(ob.transform, 22, FontStyle.Bold, new Vector2(0, -8), new Vector2(560, 30));
            tObservar.alignment = TextAnchor.UpperCenter;
            var fondoB = new GameObject("Barra_Fondo", typeof(RectTransform), typeof(Image));
            fondoB.transform.SetParent(ob.transform, false);
            var rb = (RectTransform)fondoB.transform;
            rb.anchorMin = new Vector2(0.06f, 0f); rb.anchorMax = new Vector2(0.94f, 0f); rb.pivot = new Vector2(0.5f, 0f);
            rb.anchoredPosition = new Vector2(0f, 10f); rb.sizeDelta = new Vector2(0f, 10f);
            fondoB.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);
            var relleno = new GameObject("Barra_Progreso", typeof(RectTransform), typeof(Image));
            relleno.transform.SetParent(fondoB.transform, false);
            barraObservar = (RectTransform)relleno.transform;
            barraObservar.anchorMin = Vector2.zero; barraObservar.anchorMax = new Vector2(0f, 1f);
            barraObservar.offsetMin = barraObservar.offsetMax = Vector2.zero;
            relleno.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.2f);
        }

        /// Sello i: anillo de pista + anillo que se llena + disco de «hecho» + icono; debajo, cifra y qué es.
        Sello CrearSello(Transform panel, int i)
        {
            float cx = 12f + PasoSello * 0.5f + i * PasoSello;
            var s = new Sello();
            s.raiz = Hijo(panel, "Sello_" + i, new Vector2(cx - 30f, -62f), new Vector2(60f, 60f));
            s.raiz.pivot = new Vector2(0.5f, 0.5f); s.raiz.anchoredPosition = new Vector2(cx, -92f);
            s.disco = Imagen(s.raiz, EstiloExpedicion.Disco, 50f, Color.clear);
            Imagen(s.raiz, EstiloExpedicion.Anillo, 56f, new Color(1f, 1f, 1f, 0.16f));
            s.relleno = Imagen(s.raiz, EstiloExpedicion.Anillo, 56f, EstiloExpedicion.Ocre);
            s.relleno.type = Image.Type.Filled; s.relleno.fillMethod = Image.FillMethod.Radial360;
            s.relleno.fillOrigin = (int)Image.Origin360.Top; s.relleno.fillClockwise = true; s.relleno.fillAmount = 0f;
            s.icono = Imagen(s.raiz, EstiloExpedicion.Icono(IconoSello(i, true)), 24f, EstiloExpedicion.Crema);
            s.cifra = Texto(panel, 16, FontStyle.Bold, new Vector2(cx - PasoSello * 0.5f, -124f), new Vector2(PasoSello, 20f));
            s.cifra.alignment = TextAnchor.UpperCenter;
            s.que = Texto(panel, 16, FontStyle.Normal, new Vector2(cx - PasoSello * 0.5f, -142f), new Vector2(PasoSello, 18f));
            s.que.alignment = TextAnchor.UpperCenter;
            return s;
        }

        // ------------------------------------------------------------------ utilidades de construcción
        static RectTransform Hijo(Transform padre, string nombre, Vector2 pos, Vector2 tam)
        {
            var r = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = pos; r.sizeDelta = tam;
            return r;
        }

        static Image Imagen(Transform padre, Sprite sp, float tam, Color c)
        {
            var go = new GameObject("Imagen", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(tam, tam);
            var im = go.GetComponent<Image>(); im.sprite = sp; im.color = c; im.raycastTarget = false; im.preserveAspect = true;
            return im;
        }

        static Image Icono(Transform padre, string nombre, Vector2 pos, float tam, Color c)
        {
            var im = Imagen(padre, EstiloExpedicion.Icono(nombre), tam, c);
            var r = (RectTransform)im.transform; r.anchorMin = r.anchorMax = new Vector2(0f, 1f); r.anchoredPosition = pos;
            return im;
        }

        static Text Texto(Transform padre, int tam, FontStyle estilo, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = pos; rt.sizeDelta = caja;
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = tam; t.fontStyle = estilo; t.color = Color.white; t.supportRichText = true;
            t.alignment = TextAnchor.UpperLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            go.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        // ------------------------------------------------------------------ bucle
        void Update()
        {
            if (tTitulo == null) return;
            // la indicación de observación se actualiza cada frame (barra fluida)
            var zo = SectoresZona.Instancia;
            string io = zo != null ? zo.IndicacionObservar : "";
            gObservar.alpha = string.IsNullOrEmpty(io) ? 0f : 1f;
            if (!string.IsNullOrEmpty(io)) tObservar.text = io;
            barraObservar.anchorMax = new Vector2(zo != null ? Mathf.Clamp01(zo.ProgresoObservar) : 0f, 1f);
            Animar();
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 0.25f;
            var z = SectoresZona.Instancia;
            // la parada activa (fija hasta completarla), no el sector que se pisa; con todo completo, la última
            var s = z != null ? (z.ParadaActiva ?? (z.sectores.Length > 0 ? z.sectores[z.sectores.Length - 1] : null)) : null;
            grupo.alpha = s != null ? 1f : 0f;
            if (s == null) return;

            if (s != paradaVista) entradaCabecera = 0f;   // parada nueva: la cabecera entra con un fundido
            bool modalidad = s.TieneSintesis;
            if (modalidad != conSintesis || paradaVista == null)
            {
                // cambia la modalidad: iconos del segundo sello y estado de «hecho» vuelven a empezar sin «pop»
                conSintesis = modalidad;
                for (int i = 0; i < 4; i++) sellos[i].icono.sprite = EstiloExpedicion.Icono(IconoSello(i, conSintesis));
                hechasIniciadas = false;
            }
            tParada.text = "<color=" + (s.completo ? Ichu : Ocre) + ">PARADA " + z.NumeroParada(s) + " DE " + z.sectores.Length +
                           (s.completo ? (conSintesis ? "  ·  COMPLETADA" : "  ·  RESTAURADA") : "") + "</color>";
            tTitulo.text = s.nombre.ToUpperInvariant();

            Fijar(0, s.HitosTotal > 0 ? (float)s.HitosVistos / s.HitosTotal : 1f, s.HitosVistos + "/" + s.HitosTotal, "lugares");
            if (conSintesis)
            {
                // obligatorios: lugares y síntesis. Opcionales (más tenues): residuos bien clasificados y fauna.
                Fijar(1, s.SintesisRegistrada ? 1f : (s.HitosOk ? 0.5f : 0f), s.SintesisRegistrada ? "hecha" : (s.HitosOk ? "lista" : "pendiente"), "síntesis");
                Fijar(2, s.ResiduosTotal > 0 ? (float)s.ResiduosBien / s.ResiduosTotal : 0f, s.ResiduosBien > 0 ? s.ResiduosBien + "/" + s.ResiduosTotal : "opcional", "residuos");
                Fijar(3, s.EspecieOk ? 1f : 0f, s.EspecieOk ? "visto" : "opcional", SectoresZona.Nombre(s.especie).Replace(" andino", "").ToLowerInvariant());
            }
            else
            {
                // sin síntesis: los cuatro requisitos de siempre, todos obligatorios
                bool condor = s.especie == EspecieSector.Condor;
                Fijar(1, s.ResiduosTotal > 0 ? (float)s.ResiduosRecogidos / s.ResiduosTotal : 1f, s.ResiduosRecogidos + "/" + s.ResiduosTotal, "recogidos");
                Fijar(2, s.ResiduosTotal > 0 ? (float)s.ResiduosBien / s.ResiduosTotal : 1f, s.ResiduosBien + "/" + s.ResiduosTotal, "clasificados");
                Fijar(3, s.EspecieOk ? 1f : 0f, s.EspecieOk ? "visto" : (condor ? "en el cielo" : "por ver"), SectoresZona.Nombre(s.especie).Replace(" andino", "").ToLowerInvariant());
            }
            Resaltar(s);
            paradaVista = s;

            string puntos = "";
            for (int i = 0; i < z.sectores.Length; i++) puntos += i < z.Completos ? "●" : "○";
            tPie.text = (conSintesis ? "Sectores completados: " : "Sectores restaurados: ") + z.Completos + "/" + z.sectores.Length + "  <color=" + Ichu + ">" + puntos + "</color>";
            TextoActual = conSintesis
                ? tParada.text + "\n" + tTitulo.text + "\n" +
                  "Lugares " + sellos[0].cifra.text + " | Síntesis " + sellos[1].cifra.text + " | Residuos (opcional) " + sellos[2].cifra.text +
                  " | Fauna (opcional) " + sellos[3].que.text + " " + sellos[3].cifra.text + "\n" + tPie.text
                : tParada.text + "\n" + tTitulo.text + "\n" +
                  "Lugares " + sellos[0].cifra.text + " | Recogidos " + sellos[1].cifra.text + " | Clasificados " + sellos[2].cifra.text +
                  " | Observar " + sellos[3].que.text + " " + sellos[3].cifra.text + "\n" + tPie.text;
        }

        void Fijar(int i, float p, string cifra, string que)
        {
            var s = sellos[i];
            s.meta = Mathf.Clamp01(p);
            if (s.cifra.text != cifra) s.cifra.text = cifra;
            if (s.que.text != que) s.que.text = que;
        }

        /// Detecta el requisito que pasa a completado (no al cambiar de parada ni al empezar) para el «pop».
        void Resaltar(Sector s)
        {
            bool nueva = s != paradaVista || !hechasIniciadas;
            for (int i = 0; i < 4; i++)
            {
                bool ok = sellos[i].meta >= 1f;
                if (!nueva && ok && !hechas[i] && (!conSintesis || i < 2)) { lineaResaltada = i; finResalte = Time.unscaledTime + SegundosResalte; sellos[i].completoEn = Time.unscaledTime; Confirmar(i, s); }
                hechas[i] = ok;
            }
            if (nueva) { hechasIniciadas = true; foreach (var x in sellos) x.relleno.fillAmount = x.meta; }   // sin animar el estado inicial
        }

        /// Confirmación de una tarea completada: texto breve con su icono y un sonido de sello existente (indice_sube,
        /// que nadie más usa), bajo, para no tapar el sonido de la acción que la completó.
        void Confirmar(int i, Sector s)
        {
            string[] textos = { "Lugares de la parada descubiertos", conSintesis ? "Síntesis de hallazgos registrada" : "Residuos de la parada recogidos",
                                "Residuos bien clasificados", SectoresZona.Nombre(s.especie) + " observado" };
            tHecho.text = "✓  " + textos[i];
            var ic = rHecho.Find("Icono_Hecho"); if (ic != null) ic.GetComponent<Image>().sprite = EstiloExpedicion.Icono(IconoSello(i, conSintesis));
            inicioHecho = Time.unscaledTime;
            Guardianes.Audio.GestorAudio.Sfx("indice_sube", 0.45f, 0f);
        }

        /// Llenado suave de los anillos, colores por estado, «pop» al completar y fundido de la cabecera.
        void Animar()
        {
            // confirmación: entra en 0,2 s deslizándose, se queda y sale en 0,4 s
            if (gHecho != null)
            {
                float t = Time.unscaledTime - inicioHecho;
                float a = t < 0.2f ? t / 0.2f : t < SegundosHecho - 0.4f ? 1f : Mathf.Clamp01((SegundosHecho - t) / 0.4f);
                gHecho.alpha = a;
                rHecho.anchoredPosition = new Vector2(-12f * (1f - Mathf.Clamp01(t / 0.2f)), -(Alto + 6f));
            }
            entradaCabecera = Mathf.MoveTowards(entradaCabecera, 1f, Time.unscaledDeltaTime * 2f);
            if (gCabecera != null) gCabecera.alpha = entradaCabecera;
            foreach (var s in sellos)
            {
                if (s == null) continue;
                s.relleno.fillAmount = Mathf.MoveTowards(s.relleno.fillAmount, s.meta, Time.unscaledDeltaTime * 1.5f);
                bool hecho = s.meta >= 1f && s.relleno.fillAmount >= 0.999f, empezado = s.meta > 0f;
                s.relleno.color = hecho ? EstiloExpedicion.Ichu : EstiloExpedicion.Ocre;
                var d = EstiloExpedicion.Ichu; d.a = hecho ? 0.3f : 0f; s.disco.color = d;
                var ci = EstiloExpedicion.Crema; ci.a = empezado ? 1f : 0.5f; s.icono.color = ci;
                s.cifra.color = hecho ? EstiloExpedicion.Ichu : (empezado ? EstiloExpedicion.Crema : new Color(1f, 1f, 1f, 0.55f));
                s.que.color = new Color(1f, 1f, 1f, 0.55f);
                if (conSintesis && System.Array.IndexOf(sellos, s) >= 2)   // con síntesis, residuos y fauna son opcionales: más discretos
                {
                    var c1 = s.relleno.color; c1.a *= 0.55f; s.relleno.color = c1;
                    var c2 = s.icono.color; c2.a *= 0.6f; s.icono.color = c2;
                    var c3 = s.cifra.color; c3.a *= 0.7f; s.cifra.color = c3;
                    var c4 = s.que.color; c4.a *= 0.8f; s.que.color = c4;
                    var c5 = s.disco.color; c5.a *= 0.6f; s.disco.color = c5;
                }
                float t = (Time.unscaledTime - s.completoEn) / 0.4f;   // pop: 1 → 1,18 → 1 en 0,4 s
                s.raiz.localScale = Vector3.one * (t >= 0f && t < 1f ? 1f + 0.18f * Mathf.Sin(t * Mathf.PI) : 1f);
            }
        }
    }
}
