using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// <summary>
    /// Cuaderno de expedición: la vista de la bitácora (tecla J) en la Puna de prueba (solo Carlos_ArtTest).
    ///
    /// Bitacora (compartida con las escenas principales) NO se toca: sigue atendiendo la J, bloqueando el movimiento,
    /// mostrando el cursor, sonando y guardando los lugares de cada zona para la partida. Aquí solo se oculta su lienzo
    /// y, mientras está abierta, se muestra este cuaderno con los datos reales de la escena, en tres secciones:
    ///   · EXPEDICIÓN: la ruta de las tres paradas (restaurada / en curso / por abrir), la salud del Huaytapallana y
    ///     los totales (lugares, residuos bien clasificados, especies registradas).
    ///   · OBJETIVOS: qué hacer ahora (el mismo objetivo que el rumbo), las cuatro tareas de la parada activa y el
    ///     avance que ya se lleva en las demás.
    ///   · DESCUBRIMIENTOS: los lugares (dato, cifra y fuente, como la bitácora) y las especies de la guía.
    /// No crea datos: lee SectoresZona, PuntoInfo, IndiceSalud, RumboExpedicion y GuiaEspecies (esta última en solo
    /// lectura, como ya hace GestorHUD para contar especies). Se rehace al abrir y al cambiar de sección, no cada frame.
    /// Secciones: clic en las pestañas o ← / →. Cerrar: J (como siempre).
    /// </summary>
    public class CuadernoExpedicion : MonoBehaviour
    {
        public const string Escena = "Carlos_ArtTest";
        static readonly string[] Secciones = { "EXPEDICIÓN", "OBJETIVOS", "DESCUBRIMIENTOS" };
        static readonly string[] IconosSeccion = { "Parada", "Lugar", "Observar" };

        static readonly Vector2 PosContenido = new Vector2(60f, -112f);   // bajo el título de la página
        /// <summary>Hay un cuaderno abierto en la escena (RumboExpedicion lo comunica al HUD para que se oculte).</summary>
        public static bool AbiertoAhora { get; private set; }

        GameObject raizBitacora; Canvas lienzoBitacora;
        GameObject ui; CanvasGroup gFondo, gCuaderno, gContenido;
        RectTransform cuaderno, contenido; Text tTituloPagina;
        readonly List<(Image barra, Text etiqueta, Image icono)> pestanas = new List<(Image, Text, Image)>();
        int seccion; bool abierto; float tAbrir, tSeccion = 1f;
        float proximaBusqueda;

        /// <summary>El cuaderno está a la vista y la sección actual (para las pruebas).</summary>
        public bool Abierto => abierto;
        public int Seccion => seccion;
        public string TextoPagina { get; private set; } = "";

        // ------------------------------------------------------------------ arranque (solo Carlos_ArtTest)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            if (SceneManager.GetActiveScene().name != Escena) return;
            if (FindFirstObjectByType<CuadernoExpedicion>() != null) return;
            new GameObject("CuadernoExpedicion (runtime)").AddComponent<CuadernoExpedicion>();
        }

        void Start() { Construir(); ui.SetActive(false); }

        // ------------------------------------------------------------------ bucle: sigue el estado de la Bitácora
        void LateUpdate()
        {
            if (raizBitacora == null)
            {
                if (Time.unscaledTime < proximaBusqueda) return;
                proximaBusqueda = Time.unscaledTime + 0.5f;
                var b = FindFirstObjectByType<Bitacora>();
                var t = b != null ? b.transform.Find("UI_Bitacora") : null;
                if (t == null) return;
                raizBitacora = t.gameObject;
                lienzoBitacora = t.GetComponent<Canvas>();
            }
            if (lienzoBitacora != null && lienzoBitacora.enabled) lienzoBitacora.enabled = false;   // su vista la sustituye el cuaderno

            bool debe = raizBitacora.activeSelf;
            if (debe && !abierto) Abrir();
            else if (!debe && abierto) Cerrar();
            if (!abierto) return;

#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && k.rightArrowKey.wasPressedThisFrame) IrA((seccion + 1) % Secciones.Length);
            if (k != null && k.leftArrowKey.wasPressedThisFrame) IrA((seccion + Secciones.Length - 1) % Secciones.Length);
#endif
            // entrada (0,3 s) y cambio de sección (0,25 s), con tiempo sin escala
            float dt = Time.unscaledDeltaTime;
            tAbrir = Mathf.Min(1f, tAbrir + dt / 0.3f);
            float e = 1f - Mathf.Pow(1f - tAbrir, 3f);
            gFondo.alpha = e; gCuaderno.alpha = e;
            cuaderno.anchoredPosition = new Vector2(0f, -30f * (1f - e));
            tSeccion = Mathf.Min(1f, tSeccion + dt / 0.25f);
            float s = 1f - Mathf.Pow(1f - tSeccion, 3f);
            gContenido.alpha = s;
            contenido.anchoredPosition = PosContenido + new Vector2(24f * (1f - s), 0f);
        }

        void Abrir()
        {
            abierto = AbiertoAhora = true; tAbrir = 0f; ui.SetActive(true);
            IrA(seccion, false);
        }

        void Cerrar() { abierto = AbiertoAhora = false; ui.SetActive(false); }

        void OnDestroy() { AbiertoAhora = false; }

        void IrA(int i, bool sonar = true)
        {
            seccion = i; tSeccion = 0f;
            if (sonar) Guardianes.Audio.GestorAudio.Sfx("ui_click", 0.5f, 0f);
            for (int p = 0; p < pestanas.Count; p++)
            {
                bool activa = p == seccion;
                pestanas[p].barra.color = activa ? EstiloExpedicion.Ocre : Color.clear;
                pestanas[p].etiqueta.color = activa ? EstiloExpedicion.Crema : new Color(1f, 1f, 1f, 0.5f);
                pestanas[p].icono.color = activa ? EstiloExpedicion.Ocre : new Color(1f, 1f, 1f, 0.45f);
            }
            for (int c = contenido.childCount - 1; c >= 0; c--) Destroy(contenido.GetChild(c).gameObject);
            tTituloPagina.text = Secciones[seccion];
            var sb = new System.Text.StringBuilder();
            if (seccion == 0) PaginaExpedicion(sb);
            else if (seccion == 1) PaginaObjetivos(sb);
            else PaginaDescubrimientos(sb);
            TextoPagina = Secciones[seccion] + "\n" + sb;
        }

        // ------------------------------------------------------------------ páginas
        static Color EnPapel(Color c) => Color.Lerp(c, EstiloExpedicion.Tinta, 0.35f);   // los colores de estado, legibles sobre crema
        static Color TintaA(float a) { var c = EstiloExpedicion.Tinta; c.a = a; return c; }

        void PaginaExpedicion(System.Text.StringBuilder sb)
        {
            var z = SectoresZona.Instancia;
            if (z == null || z.sectores == null) { T(contenido, "Sin datos de expedición en esta escena.", 20, false, TintaA(0.6f), 0, -10, 800); return; }
            var activa = z.ParadaActiva;
            string lead = activa != null ? "Parada " + z.NumeroParada(activa) + " de " + z.sectores.Length + "  ·  " + activa.nombre : "Expedición completa: las " + z.sectores.Length + " paradas restauradas";
            T(contenido, lead, 26, true, EstiloExpedicion.Tinta, 0, -6, 860); sb.AppendLine(lead);
            T(contenido, "La ruta de la Puna, de la apacheta al mirador del apu", 16, false, TintaA(0.6f), 0, -42, 860);

            // ruta: tres nodos unidos por el sendero
            float y = -150f, x0 = 110f, paso = 330f;
            for (int i = 0; i < z.sectores.Length; i++)
            {
                var s = z.sectores[i];
                float x = x0 + i * paso;
                // tramo de sendero hasta la parada siguiente (entre los dos nodos)
                if (i < z.sectores.Length - 1) Img(contenido, null, new Vector2(x + paso * 0.5f, y), new Vector2(paso - 90f, 3f), TintaA(s.completo ? 0.45f : 0.18f), false);
                int hechas = Tareas(s);
                bool restaurada = s.completo, enCurso = s == activa;
                var disco = Img(contenido, EstiloExpedicion.Disco, new Vector2(x, y), new Vector2(68f, 68f),
                    restaurada ? EnPapel(EstiloExpedicion.Ichu) : enCurso ? new Color(EstiloExpedicion.Ocre.r, EstiloExpedicion.Ocre.g, EstiloExpedicion.Ocre.b, 0.22f) : TintaA(0.08f), true);
                Img(contenido, EstiloExpedicion.Anillo, new Vector2(x, y), new Vector2(74f, 74f), restaurada ? EnPapel(EstiloExpedicion.Ichu) : enCurso ? EnPapel(EstiloExpedicion.Ocre) : TintaA(0.25f), true);
                Img(contenido, EstiloExpedicion.Icono("Parada"), new Vector2(x, y), new Vector2(34f, 34f), restaurada ? EstiloExpedicion.Crema : enCurso ? EnPapel(EstiloExpedicion.Ocre) : TintaA(0.35f), true);
                var tn = T(contenido, s.nombre, 18, true, TintaA(enCurso || restaurada ? 1f : 0.55f), x - 150f, y - 50f, 300); tn.alignment = TextAnchor.UpperCenter;
                string estado = restaurada ? "Restaurada" : enCurso ? "En curso  ·  " + hechas + " de 4 tareas" : (hechas > 0 ? "Por abrir  ·  " + hechas + " de 4 ya listas" : "Por abrir");
                var te = T(contenido, estado, 16, false, restaurada ? EnPapel(EstiloExpedicion.Ichu) : TintaA(0.6f), x - 150f, y - 74f, 300); te.alignment = TextAnchor.UpperCenter;
                sb.AppendLine(s.nombre + ": " + estado);
            }

            // salud del Huaytapallana
            var ind = IndiceSalud.Instancia;
            if (ind != null)
            {
                float v = ind.Valor;
                T(contenido, "SALUD DEL HUAYTAPALLANA", 16, true, TintaA(0.55f), 0, -300, 600);
                string sv = PulsoHuaytapallana.NombreEstado(v) + "   " + (Mathf.Floor(v * 10f) / 10f).ToString("0.#") + " / 100";
                T(contenido, sv, 26, true, EnPapel(PulsoHuaytapallana.ColorDe(v)), 0, -322, 600); sb.AppendLine("Salud: " + sv);
                Img(contenido, null, new Vector2(0f, -370f), new Vector2(600f, 10f), TintaA(0.12f), false).rectTransform.pivot = new Vector2(0f, 0.5f);
                var rr = Img(contenido, null, new Vector2(0f, -370f), new Vector2(600f * v / 100f, 10f), EnPapel(PulsoHuaytapallana.ColorDe(v)), false); rr.rectTransform.pivot = new Vector2(0f, 0.5f);
                for (int m = 1; m <= 3; m++) Img(contenido, null, new Vector2(600f * m / 4f, -370f), new Vector2(2f, 14f), TintaA(0.4f), false);
                T(contenido, "Sube al recoger y clasificar bien los residuos y al restaurar paradas; baja con los errores y la basura junto a la laguna.", 16, false, TintaA(0.6f), 0, -386, 880);
            }

            // totales
            int lugares = 0, lugaresTot = 0, bien = 0, bienTot = 0;
            foreach (var s in z.sectores) { lugares += s.HitosVistos; lugaresTot += s.HitosTotal; bien += s.ResiduosBien; bienTot += s.ResiduosTotal; }
            Estadistica(0, lugares + " / " + lugaresTot, "lugares descubiertos", "Lugar");
            Estadistica(1, bien + " / " + bienTot, "residuos bien clasificados", "Acopio");
            Estadistica(2, GuiaEspecies.Registradas + " / " + Especies().Count, "especies registradas", "Observar");
            sb.AppendLine("Lugares " + lugares + "/" + lugaresTot + " | Bien clasificados " + bien + "/" + bienTot + " | Especies " + GuiaEspecies.Registradas);
        }

        void Estadistica(int i, string cifra, string que, string icono)
        {
            float x = i * 300f, y = -470f;
            Img(contenido, EstiloExpedicion.Icono(icono), new Vector2(x + 18f, y - 22f), new Vector2(30f, 30f), EnPapel(EstiloExpedicion.Ocre), true);
            T(contenido, cifra, 30, true, EstiloExpedicion.Tinta, x + 46f, y - 2f, 240);
            T(contenido, que, 16, false, TintaA(0.6f), x + 46f, y - 40f, 240);
        }

        void PaginaObjetivos(System.Text.StringBuilder sb)
        {
            var z = SectoresZona.Instancia;
            var rumbo = z != null ? z.GetComponent<RumboExpedicion>() : null;
            T(contenido, "AHORA", 16, true, EnPapel(EstiloExpedicion.Ocre), 0, -4, 300);
            string obj = rumbo != null && !string.IsNullOrEmpty(rumbo.Objetivo) ? rumbo.Objetivo : (z != null && z.ParadaActiva == null ? "Expedición completa: sigue el sendero hacia la salida" : "Explora la Puna");
            string tipo = rumbo != null && !string.IsNullOrEmpty(rumbo.Tipo) ? rumbo.Tipo : "Parada";
            Img(contenido, EstiloExpedicion.Icono(tipo), new Vector2(18f, -46f), new Vector2(32f, 32f), EnPapel(EstiloExpedicion.Ocre), true);
            T(contenido, obj, 26, true, EstiloExpedicion.Tinta, 46, -30, 820); sb.AppendLine("Ahora: " + obj);
            if (z == null || z.sectores == null) return;

            var s = z.ParadaActiva ?? z.sectores[z.sectores.Length - 1];
            T(contenido, "PARADA " + z.NumeroParada(s) + "  ·  " + s.nombre.ToUpperInvariant(), 18, true, EstiloExpedicion.Tinta, 0, -96, 860);
            bool condor = s.especie == EspecieSector.Condor;
            Tarea(0, "Lugar", "Descubrir los lugares de la parada", s.HitosVistos, s.HitosTotal, sb);
            Tarea(1, "Residuo", "Recoger los residuos de la parada", s.ResiduosRecogidos, s.ResiduosTotal, sb);
            Tarea(2, "Acopio", "Clasificarlos bien en un acopio", s.ResiduosBien, s.ResiduosTotal, sb);
            Tarea(3, "Observar", "Observar: " + SectoresZona.Nombre(s.especie).ToLowerInvariant() + (condor ? " (en el cielo, mantén E)" : ""), s.EspecieOk ? 1 : 0, 1, sb);

            float y = -96f - 30f - 4 * 56f - 26f;
            T(contenido, "LAS DEMÁS PARADAS", 16, true, TintaA(0.55f), 0, y, 600);
            y -= 26f;
            foreach (var o in z.sectores)
            {
                if (o == s) continue;
                string est = o.completo ? "restaurada" : Tareas(o) + " de 4 tareas listas";
                T(contenido, o.nombre, 18, true, TintaA(o.completo ? 1f : 0.7f), 0, y, 420);
                T(contenido, est, 18, false, o.completo ? EnPapel(EstiloExpedicion.Ichu) : TintaA(0.6f), 430, y, 420);
                sb.AppendLine(o.nombre + ": " + est);
                y -= 28f;
            }
            T(contenido, "Lo que hagas en otra parada se conserva; el rumbo te guía por orden: Pampa, Laguna y Mirador.", 16, false, TintaA(0.55f), 0, y - 8f, 880);
        }

        void Tarea(int i, string icono, string texto, int hecho, int total, System.Text.StringBuilder sb)
        {
            float y = -96f - 30f - i * 56f;
            bool ok = total > 0 && hecho >= total;
            Img(contenido, null, new Vector2(430f, y - 50f), new Vector2(880f, 1f), TintaA(0.1f), false);
            Img(contenido, EstiloExpedicion.Icono(icono), new Vector2(18f, y - 24f), new Vector2(28f, 28f), ok ? EnPapel(EstiloExpedicion.Ichu) : EnPapel(EstiloExpedicion.Ocre), true);
            T(contenido, texto, 20, !ok, TintaA(ok ? 0.5f : 1f), 46, y - 12f, 640);
            string cifra = total > 1 ? hecho + " / " + total : (ok ? "" : "pendiente");
            var tc = T(contenido, ok ? (cifra.Length > 0 ? cifra + "   ✓" : "✓  hecho") : cifra, 20, true, ok ? EnPapel(EstiloExpedicion.Ichu) : EstiloExpedicion.Tinta, 640, y - 12f, 220);
            tc.alignment = TextAnchor.UpperRight;
            sb.AppendLine((ok ? "[x] " : "[ ] ") + texto + " " + cifra);
        }

        void PaginaDescubrimientos(System.Text.StringBuilder sb)
        {
            var z = SectoresZona.Instancia;
            // lugares, agrupados por parada (la misma información que la bitácora: título, cifra, dato y fuente)
            int vistos = 0, total = 0;
            if (z != null && z.sectores != null) foreach (var s in z.sectores) { vistos += s.HitosVistos; total += s.HitosTotal; }
            T(contenido, "LUGARES   " + vistos + " / " + total, 16, true, EnPapel(EstiloExpedicion.Ocre), 0, -4, 420);
            float y = -30f;
            if (z != null && z.sectores != null)
                foreach (var s in z.sectores)
                {
                    T(contenido, s.nombre.ToUpperInvariant(), 16, true, TintaA(0.5f), 0, y, 420); y -= 22f;
                    foreach (var h in s.hitos)
                    {
                        if (h == null) continue;
                        if (h.descubierto)
                        {
                            T(contenido, h.titulo, 18, true, EstiloExpedicion.Tinta, 0, y, 300);
                            var tc = T(contenido, h.cifra, 18, true, EnPapel(EstiloExpedicion.Ocre), 300, y, 130); tc.alignment = TextAnchor.UpperRight;
                            var tx = T(contenido, h.texto, 16, false, TintaA(0.7f), 0, y - 22f, 430);
                            tx.verticalOverflow = VerticalWrapMode.Truncate; tx.rectTransform.sizeDelta = new Vector2(430f, 40f);
                            // la fuente en su propia línea: los datos del juego son verificados y deben citarla
                            if (!string.IsNullOrEmpty(h.fuente))
                            {
                                var tf = T(contenido, "Fuente: " + h.fuente, 16, false, TintaA(0.45f), 0, y - 62f, 430);
                                tf.verticalOverflow = VerticalWrapMode.Truncate; tf.horizontalOverflow = HorizontalWrapMode.Overflow; tf.rectTransform.sizeDelta = new Vector2(430f, 20f);
                                tf.fontStyle = FontStyle.Italic;
                            }
                            y -= 86f; sb.AppendLine("Lugar: " + h.titulo + " (" + h.fuente + ")");
                        }
                        else { T(contenido, "Lugar por descubrir", 18, false, TintaA(0.35f), 0, y, 430); y -= 26f; }
                    }
                    y -= 4f;
                }

            // especies de la guía
            var esp = Especies();
            T(contenido, "ESPECIES   " + GuiaEspecies.Registradas + " / " + esp.Count, 16, true, EnPapel(EstiloExpedicion.Ocre), 470, -4, 420);
            float ye = -30f;
            foreach (var e in esp)
            {
                if (e.vista)
                {
                    T(contenido, e.nombre, 18, true, EstiloExpedicion.Tinta, 470, ye, 420);
                    T(contenido, e.cientifico, 16, false, TintaA(0.55f), 470, ye - 22f, 420).fontStyle = FontStyle.Italic;
                    var tx = T(contenido, e.dato, 16, false, TintaA(0.7f), 470, ye - 42f, 420);
                    tx.verticalOverflow = VerticalWrapMode.Truncate; tx.rectTransform.sizeDelta = new Vector2(420f, 60f);
                    ye -= 108f; sb.AppendLine("Especie: " + e.nombre);
                }
                else
                {
                    T(contenido, "Especie por registrar", 18, false, TintaA(0.35f), 470, ye, 420);
                    T(contenido, "Acércate a observarla para anotarla aquí.", 16, false, TintaA(0.3f), 470, ye - 22f, 420);
                    ye -= 54f;
                }
            }
        }

        // ------------------------------------------------------------------ datos
        static int Tareas(Sector s) =>
            (s.HitosOk ? 1 : 0) + (s.ResiduosRecogidos >= s.ResiduosTotal ? 1 : 0) + (s.ResiduosOk ? 1 : 0) + (s.EspecieOk ? 1 : 0);

        struct DatoEspecie { public string nombre, cientifico, dato; public bool vista; }

        /// Las especies de la Guía y si ya se registraron (sus listas son privadas: se leen sin modificarlas).
        static List<DatoEspecie> Especies()
        {
            var l = new List<DatoEspecie>();
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var lista = typeof(GuiaEspecies).GetField("especies", bf)?.GetValue(null) as IEnumerable;
            var vistas = typeof(GuiaEspecies).GetField("vistas", bf)?.GetValue(null) as HashSet<string>;
            if (lista == null) return l;
            foreach (var o in lista)
            {
                var t = o.GetType();
                string Campo(string n) => t.GetField(n)?.GetValue(o) as string ?? "";
                l.Add(new DatoEspecie { nombre = Campo("nombre"), cientifico = Campo("cientifico"), dato = Campo("dato"), vista = vistas != null && vistas.Contains(Campo("id")) });
            }
            return l;
        }

        // ------------------------------------------------------------------ construcción
        void Construir()
        {
            ui = new GameObject("UI_CuadernoExpedicion", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            var c = ui.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 61;
            var sc = ui.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            // fondo: el paisaje queda detrás, oscurecido (no se tapa del todo)
            var fondo = Rect(ui.transform, "Fondo", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
            fondo.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.03f, 0.62f);
            gFondo = fondo.gameObject.AddComponent<CanvasGroup>();

            cuaderno = Rect(ui.transform, "Cuaderno", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 860f));
            gCuaderno = cuaderno.gameObject.AddComponent<CanvasGroup>();

            // lomo / tapa: tierra, con el título y las pestañas
            var lomo = Rect(cuaderno, "Lomo", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(330f, 860f));
            lomo.pivot = new Vector2(0f, 0.5f);
            EstiloExpedicion.Placa(lomo.gameObject.AddComponent<Image>(), new Color(EstiloExpedicion.Tierra.r, EstiloExpedicion.Tierra.g, EstiloExpedicion.Tierra.b, 0.97f));
            Img(lomo, EstiloExpedicion.Icono("Parada"), new Vector2(60f, -60f), new Vector2(46f, 46f), EstiloExpedicion.Ocre, true, new Vector2(0f, 1f));
            T(lomo, "CUADERNO DE\nEXPEDICIÓN", 26, true, EstiloExpedicion.Crema, 40, -96, 270).lineSpacing = 0.95f;
            var hud = FindFirstObjectByType<RecorridoHUD>();
            T(lomo, hud != null ? (hud.zona + "\n" + hud.altitud).ToUpperInvariant() : "", 16, true, EstiloExpedicion.Ocre, 40, -166, 270);
            for (int i = 0; i < Secciones.Length; i++) Pestana(lomo, i);
            T(lomo, "J  cerrar\n←  →  secciones", 16, false, new Color(1f, 1f, 1f, 0.45f), 40, -780, 270).lineSpacing = 1.1f;

            // página: papel crema con el título de la sección y su contenido
            var pagina = Rect(cuaderno, "Pagina", new Vector2(0f, 0.5f), new Vector2(322f, 0f), new Vector2(998f, 840f));
            pagina.pivot = new Vector2(0f, 0.5f);
            EstiloExpedicion.Placa(pagina.gameObject.AddComponent<Image>(), EstiloExpedicion.CremaPapel, false);
            tTituloPagina = T(pagina, "", 30, true, EstiloExpedicion.Tinta, 60, -40, 860);
            Img(pagina, null, new Vector2(60f, -88f), new Vector2(80f, 3f), EstiloExpedicion.Ocre, false, new Vector2(0f, 1f)).rectTransform.pivot = new Vector2(0f, 0.5f);
            contenido = Rect(pagina, "Contenido", new Vector2(0f, 1f), PosContenido, new Vector2(880f, 700f));
            contenido.pivot = new Vector2(0f, 1f);
            gContenido = contenido.gameObject.AddComponent<CanvasGroup>();
        }

        void Pestana(RectTransform lomo, int i)
        {
            var r = Rect(lomo, "Pestana_" + i, new Vector2(0f, 1f), new Vector2(0f, -240f - i * 72f), new Vector2(330f, 60f));
            r.pivot = new Vector2(0f, 1f);
            var fondo = r.gameObject.AddComponent<Image>(); fondo.color = new Color(1f, 1f, 1f, 0.001f);   // recibe el clic
            int indice = i;
            r.gameObject.AddComponent<Button>().onClick.AddListener(() => IrA(indice));
            var barra = Img(r, null, new Vector2(0f, -30f), new Vector2(4f, 40f), Color.clear, false, new Vector2(0f, 1f));
            barra.rectTransform.pivot = new Vector2(0f, 0.5f);
            var icono = Img(r, EstiloExpedicion.Icono(IconosSeccion[i]), new Vector2(56f, -30f), new Vector2(26f, 26f), Color.white, true, new Vector2(0f, 1f));
            var t = T(r, Secciones[i], 20, true, Color.white, 84, -18, 240);
            pestanas.Add((barra, t, icono));
        }

        // ------------------------------------------------------------------ piezas
        static RectTransform Rect(Transform padre, string n, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; return r;
        }

        /// Texto anclado arriba a la izquierda del padre (x, y en px desde esa esquina).
        static Text T(Transform padre, string s, int tam, bool negrita, Color c, float x, float y, float ancho)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(ancho, tam * 1.4f);
            var t = go.GetComponent<Text>(); t.font = GestorFuente.Fuente(negrita); t.fontSize = tam; t.color = c; t.text = s; t.supportRichText = true;
            t.fontStyle = negrita && !GestorFuente.TieneNegrita ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.UpperLeft; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        /// Imagen centrada en (x, y) desde la esquina superior izquierda del padre (o el ancla dada).
        static Image Img(Transform padre, Sprite sp, Vector2 pos, Vector2 tam, Color c, bool aspecto, Vector2? ancla = null)
        {
            var go = new GameObject("Imagen", typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = ancla ?? new Vector2(0f, 1f); r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.sprite = sp; im.color = c; im.raycastTarget = false; im.preserveAspect = aspecto;
            return im;
        }
    }
}
