using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;
using static Guardianes.UI.EstiloLibro;

namespace Guardianes.UI
{
    /// <summary>
    /// Identidad del diario de campo para las notificaciones y el HUD normal. Solo presentación: no cambia datos, tiempos
    /// de la cola de avisos, prioridades ni puntuación.
    ///   · Ficha «Nueva especie registrada» (GuiaEspecies): registro de campo en papel rasgado, con la fotografía de la
    ///     especie tomada en el juego como protagonista (o un emblema a tinta si no hay foto auténtica), nombre común,
    ///     nombre científico, descripción y fuente diferenciados, y un sello que se estampa al aparecer.
    ///   · Sector completado (SectoresZona.OnSectorCompleto): placa de carbón con laureles, sello y la recompensa real
    ///     medida (cambio del Puntaje de conservación en ese instante y los 25 puntos de rango que suma el sistema).
    ///     Aparece 4,5 s y se retira.
    ///   · HUD normal: objetivo actual en una línea (la checklist completa queda para F1 / RT, la coloca GestorHUD como
    ///     «objetivoActual»), puntaje con emblema en tono neutro y avisos compactos sobre carbón.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public class IdentidadExpedicion : MonoBehaviour
    {
        public static IdentidadExpedicion Instancia { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            if (!GestorHUD.EscenaGestionada(SceneManager.GetActiveScene().name)) return;
            if (FindFirstObjectByType<IdentidadExpedicion>() != null) return;
            new GameObject("IdentidadExpedicion (runtime)").AddComponent<IdentidadExpedicion>();
        }

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        static readonly Color Crema = new Color(0.95f, 0.90f, 0.79f);
        Font lora, loraSemi, loraIt, loraBold, cinzel;

        Canvas lienzo;
        RectTransform objetivo; Text tObjetivo; string objetivoActual = ""; CanvasGroup gObjetivo;
        RectTransform banda; CanvasGroup gBanda; TextMeshProUGUI tBandaNombre, tBandaPremio; RectTransform selloBanda, laurelI, laurelD; float finBanda = -1f, iniBanda;
        float valorPrevio = float.NaN; SectoresZona sectoresSuscritos;

        void Start()
        {
            lora = Resources.Load<Font>("Fuentes/Lora-Regular"); loraSemi = Resources.Load<Font>("Fuentes/Lora-SemiBold");
            loraIt = Resources.Load<Font>("Fuentes/Lora-Italic"); loraBold = Resources.Load<Font>("Fuentes/Lora-Bold"); cinzel = Resources.Load<Font>("Fuentes/Cinzel-SemiBold");
            ConstruirLienzo();
        }

        void ConstruirLienzo()
        {
            var go = new GameObject("UI_Identidad", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            lienzo = go.GetComponent<Canvas>(); lienzo.renderMode = RenderMode.ScreenSpaceOverlay; lienzo.sortingOrder = 26;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            // objetivo contextual (lo distribuye GestorHUD en la columna izquierda)
            objetivo = R(go.transform, "ObjetivoActual", new Vector2(0f, 1f), new Vector2(32f, -200f), new Vector2(520f, 62f));
            var imO = objetivo.gameObject.AddComponent<Image>(); imO.sprite = S("Libro/PanelCarbon"); imO.type = Image.Type.Sliced; imO.pixelsPerUnitMultiplier = 2.2f; imO.color = new Color(1f, 1f, 1f, 0.82f); imO.raycastTarget = false;
            var ic = new GameObject("Icono", typeof(RectTransform), typeof(Image)); var ri = (RectTransform)ic.transform; ri.SetParent(objetivo, false);
            ri.anchorMin = ri.anchorMax = ri.pivot = new Vector2(0f, 0.5f); ri.anchoredPosition = new Vector2(18f, 0f); ri.sizeDelta = new Vector2(22f, 22f);
            var ii = ic.GetComponent<Image>(); ii.sprite = EstiloExpedicion.Icono("Lugar"); ii.color = EstiloExpedicion.Ocre; ii.raycastTarget = false;
            Txt(objetivo, "OBJETIVO", 14, true, new Color(EstiloExpedicion.Ocre.r, EstiloExpedicion.Ocre.g, EstiloExpedicion.Ocre.b, 0.9f), new Vector2(52f, -9f), new Vector2(460f, 18f));
            tObjetivo = Txt(objetivo, "", 22, false, Crema, new Vector2(52f, -27f), new Vector2(460f, 28f));
            tObjetivo.horizontalOverflow = HorizontalWrapMode.Overflow;
            gObjetivo = objetivo.gameObject.AddComponent<CanvasGroup>(); gObjetivo.alpha = 0f; gObjetivo.blocksRaycasts = false;

            // reconocimiento de sector: placa de carbón con laureles y sello (arriba, bajo el rumbo; se retira solo)
            banda = R(go.transform, "Reconocimiento_Sector", new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(760f, 190f));
            var imB = banda.gameObject.AddComponent<Image>(); imB.sprite = S("Libro/PanelCarbon"); imB.type = Image.Type.Sliced; imB.pixelsPerUnitMultiplier = 1.2f; imB.color = new Color(1f, 1f, 1f, 0.95f); imB.raycastTarget = false;
            gBanda = banda.gameObject.AddComponent<CanvasGroup>(); gBanda.alpha = 0f; gBanda.blocksRaycasts = false;
            var oro = new Color(0.86f, 0.70f, 0.42f);
            var cab = T(banda, "SECTOR COMPLETADO", F.Grabado, 18, oro, 0f, -26f, 760f, TextAlignmentOptions.Top); cab.characterSpacing = 6f;
            tBandaNombre = T(banda, "", F.Semi, 44, Crema, 0f, -54f, 760f, TextAlignmentOptions.Top);
            Img(banda, EstiloExpedicion.Relleno, new Vector2(380f, -122f), new Vector2(260f, 2f), new Color(oro.r, oro.g, oro.b, 0.6f), Image.Type.Simple);
            tBandaPremio = T(banda, "", F.Sans, 19, new Color(Crema.r, Crema.g, Crema.b, 0.92f), 0f, -138f, 760f, TextAlignmentOptions.Top);
            laurelI = Img(banda, S("Ico/Laurel"), new Vector2(170f, -88f), new Vector2(64f, 104f), new Color(oro.r, oro.g, oro.b, 0.85f), Image.Type.Simple, null, null, true).rectTransform;
            laurelD = Img(banda, S("Ico/Laurel"), new Vector2(590f, -88f), new Vector2(64f, 104f), new Color(oro.r, oro.g, oro.b, 0.85f), Image.Type.Simple, null, null, true).rectTransform;
            laurelI.localScale = new Vector3(-1f, 1f, 1f);
            selloBanda = R(banda, "Sello", new Vector2(0f, 0.5f), new Vector2(70f, 0f), new Vector2(118f, 118f));
            Img(selloBanda, S("Ico/SelloAnillo"), Vector2.zero, new Vector2(118f, 118f), new Color(0.55f, 0.68f, 0.36f), Image.Type.Simple, new Vector2(0.5f, 0.5f));
            Img(selloBanda, S("Ico/Check"), Vector2.zero, new Vector2(52f, 52f), new Color(0.55f, 0.68f, 0.36f), Image.Type.Simple, new Vector2(0.5f, 0.5f), null, true);
            selloBanda.localRotation = Quaternion.Euler(0f, 0f, -10f);
            banda.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ bucle
        void LateUpdate()
        {
            RetocarFichaEspecie();
            RetocarHUD();
            SeguirSectores();
            ActualizarObjetivo();
            AnimarBanda();
            AnimarFicha();
        }

        // ---------- ficha de especie ----------
        RectTransform ficha; Text fNombre; RectTransform fFoto, fEmblema, fSello; CanvasGroup gFicha; string fichaNombre = ""; float fichaAlfaPrev, tSelloFicha = 1f;
        Text fCab, fCient, fDato, fFuente, fRec; float proximaFicha;
        const float FichaAncho = 660f, FichaAlto = 330f;

        void RetocarFichaEspecie()
        {
            if (ficha != null || Time.unscaledTime < proximaFicha) return;
            proximaFicha = Time.unscaledTime + 0.5f;
            var cv = GameObject.Find("UI_GuiaEspecies"); if (cv == null) return;
            RectTransform tarjeta = null; int vistos = 0;
            foreach (var t in cv.GetComponentsInChildren<RectTransform>(true))
                if (t.name == "Panel" && t.parent != null && (t.parent == cv.transform || t.parent.name.StartsWith("GH_")) && vistos++ == 1) { tarjeta = t; break; }
            if (tarjeta == null) return;
            var textos = new List<Text>(); foreach (Transform h in tarjeta) { var tx = h.GetComponent<Text>(); if (tx != null) textos.Add(tx); }
            if (textos.Count < 5) return;
            ficha = tarjeta; gFicha = tarjeta.GetComponent<CanvasGroup>();
            // tamaño propio (GestorHUD solo la ancla arriba a la derecha bajo el progreso; la esquina se conserva)
            tarjeta.sizeDelta = new Vector2(FichaAncho, FichaAlto);
            var im = tarjeta.GetComponent<Image>(); im.sprite = S("Libro/Ficha"); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 2.4f; im.color = Color.white;
            foreach (var s in tarjeta.GetComponents<Shadow>()) s.enabled = false;
            foreach (Transform h in tarjeta) if (h.name == "Panel") h.gameObject.SetActive(false);   // franja verde original
            fCab = textos[0]; fNombre = textos[1]; fCient = textos[2]; fDato = textos[3]; fFuente = textos[4];
            foreach (var t in textos) foreach (var s in t.GetComponents<Shadow>()) s.enabled = false;
            // rótulo de papel detrás de la cabecera
            var rot = Img(tarjeta, S("Libro/Rotulo"), new Vector2(286f, -40f), new Vector2(330f, 42f), new Color(0.86f, 0.74f, 0.52f), Image.Type.Sliced, null, new Vector2(0f, 0.5f));
            rot.pixelsPerUnitMultiplier = 1.8f; rot.rectTransform.SetSiblingIndex(0); rot.rectTransform.SetSiblingIndex(1);
            Estilo(fCab, cinzel, 14, Tinta, new Vector2(302f, -30f), new Vector2(320f, 22f)); fCab.fontStyle = FontStyle.Normal; fCab.text = fCab.text.ToUpperInvariant();
            Estilo(fNombre, loraBold, 34, Tinta, new Vector2(290f, -70f), new Vector2(330f, 44f));
            Estilo(fCient, loraIt, 19, TintaA(0.7f), new Vector2(290f, -114f), new Vector2(330f, 26f)); fCient.fontStyle = FontStyle.Normal;
            Estilo(fDato, lora, 17, TintaA(0.9f), new Vector2(290f, -152f), new Vector2(338f, 110f)); fDato.lineSpacing = 1.0f; fDato.verticalOverflow = VerticalWrapMode.Truncate; fDato.fontStyle = FontStyle.Normal;
            Estilo(fFuente, loraIt, 14, TintaA(0.58f), new Vector2(290f, -270f), new Vector2(338f, 36f)); fFuente.fontStyle = FontStyle.Normal; fFuente.alignment = TextAnchor.UpperLeft;
            var linea = Img(tarjeta, EstiloExpedicion.Relleno, new Vector2(290f, -146f), new Vector2(110f, 2f), new Color(Sepia.r, Sepia.g, Sepia.b, 0.7f), Image.Type.Simple, null, new Vector2(0f, 0.5f));
            fRec = Txt(tarjeta, "Anotada en el cuaderno  ·  J", 14, false, TintaA(0.55f), new Vector2(40f, -286f), new Vector2(230f, 20f));
            fSello = Sello(tarjeta, "REGISTRADA", new Color(MusgoTinta.r, MusgoTinta.g, MusgoTinta.b, 0.9f), 100f, -14f, new Vector2(FichaAncho - 74f, -112f));
        }

        void Estilo(Text t, Font f, int tam, Color c, Vector2 pos, Vector2 caja)
        {
            if (f != null) t.font = f;
            t.fontSize = tam; t.color = c; t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = pos; r.sizeDelta = caja;
        }

        void AnimarFicha()
        {
            if (ficha == null || gFicha == null) return;
            if (ficha.sizeDelta.x != FichaAncho) ficha.sizeDelta = new Vector2(FichaAncho, FichaAlto);
            if (fNombre != null && fNombre.text != fichaNombre)
            {
                fichaNombre = fNombre.text;
                if (fFoto != null) Destroy(fFoto.gameObject);
                if (fEmblema != null) Destroy(fEmblema.gameObject);
                string id = IdPorNombre(fichaNombre);
                var foto = EstiloExpedicion.FotoEspecie(id);
                // la fotografía de campo es la protagonista; sin foto auténtica, un emblema a tinta (nunca un marco vacío)
                if (foto != null) { fFoto = Foto(ficha, foto, new Vector2(150f, -146f), new Vector2(236f, 204f), -3f, true); fFoto.SetSiblingIndex(1); }
                else fEmblema = Emblema(ficha, IconoEspecie(id ?? ""), new Vector2(150f, -140f), 150f, Sepia);
                // el nombre en mayúsculas de la tarjeta original pasa a nombre propio (mismo texto)
                fNombre.text = Capitalizar(fichaNombre); fichaNombre = fNombre.text;
                if (fCab != null) fCab.text = fCab.text.ToUpperInvariant();
            }
            if (gFicha.alpha > 0.05f && fichaAlfaPrev <= 0.05f) tSelloFicha = 0f;
            fichaAlfaPrev = gFicha.alpha;
            tSelloFicha = Mathf.Min(1f, tSelloFicha + Time.unscaledDeltaTime / 0.7f);
            float e = tSelloFicha < 0.4f ? 0f : (tSelloFicha - 0.4f) / 0.6f;
            if (fSello != null)
            {
                fSello.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, 1f - Mathf.Pow(1f - e, 3f));
                foreach (var g in fSello.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a = 0.9f * e; g.color = c; }
            }
        }

        static string Capitalizar(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var ti = System.Globalization.CultureInfo.GetCultureInfo("es-PE").TextInfo;
            var p = s.ToLowerInvariant();
            return char.ToUpper(p[0], System.Globalization.CultureInfo.GetCultureInfo("es-PE")) + p.Substring(1);
        }

        static string IdPorNombre(string nombre)
        {
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            if (!(typeof(GuiaEspecies).GetField("especies", bf)?.GetValue(null) is System.Collections.IEnumerable lista)) return null;
            foreach (var o in lista)
            {
                var t = o.GetType();
                if ((t.GetField("nombre")?.GetValue(o) as string ?? "").ToUpperInvariant() == (nombre ?? "").ToUpperInvariant()) return t.GetField("id")?.GetValue(o) as string;
            }
            return null;
        }

        // ---------- HUD normal: puntaje con emblema y avisos compactos ----------
        bool saludHecha, avisoHecho; float proximoHUD;
        void RetocarHUD()
        {
            if ((saludHecha && avisoHecho) || Time.unscaledTime < proximoHUD) return;
            proximoHUD = Time.unscaledTime + 0.5f;
            if (!saludHecha)
            {
                var salud = Buscar("Canvas_Mecanicas", "Salud");
                if (salud != null && salud.parent != null && salud.parent.name.StartsWith("GH_"))
                {
                    var im = salud.GetComponent<Image>();
                    if (im != null) { im.sprite = S("Libro/PanelCarbon"); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 2.2f; im.color = new Color(1f, 1f, 1f, 0.82f); }
                    // emblema con hoja a la izquierda; los textos y la barra se desplazan para dejarle sitio
                    var rs = (RectTransform)salud;
                    foreach (RectTransform h in rs)
                    {
                        // el icono propio del panel (cuadrado) lo sustituye el emblema; textos y barra se desplazan
                        var ih = h.GetComponent<Image>();
                        if (ih != null && Mathf.Abs(h.sizeDelta.x - h.sizeDelta.y) < 2f && h.sizeDelta.x > 14f) { ih.enabled = false; continue; }
                        h.anchoredPosition += new Vector2(58f, 0f);
                    }
                    rs.sizeDelta += new Vector2(58f, 0f);
                    var em = Img(rs, S("Ico/SelloAnillo"), new Vector2(36f, 0f), new Vector2(50f, 50f), new Color(EstiloExpedicion.Ocre.r, EstiloExpedicion.Ocre.g, EstiloExpedicion.Ocre.b, 0.9f), Image.Type.Simple, new Vector2(0f, 0.5f));
                    Img(em.rectTransform, S("Ico/Hoja"), Vector2.zero, new Vector2(22f, 22f), EstiloExpedicion.Ocre, Image.Type.Simple, new Vector2(0.5f, 0.5f), null, true);
                    saludHecha = true;
                }
            }
            if (!avisoHecho && HUDAndino.Activo) avisoHecho = true;   // en la Puna el aviso lo viste HUDAndino
            if (!avisoHecho)
            {
                var aviso = Buscar("Canvas_Recorrido", "Aviso");
                if (aviso != null)
                {
                    var im = aviso.GetComponent<Image>();
                    if (im != null) { im.sprite = S("Libro/PanelCarbon"); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 2.2f; im.color = new Color(1f, 1f, 1f, 0.9f); }
                    avisoHecho = true;
                }
            }
        }

        static RectTransform Buscar(string lienzo, string nombre)
        {
            var cv = GameObject.Find(lienzo); if (cv == null) return null;
            foreach (Transform h in cv.transform)
            {
                if (h.name == nombre) return (RectTransform)h;
                if (h.name.StartsWith("GH_")) { var t = h.Find(nombre); if (t != null) return (RectTransform)t; }
            }
            return null;
        }

        // ---------- reconocimiento de sector ----------
        void SeguirSectores()
        {
            var z = SectoresZona.Instancia;
            if (z != null && z != sectoresSuscritos) { if (sectoresSuscritos != null) sectoresSuscritos.OnSectorCompleto -= AlCompletar; z.OnSectorCompleto += AlCompletar; sectoresSuscritos = z; }
            var ind = IndiceSalud.Instancia; if (ind != null) valorPrevio = ind.Valor;
        }

        void AlCompletar(Sector s)
        {
            var ind = IndiceSalud.Instancia;
            float delta = ind != null && !float.IsNaN(valorPrevio) ? ind.Valor - valorPrevio : float.NaN;
            MostrarSector(s != null ? s.nombre : "", delta);
        }

        /// <summary>Muestra el reconocimiento. delta: cambio real del Puntaje de conservación (NaN si no se conoce).</summary>
        public void MostrarSector(string nombre, float delta)
        {
            if (banda == null) return;
            tBandaNombre.text = nombre;
            string premio = float.IsNaN(delta) ? "" : "Puntaje de conservación  " + (delta >= 0 ? "+" : "") + (Mathf.Round(delta * 10f) / 10f).ToString("0.#") + "      ";
            tBandaPremio.text = premio + "+25 puntos de rango";
            banda.gameObject.SetActive(true); iniBanda = Time.unscaledTime; finBanda = Time.unscaledTime + 4.5f;
        }

        void AnimarBanda()
        {
            if (banda == null || !banda.gameObject.activeSelf) return;
            float t = Time.unscaledTime;
            bool dialogo = GestorHUD.Instancia != null && GestorHUD.Instancia.ModoDialogo;
            float meta = t < finBanda && !dialogo ? 1f : 0f;
            gBanda.alpha = Mathf.MoveTowards(gBanda.alpha, meta, Time.unscaledDeltaTime / 0.3f);
            banda.anchoredPosition = new Vector2(0f, -196f + 16f * (1f - gBanda.alpha));
            float e = Mathf.Clamp01((t - iniBanda - 0.25f) / 0.3f);
            selloBanda.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, 1f - Mathf.Pow(1f - e, 3f));
            foreach (var g in selloBanda.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a = 0.95f * e; g.color = c; }
            float l = Mathf.Clamp01((t - iniBanda - 0.1f) / 0.4f), el = 1f - Mathf.Pow(1f - l, 3f);
            laurelI.anchoredPosition = new Vector2(Mathf.Lerp(300f, 250f, el), -96f); laurelD.anchoredPosition = new Vector2(Mathf.Lerp(460f, 510f, el), -96f);
            if (meta == 0f && gBanda.alpha <= 0f) banda.gameObject.SetActive(false);
        }

        // ---------- objetivo contextual ----------
        float proximoObjetivo;
        void ActualizarObjetivo()
        {
            if (objetivo == null || Time.unscaledTime < proximoObjetivo) return;
            proximoObjetivo = Time.unscaledTime + 0.25f;
            string actual = "";
            var cv = GameObject.Find("Canvas_Objetivos");
            if (cv != null)
                foreach (var t in cv.GetComponentsInChildren<Text>(true))
                {
                    // ObjetivosZona pinta en blanco pleno solo el objetivo actual (hecho: 45 %, pendiente: 80 %)
                    if (t.text.Length < 3 || t.text == "OBJETIVOS" || t.fontSize < 18) continue;
                    var c = t.color; if (c.a > 0.99f && c.r > 0.99f && c.g > 0.99f && c.b > 0.99f) { actual = t.text; break; }
                }
            if (actual != objetivoActual) { objetivoActual = actual; tObjetivo.text = actual; }
            bool hay = !string.IsNullOrEmpty(actual);
            gObjetivo.alpha = hay ? 1f : 0f;   // GestorHUD decide además cuándo se ve (HUD normal) y lo apila
            if (hay) objetivo.sizeDelta = HUDAndino.Activo
                ? new Vector2(Mathf.Clamp(tObjetivo.preferredWidth + 112f, 320f, 760f), 66f)
                : new Vector2(Mathf.Clamp(tObjetivo.preferredWidth + 86f, 300f, 720f), 62f);
        }

        // ------------------------------------------------------------------ piezas (texto legacy del HUD)
        static RectTransform R(Transform p, string n, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; return r;
        }

        static Text Txt(Transform p, string s, int tam, bool negrita, Color c, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = GestorFuente.Fuente(negrita); t.fontSize = tam; t.color = c; t.text = s;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }
    }
}
