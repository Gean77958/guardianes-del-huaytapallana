using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Jugador;
using Guardianes.Mecanicas;

namespace Guardianes.UI
{
    /// <summary>
    /// Reto ODS al final de cada zona (antes del portal y antes del mirador final): preguntas sobre los
    /// datos verificados del recorrido, cada una vinculada a una meta de la Agenda 2030 (ODS 6, 12, 13 y 15).
    /// Normal: 3 preguntas al azar de 4. Experto: las 4, con 25 s por pregunta.
    /// Acierto: +2 al índice de salud. Error: −1 (−2 en Experto), con explicación y fuente.
    /// </summary>
    public class RetoODS : MonoBehaviour
    {
        // ------------------------------------------------------------------ banco de preguntas
        struct Pregunta
        {
            public string meta, texto, correcta, explicacion, fuente;
            public string[] incorrectas;
        }

        const string M66 = "ODS 6 · Meta 6.6 — Proteger y restablecer los ecosistemas relacionados con el agua (montañas, humedales, ríos y lagos)";
        const string M131 = "ODS 13 · Meta 13.1 — Fortalecer la resiliencia y la adaptación a los riesgos del clima y los desastres naturales";
        const string M133 = "ODS 13 · Meta 13.3 — Mejorar la educación y la sensibilización sobre el cambio climático y la alerta temprana";
        const string M154 = "ODS 15 · Meta 15.4 — Asegurar la conservación de los ecosistemas montañosos y su diversidad biológica";
        const string M125 = "ODS 12 · Meta 12.5 — Reducir la generación de desechos: prevención, reducción, reciclado y reutilización";

