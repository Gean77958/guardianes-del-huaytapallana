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
            public DialogoGuia guia; public RectTransform continuar; public Text tContinuar;
            public Text tTexto, tPuntos; public int linea = -1;   // progreso de la conversación (línea que se lee)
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
                v.continuar.anchoredPosition = new Vector2(v.continuar.anchoredPosition.x, 22f + 4f * Mathf.Sin(Time.unscaledTime * 3f));
                if (v.guia.Hablando) ActualizarPuntos(v);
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
            var fondo = panel.GetComponent<Image>();
            EstiloExpedicion.Placa(fondo, EstiloExpedicion.CremaPapel, false);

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
                    EstiloExpedicion.Placa(h.GetComponent<Image>(), propio, false);
                    var rm = (RectTransform)h; rm.anchoredPosition = new Vector2(30f, 34f); rm.sizeDelta = new Vector2(232f, 232f);
                    var foto = rm.Find("Retrato") as RectTransform; if (foto != null) foto.sizeDelta = new Vector2(222f, 222f);
                }
            }
            // veladura baja: el diálogo pasa a primer plano sin tapar el paisaje (Firewatch: el mundo sigue ahí)
            var vel = new GameObject("Veladura_Dialogo", typeof(RectTransform), typeof(Image));
            var rv = (RectTransform)vel.transform; rv.SetParent(panel.parent, false); rv.SetAsFirstSibling();
            rv.anchorMin = new Vector2(0f, 0f); rv.anchorMax = new Vector2(1f, 0f); rv.pivot = new Vector2(0.5f, 0f);
            rv.anchoredPosition = Vector2.zero; rv.sizeDelta = new Vector2(0f, 520f);
            var iv = vel.GetComponent<Image>(); iv.sprite = EstiloExpedicion.Degradado; iv.type = Image.Type.Simple; iv.color = new Color(0.05f, 0.04f, 0.03f, 0.55f); iv.raycastTarget = false;
            if (textos.Count >= 4)
            {
                Text tNombre = textos[0], tRol = textos[1], tTexto = textos[2], tAyuda = textos[3];

                // pestaña del nombre sobre el borde superior, con el color del personaje
                var pest = new GameObject("Pestana_Nombre", typeof(RectTransform), typeof(Image));
                var rp = (RectTransform)pest.transform; rp.SetParent(panel, false);
                rp.anchorMin = rp.anchorMax = new Vector2(0f, 1f); rp.pivot = new Vector2(0f, 0.5f);
                tNombre.fontSize = GestorHUD.TMedio;
                float ancho = Mathf.Max(140f, tNombre.preferredWidth + 40f);
                rp.anchoredPosition = new Vector2(284f, 0f); rp.sizeDelta = new Vector2(ancho, 40f);
                EstiloExpedicion.Placa(pest.GetComponent<Image>(), Color.Lerp(propio, EstiloExpedicion.Tinta, 0.35f), false);
                var rn = tNombre.rectTransform; rn.SetParent(rp, false);
                rn.anchorMin = Vector2.zero; rn.anchorMax = Vector2.one; rn.offsetMin = rn.offsetMax = Vector2.zero; rn.pivot = new Vector2(0.5f, 0.5f);
                tNombre.alignment = TextAnchor.MiddleCenter; tNombre.color = EstiloExpedicion.Crema;

                Tinta(tRol, 0.62f); tRol.fontSize = GestorHUD.TPequeno;
                Caja(tRol.rectTransform, new Vector2(292f, -32f), new Vector2(880f, 22f));
                // línea de unos 65–70 caracteres (más cómoda que los ~85 de antes) y algo más de interlineado
                Tinta(tTexto, 1f); tTexto.fontSize = GestorHUD.TMedio; tTexto.lineSpacing = 1.18f;
                Caja(tTexto.rectTransform, new Vector2(292f, -64f), new Vector2(760f, 140f));
                Tinta(tAyuda, 0.5f); tAyuda.fontSize = GestorHUD.TPequeno;

                // progreso de la conversación, abajo a la izquierda del texto
                var gp = new GameObject("Progreso_Conversacion", typeof(RectTransform), typeof(Text));
                var rpp = (RectTransform)gp.transform; rpp.SetParent(panel, false);
                rpp.anchorMin = rpp.anchorMax = rpp.pivot = new Vector2(0f, 0f); rpp.anchoredPosition = new Vector2(292f, 18f); rpp.sizeDelta = new Vector2(500f, 24f);
                var tp = gp.GetComponent<Text>(); tp.font = GestorFuente.Fuente(false); tp.fontSize = GestorHUD.TPequeno; tp.raycastTarget = false;
                var cp = Color.Lerp(propio, EstiloExpedicion.Tinta, 0.35f); cp.a = 0.8f; tp.color = cp;

                // ▼ continuar (abajo a la derecha, junto a la ayuda de teclas)
                var go = new GameObject("Continuar", typeof(RectTransform), typeof(Text));
                var rc = (RectTransform)go.transform; rc.SetParent(panel, false);
                rc.anchorMin = rc.anchorMax = rc.pivot = new Vector2(1f, 0f); rc.anchoredPosition = new Vector2(-28f, 22f); rc.sizeDelta = new Vector2(30f, 30f);
                var tc = go.GetComponent<Text>(); tc.font = GestorFuente.Fuente(true); tc.fontSize = GestorHUD.TMedio; tc.text = "▼";
                tc.alignment = TextAnchor.MiddleCenter; tc.raycastTarget = false;
                var cc = Color.Lerp(propio, EstiloExpedicion.Tinta, 0.3f); cc.a = 0f; tc.color = cc;
                // la ayuda de teclas a la izquierda del ▼
                tAyuda.rectTransform.anchoredPosition = new Vector2(tAyuda.rectTransform.anchoredPosition.x - 36f, tAyuda.rectTransform.anchoredPosition.y);
                vistas.Add(new Vista { guia = guia, continuar = rc, tContinuar = tc, tTexto = tTexto, tPuntos = tp });
            }
            if (pista != null) EstiloExpedicion.Placa(pista.GetComponent<Image>(), EstiloExpedicion.Tierra);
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
