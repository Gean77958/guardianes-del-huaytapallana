using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Guardianes.UI
{
    /// <summary>
    /// Segunda pasada de UI: piezas editoriales compartidas por el cuaderno, las fichas de especie, los diálogos y los
    /// reconocimientos. Complementa a EstiloExpedicion (paleta, papel, cuero) sin sustituirlo.
    ///   · Tipografía TextMeshPro creada en tiempo de ejecución desde fuentes OFL del proyecto: Lora (texto editorial),
    ///     Cinzel (rótulos grabados) e Inter (HUD y ayudas de tecla). Inter hace de respaldo para glifos que Lora no tiene.
    ///   · Sprites de Resources/Expedicion/{Libro, Ilus, Ico}: tapa de cuero y páginas (9-slice), pestañas, rótulo de papel
    ///     rasgado, ficha de campo, ilustraciones a tinta e iconos.
    ///   · Fotografías recortadas con máscara (RectMask2D) dentro de un marco con cinta; nunca se dibuja un marco vacío.
    /// </summary>
    public static class EstiloLibro
    {
        public enum F { Texto, Cursiva, Semi, Negrita, Grabado, Sans, SansNegrita }

        static readonly Dictionary<F, TMP_FontAsset> fuentes = new Dictionary<F, TMP_FontAsset>();
        static readonly string[] Archivo = { "Lora-Regular", "Lora-Italic", "Lora-SemiBold", "Lora-Bold", "Cinzel-SemiBold", "Inter-Regular", "Inter-Bold" };

        public static TMP_FontAsset Fuente(F f)
        {
            if (fuentes.TryGetValue(f, out var fa) && fa != null) return fa;
            var font = Resources.Load<Font>("Fuentes/" + Archivo[(int)f]);
            if (font == null) return TMP_Settings.defaultFontAsset;
            fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = Archivo[(int)f] + " (runtime)";
            fuentes[f] = fa;
            if (f != F.Sans)
            {
                var respaldo = Fuente(F.Sans);
                if (respaldo != null && respaldo != fa) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { respaldo };
            }
            return fa;
        }

        // ---------------------------------------------------------------- colores editoriales
        public static readonly Color Tinta = new Color(0.17f, 0.13f, 0.09f);
        public static Color TintaA(float a) { var c = Tinta; c.a = a; return c; }
        public static readonly Color Sepia = new Color(0.45f, 0.32f, 0.18f);
        public static readonly Color OcreTinta = new Color(0.62f, 0.42f, 0.14f);
        public static readonly Color MusgoTinta = new Color(0.30f, 0.40f, 0.20f);
        public static readonly Color Mineral = new Color(0.55f, 0.55f, 0.53f);

        public static Sprite S(string ruta) => EstiloExpedicion.Recurso(ruta);

        // ---------------------------------------------------------------- piezas
        public static RectTransform Rect(Transform padre, string n, Vector2 ancla, Vector2 pos, Vector2 tam, Vector2? pivote = null)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = ancla; r.pivot = pivote ?? ancla; r.anchoredPosition = pos; r.sizeDelta = tam; return r;
        }

        /// Texto TMP anclado arriba a la izquierda del padre; (x, y) desde esa esquina.
        public static TextMeshProUGUI T(Transform padre, string s, F f, float tam, Color c, float x, float y, float ancho,
            TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(ancho, tam * 1.35f);
            var t = go.GetComponent<TextMeshProUGUI>(); t.font = Fuente(f); t.fontSize = tam; t.color = c; t.text = s;
            t.alignment = al; t.enableWordWrapping = true; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
            t.richText = true; t.lineSpacing = -4f;
            return t;
        }

        /// Alto que ocupará un texto ya creado (para apilar bloques).
        public static float Alto(TextMeshProUGUI t) { t.ForceMeshUpdate(); return t.GetPreferredValues(t.text, t.rectTransform.sizeDelta.x, 0f).y; }

        public static Image Img(Transform padre, Sprite sp, Vector2 pos, Vector2 tam, Color c, Image.Type tipo = Image.Type.Simple, Vector2? ancla = null, Vector2? pivote = null, bool aspecto = false)
        {
            var go = new GameObject(sp != null ? sp.name : "Imagen", typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = ancla ?? new Vector2(0f, 1f); r.pivot = pivote ?? new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.sprite = sp; im.color = c; im.type = tipo; im.raycastTarget = false; im.preserveAspect = aspecto;
            return im;
        }

        /// Fotografía de campo: marco de papel, la imagen recortada para llenar el hueco (máscara) y, si se pide, cinta.
        /// Sin sprite no se crea nada (devuelve null): las especies sin foto auténtica no muestran un marco vacío.
        public static RectTransform Foto(Transform padre, Sprite foto, Vector2 pos, Vector2 tam, float giro, bool cinta, Vector2? ancla = null)
        {
            if (foto == null) return null;
            var r = Rect(padre, "Foto_" + foto.name, ancla ?? new Vector2(0f, 1f), pos, tam, new Vector2(0.5f, 0.5f));
            r.localRotation = Quaternion.Euler(0f, 0f, giro);
            float pad = Mathf.Clamp(tam.x * 0.13f, 10f, 34f);
            var sombra = Img(r, S("Libro/Ficha"), new Vector2(0f, -4f), tam + new Vector2(pad, pad), new Color(1f, 1f, 1f, 1f), Image.Type.Sliced, new Vector2(0.5f, 0.5f));
            sombra.pixelsPerUnitMultiplier = Mathf.Lerp(8f, 3.2f, Mathf.InverseLerp(60f, 240f, tam.x));
            float borde = Mathf.Clamp(tam.x * 0.045f, 7f, 14f);
            var hueco = Rect(r, "Hueco", new Vector2(0.5f, 0.5f), new Vector2(0f, borde * 0.35f), tam - new Vector2(borde * 2f, borde * 2.6f));
            hueco.gameObject.AddComponent<RectMask2D>();
            var im = Img(hueco, foto, Vector2.zero, Vector2.one, Color.white, Image.Type.Simple, new Vector2(0.5f, 0.5f));
            float ar = foto.rect.width / foto.rect.height, ah = hueco.sizeDelta.x / hueco.sizeDelta.y;
            im.rectTransform.sizeDelta = ar > ah ? new Vector2(hueco.sizeDelta.y * ar, hueco.sizeDelta.y) : new Vector2(hueco.sizeDelta.x, hueco.sizeDelta.x / ar);
            Img(hueco, null, Vector2.zero, hueco.sizeDelta, new Color(0.35f, 0.25f, 0.12f, 0.08f), Image.Type.Simple, new Vector2(0.5f, 0.5f));   // tono de copia
            if (cinta)
            {
                var c = Img(r, S("Cinta"), new Vector2(0f, tam.y * 0.5f - 2f), new Vector2(Mathf.Min(120f, tam.x * 0.42f), 34f), new Color(0.93f, 0.88f, 0.74f, 0.88f), Image.Type.Simple, new Vector2(0.5f, 0.5f));
                c.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -4f + giro);
            }
            return r;
        }

        /// Emblema a tinta para una especie sin fotografía auténtica: círculo y el icono de su grupo. No simula una foto.
        public static RectTransform Emblema(Transform padre, string icono, Vector2 pos, float tam, Color tinta, Vector2? ancla = null)
        {
            var r = Rect(padre, "Emblema_" + icono, ancla ?? new Vector2(0f, 1f), pos, new Vector2(tam, tam), new Vector2(0.5f, 0.5f));
            var c = tinta; c.a *= 0.75f;
            Img(r, S("Ico/SelloAnillo"), Vector2.zero, new Vector2(tam, tam), c, Image.Type.Simple, new Vector2(0.5f, 0.5f));
            Img(r, S("Ico/" + icono), Vector2.zero, new Vector2(tam * 0.42f, tam * 0.42f), tinta, Image.Type.Simple, new Vector2(0.5f, 0.5f), null, true);
            return r;
        }

        /// Sello de registro: anillo doble con tinta irregular y el texto grabado.
        public static RectTransform Sello(Transform padre, string texto, Color tinta, float tam, float giro, Vector2 pos, Vector2? ancla = null)
        {
            var r = Rect(padre, "Sello_" + texto, ancla ?? new Vector2(0f, 1f), pos, new Vector2(tam, tam), new Vector2(0.5f, 0.5f));
            r.localRotation = Quaternion.Euler(0f, 0f, giro);
            Img(r, S("Ico/SelloAnillo"), Vector2.zero, new Vector2(tam, tam), tinta, Image.Type.Simple, new Vector2(0.5f, 0.5f));
            var t = T(r, texto, F.Grabado, tam * 0.118f, tinta, 0f, 0f, tam * 0.78f, TextAlignmentOptions.Center);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.anchoredPosition = Vector2.zero; t.characterSpacing = 1.5f; t.enableWordWrapping = false;
            t.enableAutoSizing = true; t.fontSizeMax = tam * 0.118f; t.fontSizeMin = tam * 0.07f;
            var hoja = Img(r, S("Ico/Hoja"), new Vector2(0f, tam * 0.24f), new Vector2(tam * 0.16f, tam * 0.16f), tinta, Image.Type.Simple, new Vector2(0.5f, 0.5f), null, true);
            return r;
        }

        /// Rótulo de papel rasgado con un título (encabezados de página).
        public static RectTransform Rotulo(Transform padre, string texto, Vector2 pos, float tamTexto, F f = F.Semi)
        {
            var t0 = T(padre, texto, f, tamTexto, Tinta, 0f, 0f, 2000f); t0.enableWordWrapping = false;
            float ancho = t0.preferredWidth + tamTexto * 1.6f; Object.Destroy(t0.gameObject);
            var r = Rect(padre, "Rotulo_" + texto, new Vector2(0f, 1f), pos, new Vector2(ancho, tamTexto * 1.9f), new Vector2(0f, 1f));
            var im = Img(r, S("Libro/Rotulo"), Vector2.zero, r.sizeDelta, Color.white, Image.Type.Sliced, new Vector2(0.5f, 0.5f));
            im.pixelsPerUnitMultiplier = 1.4f;
            var t = T(r, texto, f, tamTexto, Tinta, tamTexto * 0.8f, -tamTexto * 0.28f, ancho);
            t.enableWordWrapping = false;
            return r;
        }

        /// Línea de puntos (sendero) entre dos puntos.
        public static void Sendero(Transform padre, Vector2 a, Vector2 b, Color c, float paso = 14f)
        {
            float d = Vector2.Distance(a, b); int n = Mathf.Max(1, Mathf.FloorToInt(d / paso));
            for (int i = 1; i < n; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)n) + new Vector2(0f, Mathf.Sin(i * 0.9f) * 3f);
                Img(padre, EstiloExpedicion.Disco, p, new Vector2(4.5f, 4.5f), c);
            }
        }

        /// Icono de grupo para cada especie de la guía (por identificador); nunca se usa como fotografía.
        public static string IconoEspecie(string id)
        {
            switch (id)
            {
                case "condor": return "Pluma";
                case "quenual": case "ichu": return "Hoja";
                default: return "Huella";
            }
        }
    }
}
