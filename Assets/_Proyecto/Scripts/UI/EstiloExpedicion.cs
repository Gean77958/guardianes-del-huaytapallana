using UnityEngine;
using UnityEngine.UI;

namespace Guardianes.UI
{
    /// <summary>
    /// Identidad visual de la expedición (paleta y «placa»), compartida por los retoques de HUD de las escenas de prueba
    /// (PulsoHuaytapallana, AcabadoExpedicion, DialogoExpedicion y el panel de paradas). Solo datos y utilidades: no
    /// se activa sola ni cambia ningún sistema.
    ///
    /// Placa: esquinas suavizadas (radio 6 px) y un filete crema muy fino. El filete separa el panel del fondo cuando
    /// está sobre el cielo, donde la transparencia oscura se veía azul; no es un adorno.
    /// </summary>
    public static class EstiloExpedicion
    {
        // ------------------------------------------------------------------ escenas que admiten los sistemas de expedición
        /// <summary>Sistemas de expedición que una escena puede admitir, cada uno por separado.</summary>
        [System.Flags]
        public enum Capacidad
        {
            Ninguna = 0,
            /// <summary>Cuaderno de expedición (tecla J).</summary>
            Cuaderno = 1,
            /// <summary>Rumbo de expedición (siguiente paso de la zona en el HUD).</summary>
            Rumbo = 2,
            /// <summary>Indicador «Puntaje de conservación» retocado (PulsoHuaytapallana). Necesita el panel de HUDMecanicas y GestorHUD.</summary>
            Indicador = 4,
        }

        /// <summary>
        /// Qué admite cada escena. Es la ÚNICA tabla: para habilitar otro sistema o otra escena se cambia aquí, no en cada
        /// script. Nombre exacto de la escena (no por prefijo), porque las zonas se habilitan de una en una; el cuaderno
        /// y el rumbo se habilitan por separado (Laderas y Glaciar ya tienen rumbo pero todavía no cuaderno). Las demás
        /// piezas de la expedición (acabado, pulso, restauración) conservan por ahora su propia constante y pasarán a esta
        /// tabla en su etapa.
        /// </summary>
        static readonly (string escena, Capacidad capacidades)[] CapacidadesPorEscena =
        {
            ("Carlos_ArtTest", Capacidad.Cuaderno | Capacidad.Rumbo | Capacidad.Indicador),
            ("Zona1_Puna",     Capacidad.Cuaderno | Capacidad.Rumbo | Capacidad.Indicador),
            ("Zona2_Laderas",  Capacidad.Rumbo | Capacidad.Indicador),
            ("Zona3_Glaciar",  Capacidad.Rumbo | Capacidad.Indicador),
            ("Zona1_Puna_ArtSlice_QA", Capacidad.Cuaderno | Capacidad.Rumbo | Capacidad.Indicador),   // copia QA de Zona1_Puna
        };

        /// <summary>La escena con ese nombre admite esa capacidad.</summary>
        public static bool Admite(string escena, Capacidad capacidad)
        {
            if (string.IsNullOrEmpty(escena) || capacidad == Capacidad.Ninguna) return false;
            foreach (var c in CapacidadesPorEscena) if (c.escena == escena) return (c.capacidades & capacidad) == capacidad;
            return false;
        }

        /// <summary>La escena con ese nombre admite el cuaderno de expedición (se conserva el nombre de la etapa 1).</summary>
        public static bool EscenaAdmiteExpedicion(string escena) => Admite(escena, Capacidad.Cuaderno);