        static readonly Dictionary<string, Pregunta[]> Banco = new Dictionary<string, Pregunta[]>
        {
            ["Puna"] = new[]
            {
                new Pregunta { meta = M66, texto = "¿Por qué el bofedal es clave para el agua de Huancayo?",
                    correcta = "Guarda el agua de la lluvia y del deshielo y la suelta en los meses secos",
                    incorrectas = new[] { "Produce agua por sí mismo aunque no llueva", "Impide que la nieve del nevado se derrita" },
                    explicacion = "El bofedal es un humedal de altura que funciona como una esponja.", fuente = "Actualidad Ambiental – SPDA (08/07/2020)" },
                new Pregunta { meta = M154, texto = "¿Qué porcentaje del territorio peruano cubren hoy los bosques de queñual?",
                    correcta = "0,07 %", incorrectas = new[] { "7 %", "17 %" },
                    explicacion = "La tala y el sobrepastoreo los redujeron; los queñuales retienen y filtran el agua de lluvia.", fuente = "SERFOR, en Actualidad Ambiental – SPDA (09/07/2025)" },
                new Pregunta { meta = M131, texto = "Entre 1976 y 2006, ¿cómo cambió la superficie del glaciar del Huaytapallana?",
                    correcta = "Pasó de 35,6 km² a 14,5 km² (−59 %)", incorrectas = new[] { "Se redujo solo un 15 %", "Creció por las nevadas" },
                    explicacion = "Perdió más de la mitad de su hielo en 30 años.", fuente = "Zubieta y Lagos (2010)" },
                new Pregunta { meta = M131, texto = "¿Cuánto subió la temperatura mínima anual en Huancayo entre 1986 y 2016?",
                    correcta = "+1,8 °C (de 3,4 °C a 5,2 °C)", incorrectas = new[] { "+0,2 °C", "Bajó 1 °C" },
                    explicacion = "Un valle más cálido acelera el deshielo del nevado.", fuente = "Tecnología y Ciencias del Agua 11(2), 2020" },
            },
            ["Laderas"] = new[]
            {
                new Pregunta { meta = M131, texto = "¿Por qué lagunas como Lasuntay se vigilan como lagunas de riesgo?",
                    correcta = "Las represa un dique de morrena (piedras sueltas), no roca firme",
                    incorrectas = new[] { "Porque su agua es salada", "Porque se congelan todo el año" },
                    explicacion = "Si el dique cede, el agua baja de golpe como aluvión.", fuente = "INGEMMET (CPG15-086); SINIA – MINAM" },
                new Pregunta { meta = M131, texto = "¿Qué ocurrió el 28 de diciembre de 1990 en la subcuenca del río Shullcas?",
                    correcta = "Un aluvión que dejó más de 3 000 damnificados", incorrectas = new[] { "Un incendio forestal", "Una sequía de tres años" },
                    explicacion = "Es el antecedente que explica la vigilancia de las lagunas del apu.", fuente = "INGEMMET, boletín CPG15-086" },
                new Pregunta { meta = M133, texto = "La línea de equilibrio del glaciar subió unos 158 m (1976–2006). ¿Qué significa?",
                    correcta = "La nieve ahora se acumula más arriba: abajo el hielo se derrite donde antes se conservaba",
                    incorrectas = new[] { "Que el glaciar creció 158 m", "Que la montaña se elevó por la falla" },
                    explicacion = "Es un indicador directo del calentamiento sobre el glaciar.", fuente = "INGEMMET, boletín CPG15-086" },
                new Pregunta { meta = M131, texto = "Según el INAIGEM (2023), ¿cuánta superficie glaciar perdió el Perú en 58 años?",
                    correcta = "56 %", incorrectas = new[] { "16 %", "86 %" },
                    explicacion = "La cordillera Huaytapallana está entre las que perdieron entre 55 % y 80 %.", fuente = "INAIGEM, Inventario Nacional de Glaciares 2023" },
            },
            ["Glaciar"] = new[]
            {
                new Pregunta { meta = M154, texto = "¿Desde cuándo el Huaytapallana es Área de Conservación Regional y cuánto protege?",
                    correcta = "Desde 2011 · 22 406 ha", incorrectas = new[] { "Desde 1990 · 2 240 ha", "Desde 2025 · 224 060 ha" },
                    explicacion = "Se creó para cuidar sus ecosistemas y su agua.", fuente = "D.S. N.° 018-2011-MINAM" },
                new Pregunta { meta = M125, texto = "Tras las fiestas de 2024, ¿cuántos residuos se retiraron del Huaytapallana?",
                    correcta = "Más de 80 toneladas", incorrectas = new[] { "Unas 8 toneladas", "Unas 800 toneladas" },
                    explicacion = "Sobre todo botellas de vidrio y plástico: separar y bajar la basura es la acción más directa.", fuente = "Diario Correo (01/10/2024)" },
                new Pregunta { meta = M131, texto = "¿Por qué se cerró el acceso al nevado en 2025?",
                    correcta = "Por el riesgo de aludes sobre la laguna Lasuntay y para proteger el agua de Huancayo",
                    incorrectas = new[] { "Para iniciar obras mineras", "Porque ya no llegaban turistas" },
                    explicacion = "Es una medida de prevención de desastres y de protección de la fuente de agua.", fuente = "Ordenanza Regional 418-2025-GRJ/CR" },
                new Pregunta { meta = M66, texto = "Según el INAIGEM (2023), ¿cuántas lagunas de origen glaciar tiene el Perú?",
                    correcta = "8 466", incorrectas = new[] { "846", "84 660" },
                    explicacion = "Al derretirse los glaciares aparecen o crecen lagunas como la Lasuntay.", fuente = "INAIGEM, Inventario Nacional de Glaciares 2023" },
            },
        };

        // ------------------------------------------------------------------ estado de la partida
        static readonly HashSet<string> completados = new HashSet<string>();
        public static int Aciertos { get; private set; }
        public static int Respondidas { get; private set; }
        public static bool Activo => instancia != null;
        static RetoODS instancia;

        public static void Reiniciar() { completados.Clear(); Aciertos = 0; Respondidas = 0; }

        /// <summary>Estado del reto para PartidaGuardada.</summary>
        public static void Exportar(List<string> zonas, out int aciertos, out int respondidas)
        {
            zonas.AddRange(completados); aciertos = Aciertos; respondidas = Respondidas;
        }

        public static void Importar(List<string> zonas, int aciertos, int respondidas)
        {
            Reiniciar();
            if (zonas != null) foreach (var z in zonas) completados.Add(z);
            Aciertos = aciertos; Respondidas = respondidas;
        }

