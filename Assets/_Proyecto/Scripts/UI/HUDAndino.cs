using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Mecanicas;

namespace Guardianes.UI
{
    /// <summary>
    /// Identidad visual andina del HUD de exploración de la Puna (solo presentación).
    ///
    /// No crea ni cambia datos, tiempos, prioridades, posiciones de la columna ni controles: cuando los paneles de cada
    /// sistema ya existen (GestorHUD, HUDMecanicas, HUDSectores, Rangos, RecorridoHUD, Hallazgos, MisionDeshielo,
    /// IdentidadExpedicion), sustituye su fondo genérico por piezas propias y añade ornamentos:
    ///   · colores con intención: verde bofedal = conservación, oro = objetivos y recompensas, azul glaciar =
    ///     orientación y exploración, terracota = misiones y cultura; marfil, madera y cuero como soportes;
    ///   · medallones con aro de oro escalonado, cintas pinceladas, etiqueta dorada, placa de madera, teclas marfil,
    ///     rombo de destino con brillo y remates andinos;
    ///   · animaciones breves: pulso del medallón del puntaje al variar y brillo lento del rombo de destino.
    /// Solo en las escenas de la Puna (nombre «Zona1_Puna…»).
    /// </summary>
    [DefaultExecutionOrder(140)]
    public class HUDAndino : MonoBehaviour
    {
        public static bool Activo { get; private set; }

        public static bool EscenaPuna(string escena) => escena.StartsWith("Zona1_Puna");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            var esc = SceneManager.GetActiveScene().name;
            Activo = EscenaPuna(esc) && GestorHUD.EscenaGestionada(esc);
            if (!Activo || FindFirstObjectByType<HUDAndino>() != null) return;
            new GameObject("HUDAndino (runtime)").AddComponent<HUDAndino>();
        }
        void OnDestroy() { Activo = false; }

        // ------------------------------------------------------------------ paleta
        public static readonly Color Oro = new Color(0.95f, 0.72f, 0.24f);
        public static readonly Color Verde = new Color(0.17f, 0.42f, 0.27f);
        public static readonly Color VerdeClaro = new Color(0.45f, 0.75f, 0.40f);
        public static readonly Color Azul = new Color(0.14f, 0.33f, 0.52f);
        public static readonly Color Glaciar = new Color(0.62f, 0.85f, 0.95f);
        public static readonly Color Terracota = new Color(0.66f, 0.30f, 0.17f);
        public static readonly Color Marfil = new Color(0.97f, 0.93f, 0.84f);
        public static readonly Color Tinta = new Color(0.20f, 0.14f, 0.08f);

        static Sprite H(string n) => EstiloExpedicion.Recurso("Hud/" + n);

        // ------------------------------------------------------------------ bucle
        readonly HashSet<string> hechos = new HashSet<string>();
        float proximo;
        Image rombo, brilloRombo; RectTransform marcador; Image iconoMarcador;
        RectTransform medallonPuntaje; float pulso = 1f, puntajePrevio = float.NaN;
        RectTransform lineaObjetivo, fondoLinea; Text tLinea;
        RectTransform controles; Text tControles; string controlesVistos; RectTransform filaControles;

        void LateUpdate()
        {
            if (Time.unscaledTime >= proximo)
            {
                proximo = Time.unscaledTime + 0.5f;
                Intentar("puntaje", Puntaje); Intentar("objetivo", Objetivo); Intentar("rumbo", Rumbo); Intentar("sector", Sector);
                Intentar("rango", Rango); Intentar("minimapa", Minimapa); Intentar("progreso", Progreso); Intentar("lista", Lista);
                Intentar("controles", Controles); Intentar("aviso", () => Fondo("Canvas_Recorrido", "Aviso", "Cinta", Azul, 0.94f));
                Intentar("tarjeta", () => Notificacion("Canvas_Recorrido", "Tarjeta", Azul, EstiloExpedicion.Icono("Lugar")));
                Intentar("hallazgo", () => Notificacion("Canvas_Hallazgos", "Tarjeta", Terracota, EstiloExpedicion.Icono("Observar")));
                Intentar("mision", () => Notificacion("Canvas_MisionDeshielo", "Toast_Bitacora", Terracota, EstiloExpedicion.Recurso("Ico/Libro")));
                Intentar("misionPanel", () => Fondo("Canvas_MisionDeshielo", "Panel_Mision", "Madera", Color.white, 0.95f));
                Intentar("mensaje", () => Fondo("Canvas_Mecanicas", "Mensaje", "Cinta", Verde, 0.95f));
                Intentar("indicacion", () => Fondo("Canvas_Mecanicas", "Indicacion", "Madera", Color.white, 0.95f));
                Intentar("indicacionMision", () => Fondo("Canvas_MisionDeshielo", "Indicacion_Mision", "Madera", Color.white, 0.95f));
                Intentar("indicacionHallazgo", () => Fondo("Canvas_Hallazgos", "Indicacion", "Madera", Color.white, 0.95f));
                Intentar("observar", () => Fondo("Canvas_Sectores", "Panel_Observar", "Madera", Color.white, 0.95f));
                Intentar("pista", PistaGuia);
                Intentar("banda", BandaSector);
                Intentar("misionSecundaria", MisionSecundaria);
            }
            AnimarRumbo();
            AnimarPuntaje();
            ActualizarLinea();
            ActualizarControles();
        }

