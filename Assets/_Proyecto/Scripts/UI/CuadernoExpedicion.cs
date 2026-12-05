using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Mecanicas;
using Guardianes.Recorrido;
using static Guardianes.UI.EstiloLibro;

namespace Guardianes.UI
{
    /// <summary>
    /// Cuaderno de expedición: la vista de la bitácora (tecla J) en las escenas que admite EstiloExpedicion.EscenaAdmiteExpedicion.
    ///
    /// Bitacora (compartida con las escenas principales) NO se toca: sigue atendiendo la J, bloqueando el movimiento,
    /// mostrando el cursor, sonando y guardando los lugares de cada zona para la partida. Aquí solo se oculta su lienzo
    /// y, mientras está abierta, se muestra este cuaderno con los datos reales de la escena.
    ///
    /// Segunda pasada (dirección de arte): libro abierto de campo, con tapa de cuero cosida, lomo central, dos páginas con
    /// composición propia, pestañas laterales de cuero, rótulos de papel, ilustraciones a tinta, fotografías de campo
    /// (tomadas en el juego) y sellos de registro. Todo el contenido sigue siendo dinámico:
    ///   · EXPEDICIÓN: izquierda, las tres zonas como recorrido (estado real: la actual con su parada; las visitadas con
    ///     los lugares que guarda la Bitácora; el resto, por explorar) y el Puntaje de conservación; derecha, las paradas de
    ///     la zona, los totales y las especies registradas con fotografía.
    ///   · SÍNTESIS: izquierda, el índice de sectores con síntesis y su estado; derecha, el sector elegido: hallazgos,
    ///     tradición, fuentes y la acción REGISTRAR (una sola vez y solo con información y fuente válidas).
    ///   · DESCUBRIMIENTOS: izquierda, los lugares por parada (dato, cifra y fuente); derecha, la ficha de la especie
    ///     elegida y la tira de las siete especies de la guía. Sin fotografía auténtica se muestra un emblema a tinta.
    /// No crea datos: lee SectoresZona, PuntoInfo, IndiceSalud, GuiaEspecies y Bitacora (estas dos en solo lectura).
    /// Secciones: clic en las pestañas o ← / →. Registrar la síntesis: clic en el botón o Intro. Cerrar: J (como siempre).
    /// </summary>
    public class CuadernoExpedicion : MonoBehaviour
    {
        const int PagExpedicion = 0, PagSintesis = 1, PagDescubrimientos = 2;
        static readonly string[] Secciones = { "EXPEDICIÓN", "SÍNTESIS", "DESCUBRIMIENTOS" };
        static readonly string[] Titulos = { "Expedición", "Síntesis", "Descubrimientos" };
        static readonly string[] IconosSeccion = { "Brujula", "Libro", "Hoja" };

        // geometría del libro (lienzo de referencia 1920×1080)
        static readonly Vector2 TamLibro = new Vector2(1440f, 880f);
        static readonly Vector2 TamPagina = new Vector2(676f, 790f);
        const float MargenPag = 54f;

        public static bool AbiertoAhora { get; private set; }

        GameObject raizBitacora; Canvas lienzoBitacora;
        GameObject ui; CanvasGroup gFondo, gCuaderno, gContenido;
        RectTransform cuaderno, contenido, izq, der;
        readonly List<(RectTransform r, Image cuero, Image papel, Image icono, TextMeshProUGUI txt)> pestanas = new List<(RectTransform, Image, Image, Image, TextMeshProUGUI)>();
        readonly List<int> visibles = new List<int> { PagExpedicion, PagSintesis, PagDescubrimientos };
        int seccion; bool abierto; float tAbrir, tSeccion = 1f;
        float proximaBusqueda;
        int sectorSel = -1; string especieSel = "";

        public bool Abierto => abierto;
        public int Seccion => seccion;
        public string TextoPagina { get; private set; } = "";

        // ------------------------------------------------------------------ arranque
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            if (!EstiloExpedicion.EscenaAdmiteExpedicion(SceneManager.GetActiveScene().name)) return;
            if (FindFirstObjectByType<CuadernoExpedicion>() != null) return;
            new GameObject("CuadernoExpedicion (runtime)").AddComponent<CuadernoExpedicion>();
        }

        void Start() { Construir(); ActualizarPaginas(); ui.SetActive(false); }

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
            if (lienzoBitacora != null && lienzoBitacora.enabled) lienzoBitacora.enabled = false;

