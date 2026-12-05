using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// <summary>
    /// Presentación de los diálogos de <see cref="DialogoGuia"/> como una libreta de campo (solo en las escenas de prueba
    /// que ordena GestorHUD, prefijo «Carlos_»; hoy solo Carlos_Laderas_ArtTest tiene un guía). No cambia texto, ritmo,
    /// teclas ni progresión: retoca una vez el panel que DialogoGuia ya construye.
    ///
    /// · Superficie de lectura crema con texto en tinta (más cómoda que blanco sobre negro al 92 % para leer varias
    ///   líneas), esquinas suaves.
    /// · El nombre pasa a una pestaña con el color del personaje sobre el borde superior: quién habla se ve antes de
    ///   leer; el rol queda debajo, más discreto.
    /// · Retrato más grande, en un marco redondeado del color del personaje, que sobresale del borde superior.
    /// · Texto en una columna de ~65–70 caracteres con más interlineado (antes ~85: líneas largas cansan).
    /// · Progreso de la conversación («● ● ○ ○») bajo el texto y una veladura baja que pone el diálogo en primer
    ///   plano sin tapar el paisaje.
    /// · Indicador ▼ que sube y baja despacio cuando la línea ya se escribió entera (se puede continuar).
    /// · La pista «T · hablar con…» usa la placa de la expedición.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class DialogoExpedicion : MonoBehaviour
    {
        class Vista
        {
            public DialogoGuia guia; public RectTransform continuar; public Graphic tContinuar;
            public Text tTexto, tPuntos; public int linea = -1;   // progreso de la conversación (línea que se lee)
            public RectTransform franjaArriba, franjaAbajo; public bool hablabaAntes; public float franja;
        }
        /// <summary>Línea de la conversación que se está leyendo (0…) del primer guía, o −1 (para las pruebas).</summary>
        public int LineaActual => vistas.Count > 0 ? vistas[0].linea : -1;
        readonly List<Vista> vistas = new List<Vista>();
        readonly HashSet<string> hechos = new HashSet<string>();
        float proximaBusqueda;

        /// <summary>Diálogos retocados (para las pruebas).</summary>
        public int Retocados => vistas.Count;

        // ------------------------------------------------------------------ arranque (escenas de prueba «Carlos_»)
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
            if (FindFirstObjectByType<DialogoExpedicion>() != null) return;
            new GameObject("DialogoExpedicion (runtime)").AddComponent<DialogoExpedicion>();
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= proximaBusqueda && Time.timeSinceLevelLoad < 30f)
            {
                proximaBusqueda = Time.unscaledTime + 1f;
                foreach (var g in FindObjectsByType<DialogoGuia>(FindObjectsSortMode.None)) Retocar(g);
            }
            // ▼: visible cuando la línea está completa; un vaivén lento de 4 px
            foreach (var v in vistas)
            {
                if (v.guia == null || v.continuar == null) continue;
                bool ver = v.guia.Hablando && !v.guia.Escribiendo;
                var c = v.tContinuar.color; c.a = Mathf.MoveTowards(c.a, ver ? 1f : 0f, Time.unscaledDeltaTime * 4f); v.tContinuar.color = c;
                v.continuar.anchoredPosition = new Vector2(v.continuar.anchoredPosition.x, 34f + 4f * Mathf.Sin(Time.unscaledTime * 3f));
                if (v.guia.Hablando) ActualizarPuntos(v);
                // franjas cinematográficas: entran al empezar a hablar (0,35 s) y no tapan el texto ni el retrato
                if (v.guia.Hablando && !v.hablabaAntes) v.franja = 0f;
                v.hablabaAntes = v.guia.Hablando;
                v.franja = Mathf.MoveTowards(v.franja, v.guia.Hablando ? 1f : 0f, Time.unscaledDeltaTime / 0.35f);
                float hf = 52f * (1f - Mathf.Pow(1f - v.franja, 3f));
                if (v.franjaArriba != null) v.franjaArriba.sizeDelta = new Vector2(0f, hf);
                if (v.franjaAbajo != null) v.franjaAbajo.sizeDelta = new Vector2(0f, hf * 0.55f);
            }
        }

        /// Puntos de progreso de la conversación («● ● ○ ○»): qué línea se lee, deducido del texto que DialogoGuia
        /// escribe (sus índices son privados). Solo se rehace al cambiar de línea.
        void ActualizarPuntos(Vista v)
        {
            var lineas = v.guia.lineas; string t = v.tTexto != null ? v.tTexto.text : "";
            if (lineas == null || lineas.Length == 0 || v.tPuntos == null || t.Length == 0) return;
            int nueva = -1;
            for (int k = Mathf.Max(0, v.linea); k < lineas.Length && nueva < 0; k++) if (lineas[k].StartsWith(t)) nueva = k;
            for (int k = 0; k < lineas.Length && nueva < 0; k++) if (lineas[k].StartsWith(t)) nueva = k;
            if (nueva < 0 || nueva == v.linea) return;
            v.linea = nueva;
            var sb = new System.Text.StringBuilder();
            for (int k = 0; k < lineas.Length; k++) sb.Append(k <= nueva ? "●" : "○").Append(k < lineas.Length - 1 ? "  " : "");
            v.tPuntos.text = sb.ToString();
        }

        void Retocar(DialogoGuia guia)
        {
            if (guia == null || hechos.Contains(guia.nombre)) return;
            RectTransform panel = null, pista = null;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                if (c.name == "UI_Dialogo_" + guia.nombre) panel = Hijo(c.transform, "Panel");
                if (c.name == "UI_Pista_" + guia.nombre) pista = Hijo(c.transform, "Pista");
            }
            if (panel == null) return;

            Color propio = guia.color;
            // Segunda pasada: el panel de DialogoGuia (1240×250) deja de ser una caja; dentro se compone una escena:
            // retrato grande que sobresale, tarjeta de papel rasgado más estrecha con la cinta de cuero del nombre,
            // texto editorial (Lora) e indicador discreto de continuar. El paisaje y el personaje 3D quedan a la vista.
            var fondo = panel.GetComponent<Image>();
            fondo.sprite = null; fondo.color = new Color(0f, 0f, 0f, 0f);
            foreach (var sh in fondo.GetComponents<Shadow>()) sh.enabled = false;
            var tarjeta = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)tarjeta.transform; rt.SetParent(panel, false); rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f); rt.anchoredPosition = new Vector2(212f, -6f); rt.sizeDelta = new Vector2(1010f, 226f);
            var imT = tarjeta.GetComponent<Image>(); imT.sprite = EstiloExpedicion.Recurso("Libro/Ficha"); imT.type = Image.Type.Sliced; imT.pixelsPerUnitMultiplier = 2.2f; imT.raycastTarget = false;
            Font lora = Resources.Load<Font>("Fuentes/Lora-Regular"), loraSemi = Resources.Load<Font>("Fuentes/Lora-SemiBold"), loraIt = Resources.Load<Font>("Fuentes/Lora-Italic");

            // textos en el orden en que DialogoGuia los crea: nombre, rol, texto, ayuda
            var textos = new List<Text>();
            foreach (Transform h in panel) { var t = h.GetComponent<Text>(); if (t != null) textos.Add(t); }
            foreach (Transform h in panel)
            {
                // la franja lateral repetía el color de la pestaña y del marco, y su esquina recta asomaba de la placa
                if (h.name == "Franja") { var fi = h.GetComponent<Image>(); if (fi != null) fi.enabled = false; }
                if (h.name == "Marco")
                {
                    // retrato más grande y sobresaliendo del borde superior: quien habla tiene presencia antes de leer
                    // retrato en vivo dentro de un marco fotográfico, apenas girado: una foto pegada en la libreta
                    var im = h.GetComponent<Image>(); var mf = EstiloExpedicion.Recurso("Libro/Ficha");
                    if (mf != null) { im.sprite = mf; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 3f; im.color = Color.white; } else EstiloExpedicion.Placa(im, propio, false);
                    var rm = (RectTransform)h; rm.anchoredPosition = new Vector2(8f, 46f); rm.sizeDelta = new Vector2(268f, 284f); rm.localRotation = Quaternion.Euler(0f, 0f, -2.5f);
                    var foto = rm.Find("Retrato") as RectTransform; if (foto != null) { foto.sizeDelta = new Vector2(226f, 226f); foto.anchoredPosition = new Vector2(0f, 12f); }
                    rm.SetAsLastSibling();
                    // cinta que sujeta el retrato a la tarjeta
                    var ci = new GameObject("Cinta", typeof(RectTransform), typeof(Image)); var rci = (RectTransform)ci.transform; rci.SetParent(rm, false);
                    rci.anchorMin = rci.anchorMax = rci.pivot = new Vector2(0.5f, 1f); rci.anchoredPosition = new Vector2(10f, 14f); rci.sizeDelta = new Vector2(110f, 32f); rci.localRotation = Quaternion.Euler(0f, 0f, 3f);
                    var ici = ci.GetComponent<Image>(); ici.sprite = EstiloExpedicion.Recurso("Cinta"); ici.color = new Color(0.93f, 0.88f, 0.74f, 0.9f); ici.raycastTarget = false;
                }
            }
            // veladura baja: el diálogo pasa a primer plano sin tapar el paisaje (Firewatch: el mundo sigue ahí)
            var vel = new GameObject("Veladura_Dialogo", typeof(RectTransform), typeof(Image));
            var rv = (RectTransform)vel.transform; rv.SetParent(panel.parent, false); rv.SetAsFirstSibling();
            rv.anchorMin = new Vector2(0f, 0f); rv.anchorMax = new Vector2(1f, 0f); rv.pivot = new Vector2(0.5f, 0f);
            rv.anchoredPosition = Vector2.zero; rv.sizeDelta = new Vector2(0f, 520f);
            var iv = vel.GetComponent<Image>(); iv.sprite = EstiloExpedicion.Degradado; iv.type = Image.Type.Simple; iv.color = new Color(0.05f, 0.04f, 0.03f, 0.55f); iv.raycastTarget = false;
            RectTransform Franja(string n, bool arriba)
            {
                var gf = new GameObject(n, typeof(RectTransform), typeof(Image));
                var rf = (RectTransform)gf.transform; rf.SetParent(panel.parent, false); rf.SetAsFirstSibling();
                rf.anchorMin = new Vector2(0f, arriba ? 1f : 0f); rf.anchorMax = new Vector2(1f, arriba ? 1f : 0f); rf.pivot = new Vector2(0.5f, arriba ? 1f : 0f);
                rf.anchoredPosition = Vector2.zero; rf.sizeDelta = Vector2.zero;
                var imf = gf.GetComponent<Image>(); imf.color = new Color(EstiloExpedicion.Carbon.r, EstiloExpedicion.Carbon.g, EstiloExpedicion.Carbon.b, 0.92f); imf.raycastTarget = false;
                return rf;
            }
            var franjaA = Franja("Franja_Cine_Arriba", true); var franjaB = Franja("Franja_Cine_Abajo", false);
            if (textos.Count >= 4)
            {
                Text tNombre = textos[0], tRol = textos[1], tTexto = textos[2], tAyuda = textos[3];

                // cinta de cuero con el nombre, cosida sobre el borde superior de la tarjeta
                var pest = new GameObject("Pestana_Nombre", typeof(RectTransform), typeof(Image));
                var rp = (RectTransform)pest.transform; rp.SetParent(panel, false);
                rp.anchorMin = rp.anchorMax = new Vector2(0f, 1f); rp.pivot = new Vector2(0f, 0.5f);
                if (loraSemi != null) tNombre.font = loraSemi;
                tNombre.fontStyle = FontStyle.Normal; tNombre.fontSize = 26;
                float ancho = Mathf.Max(170f, tNombre.preferredWidth + 64f);
                rp.anchoredPosition = new Vector2(292f, -4f); rp.sizeDelta = new Vector2(ancho, 52f);
                var ip = pest.GetComponent<Image>(); ip.sprite = EstiloExpedicion.Recurso("Libro/Pestana"); ip.type = Image.Type.Sliced; ip.pixelsPerUnitMultiplier = 1.6f;
                ip.color = Color.Lerp(Color.white, propio, 0.12f); ip.raycastTarget = false;
                var rn = tNombre.rectTransform; rn.SetParent(rp, false);
                rn.anchorMin = Vector2.zero; rn.anchorMax = Vector2.one; rn.offsetMin = new Vector2(22f, 0f); rn.offsetMax = new Vector2(-30f, 0f); rn.pivot = new Vector2(0.5f, 0.5f);
                tNombre.alignment = TextAnchor.MiddleLeft; tNombre.color = new Color(0.95f, 0.90f, 0.78f);
                foreach (var s in tNombre.GetComponents<Shadow>()) s.enabled = false;

                Tinta(tRol, 0.72f); tRol.fontSize = 18; if (loraIt != null) { tRol.font = loraIt; tRol.fontStyle = FontStyle.Normal; }
                tRol.horizontalOverflow = HorizontalWrapMode.Overflow;
                Caja(tRol.rectTransform, new Vector2(292f + ancho + 18f, -50f), new Vector2(560f, 26f));
                // texto editorial: Lora, ~70 caracteres por línea, interlineado amplio
                Tinta(tTexto, 1f); tTexto.fontSize = 25; tTexto.lineSpacing = 1.12f; if (lora != null) { tTexto.font = lora; tTexto.fontStyle = FontStyle.Normal; }
                Caja(tTexto.rectTransform, new Vector2(300f, -86f), new Vector2(860f, 118f));
                Tinta(tAyuda, 0.5f); tAyuda.fontSize = GestorHUD.TPequeno;

                // progreso de la conversación, abajo a la izquierda del texto
                var gp = new GameObject("Progreso_Conversacion", typeof(RectTransform), typeof(Text));
                var rpp = (RectTransform)gp.transform; rpp.SetParent(panel, false);
                rpp.anchorMin = rpp.anchorMax = rpp.pivot = new Vector2(0f, 0f); rpp.anchoredPosition = new Vector2(300f, 30f); rpp.sizeDelta = new Vector2(500f, 24f);
                var tp = gp.GetComponent<Text>(); tp.font = GestorFuente.Fuente(false); tp.fontSize = GestorHUD.TPequeno; tp.raycastTarget = false;
                var cp = Color.Lerp(propio, EstiloExpedicion.Tinta, 0.35f); cp.a = 0.8f; tp.color = cp;

                // indicador de continuar: chevrón a tinta (abajo a la derecha, junto a la ayuda de teclas)
                var go = new GameObject("Continuar", typeof(RectTransform), typeof(Image));
                var rc = (RectTransform)go.transform; rc.SetParent(panel, false);
                rc.anchorMin = rc.anchorMax = rc.pivot = new Vector2(1f, 0f); rc.anchoredPosition = new Vector2(-46f, 34f); rc.sizeDelta = new Vector2(26f, 26f);
                var tc = go.GetComponent<Image>(); tc.sprite = EstiloExpedicion.Recurso("Ico/Chevron"); tc.preserveAspect = true; tc.raycastTarget = false;
                var cc = Color.Lerp(EstiloExpedicion.Ocre, EstiloExpedicion.Tinta, 0.35f); cc.a = 0f; tc.color = cc;
                // la ayuda de teclas a la izquierda del chevrón
                tAyuda.alignment = TextAnchor.MiddleRight;
                var ra = tAyuda.rectTransform; ra.anchorMin = ra.anchorMax = ra.pivot = new Vector2(1f, 0f); ra.anchoredPosition = new Vector2(-84f, 30f); ra.sizeDelta = new Vector2(300f, 30f);
                vistas.Add(new Vista { guia = guia, continuar = rc, tContinuar = tc, tTexto = tTexto, tPuntos = tp, franjaArriba = franjaA, franjaAbajo = franjaB });
            }
            if (pista != null)
            {
                var ipis = pista.GetComponent<Image>(); ipis.sprite = EstiloExpedicion.Recurso("Libro/PanelCarbon"); ipis.type = Image.Type.Sliced; ipis.pixelsPerUnitMultiplier = 1.6f; ipis.color = Color.white;
            }
            hechos.Add(guia.nombre);
        }

        /// Texto en tinta sobre el papel: sin la sombra negra (pensada para fondo oscuro).
        static void Tinta(Text t, float alfa)
        {
            var c = EstiloExpedicion.Tinta; c.a = alfa; t.color = c;
            foreach (var s in t.GetComponents<Shadow>()) s.enabled = false;
        }

        static void Caja(RectTransform r, Vector2 pos, Vector2 tam) { r.anchoredPosition = pos; r.sizeDelta = tam; }

        static RectTransform Hijo(Transform raiz, string nombre)
        {
            foreach (Transform h in raiz)
            {
                if (h.name == nombre) return (RectTransform)h;
                if (h.name.StartsWith("GH_")) { var t = h.Find(nombre); if (t != null) return (RectTransform)t; }
            }
            return null;
        }
    }
}