        // ------------------------------------------------------------------ paleta
        public static readonly Color Tierra = new Color(0.14f, 0.11f, 0.07f, 0.80f);       // fondo de paneles
        public static readonly Color Crema = new Color(0.95f, 0.92f, 0.84f);               // texto sobre tierra
        public static readonly Color CremaPapel = new Color(0.94f, 0.90f, 0.81f, 0.96f);   // superficie de lectura
        public static readonly Color Tinta = new Color(0.17f, 0.14f, 0.10f);               // texto sobre papel
        public static readonly Color Ocre = new Color(0.89f, 0.66f, 0.29f);                // objetivo, parada, descubrir
        public static readonly Color Ichu = new Color(0.66f, 0.75f, 0.36f);                // hecho, restaurar
        public static readonly Color Bofedal = new Color(0.40f, 0.74f, 0.50f);             // ecosistema sano
        public static readonly Color Glaciar = new Color(0.55f, 0.78f, 0.85f);             // agua, hielo
        public static readonly Color Arcilla = new Color(0.80f, 0.38f, 0.27f);             // deterioro, error
        public static readonly Color Filete = new Color(0.95f, 0.92f, 0.84f, 0.22f);

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // ------------------------------------------------------------------ identidad del diario de campo (fase UI)
        // Paleta: carb�n, marr�n cuero, ocre, marfil y verde musgo apagado. Los recursos son PNG reales en
        // Assets/_Proyecto/UI/Resources/Expedicion (papel, cuero, costura, sello, pesta�a, marco de foto, cinta, l�nea, marcador).
        public static readonly Color Carbon = new Color(0.10f, 0.09f, 0.08f);
        public static readonly Color CueroMarron = new Color(0.36f, 0.23f, 0.14f);
        public static readonly Color Marfil = new Color(0.94f, 0.91f, 0.83f);
        public static readonly Color Musgo = new Color(0.40f, 0.47f, 0.31f);
        public static readonly Color TintaSuave = new Color(0.17f, 0.14f, 0.10f, 0.62f);

