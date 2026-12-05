using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Guardianes.UI.EstiloLibro.F;
using M = Guardianes.UI.EstiloMenus;

namespace Guardianes.UI
{
    /// <summary>
    /// Menú de inicio armado por código: panorámica del Huaytapallana tomada del propio juego (con el Guardián en
    /// primer plano), título, botones de expedición y la guía visual "Cómo jugar".
    /// Lógica sin cambios: Continuar (si hay partida guardada) · Nueva expedición / Jugar (borra la partida y carga
    /// Zona1_Puna con la pantalla de carga) · Cómo jugar · Logros · Ajustes · Salir · récord · créditos.
    /// </summary>
    public class MenuInicio : MonoBehaviour
    {
        public string primeraEscena = "Zona1_Puna";
        GameObject panelAyuda; Button primero, bAyuda, bAjustes, bVolverAyuda;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Time.timeScale = 1f;
            M.AsegurarEventSystem();
            var cv = M.Lienzo("UI_Menu", 0).transform;

            // fondo: panorámica del juego con acercamiento lento (FondoMenu)
            var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(RawImage)); var rf = (RectTransform)fondo.transform; rf.SetParent(cv, false);
            rf.anchorMin = Vector2.zero; rf.anchorMax = Vector2.one; rf.offsetMin = rf.offsetMax = Vector2.zero;
            fondo.GetComponent<RawImage>().raycastTarget = false;
            fondo.AddComponent<FondoMenu>();
            M.Vineta(cv, 0.5f);
            M.DegradadoInferior(cv, 230f, 0.7f);

            Titulo(cv);
            Botones(cv);

            // créditos (mismo contenido; se agregan las tipografías nuevas, también OFL)
            M.Texto(cv, "Universidad Continental · Mandujano Coronel, Gean Carlos · Jumpa Fierro, Jhovani Salvador · ODS 13 Acción por el clima · Música y sonido originales · Tipografías Inter, Lora y Cinzel (OFL)",
                F.Sans, 17f, M.A(M.Crema, 0.82f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1800f, 28f));
            var ayudaNav = M.Texto(cv, "<b>Intro</b> / <b>A</b>  elegir     <b>Esc</b> / <b>B</b>  volver", F.Sans, 16f, M.A(M.Crema, 0.62f),
                new Vector2(1f, 0f), new Vector2(-40f, 64f), new Vector2(520f, 24f), TextAlignmentOptions.MidlineRight);
            ayudaNav.rectTransform.pivot = new Vector2(1f, 0.5f);

