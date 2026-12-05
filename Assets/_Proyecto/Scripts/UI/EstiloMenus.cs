using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using F = Guardianes.UI.EstiloLibro.F;

namespace Guardianes.UI
{
    /// <summary>
    /// Sistema visual de las interfaces fuera del juego (menú principal, ajustes, cómo jugar, carga y pausa).
    /// Solo presentación: cada interfaz conserva su propia lógica y llama a estas piezas para dibujarse.
    ///   · Paleta de la expedición: azul glaciar, turquesa de laguna, verde bofedal, terracota, crema de papel,
    ///     dorado de sol y cuero.
    ///   · Tipografía (TextMeshPro, fuentes OFL): Cinzel para títulos y zonas, Lora para textos editoriales,
    ///     Inter para botones, controles y valores.
    ///   · Piezas: botón de papel/oro con estados (normal, resaltado, seleccionado, presionado, deshabilitado),
    ///     deslizador, selector lateral, casilla, teclas y botones de mando dibujados, libro abierto.
    /// Sprites en Resources/Expedicion/Menus (procedurales) y fondos en Resources/Fondos (capturas del propio juego).
    /// Todo usa tiempo sin escala para funcionar con el juego en pausa.
    /// </summary>
    public static class EstiloMenus
    {
        // ---------------------------------------------------------------- paleta
        public static readonly Color Glaciar = new Color(0.40f, 0.68f, 0.82f);
        public static readonly Color Turquesa = new Color(0.16f, 0.62f, 0.62f);
        public static readonly Color Bofedal = new Color(0.35f, 0.58f, 0.33f);
        public static readonly Color Terracota = new Color(0.74f, 0.33f, 0.20f);
        public static readonly Color Crema = new Color(0.96f, 0.92f, 0.82f);
        public static readonly Color Oro = new Color(0.93f, 0.72f, 0.29f);
        public static readonly Color Cuero = new Color(0.24f, 0.15f, 0.09f);
        public static readonly Color TealProfundo = new Color(0.08f, 0.27f, 0.31f);
        public static Color Tinta => EstiloLibro.Tinta;
        public static Color A(Color c, float a) { c.a = a; return c; }

        public static Sprite S(string n) => EstiloExpedicion.Recurso("Menus/" + n);
        public static Sprite Ico(string n) => S("Ico_" + n);
        /// Icono por nombre: "Ico/X" (iconos del cuaderno), un icono de Menus ("Jugar") o, si no existe, Ico/X.
        public static Sprite Icono(string n)
        {
            if (string.IsNullOrEmpty(n)) return null;
            if (n.Contains("/")) return EstiloLibro.S(n);
            return Ico(n) ?? EstiloLibro.S("Ico/" + n);
        }