        public static string ZonaActual()
        {
            string n = SceneManager.GetActiveScene().name;
            if (n.StartsWith("Zona2")) return "Laderas";
            if (n.StartsWith("Zona3")) return "Glaciar";
            return "Puna";
        }

        public static bool Completado(string zona) => completados.Contains(zona);

        public static void Iniciar(string zona, Action alTerminar = null)
        {
            if (instancia != null || !Banco.ContainsKey(zona)) return;
            var go = new GameObject("=== RetoODS ===");
            instancia = go.AddComponent<RetoODS>();
            instancia.Empezar(zona, alTerminar);
        }

        // ------------------------------------------------------------------ instancia
        string zona; Action fin;
        List<Pregunta> preguntas; int idx, aciertosZona;
        bool respondida; float limite;
        GuardianJugador jugador; CursorLockMode cursor0; bool cursorVisible0;
        GameObject ui; Text tMeta, tNum, tPregunta, tExplicacion, tTiempo; Image barraTiempo;
        readonly List<Button> opciones = new List<Button>();
        Button bSiguiente; Text tSiguiente; RectTransform panelResultado;

        static readonly Color Oro = new Color(0.95f, 0.75f, 0.2f);
        static readonly Color Verde = new Color(0.35f, 0.85f, 0.45f);
        static readonly Color Rojo = new Color(0.95f, 0.38f, 0.32f);
        static readonly Color Opcion = new Color(1f, 1f, 1f, 0.12f);

        void Empezar(string z, Action alTerminar)
        {
            zona = z; fin = alTerminar;
            var lista = new List<Pregunta>(Banco[z]);
            for (int i = lista.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (lista[i], lista[j]) = (lista[j], lista[i]); }
            if (!Dificultad.Experto && lista.Count > 3) lista.RemoveAt(lista.Count - 1);
            preguntas = lista;
            jugador = FindFirstObjectByType<GuardianJugador>();
            if (jugador != null) jugador.puedeMoverse = false;
            cursor0 = Cursor.lockState; cursorVisible0 = Cursor.visible;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Construir();
            Audio.GestorAudio.Sfx("dialogo_abrir", 0.7f, 0f);
            Mostrar(0);
        }