            bool debe = raizBitacora.activeSelf;
            if (debe && !abierto) Abrir();
            else if (!debe && abierto) Cerrar();
            if (!abierto) return;

#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && k.rightArrowKey.wasPressedThisFrame) IrA(visibles[(visibles.IndexOf(seccion) + 1) % visibles.Count]);
            if (k != null && k.leftArrowKey.wasPressedThisFrame) IrA(visibles[(visibles.IndexOf(seccion) + visibles.Count - 1) % visibles.Count]);
            if (seccion == PagSintesis && k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) RegistrarPrimera();
#endif
            // apertura (0,3 s) y cambio de sección (0,22 s), sin escala de tiempo
            float dt = Time.unscaledDeltaTime;
            tAbrir = Mathf.Min(1f, tAbrir + dt / 0.3f);
            float e = 1f - Mathf.Pow(1f - tAbrir, 3f);
            gFondo.alpha = e; gCuaderno.alpha = e;
            cuaderno.anchoredPosition = new Vector2(0f, -24f * (1f - e));
            cuaderno.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, e);
            tSeccion = Mathf.Min(1f, tSeccion + dt / 0.22f);
            float s = 1f - Mathf.Pow(1f - tSeccion, 3f);
            gContenido.alpha = s;
            contenido.anchoredPosition = new Vector2(18f * (1f - s), 0f);
            for (int p = 0; p < pestanas.Count; p++)
            {
                var r = pestanas[p].r; float meta = p == seccion ? 26f : 0f;
                r.anchoredPosition = new Vector2(Mathf.MoveTowards(r.anchoredPosition.x, meta, dt * 260f), r.anchoredPosition.y);
            }
        }

        void Abrir()
        {
            abierto = AbiertoAhora = true; tAbrir = 0f; ui.SetActive(true);
            ActualizarPaginas();
            IrA(seccion, false);
        }

        static bool HaySintesis()
        {
            var z = SectoresZona.Instancia;
            if (z == null || z.sectores == null) return false;
            foreach (var s in z.sectores) if (s != null && s.TieneSintesis) return true;
            return false;
        }

        void ActualizarPaginas()
        {
            visibles.Clear();
            visibles.Add(PagExpedicion);
            if (HaySintesis()) visibles.Add(PagSintesis);
            visibles.Add(PagDescubrimientos);
            for (int p = 0; p < pestanas.Count; p++)
            {
                int pos = visibles.IndexOf(p);
                pestanas[p].r.gameObject.SetActive(pos >= 0);
                if (pos >= 0) pestanas[p].r.anchoredPosition = new Vector2(pestanas[p].r.anchoredPosition.x, -150f - pos * 96f);
            }
            if (!visibles.Contains(seccion)) seccion = PagExpedicion;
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
                pestanas[p].papel.enabled = activa; pestanas[p].cuero.enabled = !activa;
                pestanas[p].icono.color = activa ? EstiloExpedicion.CueroMarron : new Color(0.93f, 0.86f, 0.72f, 0.85f);
                pestanas[p].txt.color = activa ? Tinta : new Color(0.93f, 0.86f, 0.72f, 0.92f);
            }
            for (int c = izq.childCount - 1; c >= 0; c--) Destroy(izq.GetChild(c).gameObject);
            for (int c = der.childCount - 1; c >= 0; c--) Destroy(der.GetChild(c).gameObject);
            var sb = new System.Text.StringBuilder();
            if (seccion == PagExpedicion) PaginaExpedicion(sb);
            else if (seccion == PagSintesis) PaginaSintesis(sb);
            else PaginaDescubrimientos(sb);
            TextoPagina = Secciones[seccion] + "\n" + sb;
        }

        float AnchoUtil => TamPagina.x - MargenPag * 2f;

        // ================================================================== EXPEDICIÓN
        void PaginaExpedicion(System.Text.StringBuilder sb)
        {
            var z = SectoresZona.Instancia;
            var hud = FindFirstObjectByType<RecorridoHUD>();
            Rotulo(izq, "Expedición", new Vector2(MargenPag - 14f, -46f), 40f);
            string sub = hud != null ? Capital(hud.zona) + "  ·  " + hud.altitud : "";
            T(izq, sub, F.Cursiva, 21, TintaA(0.72f), MargenPag, -128f, AnchoUtil);

            // ilustración del paisaje a tinta
            Img(izq, S("Ilus/Montanas"), new Vector2(TamPagina.x * 0.5f, -250f), new Vector2(600f, 220f), TintaA(0.55f), Image.Type.Simple, null, null, true);

            // las tres zonas como recorrido
            string zonaActual = hud != null ? hud.zona : "";
            var porZona = LugaresPorZona();
            string[] zonas = { "Puna", "Laderas", "Glaciar" };
            float yN = -420f; float x0 = MargenPag + 80f, paso = (AnchoUtil - 160f) / 2f;
            for (int i = 0; i < 3; i++)
            {
                float x = x0 + i * paso;
                bool actual = zonaActual.ToLowerInvariant().Contains(zonas[i].ToLowerInvariant());
                porZona.TryGetValue(zonas[i], out int vistos);
                bool visitada = !actual && porZona.ContainsKey(zonas[i]);
                if (i < 2) Sendero(izq, new Vector2(x + 52f, yN), new Vector2(x + paso - 52f, yN), TintaA(actual || visitada ? 0.6f : 0.28f));
                var anillo = Img(izq, S("Ico/SelloAnillo"), new Vector2(x, yN), new Vector2(actual ? 96f : 82f, actual ? 96f : 82f),
                    actual ? OcreTinta : visitada ? MusgoTinta : TintaA(0.32f));
                if (actual) Img(izq, EstiloExpedicion.Disco, new Vector2(x, yN), new Vector2(76f, 76f), new Color(OcreTinta.r, OcreTinta.g, OcreTinta.b, 0.16f));
                Img(izq, S("Ico/" + zonas[i]), new Vector2(x, yN), new Vector2(42f, 42f), actual ? Sepia : visitada ? MusgoTinta : TintaA(0.4f), Image.Type.Simple, null, null, true);
                T(izq, zonas[i], F.Semi, 22, TintaA(actual || visitada ? 1f : 0.55f), x - 110f, yN - 58f, 220f, TextAlignmentOptions.Top);
                string estado;
                if (actual && z != null && z.sectores != null)
                {
                    var activa = z.ParadaActiva;
                    estado = activa != null ? "Parada " + z.NumeroParada(activa) + " de " + z.sectores.Length : "Zona completada";
                }
                else if (visitada) estado = vistos + (vistos == 1 ? " lugar anotado" : " lugares anotados");
                else estado = actual ? "En curso" : "Por explorar";
                T(izq, estado, F.Cursiva, 17, actual ? OcreTinta : TintaA(0.58f), x - 110f, yN - 86f, 220f, TextAlignmentOptions.Top);
                if (visitada) Img(izq, S("Ico/Check"), new Vector2(x + 32f, yN + 30f), new Vector2(26f, 26f), MusgoTinta);
                sb.AppendLine(zonas[i] + ": " + estado);
            }

            // Puntaje de conservación
            var ind = IndiceSalud.Instancia;
            if (ind != null)
            {
                float v = ind.Valor, y = -600f;
                Img(izq, S("Ico/SelloAnillo"), new Vector2(MargenPag + 42f, y - 30f), new Vector2(84f, 84f), MusgoTinta);
                Img(izq, S("Ico/Hoja"), new Vector2(MargenPag + 42f, y - 30f), new Vector2(34f, 34f), MusgoTinta, Image.Type.Simple, null, null, true);
                T(izq, "Puntaje de conservación", F.Semi, 22, Tinta, MargenPag + 104f, y, 360f);
                string sv = (Mathf.Floor(v * 10f) / 10f).ToString("0.#") + " / 100";
                var tv = T(izq, sv, F.Semi, 22, Tinta, MargenPag + 104f, y - 34f, AnchoUtil - 104f, TextAlignmentOptions.TopRight);
                float anchoBarra = AnchoUtil - 104f - 120f;
                var fondo = Img(izq, EstiloExpedicion.Relleno, new Vector2(MargenPag + 104f, y - 50f), new Vector2(anchoBarra, 12f), TintaA(0.12f), Image.Type.Sliced, null, new Vector2(0f, 0.5f));
                Img(izq, EstiloExpedicion.Relleno, new Vector2(MargenPag + 104f, y - 50f), new Vector2(anchoBarra * Mathf.Clamp01(v / 100f), 12f),
                    Color.Lerp(PulsoHuaytapallana.ColorDe(v), Tinta, 0.28f), Image.Type.Sliced, null, new Vector2(0f, 0.5f));
                sb.AppendLine("Puntaje de conservación: " + sv);
                T(izq, "Sube al clasificar bien los residuos, restaurar sectores, descubrir hallazgos y completar misiones; baja con los errores de clasificación y los residuos que quedan junto a la laguna.",
                    F.Cursiva, 16, TintaA(0.62f), MargenPag, y - 86f, AnchoUtil);
            }

            // ---- página derecha: paradas de la zona, totales y especies registradas
            T(der, "Progreso de la zona", F.Semi, 30, Tinta, MargenPag, -60f, AnchoUtil);
            EstiloExpedicion.LineaTinta(der, new Vector2(MargenPag, -106f), 220f, new Color(Sepia.r, Sepia.g, Sepia.b, 0.8f));
            if (z == null || z.sectores == null)
            {
                T(der, "Sin datos de expedición en esta escena.", F.Cursiva, 20, TintaA(0.6f), MargenPag, -136f, AnchoUtil);
                return;
            }
            float yp = -134f;
            var activaZ = z.ParadaActiva;
            for (int i = 0; i < z.sectores.Length; i++)
            {
                var s = z.sectores[i];
                bool hecha = s.completo, enCurso = s == activaZ;
                Img(der, S(hecha ? "Ico/Check" : "Ico/Casilla"), new Vector2(MargenPag + 16f, yp - 16f), new Vector2(hecha ? 30f : 24f, hecha ? 30f : 24f), hecha ? MusgoTinta : TintaA(enCurso ? 0.75f : 0.4f));
                T(der, "Parada " + (i + 1) + "  ·  " + s.nombre, enCurso ? F.Semi : F.Texto, 21, TintaA(hecha || enCurso ? 1f : 0.6f), MargenPag + 46f, yp, 360f);
                string estado = hecha ? "restaurada" : enCurso ? "en curso" : "por abrir";
                T(der, estado, F.Cursiva, 18, hecha ? MusgoTinta : enCurso ? OcreTinta : TintaA(0.5f), MargenPag + 46f, yp, AnchoUtil - 46f, TextAlignmentOptions.TopRight);
                sb.AppendLine(s.nombre + ": " + estado);
                yp -= 42f;
            }

            // totales
            int lugares = 0, lugaresTot = 0, bien = 0, bienTot = 0;
            foreach (var s in z.sectores) { lugares += s.HitosVistos; lugaresTot += s.HitosTotal; bien += s.ResiduosBien; bienTot += s.ResiduosTotal; }
            var esp = Especies();
            yp -= 22f;
            EstiloExpedicion.LineaTinta(der, new Vector2(MargenPag, yp), AnchoUtil, TintaA(0.18f));
            Estadistica(0, yp - 18f, lugares + " / " + lugaresTot, "lugares\ndescubiertos", "Lugar");
            Estadistica(1, yp - 18f, bien + " / " + bienTot, "residuos bien\nclasificados", "Acopio");
            Estadistica(2, yp - 18f, GuiaEspecies.Registradas + " / " + esp.Count, "especies\nregistradas", "Observar");
            sb.AppendLine("Lugares " + lugares + "/" + lugaresTot + " | Bien clasificados " + bien + "/" + bienTot + " | Especies " + GuiaEspecies.Registradas);
            yp -= 150f;

            // descubrimientos recientes: solo especies registradas con fotografía de campo
            T(der, "Especies registradas", F.Semi, 24, Tinta, MargenPag, yp, AnchoUtil);
            Img(der, S("Ilus/Ichu"), new Vector2(TamPagina.x - 120f, -TamPagina.y + 120f), new Vector2(190f, 190f), TintaA(0.28f), Image.Type.Simple, null, null, true);
            var conFoto = new List<DatoEspecie>();
            foreach (var e in esp) if (e.vista && EstiloExpedicion.FotoEspecie(e.id) != null) conFoto.Add(e);
            if (conFoto.Count == 0)
            {
                T(der, GuiaEspecies.Registradas > 0 ? "Las especies anotadas aún no tienen fotografía de campo." : "Aún no has registrado especies. Acércate a observarlas.",
                    F.Cursiva, 18, TintaA(0.55f), MargenPag, yp - 40f, AnchoUtil);
            }
            else
            {
                int n = Mathf.Min(3, conFoto.Count);
                for (int i = 0; i < n; i++)
                {
                    var e = conFoto[i]; float x = MargenPag + 92f + i * 192f, y = yp - 150f;
                    Foto(der, EstiloExpedicion.FotoEspecie(e.id), new Vector2(x, y), new Vector2(170f, 150f), (i - 1) * 2.5f, true);
                    T(der, e.nombre, F.Semi, 17, Tinta, x - 90f, y - 86f, 180f, TextAlignmentOptions.Top);
                }
            }
        }

        /// «ZONA 1 · PUNA» → «Zona 1 · Puna» (solo presentación).
        static string Capital(string s) => System.Globalization.CultureInfo.GetCultureInfo("es-PE").TextInfo.ToTitleCase((s ?? "").ToLowerInvariant());

        void Estadistica(int i, float y, string cifra, string que, string icono)
        {
            float ancho = AnchoUtil / 3f, x = MargenPag + i * ancho;
            Img(der, EstiloExpedicion.Icono(icono), new Vector2(x + 18f, y - 20f), new Vector2(28f, 28f), OcreTinta, Image.Type.Simple, null, null, true);
            T(der, cifra, F.Semi, 30, Tinta, x + 42f, y, ancho - 42f);
            T(der, que, F.Cursiva, 16, TintaA(0.6f), x + 42f, y - 42f, ancho - 42f);
        }

        /// Lugares anotados por zona en esta partida (Bitacora, solo lectura). Clave: nombre de zona.
        static Dictionary<string, int> LugaresPorZona()
        {
            var d = new Dictionary<string, int>();
            var f = typeof(Bitacora).GetField("porZona", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (f?.GetValue(null) is IDictionary dic)
                foreach (DictionaryEntry kv in dic) d[kv.Key as string ?? ""] = kv.Value is ICollection c ? c.Count : 0;
            return d;
        }

        // ================================================================== SÍNTESIS
        void PaginaSintesis(System.Text.StringBuilder sb)
        {
            var z = SectoresZona.Instancia;
            Rotulo(izq, "Síntesis", new Vector2(MargenPag - 14f, -46f), 40f);
            if (z == null || z.sectores == null) { T(izq, "Sin datos de expedición en esta escena.", F.Cursiva, 20, TintaA(0.6f), MargenPag, -136f, AnchoUtil); return; }
            T(izq, "Aquí se anota lo que dicen los lugares de cada sector, con su fuente. Se registra una sola vez.", F.Cursiva, 18, TintaA(0.65f), MargenPag, -128f, AnchoUtil);

            // índice de sectores con síntesis
            var lista = new List<int>();
            for (int i = 0; i < z.sectores.Length; i++) if (z.sectores[i] != null && z.sectores[i].TieneSintesis) lista.Add(i);
            if (!lista.Contains(sectorSel))
            {
                sectorSel = lista[0];
                foreach (var i in lista) if (z.sectores[i].HitosOk && !z.sectores[i].SintesisRegistrada) { sectorSel = i; break; }
                if (!z.sectores[sectorSel].HitosOk) foreach (var i in lista) if (z.sectores[i].SintesisRegistrada) { sectorSel = i; break; }
            }
            float y = -206f;
            foreach (var i in lista)
            {
                var s = z.sectores[i]; bool sel = i == sectorSel, registrada = s.SintesisRegistrada;
                var fila = EstiloLibro.Rect(izq, "Sector_" + s.nombre, new Vector2(0f, 1f), new Vector2(MargenPag - 16f, y), new Vector2(AnchoUtil + 32f, 112f), new Vector2(0f, 1f));
                var fondo = fila.gameObject.AddComponent<Image>(); fondo.color = sel ? new Color(Sepia.r, Sepia.g, Sepia.b, 0.10f) : new Color(1f, 1f, 1f, 0.001f);
                int indice = i; fila.gameObject.AddComponent<Button>().onClick.AddListener(() => { sectorSel = indice; IrA(seccion, true); });
                if (sel) Img(fila, null, new Vector2(3f, -56f), new Vector2(5f, 96f), OcreTinta);
                T(fila, s.nombre, F.Semi, 26, Tinta, 22f, -16f, 380f);
                string estado = registrada ? "Síntesis registrada" : s.HitosOk ? "Lista para registrar" : "Sin reunir";
                T(fila, estado, F.Cursiva, 18, registrada ? MusgoTinta : s.HitosOk ? OcreTinta : TintaA(0.5f), 22f, -54f, 380f);
                T(fila, "Lugares " + s.HitosVistos + " / " + s.HitosTotal, F.Texto, 17, TintaA(0.55f), 22f, -80f, 380f);
                if (registrada) Sello(fila, "REGISTRADA", new Color(MusgoTinta.r, MusgoTinta.g, MusgoTinta.b, 0.85f), 104f, -12f, new Vector2(AnchoUtil - 60f, -56f));
                else if (s.HitosOk) Img(fila, S("Ico/Flecha"), new Vector2(AnchoUtil - 30f, -56f), new Vector2(30f, 30f), OcreTinta);
                sb.AppendLine(s.nombre + ": " + estado);
                y -= 124f;
            }
            Img(izq, S("Ilus/Juncos"), new Vector2(TamPagina.x * 0.5f, -TamPagina.y + 120f), new Vector2(420f, 200f), TintaA(0.4f), Image.Type.Simple, null, null, true);

            // ---- página derecha: el sector elegido
            var se = z.sectores[sectorSel];
            T(der, se.nombre, F.Semi, 34, Tinta, MargenPag, -58f, AnchoUtil);
            EstiloExpedicion.LineaTinta(der, new Vector2(MargenPag, -106f), 200f, new Color(Sepia.r, Sepia.g, Sepia.b, 0.8f));
            float yd = -128f;
            if (!se.HitosOk)
            {
                T(der, "Aún no reúnes todos los hallazgos de este sector.", F.Cursiva, 21, TintaA(0.6f), MargenPag, yd, AnchoUtil);
                T(der, "Descubre sus " + se.HitosTotal + " lugares para poder escribir su síntesis.", F.Texto, 18, TintaA(0.5f), MargenPag, yd - 40f, AnchoUtil);
                Img(der, S("Ilus/Rama"), new Vector2(TamPagina.x * 0.5f, -470f), new Vector2(220f, 360f), TintaA(0.3f), Image.Type.Simple, null, null, true);
                return;
            }
            if (!se.SintesisValida(out string motivo))
            {
                T(der, "Síntesis no disponible: " + motivo + ". No se puede registrar.", F.Cursiva, 19, Color.Lerp(EstiloExpedicion.Arcilla, Tinta, 0.35f), MargenPag, yd, AnchoUtil);
                sb.AppendLine("No disponible: " + motivo);
                return;
            }
            yd = Bloque("Hallazgos", se.sintesis, se.LugaresDeHechos(), se.sintesisValidada, yd, sb);
            if (se.HayTradicion)
            {
                if (se.TradicionValida(out string motivoT)) yd = Bloque("Tradición", se.registroCultural, se.LugaresDeTradicion(), se.registroCulturalValidado, yd, sb);
                else { T(der, "Tradición no disponible: " + motivoT + ".", F.Cursiva, 17, Color.Lerp(EstiloExpedicion.Arcilla, Tinta, 0.35f), MargenPag, yd, AnchoUtil); yd -= 32f; }
            }
            if (se.SintesisRegistrada)
                Sello(der, "REGISTRADA", new Color(MusgoTinta.r, MusgoTinta.g, MusgoTinta.b, 0.88f), 150f, -14f, new Vector2(TamPagina.x - 120f, -70f));
            else BotonRegistrar(se, Mathf.Min(yd - 10f, -TamPagina.y + 120f), sb);
        }

        float Bloque(string etiqueta, string texto, List<PuntoInfo> lugares, bool validado, float y, System.Text.StringBuilder sb)
        {
            T(der, etiqueta.ToUpperInvariant(), F.Grabado, 17, OcreTinta, MargenPag, y, 260f).characterSpacing = 3f;
            if (!validado) T(der, "borrador · pendiente de validar", F.Cursiva, 16, TintaA(0.5f), MargenPag, y, AnchoUtil, TextAlignmentOptions.TopRight);
            y -= 30f;
            var tt = T(der, texto.Trim(), F.Texto, 19, Tinta, MargenPag, y, AnchoUtil);
            y -= Alto(tt) + 10f;
            sb.AppendLine(etiqueta.ToUpperInvariant() + ": " + texto.Trim().Replace("\n", " "));
            foreach (var h in lugares)
            {
                Img(der, S("Ico/Libro"), new Vector2(MargenPag + 10f, y - 11f), new Vector2(18f, 18f), TintaA(0.5f), Image.Type.Simple, null, null, true);
                string f = h.titulo + ": " + h.fuente;
                var tf = T(der, f, F.Cursiva, 16, TintaA(0.58f), MargenPag + 28f, y, AnchoUtil - 28f);
                y -= Alto(tf) + 4f;
                sb.AppendLine("  Fuente · " + f);
            }
            return y - 18f;
        }

        void BotonRegistrar(Sector s, float y, System.Text.StringBuilder sb)
        {
            var r = EstiloLibro.Rect(der, "Registrar_" + s.nombre, new Vector2(0f, 1f), new Vector2(MargenPag, y), new Vector2(AnchoUtil, 64f), new Vector2(0f, 1f));
            var im = r.gameObject.AddComponent<Image>(); im.sprite = S("Libro/Pestana"); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1.4f;
            var sector = s;
            r.gameObject.AddComponent<Button>().onClick.AddListener(() => Registrar(sector));
            Img(r, S("Ico/Libro"), new Vector2(44f, -32f), new Vector2(28f, 28f), new Color(0.93f, 0.86f, 0.72f), Image.Type.Simple, null, null, true);
            T(r, "Registrar síntesis", F.Semi, 22, new Color(0.95f, 0.90f, 0.78f), 78f, -16f, 300f);
            T(r, "Intro", F.Sans, 16, new Color(0.95f, 0.90f, 0.78f, 0.7f), 0f, -21f, AnchoUtil - 40f, TextAlignmentOptions.TopRight);
            sb.AppendLine("[REGISTRAR] " + s.nombre);
        }

        void Registrar(Sector s)
        {
            var z = SectoresZona.Instancia;
            if (z == null || !z.RegistrarSintesis(s)) return;
            Guardianes.Audio.GestorAudio.Sfx("ui_click", 0.5f, 0f);
            IrA(seccion, false);
        }

        /// Intro: registra el sector que se está viendo si se puede; si no, el primero disponible (como antes).
        void RegistrarPrimera()
        {
            var z = SectoresZona.Instancia;
            if (z == null || z.sectores == null) return;
            if (sectorSel >= 0 && sectorSel < z.sectores.Length)
            {
                var s = z.sectores[sectorSel];
                if (s != null && s.TieneSintesis && s.SintesisDisponible && s.SintesisValida(out _)) { Registrar(s); return; }
            }
            foreach (var s in z.sectores)
                if (s != null && s.TieneSintesis && s.SintesisDisponible && s.SintesisValida(out _)) { Registrar(s); return; }
        }

        // ================================================================== DESCUBRIMIENTOS
        void PaginaDescubrimientos(System.Text.StringBuilder sb)
        {
            var z = SectoresZona.Instancia;
            Rotulo(izq, "Descubrimientos", new Vector2(MargenPag - 14f, -46f), 40f);
            int vistos = 0, total = 0;
            if (z != null && z.sectores != null) foreach (var s in z.sectores) { vistos += s.HitosVistos; total += s.HitosTotal; }
            T(izq, "Lugares", F.Semi, 24, Tinta, MargenPag, -132f, 300f);
            T(izq, vistos + " / " + total, F.Semi, 22, OcreTinta, MargenPag, -134f, AnchoUtil, TextAlignmentOptions.TopRight);
            float y = -176f;
            if (z != null && z.sectores != null)
                foreach (var s in z.sectores)
                {
                    var ts = T(izq, s.nombre.ToUpperInvariant(), F.Grabado, 15, TintaA(0.55f), MargenPag, y, 400f); ts.characterSpacing = 3f;
                    y -= 28f;
                    foreach (var h in s.hitos)
                    {
                        if (h == null) continue;
                        if (h.descubierto)
                        {
                            Img(izq, S("Ico/Punto"), new Vector2(MargenPag + 6f, y - 13f), new Vector2(9f, 9f), OcreTinta);
                            T(izq, h.titulo, F.Semi, 19, Tinta, MargenPag + 22f, y, AnchoUtil - 160f);
                            if (!string.IsNullOrEmpty(h.cifra)) T(izq, h.cifra, F.Semi, 18, OcreTinta, MargenPag, y, AnchoUtil, TextAlignmentOptions.TopRight);
                            var tx = T(izq, h.texto, F.Texto, 16, TintaA(0.75f), MargenPag + 22f, y - 26f, AnchoUtil - 22f);
                            tx.maxVisibleLines = 2; tx.overflowMode = TextOverflowModes.Ellipsis; tx.rectTransform.sizeDelta = new Vector2(AnchoUtil - 22f, 44f);
                            float dy = Mathf.Min(Alto(tx), 44f) + 30f;
                            if (!string.IsNullOrEmpty(h.fuente))
                            {
                                var tf = T(izq, "Fuente: " + h.fuente, F.Cursiva, 15, TintaA(0.52f), MargenPag + 22f, y - dy, AnchoUtil - 22f);
                                tf.maxVisibleLines = 1; tf.overflowMode = TextOverflowModes.Ellipsis;
                                dy += 22f;
                            }
                            y -= dy + 10f; sb.AppendLine("Lugar: " + h.titulo + " (" + h.fuente + ")");
                        }
                        else
                        {
                            Img(izq, S("Ico/Casilla"), new Vector2(MargenPag + 7f, y - 12f), new Vector2(14f, 14f), TintaA(0.3f));
                            T(izq, "Lugar por descubrir", F.Cursiva, 18, TintaA(0.5f), MargenPag + 22f, y, AnchoUtil - 22f);
                            y -= 32f;
                        }
                    }
                    y -= 8f;
                }

            Img(izq, S("Ilus/Brujula"), new Vector2(TamPagina.x - 150f, -TamPagina.y + 150f), new Vector2(200f, 200f), TintaA(0.22f), Image.Type.Simple, null, null, true);
            // ---- página derecha: ficha de la especie elegida + tira de la guía
            var esp = Especies();
            int reg = 0; foreach (var e in esp) if (e.vista) reg++;
            if (string.IsNullOrEmpty(especieSel) || !esp.Exists(e => e.id == especieSel && e.vista))
            {
                especieSel = "";
                foreach (var e in esp) if (e.vista && EstiloExpedicion.FotoEspecie(e.id) != null) { especieSel = e.id; break; }
                if (especieSel == "") foreach (var e in esp) if (e.vista) { especieSel = e.id; break; }
            }
            T(der, "Especies", F.Semi, 24, Tinta, MargenPag, -60f, 300f);
            T(der, reg + " / " + esp.Count, F.Semi, 22, OcreTinta, MargenPag, -62f, AnchoUtil, TextAlignmentOptions.TopRight);
            EstiloExpedicion.LineaTinta(der, new Vector2(MargenPag, -98f), AnchoUtil, TintaA(0.18f));

            var sel = esp.Find(e => e.id == especieSel);
            if (string.IsNullOrEmpty(especieSel))
            {
                T(der, "Aún no has registrado especies.", F.Semi, 26, TintaA(0.7f), MargenPag, -150f, AnchoUtil);
                T(der, "Acércate a observar la fauna y la flora de la Puna para anotarlas aquí.", F.Cursiva, 19, TintaA(0.55f), MargenPag, -192f, AnchoUtil);
                Img(der, S("Ilus/Ichu"), new Vector2(TamPagina.x * 0.5f, -430f), new Vector2(300f, 300f), TintaA(0.3f), Image.Type.Simple, null, null, true);
            }
            else FichaEspecie(sel, sb);

            // tira de las siete especies (clic para ver su ficha; las no registradas no revelan su nombre)
            float yT = -TamPagina.y + 124f, paso = AnchoUtil / esp.Count;
            for (int i = 0; i < esp.Count; i++)
            {
                var e = esp[i]; float x = MargenPag + paso * (i + 0.5f);
                var celda = EstiloLibro.Rect(der, "Especie_" + e.id, new Vector2(0f, 1f), new Vector2(x, yT), new Vector2(paso - 4f, 116f), new Vector2(0.5f, 0.5f));
                var fondo = celda.gameObject.AddComponent<Image>(); fondo.color = e.id == especieSel ? new Color(Sepia.r, Sepia.g, Sepia.b, 0.12f) : new Color(1f, 1f, 1f, 0.001f);
                var foto = e.vista ? EstiloExpedicion.FotoEspecie(e.id) : null;
                if (foto != null) Foto(celda, foto, new Vector2(0f, 16f), new Vector2(66f, 58f), (i % 2 == 0 ? -2f : 2f), false, new Vector2(0.5f, 0.5f));
                else Emblema(celda, e.vista ? IconoEspecie(e.id) : "Punto", new Vector2(0f, 14f), 60f, e.vista ? Sepia : TintaA(0.22f), new Vector2(0.5f, 0.5f));
                var tn = T(celda, e.vista ? e.nombre : "Por registrar", e.vista ? F.Semi : F.Cursiva, 14, TintaA(e.vista ? 0.9f : 0.5f), 0f, -78f, paso - 2f, TextAlignmentOptions.Top);
                tn.maxVisibleLines = 2; tn.lineSpacing = -14f;
                if (e.vista)
                {
                    string id = e.id;
                    celda.gameObject.AddComponent<Button>().onClick.AddListener(() => { especieSel = id; IrA(seccion, true); });
                }
                if (e.vista) sb.AppendLine("Especie: " + e.nombre);
            }
        }

        void FichaEspecie(DatoEspecie e, System.Text.StringBuilder sb)
        {
            var foto = EstiloExpedicion.FotoEspecie(e.id);
            float yTop = -124f;
            float xTexto;
            if (foto != null)
            {
                Foto(der, foto, new Vector2(MargenPag + 150f, yTop - 120f), new Vector2(300f, 236f), -2.5f, true);
                var clip = Img(der, S("Libro/Clip"), new Vector2(MargenPag + 40f, yTop + 8f), new Vector2(30f, 85f), Color.white);
                clip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 8f);
                xTexto = MargenPag + 326f;
            }
            else
            {
                Emblema(der, IconoEspecie(e.id), new Vector2(MargenPag + 110f, yTop - 100f), 170f, Sepia);
                T(der, "sin fotografía de campo", F.Cursiva, 15, TintaA(0.5f), MargenPag, yTop - 196f, 220f, TextAlignmentOptions.Top);
                xTexto = MargenPag + 250f;
            }
            float anchoT = TamPagina.x - MargenPag - xTexto;
            var tn = T(der, e.nombre, F.Negrita, 36, Tinta, xTexto, yTop - 12f, anchoT);
            float y = yTop - 12f - Alto(tn) - 2f;
            T(der, e.cientifico, F.Cursiva, 21, TintaA(0.7f), xTexto, y, anchoT);
            y -= 38f;
            EstiloExpedicion.LineaTinta(der, new Vector2(xTexto, y), 120f, new Color(Sepia.r, Sepia.g, Sepia.b, 0.8f));
            Sello(der, "REGISTRADA", new Color(MusgoTinta.r, MusgoTinta.g, MusgoTinta.b, 0.85f), 116f, -12f, new Vector2(TamPagina.x - MargenPag - 50f, y - 70f));

            float yD = yTop - 276f;
            var td = T(der, e.dato, F.Texto, 19, TintaA(0.9f), MargenPag, yD, AnchoUtil);
            td.maxVisibleLines = 7; td.overflowMode = TextOverflowModes.Ellipsis; td.rectTransform.sizeDelta = new Vector2(AnchoUtil, 190f);
            float yF = yD - Mathf.Min(Alto(td), 190f) - 16f;
            if (!string.IsNullOrEmpty(e.fuente))
            {
                Img(der, S("Ico/Libro"), new Vector2(MargenPag + 11f, yF - 11f), new Vector2(20f, 20f), TintaA(0.55f), Image.Type.Simple, null, null, true);
                var tf = T(der, "Fuente: " + e.fuente, F.Cursiva, 16, TintaA(0.6f), MargenPag + 30f, yF, AnchoUtil - 30f);
                tf.maxVisibleLines = 2; tf.overflowMode = TextOverflowModes.Ellipsis;
            }
            sb.AppendLine("Ficha: " + e.nombre + " (" + e.fuente + ")");
        }

        // ------------------------------------------------------------------ datos
        struct DatoEspecie { public string id, nombre, cientifico, dato, fuente; public bool vista; }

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
                l.Add(new DatoEspecie { id = Campo("id"), nombre = Campo("nombre"), cientifico = Campo("cientifico"), dato = Campo("dato"), fuente = Campo("fuente"), vista = vistas != null && vistas.Contains(Campo("id")) });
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

            var fondo = EstiloLibro.Rect(ui.transform, "Fondo", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
            fondo.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.03f, 0.66f);
            gFondo = fondo.gameObject.AddComponent<CanvasGroup>();

            cuaderno = EstiloLibro.Rect(ui.transform, "Cuaderno", new Vector2(0.5f, 0.5f), Vector2.zero, TamLibro);
            gCuaderno = cuaderno.gameObject.AddComponent<CanvasGroup>();

            // pestañas laterales (detrás de la tapa: asoman por el canto derecho)
            var raizPestanas = EstiloLibro.Rect(cuaderno, "Pestanas", new Vector2(1f, 1f), new Vector2(-60f, 0f), new Vector2(300f, TamLibro.y), new Vector2(0f, 1f));
            for (int i = 0; i < Secciones.Length; i++) Pestana(raizPestanas, i);

            // sombra proyectada y tapa de cuero cosida
            var sombra = Img(cuaderno, EstiloExpedicion.Velo, new Vector2(0f, -18f), TamLibro + new Vector2(90f, 90f), new Color(0f, 0f, 0f, 0.55f), Image.Type.Simple, new Vector2(0.5f, 0.5f));
            var tapa = Img(cuaderno, S("Libro/Tapa"), Vector2.zero, TamLibro, Color.white, Image.Type.Sliced, new Vector2(0.5f, 0.5f));
            tapa.pixelsPerUnitMultiplier = 1.15f;
            // correa con broche en el canto izquierdo
            Img(cuaderno, S("Libro/Correa"), new Vector2(-TamLibro.x * 0.5f + 14f, 0f), new Vector2(104f, 150f), Color.white, Image.Type.Simple, new Vector2(0.5f, 0.5f));
            // título grabado en el cuero, sobre las páginas
            var hud = FindFirstObjectByType<RecorridoHUD>();
            var tt = T(cuaderno, "CUADERNO DE EXPEDICIÓN", F.Grabado, 22, new Color(0.86f, 0.70f, 0.42f, 0.92f), 0f, -14f, TamLibro.x, TextAlignmentOptions.Top);
            tt.characterSpacing = 6f;

            // páginas: papel (en mosaico) + marco con el lomo, el canto y el envejecimiento (9-slice)
            var pagIzq = Pagina("PaginaIzq", new Vector2(-TamPagina.x * 0.5f, -18f), "Libro/PaginaIzq");
            var pagDer = Pagina("PaginaDer", new Vector2(TamPagina.x * 0.5f, -18f), "Libro/PaginaDer");
            // lomo central
            Img(cuaderno, EstiloExpedicion.Degradado, new Vector2(0f, -18f), new Vector2(10f, TamPagina.y), new Color(0.12f, 0.08f, 0.04f, 0.55f), Image.Type.Simple, new Vector2(0.5f, 0.5f));
            // cinta marcadora que cuelga del lomo
            var cinta = Img(cuaderno, EstiloExpedicion.Recurso("Marcador"), new Vector2(26f, -TamLibro.y * 0.5f + 40f), new Vector2(26f, 74f), Color.Lerp(EstiloExpedicion.Ocre, EstiloExpedicion.CueroMarron, 0.25f), Image.Type.Simple, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f));

            contenido = EstiloLibro.Rect(cuaderno, "Contenido", new Vector2(0.5f, 0.5f), Vector2.zero, TamLibro);
            gContenido = contenido.gameObject.AddComponent<CanvasGroup>();
            izq = EstiloLibro.Rect(contenido, "Izquierda", new Vector2(0.5f, 0.5f), pagIzq.anchoredPosition, TamPagina); izq.gameObject.AddComponent<RectMask2D>();
            der = EstiloLibro.Rect(contenido, "Derecha", new Vector2(0.5f, 0.5f), pagDer.anchoredPosition, TamPagina); der.gameObject.AddComponent<RectMask2D>();
            // el contenido se ancla arriba a la izquierda de cada página
            foreach (var p in new[] { izq, der }) { p.pivot = new Vector2(0.5f, 0.5f); }

            // ayudas de control bajo el libro
            var ayuda = T(ui.transform, "<b>J</b>  cerrar      <b>←  →</b>  secciones      <b>Intro</b>  registrar síntesis      <b>Clic</b>  elegir", F.Sans, 18,
                new Color(0.93f, 0.88f, 0.78f, 0.75f), 0f, 0f, 1200f, TextAlignmentOptions.Center);
            ayuda.rectTransform.anchorMin = ayuda.rectTransform.anchorMax = ayuda.rectTransform.pivot = new Vector2(0.5f, 0f);
            ayuda.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            ayuda.transform.SetParent(cuaderno.parent, true);
            var ga = ayuda.gameObject.AddComponent<CanvasGroup>(); ga.blocksRaycasts = false;
        }

        RectTransform Pagina(string n, Vector2 pos, string marco)
        {
            var r = EstiloLibro.Rect(cuaderno, n, new Vector2(0.5f, 0.5f), pos, TamPagina);
            var papel = r.gameObject.AddComponent<Image>(); EstiloExpedicion.Papel(papel);
            papel.raycastTarget = true;   // el libro recibe los clics (no atraviesan al juego)
            var m = Img(r, S(marco), Vector2.zero, TamPagina, Color.white, Image.Type.Sliced, new Vector2(0.5f, 0.5f));
            m.pixelsPerUnitMultiplier = 1f;
            return r;
        }

        void Pestana(RectTransform raiz, int i)
        {
            var r = EstiloLibro.Rect(raiz, "Pestana_" + i, new Vector2(0f, 1f), new Vector2(0f, -150f - i * 96f), new Vector2(258f, 76f), new Vector2(0f, 1f));
            var cuero = r.gameObject.AddComponent<Image>(); cuero.sprite = S("Libro/Pestana"); cuero.type = Image.Type.Sliced; cuero.pixelsPerUnitMultiplier = 1.2f;
            var papel = Img(r, S("Libro/PestanaPapel"), new Vector2(129f, -38f), new Vector2(258f, 76f), Color.white, Image.Type.Sliced);
            papel.pixelsPerUnitMultiplier = 1.2f; papel.enabled = false;
            var btn = r.gameObject.AddComponent<Button>(); btn.targetGraphic = cuero;
            int indice = i; btn.onClick.AddListener(() => IrA(indice));
            var icono = Img(r, S("Ico/" + IconosSeccion[i]), new Vector2(86f, -38f), new Vector2(26f, 26f), Color.white, Image.Type.Simple, null, null, true);
            var t = T(r, Titulos[i], F.Semi, 18, Color.white, 106f, -25f, 150f);
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Ellipsis;
            pestanas.Add((r, cuero, papel, icono, t));
        }
    }
}