            ConstruirAyuda(cv);
            panelAyuda.SetActive(false);
            StartCoroutine(SeleccionInicial());
        }

        IEnumerator SeleccionInicial() { yield return null; yield return null; M.Seleccionar(primero.gameObject); }

        void Update()
        {
            if (panelAyuda != null && panelAyuda.activeSelf && !PanelAjustes.EstaAbierto && M.Volver()) CerrarAyuda();
        }

        // ------------------------------------------------------------------ título
        void Titulo(Transform cv)
        {
            var r = M.Caja(cv, "Titulo", new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1260f, 300f));
            var montes = EstiloLibro.S("Ilus/Montanas");
            if (montes != null) { var im = M.Img(r, montes, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(300f, 90f), M.A(M.Crema, 0.92f)); im.preserveAspect = true; }
            M.Img(r, M.S("CintaTitulo"), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1320f, 320f), Color.white);
            var t1 = M.Texto(r, "GUARDIANES DEL", F.Grabado, 40f, M.Crema, new Vector2(0.5f, 0.5f), new Vector2(0f, 74f), new Vector2(1100f, 50f));
            t1.characterSpacing = 14f;
            var t2 = M.Texto(r, "HUAYTAPALLANA", F.Grabado, 104f, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(1200f, 120f));
            t2.enableWordWrapping = false; t2.characterSpacing = 3f;
            t2.enableVertexGradient = true; t2.colorGradient = new VertexGradient(new Color(1f, 0.97f, 0.88f), new Color(1f, 0.97f, 0.88f), M.Oro, M.Oro);
            M.Img(r, M.S("Ornamento"), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(860f, 62f), Color.white);
            var et = r.gameObject.AddComponent<EntradaSuave>(); et.desde = new Vector2(0f, 36f); et.duracion = 0.8f;

            var sub = M.Texto(r, "Sube al apu de los huancas, descubre por qué se va su hielo y ayúdalo a respirar.", F.Cursiva, 24f, M.A(M.Crema, 0.95f),
                              new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(1060f, 40f));
            sub.enableWordWrapping = false;
        }

        // ------------------------------------------------------------------ botones
        void Botones(Transform cv)
        {
            bool hayGuardada = Guardianes.Recorrido.PartidaGuardada.Hay;
            var col = M.Caja(cv, "Botones", new Vector2(1f, 0.5f), new Vector2(-380f, -96f), new Vector2(560f, 620f));
            var lista = new List<Selectable>();
            float y = 196f; const float paso = 86f; int i = 0;

            // tejido andino colgando junto al botón principal (decoración)
            var tejido = M.Img(col, M.S("Tejido"), new Vector2(0.5f, 0.5f), new Vector2(298f, y - 112f), new Vector2(50f, 250f), Color.white);
            tejido.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 2.5f);

            Button Agregar(string texto, string icono, UnityEngine.Events.UnityAction a, bool principal = false, string sub = null)
            {
                var b = M.Boton(col, texto, icono, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(540f, 76f), a, principal, 29f, sub);
                var e = b.gameObject.AddComponent<EntradaSuave>(); e.desde = new Vector2(70f, 0f); e.retraso = 0.25f + 0.07f * i;
                lista.Add(b); y -= paso; i++; return b;
            }

            if (hayGuardada)
                primero = Agregar("Continuar", "Continuar", () => Guardianes.Recorrido.PartidaGuardada.Continuar(), true, Guardianes.Recorrido.PartidaGuardada.Resumen());
            var bJugar = Agregar(hayGuardada ? "Nueva expedición" : "Jugar", "Jugar", () =>
            {
                Guardianes.Recorrido.PartidaGuardada.Borrar();
                Guardianes.Recorrido.ContinuidadPartida.Reiniciar();
                PantallaCarga.Cargar(primeraEscena);
            }, !hayGuardada);
            if (primero == null) primero = bJugar;
            bAyuda = Agregar("Cómo jugar", "Libro", AbrirAyuda);
            Agregar("Logros   " + Logros.Conseguidos + " / " + Logros.Todos.Length, "Logros", () => Logros.AbrirPanel());
            bAjustes = Agregar("Ajustes", "Ajustes", () => PanelAjustes.Abrir(() => M.Seleccionar(bAjustes.gameObject)));
            Agregar("Salir", "Salir", () => Application.Quit());
            tejido.transform.SetAsFirstSibling();
            M.Encadenar(lista);

            // récord (estrellas dibujadas, sin depender de glifos)
            int recEst = PlayerPrefs.GetInt("record_estrellas", 0);
            if (recEst > 0)
            {
                float recInd = PlayerPrefs.GetFloat("record_indice", 0f);
                var rec = M.Caja(col, "Record", new Vector2(0.5f, 0.5f), new Vector2(0f, y + 18f), new Vector2(540f, 40f));
                M.Img(rec, EstiloExpedicion.Velo, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 44f), new Color(0.03f, 0.08f, 0.1f, 0.55f), true);
                var tr = M.Texto(rec, "Récord", F.SansNegrita, 18f, M.Oro, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(80f, 30f), TextAlignmentOptions.MidlineLeft);
                tr.rectTransform.pivot = new Vector2(0f, 0.5f);
                for (int k = 0; k < 3; k++)
                    M.Img(rec, EstiloExpedicion.Recurso("Hud/Estrella"), new Vector2(0f, 0.5f), new Vector2(110f + k * 24f, 0f), new Vector2(22f, 22f), k < recEst ? M.Oro : M.A(Color.white, 0.25f)).preserveAspect = true;
                var ti = M.Texto(rec, "Puntaje de conservación " + recInd.ToString("0") + " / 100  ·  " + Dificultad.Nombre.ToLowerInvariant(),
                                 F.Sans, 17f, M.A(M.Crema, 0.9f), new Vector2(0f, 0.5f), new Vector2(192f, 0f), new Vector2(340f, 30f), TextAlignmentOptions.MidlineLeft);
                ti.rectTransform.pivot = new Vector2(0f, 0.5f); ti.enableWordWrapping = false;
                rec.gameObject.AddComponent<EntradaSuave>().retraso = 0.8f;
            }
        }

        // ------------------------------------------------------------------ cómo jugar
        void AbrirAyuda() { panelAyuda.SetActive(true); StartCoroutine(SeleccionarLuego(bVolverAyuda)); }
        void CerrarAyuda() { panelAyuda.SetActive(false); M.Seleccionar(bAyuda.gameObject); }
        IEnumerator SeleccionarLuego(Button b) { yield return null; M.Seleccionar(b.gameObject); }

        void ConstruirAyuda(Transform cv)
        {
            var raiz = M.Pleno(cv, "ComoJugar"); panelAyuda = raiz.gameObject;
            var velo = raiz.gameObject.AddComponent<Image>(); velo.color = new Color(0.02f, 0.05f, 0.06f, 0.86f);
            var libro = M.Libro(raiz, new Vector2(1500f, 860f), out var izq, out var der);
            libro.anchoredPosition = new Vector2(0f, 30f);
            libro.gameObject.AddComponent<AparecerUI>().desde = new Vector2(0f, -40f);
            float pw = izq.sizeDelta.x;

            // ---------- página izquierda: la expedición
            M.Encabezado(izq, "Brujula", "Cómo jugar");
            var tex = Resources.Load<Texture2D>("Fondos/Menu");
            if (tex != null)
            {
                var sp = Sprite.Create(tex, new Rect(180f, 170f, 1000f, 760f), new Vector2(0.5f, 0.5f), 100f);
                sp.name = "Expedicion";
                EstiloLibro.Foto(izq, sp, new Vector2(250f, -256f), new Vector2(370f, 280f), -3f, true);
            }
            var lema = M.Texto(izq, "Explora, descubre\ny cuida el\nHuaytapallana.", F.Cursiva, 25f, EstiloLibro.Sepia, new Vector2(0f, 1f),
                               new Vector2(pw - 230f, -200f), new Vector2(180f, 120f), TextAlignmentOptions.MidlineLeft);
            lema.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);

            M.Seccion(izq, "TU EXPEDICIÓN", new Vector2(54f, -432f), pw - 108f);
            var pasos = new (string ico, string txt)[]
            {
                ("Hablar", "Habla con los guías"), ("Lupa", "Descubre los lugares"), ("Ico/Hoja", "Aprende sobre las especies y el ecosistema"),
                ("Residuos", "Recoge y clasifica los residuos"), ("Ico/Pluma", "Completa la investigación de cada zona"), ("Jugar", "Avanza por Puna, Laderas y Glaciar"),
            };
            float cw = (pw - 108f) / 3f;
            for (int k = 0; k < pasos.Length; k++)
            {
                float cx = 54f + cw * (k % 3) + cw * 0.5f, cy = -490f - (k / 3) * 128f;
                var sp = pasos[k].ico.StartsWith("Ico/") ? EstiloLibro.S(pasos[k].ico) : M.Ico(pasos[k].ico);
                var ic = M.Img(izq, sp, new Vector2(0f, 1f), new Vector2(cx, cy), new Vector2(46f, 46f), k == 3 ? M.Bofedal : k == 5 ? M.Terracota : M.TealProfundo);
                ic.preserveAspect = true;
                var n = M.Img(izq, EstiloExpedicion.Disco, new Vector2(0f, 1f), new Vector2(cx - 34f, cy + 20f), new Vector2(26f, 26f), M.Oro);
                M.Texto(n.rectTransform, (k + 1).ToString(), F.SansNegrita, 15f, EstiloLibro.Tinta, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(26f, 26f));
                var tp = M.Texto(izq, pasos[k].txt, F.Texto, 17f, EstiloLibro.Tinta, new Vector2(0f, 1f), new Vector2(cx, cy - 32f), new Vector2(cw - 16f, 48f), TextAlignmentOptions.Top);
                tp.rectTransform.pivot = new Vector2(0.5f, 1f);
                if (k % 3 < 2) M.Img(izq, EstiloLibro.S("Ico/Flecha"), new Vector2(0f, 1f), new Vector2(cx + cw * 0.5f, cy), new Vector2(22f, 22f), M.A(EstiloLibro.Sepia, 0.6f)).preserveAspect = true;
            }

            // ---------- página derecha: controles reales (Jugador/Entrada.cs)
            M.Encabezado(der, "Teclado", "Controles");
            float xk = 54f, xm = 400f; float yk = -122f, ym = -122f;
            void SecK(string s) { M.Seccion(der, s, new Vector2(xk, yk), 320f); yk -= 36f; }
            void FilaK(string[] teclas, string accion, string icono = null)
            {
                float x = xk;
                if (icono != null) { M.Img(der, M.Ico(icono), new Vector2(0f, 1f), new Vector2(x + 18f, yk), new Vector2(34f, 34f), EstiloLibro.Sepia).preserveAspect = true; x += 40f; }
                foreach (var tk in teclas) { var r = M.Tecla(der, tk, new Vector2(0f, 1f), new Vector2(x, yk), 34f); x += r.sizeDelta.x + 4f; }
                var t = M.Texto(der, accion, F.Sans, 17f, EstiloLibro.Tinta, new Vector2(0f, 1f), new Vector2(x + 8f, yk), new Vector2(330f - (x - xk), 30f), TextAlignmentOptions.MidlineLeft);
                t.rectTransform.pivot = new Vector2(0f, 0.5f); t.enableWordWrapping = false;
                yk -= 40f;
            }
            SecK("EXPLORACIÓN");
            FilaK(new[] { "W", "A", "S", "D" }, "moverse"); FilaK(new[] { "Shift" }, "correr"); FilaK(new[] { "Espacio" }, "saltar"); FilaK(new string[0], "Mouse: mirar", "Raton");
            yk -= 6f; SecK("INTERACCIÓN");
            FilaK(new[] { "E" }, "recoger / depositar"); FilaK(new[] { "T" }, "hablar"); FilaK(new[] { "J" }, "abrir cuaderno");
            yk -= 6f; SecK("HUD Y MAPA");
            FilaK(new[] { "M" }, "minimapa"); FilaK(new[] { "Tab" }, "indicadores"); FilaK(new[] { "F1" }, "HUD completo (mantener)");
            FilaK(new[] { "F" }, "fotografía"); FilaK(new[] { "Esc" }, "pausa");

            // mando
            M.Img(der, EstiloExpedicion.Velo, new Vector2(0f, 1f), new Vector2(xm + 128f, -400f), new Vector2(300f, 600f), M.A(M.Glaciar, 0.16f), true);
            var im = M.Img(der, M.Ico("Mando"), new Vector2(0f, 1f), new Vector2(xm + 20f, ym), new Vector2(40f, 40f), M.TealProfundo); im.preserveAspect = true;
            M.Seccion(der, "MANDO", new Vector2(xm + 48f, ym), 200f, M.TealProfundo); ym -= 44f;
            void FilaM(System.Func<Vector2, RectTransform> control, string accion)
            {
                control(new Vector2(xm, ym));
                var t = M.Texto(der, accion, F.Sans, 17f, EstiloLibro.Tinta, new Vector2(0f, 1f), new Vector2(xm + 124f, ym), new Vector2(150f, 30f), TextAlignmentOptions.MidlineLeft);
                t.rectTransform.pivot = new Vector2(0f, 0.5f); t.enableWordWrapping = false;
                ym -= 45f;
            }
            Vector2 a = new Vector2(0f, 1f);
            FilaM(p => M.PastillaMando(der, "Izq.", a, p, 36f, "Stick"), "moverse");
            FilaM(p => M.PastillaMando(der, "Der.", a, p, 36f, "Stick"), "mirar");
            FilaM(p => M.PastillaMando(der, "LT / L3", a, p, 36f), "correr");
            FilaM(p => M.BotonMando(der, "A", a, p, 36f), "saltar");
            FilaM(p => M.BotonMando(der, "Y", a, p, 36f), "interactuar");
            FilaM(p => M.BotonMando(der, "X", a, p, 36f), "hablar");
            FilaM(p => M.PastillaMando(der, "Select", a, p, 36f), "cuaderno");
            FilaM(p => M.PastillaMando(der, "Start", a, p, 36f), "pausa");
            FilaM(p => M.PastillaMando(der, "RT", a, p, 36f), "HUD completo");
            FilaM(p => M.PastillaMando(der, "Abajo", a, p, 36f, "Dpad"), "indicadores");

            bVolverAyuda = M.Boton(der, "Volver", "Volver", new Vector2(1f, 0f), new Vector2(-150f, 58f), new Vector2(250f, 64f), CerrarAyuda, false, 24f);
            bVolverAyuda.navigation = new Navigation { mode = Navigation.Mode.None };
        }
    }
}