        void Update()
        {
            if (Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (!respondida && Dificultad.Experto && preguntas != null && idx < preguntas.Count)
            {
                float resta = limite - Time.unscaledTime;
                barraTiempo.fillAmount = Mathf.Clamp01(resta / 25f);
                tTiempo.text = Mathf.CeilToInt(Mathf.Max(0, resta)) + " s";
                if (resta <= 0f) Responder(-1);
            }
        }

        void Mostrar(int i)
        {
            idx = i; respondida = false;
            panelResultado.gameObject.SetActive(false);
            var p = preguntas[i];
            tMeta.text = p.meta;
            tNum.text = "RETO ODS · " + zona.ToUpperInvariant() + "   ·   PREGUNTA " + (i + 1) + " DE " + preguntas.Count;
            tPregunta.text = p.texto;
            var textos = new List<string> { p.correcta };
            textos.AddRange(p.incorrectas);
            for (int k = textos.Count - 1; k > 0; k--) { int j = UnityEngine.Random.Range(0, k + 1); (textos[k], textos[j]) = (textos[j], textos[k]); }
            for (int k = 0; k < opciones.Count; k++)
            {
                var b = opciones[k];
                b.gameObject.SetActive(k < textos.Count);
                if (k >= textos.Count) continue;
                b.interactable = true;
                b.GetComponent<Image>().color = Opcion;
                var t = b.GetComponentInChildren<Text>();
                t.text = (char)('A' + k) + ")   " + textos[k];
                b.name = textos[k] == p.correcta ? "Correcta" : "Opcion";
            }
            limite = Time.unscaledTime + 25f;
            barraTiempo.transform.parent.gameObject.SetActive(Dificultad.Experto);
        }

        void Responder(int k)
        {
            if (respondida) return;
            respondida = true;
            var p = preguntas[idx];
            bool ok = k >= 0 && opciones[k].name == "Correcta";
            for (int i = 0; i < opciones.Count; i++)
            {
                opciones[i].interactable = false;
                var img = opciones[i].GetComponent<Image>();
                if (opciones[i].name == "Correcta") img.color = Verde;
                else if (i == k) img.color = Rojo;
            }
            Respondidas++;
            var indice = IndiceSalud.Instancia;
            if (ok)
            {
                Aciertos++; aciertosZona++;
                if (indice != null) indice.Sumar(2f, "Reto ODS: respuesta correcta");
                Audio.GestorAudio.Sfx("depositar_bien", 0.8f, 0f);
            }
            else
            {
                if (indice != null) indice.Restar(Dificultad.Experto ? 2f : 1f, "Reto ODS: respuesta incorrecta");
                Audio.GestorAudio.Sfx("depositar_mal", 0.8f, 0f);
            }
            tExplicacion.text = (ok ? "<color=#5BD873>¡Correcto!</color>  " : (k < 0 ? "<color=#F2614F>Se acabó el tiempo.</color>  " : "<color=#F2614F>Incorrecto.</color>  ")) +
                                "Respuesta: <b>" + p.correcta + "</b>. " + p.explicacion + "\n<i>Fuente: " + p.fuente + "</i>";
            tSiguiente.text = idx < preguntas.Count - 1 ? "SIGUIENTE" : "VER RESULTADO";
            panelResultado.gameObject.SetActive(true);
        }

        void Siguiente()
        {
            if (idx < preguntas.Count - 1) { Mostrar(idx + 1); return; }
            if (tSiguiente.text == "CONTINUAR") { Terminar(); return; }
            // resultado de la zona
            foreach (var b in opciones) b.gameObject.SetActive(false);
            barraTiempo.transform.parent.gameObject.SetActive(false);
            tNum.text = "RETO ODS · " + zona.ToUpperInvariant() + "   ·   RESULTADO";
            tMeta.text = "Agenda 2030 · ODS 13 Clima · ODS 6 Agua · ODS 15 Ecosistemas · ODS 12 Residuos";
            int n = preguntas.Count;
            string nivel = aciertosZona == n ? "¡Experto del apu!" : aciertosZona >= n - 1 ? "Muy bien, guardián" : "Sigue aprendiendo del apu";
            int neto = aciertosZona * 2 - (n - aciertosZona) * (Dificultad.Experto ? 2 : 1);
            tPregunta.text = nivel + "\n<size=34>Acertaste " + aciertosZona + " de " + n + " (Puntaje de conservación " + (neto >= 0 ? "+" : "") + neto + ")</size>";
            tExplicacion.text = "Los datos del reto están en tu bitácora (J), con su fuente.";
            tSiguiente.text = "CONTINUAR";
            Audio.GestorAudio.Sfx(aciertosZona >= n - 1 ? "hito_descubierto" : "aviso", 0.8f, 0f);
        }

        void Terminar()
        {
            completados.Add(zona);
            if (jugador != null) jugador.puedeMoverse = true;
            Cursor.lockState = cursor0; Cursor.visible = cursorVisible0;
            Audio.GestorAudio.Sfx("dialogo_cerrar", 0.6f, 0f);
            instancia = null;
            Destroy(gameObject);
            fin?.Invoke();
        }

        void OnDestroy() { if (instancia == this) instancia = null; }

        // ------------------------------------------------------------------ interfaz
        void Construir()
        {
            ui = new GameObject("UI_RetoODS", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            var c = ui.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 70;
            var sc = ui.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            }
            var velo = Caja(ui.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, 0.62f));
            velo.GetComponent<Image>().raycastTarget = true;
            var p = Caja(ui.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320, 900), new Color(0.04f, 0.05f, 0.08f, 0.98f));
            p.gameObject.AddComponent<AparecerUI>().desde = new Vector2(0, -40);
            Caja(p, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1320, 10), Oro);