        // ---------------------------------------------------------------- lienzo y capas
        public static Canvas Lienzo(string nombre, int orden, Transform padre = null)
        {
            var go = new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (padre != null) go.transform.SetParent(padre, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = orden;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static void AsegurarEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Pleno(Transform padre, string n)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(padre, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r;
        }

        public static RectTransform Caja(Transform padre, string n, Vector2 ancla, Vector2 pos, Vector2 tam, Vector2? pivote = null)
            => EstiloLibro.Rect(padre, n, ancla, pos, tam, pivote);

        public static Image Img(Transform padre, Sprite sp, Vector2 ancla, Vector2 pos, Vector2 tam, Color c, bool slice = false, float ppu = 1f)
        {
            var im = EstiloLibro.Img(padre, sp, pos, tam, c, slice ? Image.Type.Sliced : Image.Type.Simple, ancla, new Vector2(0.5f, 0.5f));
            im.pixelsPerUnitMultiplier = ppu; return im;
        }

        /// Imagen a pantalla completa que cubre sin deformarse (recorta lo que sobre).
        public static RawImage Cubrir(Transform padre, Texture tex, string n = "Fondo")
        {
            var marco = Pleno(padre, n); marco.gameObject.AddComponent<RectMask2D>();
            var go = new GameObject("Imagen", typeof(RectTransform), typeof(RawImage)); var r = (RectTransform)go.transform; r.SetParent(marco, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            var ri = go.GetComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
            var arf = go.AddComponent<AspectRatioFitter>(); arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = tex != null && tex.height > 0 ? tex.width / (float)tex.height : 16f / 9f;
            return ri;
        }

        /// Velo de lectura: viñeta suave o degradado inferior.
        public static Image Vineta(Transform padre, float alfa)
        {
            var r = Pleno(padre, "Vineta"); var im = r.gameObject.AddComponent<Image>(); im.sprite = S("Vineta"); im.color = new Color(0f, 0f, 0f, alfa); im.raycastTarget = false; return im;
        }

        public static Image DegradadoInferior(Transform padre, float alto, float alfa, Color? c = null)
        {
            var r = Caja(padre, "DegradadoInferior", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, alto), new Vector2(0.5f, 0f));
            r.anchorMin = new Vector2(0f, 0f); r.anchorMax = new Vector2(1f, 0f);
            var im = r.gameObject.AddComponent<Image>(); im.sprite = S("DegradadoAbajo"); im.raycastTarget = false;
            var col = c ?? Color.black; col.a = alfa; im.color = col;
            return im;
        }

        // ---------------------------------------------------------------- texto
        /// Texto TMP centrado en su caja (ancla y pivote = ancla).
        public static TextMeshProUGUI Texto(Transform padre, string s, F f, float tam, Color c, Vector2 ancla, Vector2 pos, Vector2 caja,
                                            TextAlignmentOptions al = TextAlignmentOptions.Center)
        {
            var t = EstiloLibro.T(padre, s, f, tam, c, 0f, 0f, caja.x, al);
            var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = caja;
            t.lineSpacing = 0f; return t;
        }

        // ---------------------------------------------------------------- selección
        public static void Seleccionar(GameObject go)
        {
            if (go == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(go);
        }

        /// Navegación explícita arriba/abajo (y opcionalmente cíclica) entre una lista de controles.
        public static void Encadenar(IList<Selectable> lista, bool ciclico = true)
        {
            int n = lista.Count;
            for (int i = 0; i < n; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnUp = i > 0 ? lista[i - 1] : (ciclico ? lista[n - 1] : null);
                nav.selectOnDown = i < n - 1 ? lista[i + 1] : (ciclico ? lista[0] : null);
                var actual = lista[i].navigation;
                nav.selectOnLeft = actual.selectOnLeft; nav.selectOnRight = actual.selectOnRight;
                lista[i].navigation = nav;
            }
        }

        // ---------------------------------------------------------------- botón de expedición
        /// Botón de papel rasgado (o dorado si es el principal) con icono y texto. Estados animados por BotonExpedicion.
        public static Button Boton(Transform padre, string texto, string icono, Vector2 ancla, Vector2 pos, Vector2 tam,
                                   UnityEngine.Events.UnityAction accion, bool principal = false, float tamTexto = 30f, string subtitulo = null)
        {
            var r = Caja(padre, "Boton_" + texto, ancla, pos, tam, new Vector2(0.5f, 0.5f));
            var im = r.gameObject.AddComponent<Image>(); im.color = new Color(1f, 1f, 1f, 0.001f);   // zona de clic
            var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(accion);
            b.targetGraphic = im;

            var vis = Caja(r, "Visual", new Vector2(0.5f, 0.5f), Vector2.zero, tam);
            var papel = Img(vis, S("BotonPapel"), new Vector2(0.5f, 0.5f), Vector2.zero, tam, Color.white, true, 1f);
            var oro = Img(vis, S("BotonOro"), new Vector2(0.5f, 0.5f), Vector2.zero, tam, A(Color.white, principal ? 1f : 0f), true, 1f);
            var contenido = Caja(vis, "Contenido", new Vector2(0.5f, 0.5f), Vector2.zero, tam);
            float x0 = -tam.x * 0.5f + 46f;
            Image ico = null;
            if (!string.IsNullOrEmpty(icono))
            {
                var sp = Icono(icono);
                ico = Img(contenido, sp, new Vector2(0.5f, 0.5f), new Vector2(x0 + 18f, 0f), new Vector2(tamTexto * 1.25f, tamTexto * 1.25f), Tinta);
                ico.preserveAspect = true;
            }
            float xt = ico != null ? x0 + 52f : x0;
            var t = Texto(contenido, texto, F.Semi, tamTexto, Tinta, new Vector2(0.5f, 0.5f),
                          new Vector2((xt + tam.x * 0.5f - 34f) * 0.5f, string.IsNullOrEmpty(subtitulo) ? 2f : 10f),
                          new Vector2(tam.x * 0.5f - 34f - xt, tam.y), TextAlignmentOptions.MidlineLeft);
            t.enableWordWrapping = false;
            TextMeshProUGUI sub = null;
            if (!string.IsNullOrEmpty(subtitulo))
            {
                sub = Texto(contenido, subtitulo, F.Sans, 16f, A(Tinta, 0.9f), new Vector2(0.5f, 0.5f),
                            new Vector2((xt + tam.x * 0.5f - 34f) * 0.5f, -20f), new Vector2(tam.x * 0.5f - 34f - xt, 22f), TextAlignmentOptions.MidlineLeft);
                sub.enableWordWrapping = false; sub.overflowMode = TextOverflowModes.Ellipsis;
            }
            var marca = Img(vis, S("Perilla"), new Vector2(0.5f, 0.5f), new Vector2(-tam.x * 0.5f - 6f, 0f), new Vector2(26f, 26f), A(Color.white, 0f));

            var be = r.gameObject.AddComponent<BotonExpedicion>();
            be.Configurar(b, vis, contenido, oro, marca, t, ico, principal);
            return b;
        }

        // ---------------------------------------------------------------- fila resaltable (ajustes)
        public static RectTransform Fila(Transform padre, string n, Vector2 pos, Vector2 tam, out Image resalte)
        {
            var r = Caja(padre, n, new Vector2(0f, 1f), pos, tam, new Vector2(0f, 1f));
            resalte = r.gameObject.AddComponent<Image>(); resalte.sprite = S("BotonOro"); resalte.type = Image.Type.Sliced;
            resalte.pixelsPerUnitMultiplier = 1.6f; resalte.color = A(Color.white, 0f); resalte.raycastTarget = true;
            return r;
        }

        static TextMeshProUGUI Etiqueta(RectTransform fila, string icono, string etiqueta, float tam = 24f)
        {
            float h = fila.sizeDelta.y;
            var ic = Img(fila, Icono(icono), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(34f, 34f), EstiloLibro.Sepia);
            ic.preserveAspect = true;
            var t = Texto(fila, etiqueta, F.Semi, tam, Tinta, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(220f, h), TextAlignmentOptions.MidlineLeft);
            t.rectTransform.pivot = new Vector2(0f, 0.5f); t.enableWordWrapping = false;
            return t;
        }

        /// Deslizador 0..1 con pista a tinta, relleno turquesa, perilla dorada y valor en %.
        public static Slider Deslizador(Transform padre, string icono, string etiqueta, Vector2 pos, float ancho, float valor, Action<float> alCambiar)
        {
            var fila = Fila(padre, "Fila_" + etiqueta, pos, new Vector2(ancho, 64f), out var resalte);
            Etiqueta(fila, icono, etiqueta);
            float xPista = 250f, wPista = ancho - xPista - 96f;
            var raiz = Caja(fila, "Slider", new Vector2(0f, 0.5f), new Vector2(xPista, 0f), new Vector2(wPista, 30f), new Vector2(0f, 0.5f));
            var fondo = Img(raiz, S("Pista"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wPista, 16f), Color.white, true, 2f);
            fondo.rectTransform.anchorMin = new Vector2(0f, 0.5f); fondo.rectTransform.anchorMax = new Vector2(1f, 0.5f); fondo.rectTransform.sizeDelta = new Vector2(0f, 16f);
            var area = Caja(raiz, "Relleno_Area", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            area.anchorMin = new Vector2(0f, 0.5f); area.anchorMax = new Vector2(1f, 0.5f); area.sizeDelta = new Vector2(0f, 16f);
            var relleno = Img(area, S("RellenoTurquesa"), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, Color.white, true, 2f);
            var rr = relleno.rectTransform; rr.anchorMin = new Vector2(0f, 0f); rr.anchorMax = new Vector2(0f, 1f); rr.pivot = new Vector2(0f, 0.5f); rr.sizeDelta = new Vector2(16f, 0f);
            var areaM = Caja(raiz, "Manija_Area", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            areaM.anchorMin = Vector2.zero; areaM.anchorMax = Vector2.one; areaM.offsetMin = new Vector2(12f, 0f); areaM.offsetMax = new Vector2(-12f, 0f);
            var manija = Img(areaM, S("Perilla"), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(38f, 38f), Color.white);
            manija.preserveAspect = true;
            manija.raycastTarget = true;
            var tVal = Texto(fila, Mathf.RoundToInt(valor * 100) + " %", F.SansNegrita, 20f, EstiloLibro.Sepia, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(74f, 30f), TextAlignmentOptions.MidlineRight);
            tVal.rectTransform.pivot = new Vector2(1f, 0.5f);

            var s = raiz.gameObject.AddComponent<Slider>();
            s.fillRect = rr; s.handleRect = manija.rectTransform; s.targetGraphic = manija; s.transition = Selectable.Transition.None;
            s.direction = Slider.Direction.LeftToRight; s.minValue = 0f; s.maxValue = 1f; s.value = valor;
            manija.rectTransform.sizeDelta = new Vector2(38f, 8f);   // el slider estira la manija al alto del área (30): queda 38 × 38
            s.onValueChanged.AddListener(v => { alCambiar(v); tVal.text = Mathf.RoundToInt(v * 100) + " %"; });
            raiz.gameObject.AddComponent<ResalteControl>().Configurar(resalte, manija.rectTransform);
            fila.gameObject.AddComponent<ReenviarSeleccion>().destino = s;
            return s;
        }

        /// Selector lateral ◀ valor ▶ (izquierda/derecha con teclado o mando; clic en las flechas; Intro avanza).
        public static SelectorExpedicion Selector(Transform padre, string icono, string etiqueta, Vector2 pos, float ancho, Func<string> valor, Action<int> alCambiar)
        {
            var fila = Fila(padre, "Fila_" + etiqueta, pos, new Vector2(ancho, 64f), out var resalte);
            Etiqueta(fila, icono, etiqueta);
            float x0 = 250f, w = ancho - x0 - 20f;
            var zona = Caja(fila, "Selector", new Vector2(0f, 0.5f), new Vector2(x0, 0f), new Vector2(w, 52f), new Vector2(0f, 0.5f));
            var im = zona.gameObject.AddComponent<Image>(); im.color = new Color(1f, 1f, 1f, 0.001f);
            var tVal = Texto(zona, valor(), F.SansNegrita, 21f, Tinta, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w - 110f, 40f));
            var sel = zona.gameObject.AddComponent<SelectorExpedicion>();
            sel.targetGraphic = im; sel.transition = Selectable.Transition.None;
            sel.alCambiar = d => { alCambiar(d); tVal.text = valor(); };
            for (int k = -1; k <= 1; k += 2)
            {
                int dir = k;
                var fr = Caja(zona, k < 0 ? "Anterior" : "Siguiente", new Vector2(k < 0 ? 0f : 1f, 0.5f), new Vector2(k < 0 ? 24f : -24f, 0f), new Vector2(44f, 44f));
                var fi = fr.gameObject.AddComponent<Image>(); fi.sprite = EstiloLibro.S("Ico/Chevron"); fi.color = EstiloLibro.Sepia; fi.preserveAspect = true;
                fr.localRotation = Quaternion.Euler(0f, 0f, k < 0 ? -90f : 90f);
                var fb = fr.gameObject.AddComponent<Button>(); fb.navigation = new Navigation { mode = Navigation.Mode.None };
                fb.onClick.AddListener(() => { sel.Cambiar(dir); EventSystem.current?.SetSelectedGameObject(sel.gameObject); });
            }
            zona.gameObject.AddComponent<ResalteControl>().Configurar(resalte, tVal.rectTransform);
            fila.gameObject.AddComponent<ReenviarSeleccion>().destino = sel;
            return sel;
        }

        /// Casilla de verificación dibujada (Intro, A o clic la alternan).
        public static SelectorExpedicion Casilla(Transform padre, string icono, string etiqueta, Vector2 pos, float ancho, Func<bool> valor, Action alternar)
        {
            var fila = Fila(padre, "Fila_" + etiqueta, pos, new Vector2(ancho, 64f), out var resalte);
            Etiqueta(fila, icono, etiqueta);
            var zona = Caja(fila, "Casilla", new Vector2(1f, 0.5f), new Vector2(-50f, 0f), new Vector2(52f, 52f));
            var marco = zona.gameObject.AddComponent<Image>(); marco.sprite = EstiloLibro.S("Ico/Casilla"); marco.color = EstiloLibro.Sepia; marco.preserveAspect = true;
            var check = Img(zona, EstiloLibro.S("Ico/Check"), new Vector2(0.5f, 0.5f), new Vector2(4f, 6f), new Vector2(46f, 46f), Turquesa);
            check.preserveAspect = true; check.enabled = valor();
            var sel = zona.gameObject.AddComponent<SelectorExpedicion>();
            sel.targetGraphic = marco; sel.transition = Selectable.Transition.None; sel.esCasilla = true;
            sel.alCambiar = d => { alternar(); check.enabled = valor(); };
            zona.gameObject.AddComponent<ResalteControl>().Configurar(resalte, zona);
            fila.gameObject.AddComponent<ReenviarSeleccion>().destino = sel;
            return sel;
        }

        // ---------------------------------------------------------------- teclas y mando
        /// Tecla de marfil con su rótulo; el ancho se ajusta al texto.
        public static RectTransform Tecla(Transform padre, string texto, Vector2 ancla, Vector2 pos, float alto = 40f)
        {
            float ancho = Mathf.Max(alto, 18f + texto.Length * alto * 0.36f);
            var r = Caja(padre, "Tecla_" + texto, ancla, pos, new Vector2(ancho, alto), new Vector2(0f, 0.5f));
            var im = r.gameObject.AddComponent<Image>(); im.sprite = EstiloExpedicion.Recurso("Hud/Tecla"); im.type = Image.Type.Sliced;
            im.pixelsPerUnitMultiplier = 1.6f; im.raycastTarget = false;
            var t = Texto(r, texto, F.SansNegrita, alto * 0.42f, Tinta, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(ancho, alto));
            t.enableWordWrapping = false;
            return r;
        }

        /// Botón de mando: disco de color con su letra (A verde, B rojo, X azul, Y amarillo).
        public static RectTransform BotonMando(Transform padre, string letra, Vector2 ancla, Vector2 pos, float tam = 40f)
        {
            Color c = letra == "A" ? new Color(0.30f, 0.62f, 0.30f) : letra == "B" ? new Color(0.78f, 0.27f, 0.22f)
                    : letra == "X" ? new Color(0.22f, 0.45f, 0.78f) : new Color(0.88f, 0.70f, 0.20f);
            var r = Caja(padre, "Mando_" + letra, ancla, pos, new Vector2(tam, tam), new Vector2(0f, 0.5f));
            var im = r.gameObject.AddComponent<Image>(); im.sprite = EstiloExpedicion.Disco; im.color = c; im.raycastTarget = false;
            var t = Texto(r, letra, F.SansNegrita, tam * 0.52f, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(tam, tam));
            return r;
        }

        /// Pastilla de mando para gatillos, sticks y Start/Select.
        public static RectTransform PastillaMando(Transform padre, string texto, Vector2 ancla, Vector2 pos, float alto = 40f, string icono = null)
        {
            float ancho = Mathf.Max(alto * 1.2f, 22f + texto.Length * alto * 0.34f) + (icono != null ? alto * 0.8f : 0f);
            var r = Caja(padre, "Pastilla_" + texto, ancla, pos, new Vector2(ancho, alto), new Vector2(0f, 0.5f));
            var im = r.gameObject.AddComponent<Image>(); im.sprite = EstiloExpedicion.Recurso("Hud/Tecla"); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1.6f;
            im.color = new Color(0.24f, 0.27f, 0.29f, 1f); im.raycastTarget = false;
            float xt = 0f;
            if (icono != null)
            {
                var ic = Img(r, Ico(icono), new Vector2(0f, 0.5f), new Vector2(alto * 0.55f, 0f), new Vector2(alto * 0.62f, alto * 0.62f), Crema);
                ic.preserveAspect = true; xt = alto * 0.38f;
            }
            var t = Texto(r, texto, F.SansNegrita, alto * 0.4f, Crema, new Vector2(0.5f, 0.5f), new Vector2(xt, 1f), new Vector2(ancho, alto));
            t.enableWordWrapping = false;
            return r;
        }

        // ---------------------------------------------------------------- libro abierto
        /// Libro de cuero abierto con dos páginas (como el cuaderno). Devuelve la raíz; las páginas salen en izq/der.
        public static RectTransform Libro(Transform padre, Vector2 tam, out RectTransform izq, out RectTransform der)
        {
            var r = Caja(padre, "Libro", new Vector2(0.5f, 0.5f), Vector2.zero, tam);
            Img(r, EstiloExpedicion.Velo, new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), tam + new Vector2(90f, 90f), new Color(0f, 0f, 0f, 0.55f));
            Img(r, EstiloLibro.S("Libro/Tapa"), new Vector2(0.5f, 0.5f), Vector2.zero, tam, Color.white, true, 1.15f);
            var pagina = new Vector2(Mathf.Round(tam.x * 0.4694f), Mathf.Round(tam.y * 0.8977f));
            RectTransform Pag(string n, float x, string marco)
            {
                var p = Caja(r, n, new Vector2(0.5f, 0.5f), new Vector2(x, -18f), pagina);
                var papel = p.gameObject.AddComponent<Image>(); EstiloExpedicion.Papel(papel); papel.raycastTarget = true;
                Img(p, EstiloLibro.S(marco), new Vector2(0.5f, 0.5f), Vector2.zero, pagina, Color.white, true, 1f);
                return p;
            }
            izq = Pag("PaginaIzq", -pagina.x * 0.5f, "Libro/PaginaIzq");
            der = Pag("PaginaDer", pagina.x * 0.5f, "Libro/PaginaDer");
            Img(r, EstiloExpedicion.Degradado, new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(10f, pagina.y), new Color(0.12f, 0.08f, 0.04f, 0.55f));
            return r;
        }

        /// Encabezado de página: icono a tinta, título en Lora y filete.
        public static void Encabezado(RectTransform pagina, string icono, string titulo, float y = -46f, float x = 54f)
        {
            var ic = Img(pagina, Icono(icono), new Vector2(0f, 1f), new Vector2(x + 22f, y), new Vector2(46f, 46f), EstiloLibro.Sepia);
            ic.preserveAspect = true;
            var t = Texto(pagina, titulo, F.Negrita, 44f, Tinta, new Vector2(0f, 1f), new Vector2(x + 60f, y), new Vector2(pagina.sizeDelta.x - x * 2f - 60f, 56f), TextAlignmentOptions.MidlineLeft);
            t.rectTransform.pivot = new Vector2(0f, 0.5f);
            EstiloExpedicion.LineaTinta(pagina, new Vector2(x, y - 40f), pagina.sizeDelta.x - x * 2f, A(EstiloLibro.Sepia, 0.5f));
        }

        /// Subtítulo de sección dentro de una página.
        public static TextMeshProUGUI Seccion(RectTransform pagina, string texto, Vector2 pos, float ancho, Color? c = null)
        {
            var t = Texto(pagina, texto, F.Grabado, 19f, c ?? EstiloLibro.OcreTinta, new Vector2(0f, 1f), pos, new Vector2(ancho, 28f), TextAlignmentOptions.MidlineLeft);
            t.rectTransform.pivot = new Vector2(0f, 0.5f); t.characterSpacing = 4f;
            return t;
        }

        /// Comprueba si se pulsó "volver" (Esc o B del mando) en este frame.
        public static bool Volver()
        {
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current; var g = UnityEngine.InputSystem.Gamepad.current;
            return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }

    // ==================================================================== componentes

    /// <summary>Estados visuales del botón de expedición: normal, resaltado (ratón o selección), presionado y deshabilitado.</summary>
    public class BotonExpedicion : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        Button boton; RectTransform visual, contenido; Image oro, marca, icono; TextMeshProUGUI texto; bool principal;
        bool seleccionado, presionado, raton; float k, kp;

        public void Configurar(Button b, RectTransform vis, RectTransform cont, Image o, Image m, TextMeshProUGUI t, Image ic, bool p)
        { boton = b; visual = vis; contenido = cont; oro = o; marca = m; texto = t; icono = ic; principal = p; }

        public void OnSelect(BaseEventData e) { seleccionado = true; if (!raton) Audio.GestorAudio.Sfx("ui_hover", 0.45f, 0.02f); }
        public void OnDeselect(BaseEventData e) { seleccionado = false; presionado = false; }
        public void OnPointerEnter(PointerEventData e) { raton = true; if (boton != null && boton.interactable) EstiloMenus.Seleccionar(gameObject); }
        public void OnPointerExit(PointerEventData e) { raton = false; }
        public void OnPointerDown(PointerEventData e) { presionado = true; }
        public void OnPointerUp(PointerEventData e) { presionado = false; }
        void OnDisable() { seleccionado = presionado = raton = false; k = kp = 0f; Aplicar(); }

        void Update()
        {
            bool activo = boton == null || boton.interactable;
            float dt = Time.unscaledDeltaTime;
            k = Mathf.MoveTowards(k, activo && seleccionado ? 1f : 0f, dt / 0.14f);
            kp = Mathf.MoveTowards(kp, presionado ? 1f : 0f, dt / 0.06f);
            Aplicar();
        }

        void Aplicar()
        {
            if (visual == null) return;
            bool activo = boton == null || boton.interactable;
            float e = 1f - (1f - k) * (1f - k);
            visual.localScale = Vector3.one * (1f + 0.035f * e - 0.04f * kp);
            contenido.anchoredPosition = new Vector2(12f * e, 0f);
            oro.color = new Color(1f, 1f, 1f, principal ? 1f : e * 0.92f);
            marca.color = new Color(1f, 1f, 1f, e);
            marca.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f * e);
            var tinta = activo ? EstiloLibro.Tinta : new Color(0.35f, 0.32f, 0.28f, 0.55f);
            texto.color = tinta; if (icono != null) icono.color = tinta;
            if (!activo) oro.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    /// <summary>Resalta una fila de ajustes cuando su control está seleccionado (ratón, teclado o mando).</summary>
    public class ResalteControl : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        Image resalte; RectTransform pieza; bool sel; float k;
        public void Configurar(Image r, RectTransform p) { resalte = r; pieza = p; }
        public void OnSelect(BaseEventData e) { sel = true; Audio.GestorAudio.Sfx("ui_hover", 0.35f, 0.02f); }
        public void OnDeselect(BaseEventData e) { sel = false; }
        public void OnPointerEnter(PointerEventData e) { EstiloMenus.Seleccionar(gameObject); }
        void OnDisable() { sel = false; k = 0f; if (resalte != null) resalte.color = new Color(1f, 1f, 1f, 0f); }
        void Update()
        {
            k = Mathf.MoveTowards(k, sel ? 1f : 0f, Time.unscaledDeltaTime / 0.12f);
            if (resalte != null) resalte.color = new Color(1f, 1f, 1f, 0.38f * k);
            if (pieza != null) pieza.localScale = Vector3.one * (1f + 0.12f * k);
        }
    }

    /// <summary>Al pasar el ratón por una fila, selecciona su control.</summary>
    public class ReenviarSeleccion : MonoBehaviour, IPointerEnterHandler
    {
        public Selectable destino;
        public void OnPointerEnter(PointerEventData e) { if (destino != null) EstiloMenus.Seleccionar(destino.gameObject); }
    }

    /// <summary>Selector lateral (y casilla): izquierda/derecha cambian el valor; Intro/A o clic lo avanzan.</summary>
    public class SelectorExpedicion : Selectable, ISubmitHandler, IPointerClickHandler
    {
        public Action<int> alCambiar; public bool esCasilla;
        public void Cambiar(int d) { alCambiar?.Invoke(d); Audio.GestorAudio.Sfx("ui_click", 0.7f, 0.02f); }
        public override void OnMove(AxisEventData e)
        {
            if (!esCasilla && (e.moveDir == MoveDirection.Left || e.moveDir == MoveDirection.Right)) { Cambiar(e.moveDir == MoveDirection.Left ? -1 : 1); return; }
            base.OnMove(e);
        }
        public void OnSubmit(BaseEventData e) => Cambiar(1);
        public void OnPointerClick(PointerEventData e) { if (esCasilla) Cambiar(1); }
    }

    /// <summary>Entrada escalonada: espera, y luego desliza y aparece (tiempo sin escala).</summary>
    public class EntradaSuave : MonoBehaviour
    {
        public Vector2 desde = new Vector2(40f, 0f); public float retraso, duracion = 0.45f;
        RectTransform r; CanvasGroup g; Vector2 destino; float t; bool listo;
        void Awake() { r = (RectTransform)transform; g = GetComponent<CanvasGroup>(); if (g == null) g = gameObject.AddComponent<CanvasGroup>(); }
        void OnEnable()
        {
            if (!listo) { destino = r.anchoredPosition; listo = true; }
            t = -retraso / Mathf.Max(0.01f, duracion); g.alpha = 0f; r.anchoredPosition = destino + desde;
        }
        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / duracion);
            float e = Mathf.Clamp01(t); e = 1f - Mathf.Pow(1f - e, 3f);
            r.anchoredPosition = Vector2.LerpUnclamped(destino + desde, destino, e); g.alpha = e;
        }
    }
}