        void Intentar(string clave, System.Func<bool> f) { if (!hechos.Contains(clave) && f()) hechos.Add(clave); }

        // ------------------------------------------------------------------ búsqueda (paneles envueltos por GestorHUD en GH_*)
        static RectTransform Buscar(string lienzo, string nombre)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.name != lienzo) continue;
                foreach (Transform h in c.transform)
                {
                    if (h.name == nombre) return (RectTransform)h;
                    if (h.name.StartsWith("GH_")) { var t = h.Find(nombre); if (t != null) return (RectTransform)t; }
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ piezas
        static Image Img(Transform p, Sprite sp, Vector2 ancla, Vector2 pos, Vector2 tam, Color c, Image.Type tipo = Image.Type.Simple, string n = null)
        {
            var go = new GameObject(n ?? (sp != null ? sp.name : "Imagen"), typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = ancla; r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.sprite = sp; im.color = c; im.type = tipo; im.raycastTarget = false; im.preserveAspect = tipo == Image.Type.Simple;
            return im;
        }

        /// Medallón: disco del color de su función, aro de oro escalonado e icono marfil.
        public static RectTransform Medallon(Transform p, Vector2 ancla, Vector2 pos, float tam, Color color, Sprite icono)
        {
            var r = new GameObject("Medallon", typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false);
            r.anchorMin = r.anchorMax = ancla; r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = new Vector2(tam, tam);
            Img(r, H("Brillo"), new Vector2(0.5f, 0.5f), new Vector2(0f, -tam * 0.06f), new Vector2(tam * 1.35f, tam * 1.35f), new Color(0f, 0f, 0f, 0.35f));
            Img(r, H("MedallonFondo"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tam * 0.9f, tam * 0.9f), color);
            Img(r, H("MedallonAro"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tam, tam), Color.white);
            if (icono != null) Img(r, icono, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tam * 0.44f, tam * 0.44f), Marfil, Image.Type.Simple, "Icono");
            return r;
        }

        static void Pintar(Image im, string sprite, Color c, float ppu = 1.6f)
        {
            if (im == null) return;
            im.sprite = H(sprite); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = ppu; im.color = c;
            foreach (var s in im.GetComponents<Shadow>()) s.enabled = false;
        }

        static void SombraTexto(Text t, float a = 0.55f)
        {
            if (t == null) return;
            var s = t.GetComponent<Shadow>() ?? t.gameObject.AddComponent<Shadow>();
            s.enabled = true; s.effectColor = new Color(0f, 0f, 0f, a); s.effectDistance = new Vector2(1.2f, -1.6f);
        }

        bool Fondo(string lienzo, string nombre, string sprite, Color c, float alfa)
        {
            var r = Buscar(lienzo, nombre); if (r == null) return false;
            c.a = alfa; Pintar(r.GetComponent<Image>(), sprite, c);
            foreach (var t in r.GetComponentsInChildren<Text>(true)) SombraTexto(t, 0.45f);
            return true;
        }

        bool Notificacion(string lienzo, string nombre, Color color, Sprite icono)
        {
            var r = Buscar(lienzo, nombre); if (r == null) return false;
            var c = color; c.a = 0.95f; Pintar(r.GetComponent<Image>(), "Cinta", c);
            foreach (var t in r.GetComponentsInChildren<Text>(true)) SombraTexto(t, 0.45f);
            var m = Medallon(r, new Vector2(0f, 0.5f), new Vector2(-22f, 0f), 64f, color, icono);
            return true;
        }

        // ------------------------------------------------------------------ 1 · puntaje de conservación (verde)
        bool Puntaje()
        {
            var r = Buscar("Canvas_Mecanicas", "Salud"); if (r == null || r.parent == null || !r.parent.name.StartsWith("GH_")) return false;
            if (r.sizeDelta.x < 420f) return false;   // espera al retoque de IdentidadExpedicion (deja sitio al emblema)
            Pintar(r.GetComponent<Image>(), "Cinta", new Color(Verde.r, Verde.g, Verde.b, 0.96f), 1.3f);
            // emblema de la pasada anterior y el icono propio del panel: los sustituye el medallón (las barras, de 8 px, se quedan)
            foreach (Transform h in r) if (h.GetComponent<Text>() == null && h.GetComponent<Image>() != null && ((RectTransform)h).sizeDelta.y >= 16f) h.gameObject.SetActive(false);
            var ts = r.GetComponentsInChildren<Text>(true);
            foreach (var t in ts)
            {
                SombraTexto(t);
                if (t.fontSize <= 17) t.color = new Color(Oro.r, Oro.g, Oro.b, 0.95f); else t.color = Marfil;
            }
            medallonPuntaje = Medallon(r, new Vector2(0f, 0.5f), new Vector2(26f, 0f), 88f, Verde, EstiloExpedicion.Recurso("Ico/Hoja"));
            return true;
        }

        void AnimarPuntaje()
        {
            if (medallonPuntaje == null) return;
            var ind = IndiceSalud.Instancia;
            if (ind != null)
            {
                if (!float.IsNaN(puntajePrevio) && Mathf.Abs(ind.Valor - puntajePrevio) > 0.01f) pulso = 0f;
                puntajePrevio = ind.Valor;
            }
            pulso = Mathf.Min(1f, pulso + Time.unscaledDeltaTime / 0.45f);
            float e = Mathf.Sin(pulso * Mathf.PI);
            medallonPuntaje.localScale = Vector3.one * (1f + 0.14f * e);
        }

        // ------------------------------------------------------------------ 2 · objetivo actual (marfil + oro)
        bool Objetivo()
        {
            var r = Buscar("UI_Identidad", "ObjetivoActual"); if (r == null) return false;
            Pintar(r.GetComponent<Image>(), "Marfil", Color.white, 1.4f);
            var ts = r.GetComponentsInChildren<Text>(true); if (ts.Length < 2) return false;
            Text et = null, txt = null;
            foreach (var t in ts) if (t.text == "OBJETIVO") et = t; else txt = t;
            if (et == null || txt == null) return false;
            foreach (Transform h in r) if (h.name == "Icono") h.gameObject.SetActive(false);
            // etiqueta dorada «Objetivo actual» que asoma por arriba
            var tag = Img(r, H("Etiqueta"), new Vector2(0f, 1f), new Vector2(150f, 2f), new Vector2(170f, 30f), Color.white, Image.Type.Sliced, "Etiqueta");
            tag.pixelsPerUnitMultiplier = 1.8f; tag.transform.SetSiblingIndex(0); tag.transform.SetAsLastSibling();
            et.transform.SetParent(tag.transform, false);
            var re = et.rectTransform; re.anchorMin = Vector2.zero; re.anchorMax = Vector2.one; re.offsetMin = new Vector2(12f, 0f); re.offsetMax = new Vector2(-24f, 0f);
            et.text = "Objetivo actual"; et.color = Tinta; et.fontSize = 15; et.alignment = TextAnchor.MiddleLeft;
            foreach (var s in et.GetComponents<Shadow>()) s.enabled = false;
            var rt = txt.rectTransform; rt.anchoredPosition = new Vector2(82f, -26f); txt.color = Tinta; txt.fontSize = 22;
            foreach (var s in txt.GetComponents<Shadow>()) s.enabled = false;
            Medallon(r, new Vector2(0f, 0.5f), new Vector2(34f, -2f), 72f, new Color(0.80f, 0.55f, 0.14f), EstiloExpedicion.Icono("Lugar"));
            return true;
        }

        // ------------------------------------------------------------------ 3 · brújula y destino (azul + rombo de oro)
        bool Rumbo()
        {
            var cv = GameObject.Find("Canvas_GestorHUD"); if (cv == null) return false;
            var rumbo = cv.transform.Find("Rumbo") as RectTransform; if (rumbo == null) return false;
            Pintar(rumbo.GetComponent<Image>(), "Cinta", new Color(Azul.r, Azul.g, Azul.b, 0.80f), 1.6f);
            var cinta = rumbo.Find("Cinta");
            if (cinta != null)
                foreach (Transform h in cinta)
                {
                    var t = h.GetComponent<Text>();
                    if (t != null) { t.color = t.text == "N" ? Oro : new Color(Marfil.r, Marfil.g, Marfil.b, t.text.Length == 1 ? 0.98f : 0.75f); SombraTexto(t, 0.5f); }
                    var i = h.GetComponent<Image>(); if (i != null) i.color = new Color(Glaciar.r, Glaciar.g, Glaciar.b, 0.65f);
                }
            var fiel = rumbo.Find("Fiel"); if (fiel != null) { fiel.GetComponent<Image>().color = Oro; ((RectTransform)fiel).sizeDelta = new Vector2(3f, 10f); }
            // remates andinos en los extremos de la cinta de la brújula
            Img(rumbo, H("Remate"), new Vector2(0f, 1f), new Vector2(18f, -23f), new Vector2(26f, 26f), Oro, Image.Type.Simple, "RemateI");
            Img(rumbo, H("Remate"), new Vector2(1f, 1f), new Vector2(-18f, -23f), new Vector2(26f, 26f), Oro, Image.Type.Simple, "RemateD");
            marcador = rumbo.Find("Marcador") as RectTransform;
            if (marcador != null)
            {
                iconoMarcador = marcador.Find("Icono")?.GetComponent<Image>();
                brilloRombo = Img(marcador, H("Brillo"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f), new Color(Oro.r, Oro.g, Oro.b, 0.5f));
                brilloRombo.transform.SetAsFirstSibling();
                rombo = Img(marcador, H("Rombo"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f), Color.white);
            }
            // nombre del destino bajo la brújula: cinta azul con remates andinos
            lineaObjetivo = rumbo.Find("Linea_Objetivo") as RectTransform;
            if (lineaObjetivo != null)
            {
                foreach (var t in lineaObjetivo.GetComponentsInChildren<Text>(true)) { tLinea = t; SombraTexto(t, 0.6f); t.color = Marfil; }
                fondoLinea = new GameObject("Fondo_Destino", typeof(RectTransform)).GetComponent<RectTransform>();
                fondoLinea.SetParent(lineaObjetivo, false); fondoLinea.SetAsFirstSibling();
                fondoLinea.anchorMin = fondoLinea.anchorMax = fondoLinea.pivot = new Vector2(0.5f, 0.5f); fondoLinea.sizeDelta = new Vector2(320f, 44f);
                var f = Img(fondoLinea, H("Cinta"), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.10f, 0.25f, 0.42f, 0.95f), Image.Type.Sliced);
                f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = Vector2.one; f.rectTransform.sizeDelta = Vector2.zero; f.pixelsPerUnitMultiplier = 1.5f;
                Img(fondoLinea, H("Remate"), new Vector2(0f, 0.5f), new Vector2(-4f, 0f), new Vector2(30f, 30f), Oro);
                Img(fondoLinea, H("Remate"), new Vector2(1f, 0.5f), new Vector2(4f, 0f), new Vector2(30f, 30f), Oro);
            }
            return true;
        }

        void AnimarRumbo()
        {
            if (marcador == null || iconoMarcador == null || rombo == null) return;
            bool flecha = iconoMarcador.sprite != null && iconoMarcador.sprite.name.Contains("Flecha");
            iconoMarcador.enabled = flecha;   // fuera de la vista se sigue viendo la flecha de GestorHUD
            if (flecha) iconoMarcador.color = Oro;
            rombo.enabled = !flecha; brilloRombo.enabled = !flecha;
            float s = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f);
            brilloRombo.color = new Color(Oro.r, Oro.g, Oro.b, 0.25f + 0.35f * s);
            brilloRombo.rectTransform.sizeDelta = Vector2.one * (48f + 10f * s);
        }

        void ActualizarLinea()
        {
            if (fondoLinea == null || tLinea == null) return;
            float w = Mathf.Min(tLinea.preferredWidth, GestorHUD.AnchoRumbo - 60f) + 26f + 10f + 64f;
            fondoLinea.sizeDelta = new Vector2(w, 44f);
        }

        // ------------------------------------------------------------------ 4 · progreso del sector (madera + medallones)
        static readonly Color[] ColoresSello = { Azul, Terracota, Verde, new Color(0.80f, 0.55f, 0.14f) };
        bool Sector()
        {
            var r = Buscar("Canvas_Sectores", "Panel_Sector"); if (r == null) return false;
            Pintar(r.GetComponent<Image>(), "Madera", new Color(1f, 1f, 1f, 0.95f), 1.4f);
            var cab = r.Find("Cabecera");
            if (cab != null)
            {
                var banda = Img(cab, H("Cinta"), new Vector2(0f, 1f), new Vector2(r.sizeDelta.x * 0.5f, -30f), new Vector2(r.sizeDelta.x + 16f, 50f), new Color(Verde.r, Verde.g, Verde.b, 0.97f), Image.Type.Sliced);
                banda.pixelsPerUnitMultiplier = 1.4f; banda.transform.SetAsFirstSibling();
                var ts = cab.GetComponentsInChildren<Text>(true);
                if (ts.Length >= 2) { ts[0].color = Oro; ts[1].color = Marfil; }
                foreach (var t in ts) SombraTexto(t);
                foreach (Transform h in cab) { var im = h.GetComponent<Image>(); if (im != null && h != banda.transform) im.color = Oro; }
            }
            for (int i = 0; i < 4; i++)
            {
                var s = r.Find("Sello_" + i); if (s == null) continue;
                var d = Img(s, H("MedallonFondo"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f), ColoresSello[i]);
                d.transform.SetAsFirstSibling();
                var sh = Img(s, H("Brillo"), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(78f, 78f), new Color(0f, 0f, 0f, 0.4f));
                sh.transform.SetAsFirstSibling();
            }
            foreach (Transform h in r)
            {
                var t = h.GetComponent<Text>(); if (t == null) continue;
                SombraTexto(t, 0.5f); var c = t.color; t.color = new Color(Marfil.r, Marfil.g, Marfil.b, Mathf.Max(0.75f, c.a));
            }
            var hecho = r.Find("Tarea_Completada");
            if (hecho != null) Pintar(hecho.GetComponent<Image>(), "Cinta", new Color(Verde.r, Verde.g, Verde.b, 0.97f), 1.4f);
            return true;
        }

        // ------------------------------------------------------------------ rango (oro)
        bool Rango()
        {
            var cv = GameObject.Find("UI_Rango"); if (cv == null) return false;
            var r = cv.transform.Find("Rango") as RectTransform; if (r == null) return false;
            Pintar(r.GetComponent<Image>(), "Cinta", new Color(Verde.r * 0.8f, Verde.g * 0.8f, Verde.b * 0.8f, 0.95f), 1.6f);
            var ins = r.Find("Insignia"); if (ins != null) { var im = ins.GetComponent<Image>(); if (im != null) im.enabled = false; foreach (Transform h in ins) h.gameObject.SetActive(false); }
            Medallon(r, new Vector2(0f, 0.5f), new Vector2(22f, 0f), 64f, new Color(0.80f, 0.55f, 0.14f), H("Estrella"));
            foreach (var t in r.GetComponentsInChildren<Text>(true)) SombraTexto(t, 0.5f);
            return true;
        }

        // ------------------------------------------------------------------ minimapa (aro de oro)
        bool Minimapa()
        {
            var r = Buscar("UI_Minimapa", "Borde"); if (r == null) return false;
            var aro = Img(r, H("AroMapa"), new Vector2(0.5f, 0.5f), Vector2.zero, r.sizeDelta * 1.08f, Color.white);
            aro.transform.SetAsLastSibling();
            return true;
        }

        // ------------------------------------------------------------------ HUD completo: LUGARES · ESPECIES y lista de objetivos
        bool Progreso()
        {
            var cv = GameObject.Find("Canvas_GestorHUD"); if (cv == null) return false;
            var p = cv.transform.Find("Progreso"); if (p == null) return false;
            Pintar(p.GetComponent<Image>(), "Cinta", new Color(Azul.r, Azul.g, Azul.b, 0.92f), 1.4f);
            foreach (var t in p.GetComponentsInChildren<Text>(true)) SombraTexto(t, 0.5f);
            return true;
        }

        bool Lista()
        {
            var r = Buscar("Canvas_Objetivos", "Objetivos"); if (r == null) return false;
            Pintar(r.GetComponent<Image>(), "Madera", new Color(1f, 1f, 1f, 0.95f), 1.4f);
            foreach (var t in r.GetComponentsInChildren<Text>(true))
            {
                SombraTexto(t, 0.5f);
                if (t.text == "OBJETIVOS")
                {
                    var tag = Img(t.transform.parent, H("Etiqueta"), t.rectTransform.anchorMin, t.rectTransform.anchoredPosition + new Vector2(70f, -12f), new Vector2(170f, 32f), Color.white, Image.Type.Sliced, "Etiqueta");
                    tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = t.rectTransform.anchorMin;
                    tag.pixelsPerUnitMultiplier = 1.8f; tag.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
                    t.color = Tinta; foreach (var s in t.GetComponents<Shadow>()) s.enabled = false;
                    t.rectTransform.anchoredPosition += new Vector2(12f, 0f);
                }
            }
            // franja lateral de color de la lista: oro (objetivos)
            foreach (Transform h in r) { var im = h.GetComponent<Image>(); if (im != null && h.GetComponent<RectTransform>().sizeDelta.x <= 6f) im.color = Oro; }
            return true;
        }

        // ------------------------------------------------------------------ avisos de interacción
        bool PistaGuia()
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || !c.name.StartsWith("UI_Pista_")) continue;
                foreach (var im in c.GetComponentsInChildren<Image>(true)) if (im.name == "Pista") Pintar(im, "Madera", new Color(1f, 1f, 1f, 0.95f), 1.4f);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ misión secundaria (terracota)
        bool MisionSecundaria()
        {
            var cv = GameObject.Find("UI_MisionSecundaria"); if (cv == null) return false;
            foreach (Transform h in cv.transform)
            {
                var r = (RectTransform)h; var im = h.GetComponent<Image>(); if (im == null || r.sizeDelta.x > 3000f) continue;
                if (r.anchorMin == new Vector2(1f, 0f))   // seguimiento de la misión (abajo a la derecha)
                {
                    Pintar(im, "Cinta", new Color(Terracota.r, Terracota.g, Terracota.b, 0.95f), 1.4f);
                    Medallon(r, new Vector2(0f, 0.5f), new Vector2(-24f, 0f), 64f, Terracota, EstiloExpedicion.Recurso("Ico/Libro"));
                }
                else if (r.sizeDelta.x < 600f) Pintar(im, "Madera", new Color(1f, 1f, 1f, 0.95f), 1.4f);   // indicación de tecla
                else Pintar(im, "Madera", new Color(1f, 1f, 1f, 0.96f), 1.2f);                              // diálogo breve del NPC
                foreach (var t in h.GetComponentsInChildren<Text>(true)) SombraTexto(t, 0.45f);
            }
            return true;
        }

        // ------------------------------------------------------------------ sector completado (madera + oro)
        bool BandaSector()
        {
            var cv = GameObject.Find("UI_Identidad"); if (cv == null) return false;
            var b = cv.transform.Find("Reconocimiento_Sector"); if (b == null) return false;
            Pintar(b.GetComponent<Image>(), "Madera", Color.white, 1.2f);
            var tira = Img(b, H("Escalonado"), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(560f, 14f), new Color(Oro.r, Oro.g, Oro.b, 0.8f), Image.Type.Tiled);
            tira.pixelsPerUnitMultiplier = 1.6f;
            var tira2 = Img(b, H("Escalonado"), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(560f, 14f), new Color(Oro.r, Oro.g, Oro.b, 0.8f), Image.Type.Tiled);
            tira2.pixelsPerUnitMultiplier = 1.6f; tira2.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            return true;
        }

        // ------------------------------------------------------------------ franja inferior de controles (madera + teclas marfil)
        bool Controles()
        {
            var r = Buscar("Canvas_Recorrido", "Controles"); if (r == null || r.parent == null || !r.parent.name.StartsWith("GH_")) return false;
            controles = r; tControles = r.GetComponentInChildren<Text>(true); if (tControles == null) return false;
            Pintar(r.GetComponent<Image>(), "Madera", new Color(1f, 1f, 1f, 0.94f), 1.6f);
            filaControles = new GameObject("Teclas", typeof(RectTransform)).GetComponent<RectTransform>();
            filaControles.SetParent(r, false); filaControles.anchorMin = filaControles.anchorMax = filaControles.pivot = new Vector2(0.5f, 0.5f);
            Img(r, H("Remate"), new Vector2(0f, 0.5f), new Vector2(-6f, 0f), new Vector2(34f, 34f), Oro, Image.Type.Simple, "RemateI");
            Img(r, H("Remate"), new Vector2(1f, 0.5f), new Vector2(6f, 0f), new Vector2(34f, 34f), Oro, Image.Type.Simple, "RemateD");
            return true;
        }

        void ActualizarControles()
        {
            if (tControles == null || filaControles == null) return;
            if (tControles.enabled) tControles.enabled = false;   // el texto original sigue existiendo (RecorridoHUD lo actualiza); se dibuja en teclas
            if (tControles.text == controlesVistos) return;
            controlesVistos = tControles.text;
            for (int i = filaControles.childCount - 1; i >= 0; i--) Destroy(filaControles.GetChild(i).gameObject);
            var fuente = GestorFuente.Fuente(true); var fuenteN = GestorFuente.Fuente(false);
            float x = 0f; const float alto = 30f, sep = 22f;
            var piezas = new List<RectTransform>();
            foreach (var crudo in controlesVistos.Split('·'))
            {
                var p = crudo.Trim(); if (p.Length == 0) continue;
                string tecla, accion;
                if (p.StartsWith("Mantén ")) { var resto = p.Substring(7); int dp = resto.IndexOf(':'); tecla = dp > 0 ? resto.Substring(0, dp) : resto; accion = dp > 0 ? resto.Substring(dp + 1).Trim() : ""; }
                else { int sp = p.IndexOf(' '); tecla = sp > 0 ? p.Substring(0, sp) : p; accion = sp > 0 ? p.Substring(sp + 1) : ""; }
                var grupo = new GameObject("Control", typeof(RectTransform)).GetComponent<RectTransform>(); grupo.SetParent(filaControles, false);
                grupo.anchorMin = grupo.anchorMax = grupo.pivot = new Vector2(0f, 0.5f);
                var tk = new GameObject("Tecla", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); tk.SetParent(grupo, false);
                tk.anchorMin = tk.anchorMax = tk.pivot = new Vector2(0f, 0.5f);
                var it = tk.GetComponent<Image>(); it.sprite = H("Tecla"); it.type = Image.Type.Sliced; it.pixelsPerUnitMultiplier = 3f; it.raycastTarget = false;
                var tt = Texto(tk, tecla, fuente, 15, Tinta); tt.alignment = TextAnchor.MiddleCenter;
                float wt = Mathf.Max(alto, tt.preferredWidth + 16f); tk.sizeDelta = new Vector2(wt, alto); tk.anchoredPosition = new Vector2(0f, 1f);
                var rtt = tt.rectTransform; rtt.anchorMin = Vector2.zero; rtt.anchorMax = Vector2.one; rtt.offsetMin = new Vector2(0f, 2f); rtt.offsetMax = Vector2.zero;
                var ta = Texto(grupo, accion, fuenteN, 16, Marfil); SombraTexto(ta, 0.5f);
                ta.alignment = TextAnchor.MiddleLeft; float wa = ta.preferredWidth;
                var rta = ta.rectTransform; rta.anchorMin = rta.anchorMax = rta.pivot = new Vector2(0f, 0.5f); rta.anchoredPosition = new Vector2(wt + 8f, 0f); rta.sizeDelta = new Vector2(wa + 4f, 26f);
                float w = wt + 8f + wa;
                grupo.sizeDelta = new Vector2(w, alto); grupo.anchoredPosition = new Vector2(x, 0f);
                x += w + sep; piezas.Add(grupo);
            }
            float total = Mathf.Max(0f, x - sep);
            filaControles.sizeDelta = new Vector2(total, alto);
            controles.sizeDelta = new Vector2(total + 64f, 50f);
        }

        static Text Texto(Transform p, string s, Font f, int tam, Color c)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            var t = go.GetComponent<Text>(); t.font = f; t.fontSize = tam; t.color = c; t.text = s; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