            tNum = Texto(p, "", 24, true, Oro, new Vector2(50, -34), new Vector2(1000, 34), TextAnchor.MiddleLeft);
            var meta = Caja(p, new Vector2(0, 1), new Vector2(50, -80), new Vector2(1220, 58), new Color(0.25f, 0.55f, 0.85f, 0.25f));
            meta.pivot = new Vector2(0, 1); meta.anchoredPosition = new Vector2(50, -78);
            tMeta = Texto(meta, "", 19, false, new Color(0.8f, 0.9f, 1f), new Vector2(18, -6), new Vector2(1190, 50), TextAnchor.MiddleLeft);
            tPregunta = Texto(p, "", 40, true, Color.white, new Vector2(50, -160), new Vector2(1220, 130), TextAnchor.UpperLeft);
            tPregunta.supportRichText = true;

            for (int k = 0; k < 3; k++)
            {
                int indice = k;
                var b = Boton(p, "", new Vector2(50, -305 - k * 100), new Vector2(1220, 84), () => Responder(indice));
                opciones.Add(b);
            }

            // barra de tiempo (Experto)
            var bt = Caja(p, new Vector2(0, 1), new Vector2(1050, -34), new Vector2(160, 10), new Color(1, 1, 1, 0.15f));
            bt.pivot = new Vector2(0, 0.5f); bt.anchoredPosition = new Vector2(1050, -34);
            var fill = Caja(bt, new Vector2(0, 0.5f), Vector2.zero, new Vector2(160, 10), Rojo);
            fill.pivot = new Vector2(0, 0.5f);
            barraTiempo = fill.GetComponent<Image>();
            barraTiempo.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            barraTiempo.type = Image.Type.Filled; barraTiempo.fillMethod = Image.FillMethod.Horizontal;
            tTiempo = Texto(bt, "", 20, true, Rojo, new Vector2(170, 12), new Vector2(80, 30), TextAnchor.MiddleLeft);

            panelResultado = Caja(p, new Vector2(0, 1), new Vector2(50, -615), new Vector2(1220, 250), new Color(1, 1, 1, 0.05f));
            panelResultado.pivot = new Vector2(0, 1); panelResultado.anchoredPosition = new Vector2(50, -615);
            tExplicacion = Texto(panelResultado, "", 24, false, new Color(1, 1, 1, 0.92f), new Vector2(24, -18), new Vector2(1170, 130), TextAnchor.UpperLeft);
            tExplicacion.supportRichText = true;
            bSiguiente = Boton(panelResultado, "SIGUIENTE", new Vector2(830, -160), new Vector2(360, 70), Siguiente);
            bSiguiente.GetComponent<Image>().color = Oro;
            tSiguiente = bSiguiente.GetComponentInChildren<Text>();
            tSiguiente.alignment = TextAnchor.MiddleCenter; tSiguiente.color = new Color(0.06f, 0.07f, 0.1f);
            ((RectTransform)tSiguiente.transform).anchoredPosition = Vector2.zero;
        }

        static RectTransform Caja(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color col)
        {
            var go = new GameObject("Caja", typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = col; im.raycastTarget = false;
            return r;
        }

        static Text Texto(Transform padre, string s, int tam, bool negrita, Color col, Vector2 pos, Vector2 caja, TextAnchor al)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = GestorFuente.Fuente(negrita); t.text = s; t.fontSize = tam; t.color = col; t.alignment = al;
            t.fontStyle = negrita && !GestorFuente.TieneNegrita ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        static Button Boton(Transform padre, string s, Vector2 pos, Vector2 tam, UnityEngine.Events.UnityAction accion)
        {
            var go = new GameObject("Opcion", typeof(RectTransform), typeof(Image), typeof(Button)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = tam;
            go.GetComponent<Image>().color = Opcion;
            var b = go.GetComponent<Button>(); b.onClick.AddListener(accion);
            var cb = b.colors; cb.highlightedColor = new Color(1.4f, 1.4f, 1.4f, 1f); cb.disabledColor = Color.white; b.colors = cb;
            Texto(r, s, 26, false, Color.white, new Vector2(28, 0), new Vector2(tam.x - 40, tam.y), TextAnchor.MiddleLeft);
            go.AddComponent<Audio.SonidoBoton>();
            return b;
        }
    }
}