        static readonly System.Collections.Generic.Dictionary<string, Sprite> recursos = new System.Collections.Generic.Dictionary<string, Sprite>();
        /// <summary>Sprite de UI de la expedici�n por nombre (Papel, Cuero, Costura, Sello, Pestana, MarcoFoto, Cinta, Linea, Marcador).</summary>
        public static Sprite Recurso(string nombre)
        {
            if (recursos.TryGetValue(nombre, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Expedicion/" + nombre);
            recursos[nombre] = s; return s;
        }
        /// <summary>Fotograf�a real de la especie (tomada en el juego) o null si no existe.</summary>
        public static Sprite FotoEspecie(string id) => string.IsNullOrEmpty(id) ? null : Recurso("Especies/" + id);

        /// <summary>Superficie de papel marfil con textura (repetida, no estirada).</summary>
        public static void Papel(Image im, float alfa = 1f)
        {
            if (im == null) return;
            var s = Recurso("Papel"); if (s == null) { Placa(im, CremaPapel, false); return; }
            im.sprite = s; im.type = Image.Type.Tiled; im.pixelsPerUnitMultiplier = 1f; im.color = new Color(1f, 1f, 1f, alfa);
        }
        /// <summary>Superficie de cuero (repetida) con costura opcional a 14 px del borde.</summary>
        public static void Cuero(Image im, bool costura = true)
        {
            if (im == null) return;
            var s = Recurso("Cuero"); if (s == null) { Placa(im, Tierra); return; }
            im.sprite = s; im.type = Image.Type.Tiled; im.pixelsPerUnitMultiplier = 1f; im.color = Color.white;
            if (!costura || im.transform.Find("Costura") != null || Recurso("Costura") == null) return;
            var rt = (RectTransform)im.transform;
            foreach (var lado in new[] { 0, 1, 2, 3 })
            {
                var go = new GameObject("Costura", typeof(RectTransform), typeof(Image));
                var r = (RectTransform)go.transform; r.SetParent(rt, false);
                bool h = lado < 2;
                r.anchorMin = h ? new Vector2(0f, lado == 0 ? 1f : 0f) : new Vector2(lado == 2 ? 0f : 1f, 0f);
                r.anchorMax = h ? new Vector2(1f, lado == 0 ? 1f : 0f) : new Vector2(lado == 2 ? 0f : 1f, 1f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = h ? new Vector2(-28f, 8f) : new Vector2(8f, -28f);
                r.anchoredPosition = h ? new Vector2(0f, lado == 0 ? -14f : 14f) : new Vector2(lado == 2 ? 14f : -14f, 0f);
                if (!h) r.localRotation = Quaternion.Euler(0, 0, 90f);
                if (!h) { r.sizeDelta = new Vector2(rt.rect.height - 28f, 8f); r.anchorMin = r.anchorMax = new Vector2(lado == 2 ? 0f : 1f, 0.5f); }
                var im2 = go.GetComponent<Image>(); im2.sprite = Recurso("Costura"); im2.type = Image.Type.Tiled; im2.raycastTarget = false; im2.color = new Color(1f, 1f, 1f, 0.75f);
            }
        }
        /// <summary>Sello de tinta con texto (girado). Devuelve la ra�z para animarlo.</summary>
        public static RectTransform SelloTexto(Transform padre, string texto, Color tinta, float tam, float giro)
        {
            var go = new GameObject("Sello_" + texto, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false); r.sizeDelta = new Vector2(tam, tam); r.localRotation = Quaternion.Euler(0, 0, giro);
            var im = go.GetComponent<Image>(); im.sprite = Recurso("Sello"); im.color = tinta; im.raycastTarget = false; im.preserveAspect = true;
            var gt = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var rtx = (RectTransform)gt.transform; rtx.SetParent(r, false); rtx.anchorMin = Vector2.zero; rtx.anchorMax = Vector2.one; rtx.offsetMin = rtx.offsetMax = Vector2.zero;
            var t = gt.GetComponent<Text>(); t.font = GestorFuente.Fuente(true); t.fontSize = Mathf.RoundToInt(tam * 0.13f); t.text = texto; t.color = tinta;
            t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.raycastTarget = false;
            return r;
        }
        /// <summary>L�nea de tinta trazada a mano (separador).</summary>
        public static Image LineaTinta(Transform padre, Vector2 pos, float ancho, Color c)
        {
            var go = new GameObject("Linea", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false); r.anchorMin = r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = new Vector2(ancho, 6f);
            var im = go.GetComponent<Image>(); im.sprite = Recurso("Linea"); im.color = c; im.raycastTarget = false;
            return im;
        }
        /// <summary>Fotograf�a en marco blanco con cinta, ligeramente girada. Sin foto: hueco en tinta tenue.</summary>
        public static RectTransform Fotografia(Transform padre, Sprite foto, Vector2 pos, Vector2 tam, float giro, bool cinta = true)
        {
            var go = new GameObject("Fotografia", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false); r.anchorMin = r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = tam; r.localRotation = Quaternion.Euler(0, 0, giro);
            var marco = go.GetComponent<Image>(); marco.sprite = Recurso("MarcoFoto"); marco.type = Image.Type.Sliced; marco.raycastTarget = false;
            var gf = new GameObject("Foto", typeof(RectTransform), typeof(Image));
            var rf = (RectTransform)gf.transform; rf.SetParent(r, false); rf.anchorMin = Vector2.zero; rf.anchorMax = Vector2.one; rf.offsetMin = new Vector2(19f, 19f); rf.offsetMax = new Vector2(-19f, -19f);
            var imf = gf.GetComponent<Image>(); imf.raycastTarget = false;
            if (foto != null) { imf.sprite = foto; imf.preserveAspect = false; imf.color = Color.white; }
            else imf.color = new Color(Tinta.r, Tinta.g, Tinta.b, 0.10f);
            if (cinta && Recurso("Cinta") != null)
            {
                var gc = new GameObject("Cinta", typeof(RectTransform), typeof(Image));
                var rc = (RectTransform)gc.transform; rc.SetParent(r, false); rc.anchorMin = rc.anchorMax = new Vector2(0.5f, 1f);
                rc.anchoredPosition = new Vector2(0f, -6f); rc.sizeDelta = new Vector2(tam.x * 0.42f, 22f); rc.localRotation = Quaternion.Euler(0, 0, -giro * 1.5f + 3f);
                var ic = gc.GetComponent<Image>(); ic.sprite = Recurso("Cinta"); ic.raycastTarget = false;
            }
            return r;
        }

        // ------------------------------------------------------------------ placa
        static Sprite relleno, borde;

        /// Sprite 9-slice blanco con esquinas redondeadas (se tiñe con Image.color).
        public static Sprite Relleno { get { if (relleno == null) relleno = Crear(false); return relleno; } }
        /// Solo el contorno de 1 px, mismas esquinas (para el filete).
        public static Sprite Borde { get { if (borde == null) borde = Crear(true); return borde; } }

        static Sprite Crear(bool soloBorde)
        {
            const int n = 32; const float radio = 6f;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = soloBorde ? "Placa_Borde" : "Placa_Relleno" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // distancia con signo al rectángulo redondeado (negativa dentro)
                    float cx = Mathf.Clamp(x + 0.5f, radio, n - radio), cy = Mathf.Clamp(y + 0.5f, radio, n - radio);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - radio;
                    float dentro = Mathf.Clamp01(0.5f - d);                       // borde exterior suavizado
                    float a = soloBorde ? dentro * Mathf.Clamp01(d + 1.5f) : dentro;   // anillo de ~1 px
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
        }

        // ------------------------------------------------------------------ veladura (sin caja)
        static Sprite velo;
        /// <summary>
        /// Fondo sin bordes: una mancha oscura que se desvanece en ~16 px (como el pincel de The Long Dark). El texto
        /// flota sobre el paisaje con contraste suficiente, sin el recorte de un rectángulo. 9-slice.
        /// </summary>
        public static Sprite Velo { get { if (velo == null) velo = CrearVelo(); return velo; } }

        static Sprite CrearVelo()
        {
            const int n = 64; const float radio = 26f, pluma = 18f;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Velo" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radio, n - radio), cy = Mathf.Clamp(y + 0.5f, radio, n - radio);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - radio;   // < 0 dentro
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(-d / pluma + 0.05f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(30, 30, 30, 30));
        }

        static Sprite degradado;
        /// <summary>Degradado vertical: opaco abajo, transparente arriba (suave, sin borde visible al estirarlo).</summary>
        public static Sprite Degradado
        {
            get
            {
                if (degradado != null) return degradado;
                const int h = 128;
                var t = new Texture2D(4, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Degradado" };
                var px = new Color32[4 * h];
                for (int y = 0; y < h; y++)
                {
                    float a = Mathf.SmoothStep(1f, 0f, y / (h - 1f));
                    for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
                t.SetPixels32(px); t.Apply(false, true);
                degradado = Sprite.Create(t, new Rect(0, 0, 4, h), new Vector2(0.5f, 0f), 100f);
                return degradado;
            }
        }

        /// Veladura: fondo difuminado (sin borde ni filete).
        public static void Veladura(Image im, float alfa = 0.6f)
        {
            if (im == null) return;
            im.sprite = Velo; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f;
            im.color = new Color(Tierra.r, Tierra.g, Tierra.b, alfa);
            var f = im.transform.Find("Placa_Filete"); if (f != null) f.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ anillo, disco e iconos (dibujados por código)
        static Sprite anillo, disco;
        /// Anillo de progreso (para Image Filled radial): 128 px, grosor ~10 px.
        public static Sprite Anillo { get { if (anillo == null) anillo = Dibujar("Anillo", 128, p => Mathf.Abs(Vector2.Distance(p, new Vector2(64, 64)) - 57f) - 5f); return anillo; } }
        /// Disco lleno de 128 px.
        public static Sprite Disco { get { if (disco == null) disco = Dibujar("Disco", 128, p => Vector2.Distance(p, new Vector2(64, 64)) - 62f); return disco; } }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> iconos = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>
        /// Iconos de trazo propio (64 px, blancos para teñir), uno por tipo de tarea, con relación directa con el mundo:
        /// «Lugar» = la gema del hito; «Residuo» = bolsa; «Acopio» = contenedor; «Observar» = ojo; «Parada» = montañas;
        /// «Flecha» = chevron hacia la derecha (destino fuera de la vista).
        /// </summary>
        public static Sprite Icono(string nombre)
        {
            if (iconos.TryGetValue(nombre, out var s)) return s;
            System.Func<Vector2, float> f;
            switch (nombre)
            {
                case "Lugar":   // rombo: la gema que corona cada hito
                    f = p => Poligono(p, new Vector2(32, 58), new Vector2(54, 32), new Vector2(32, 6), new Vector2(10, 32)); break;
                case "Residuo": // bolsa de basura atada: saco ancho, cuello y las dos puntas del nudo hacia fuera
                    f = p => Mathf.Min(Elipse(p, new Vector2(32, 22), 21f, 17f),
                                Mathf.Min(Poligono(p, new Vector2(26, 36), new Vector2(38, 36), new Vector2(35, 45), new Vector2(29, 45)),
                                Mathf.Min(Poligono(p, new Vector2(16, 56), new Vector2(26, 42), new Vector2(31, 47)),
                                          Poligono(p, new Vector2(48, 56), new Vector2(38, 42), new Vector2(33, 47))))); break;
                case "Acopio":  // contenedor con tapa y dos ranuras
                    f = p => Mathf.Max(Mathf.Min(Poligono(p, new Vector2(16, 8), new Vector2(48, 8), new Vector2(50, 42), new Vector2(14, 42)),
                                                 Poligono(p, new Vector2(10, 46), new Vector2(54, 46), new Vector2(54, 53), new Vector2(10, 53))),
                                       -Mathf.Min(Caja(p, 25, 15, 28, 36), Caja(p, 36, 15, 39, 36))); break;
                case "Observar": // ojo: lente (intersección de dos círculos) en trazo + pupila
                    f = p =>
                    {
                        float lente = Mathf.Max(Vector2.Distance(p, new Vector2(32, 14)) - 30f, Vector2.Distance(p, new Vector2(32, 50)) - 30f);
                        return Mathf.Min(Mathf.Abs(lente) - 2.5f, Vector2.Distance(p, new Vector2(32, 32)) - 8f);
                    }; break;
                case "Parada":  // dos cumbres
                    f = p => Mathf.Min(Poligono(p, new Vector2(4, 12), new Vector2(40, 12), new Vector2(24, 52)),
                                       Poligono(p, new Vector2(28, 12), new Vector2(60, 12), new Vector2(45, 40))); break;
                case "Nevado":  // el apu: una cumbre ancha (cuerpo de roca; la nieve va aparte para graduarla)
                    f = p => Poligono(p, new Vector2(3, 6), new Vector2(61, 6), new Vector2(32, 58)); break;
                case "Nieve":   // casquete del nevado: la cumbre por encima de una línea de nieve en «∧»
                    f = p => Mathf.Max(Poligono(p, new Vector2(3, 6), new Vector2(61, 6), new Vector2(32, 58)),
                                       (34f - 0.45f * Mathf.Abs(p.x - 32f)) - p.y); break;
                case "Flecha":  // chevron «›»
                    f = p => Mathf.Min(Segmento(p, new Vector2(22, 10), new Vector2(44, 32)), Segmento(p, new Vector2(44, 32), new Vector2(22, 54))) - 4.5f; break;
                default:        // punto
                    f = p => Vector2.Distance(p, new Vector2(32, 32)) - 12f; break;
            }
            s = Dibujar("Icono_" + nombre, 64, f);
            iconos[nombre] = s;
            return s;
        }

        /// Rasteriza una función de distancia con signo (px, negativa dentro) con borde suavizado de 1 px.
        static Sprite Dibujar(string nombre, int n, System.Func<Vector2, float> distancia)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = nombre };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float a = Mathf.Clamp01(0.5f - distancia(new Vector2(x + 0.5f, y + 0.5f)));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        /// Distancia con signo a un polígono convexo: máximo de las distancias a sus lados (cada normal se orienta hacia
        /// fuera del centro, así el orden de los vértices no importa).
        static float Poligono(Vector2 p, params Vector2[] v)
        {
            var c = Vector2.zero; foreach (var q in v) c += q; c /= v.Length;
            float d = float.MinValue;
            for (int i = 0; i < v.Length; i++)
            {
                Vector2 a = v[i], b = v[(i + 1) % v.Length];
                var nrm = new Vector2(b.y - a.y, a.x - b.x).normalized;
                if (Vector2.Dot(c - a, nrm) > 0f) nrm = -nrm;
                d = Mathf.Max(d, Vector2.Dot(p - a, nrm));
            }
            return d;
        }

        static float Elipse(Vector2 p, Vector2 c, float rx, float ry)
        {
            var q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
            return (q.magnitude - 1f) * Mathf.Min(rx, ry);
        }

        static float Caja(Vector2 p, float x0, float y0, float x1, float y1) =>
            Mathf.Max(Mathf.Max(x0 - p.x, p.x - x1), Mathf.Max(y0 - p.y, p.y - y1));

        static float Segmento(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float h = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * h);
        }

        /// Convierte una Image en placa: esquinas suaves, color dado y un filete fino como último hijo. Una sola vez.
        public static void Placa(Image im, Color fondo, bool filete = true)
        {
            if (im == null) return;
            im.sprite = Relleno; im.type = Image.Type.Sliced; im.color = fondo; im.pixelsPerUnitMultiplier = 1f;
            if (!filete || im.transform.Find("Placa_Filete") != null) return;
            var go = new GameObject("Placa_Filete", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(im.transform, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var b = go.GetComponent<Image>(); b.sprite = Borde; b.type = Image.Type.Sliced; b.color = Filete; b.raycastTarget = false;
        }
    }
}

