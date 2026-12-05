using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Jugador;
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// <summary>
    /// Bitácora del Guardián (tecla J): todos los datos descubiertos en el recorrido, ordenados por zona,
    /// con su cifra y su fuente. Los lugares aún no visitados aparecen como "???" para invitar a explorar.
    /// Guarda lo descubierto de las zonas anteriores mientras dure la partida (se reinicia en el menú).
    /// </summary>
    public class Bitacora : MonoBehaviour
    {
        struct Entrada { public string titulo, cifra, texto, fuente; }

        static readonly Dictionary<string, List<Entrada>> porZona = new Dictionary<string, List<Entrada>>();
        static readonly List<string> ordenZonas = new List<string>();
        public static void Reiniciar() { porZona.Clear(); ordenZonas.Clear(); }

        /// <summary>Abre la bitácora (y con ella el cuaderno de expedición) igual que la tecla J. La usa el botón Cuaderno de la pausa.</summary>
        public static void AbrirDesdePausa()
        {
            var b = FindFirstObjectByType<Bitacora>();
            if (b != null && b.ui != null && !b.ui.activeSelf) b.Alternar();
        }

        [System.Serializable] class EntradaJson { public string titulo, cifra, texto, fuente; }
        [System.Serializable] class ZonaJson { public string zona; public List<EntradaJson> entradas = new List<EntradaJson>(); }
        [System.Serializable] class TodoJson { public List<ZonaJson> zonas = new List<ZonaJson>(); }

        /// <summary>Lo descubierto en las zonas anteriores, en JSON (para PartidaGuardada).</summary>
        public static string Exportar()
        {
            var todo = new TodoJson();
            string actual = NombreZona(SceneManager.GetActiveScene().name);
            foreach (var z in ordenZonas)
            {
                if (z == actual || !porZona.TryGetValue(z, out var lst)) continue;   // la zona actual se vuelve a jugar
                var zj = new ZonaJson { zona = z };
                foreach (var e in lst) zj.entradas.Add(new EntradaJson { titulo = e.titulo, cifra = e.cifra, texto = e.texto, fuente = e.fuente });
                todo.zonas.Add(zj);
            }
            return JsonUtility.ToJson(todo);
        }

        public static void Importar(string json)
        {
            Reiniciar();
            if (string.IsNullOrEmpty(json)) return;
            TodoJson todo;
            try { todo = JsonUtility.FromJson<TodoJson>(json); } catch (System.Exception) { return; }
            if (todo == null || todo.zonas == null) return;
            foreach (var zj in todo.zonas)
            {
                var lst = new List<Entrada>();
                foreach (var e in zj.entradas)
                    lst.Add(new Entrada { titulo = string.IsNullOrEmpty(e.titulo) ? null : e.titulo, cifra = e.cifra, texto = e.texto, fuente = e.fuente });
                porZona[zj.zona] = lst;
                if (!ordenZonas.Contains(zj.zona)) ordenZonas.Add(zj.zona);
            }
        }

        GameObject ui; Transform lista; Text tTitulo, tProgreso;
        readonly List<Button> pestanas = new List<Button>();
        string zonaVista, zonaActual;
        GuardianJugador jugador; bool podiaMoverse;
        CursorLockMode cursorPrevio; bool cursorVisiblePrevio;

        static string NombreZona(string escena)
        {
            if (escena.StartsWith("Zona2")) return "Laderas";
            if (escena.StartsWith("Zona3")) return "Glaciar";
            return "Puna";
        }

        void Start()
        {
            zonaActual = NombreZona(SceneManager.GetActiveScene().name);
            if (!ordenZonas.Contains(zonaActual)) ordenZonas.Add(zonaActual);
            Construir();
            ui.SetActive(false);
        }

        float proximoGuardado;

        void Update()
        {
            if (Time.unscaledTime >= proximoGuardado) { proximoGuardado = Time.unscaledTime + 0.5f; GuardarActual(); }
            if (Guardianes.Jugador.Entrada.Bitacora && !PanelAjustes.EstaAbierto && Time.timeScale > 0f) Alternar();
        }

        /// <summary>Copia los lugares descubiertos de la escena actual a la memoria de la partida.</summary>
        void GuardarActual()
        {
            var lst = new List<Entrada>();
            foreach (var p in OrdenadosEnEscena())
                lst.Add(p.descubierto ? new Entrada { titulo = p.titulo, cifra = p.cifra, texto = p.texto, fuente = p.fuente }
                                      : new Entrada { titulo = null });
            porZona[zonaActual] = lst;
        }

        static List<PuntoInfo> OrdenadosEnEscena()
        {
            var l = new List<PuntoInfo>(FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None));
            l.RemoveAll(p => p == null || p.name.StartsWith("Z_Hallazgo"));
            l.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return l;
        }

        void Alternar()
        {
            bool abrir = !ui.activeSelf;
            if (abrir)
            {
                jugador = FindFirstObjectByType<GuardianJugador>();
                if (jugador != null) { podiaMoverse = jugador.puedeMoverse; jugador.puedeMoverse = false; }
                cursorPrevio = Cursor.lockState; cursorVisiblePrevio = Cursor.visible;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                Mostrar(zonaActual);
                Audio.GestorAudio.Sfx("dialogo_abrir", 0.6f, 0f);
            }
            else Cerrar();
            ui.SetActive(abrir);
        }

        void Cerrar()
        {
            if (jugador != null) jugador.puedeMoverse = podiaMoverse;
            Cursor.lockState = cursorPrevio; Cursor.visible = cursorVisiblePrevio;
            Audio.GestorAudio.Sfx("dialogo_cerrar", 0.5f, 0f);
            ui.SetActive(false);
        }

        void Mostrar(string zona)
        {
            zonaVista = zona;
            for (int i = lista.childCount - 1; i >= 0; i--) Destroy(lista.GetChild(i).gameObject);
            porZona.TryGetValue(zona, out var entradas);
            entradas = entradas ?? new List<Entrada>();
            int vistos = 0;
            float paso = entradas.Count > 0 ? Mathf.Min(92f, 650f / entradas.Count) : 92f, alto = paso - 8f;
            bool compacto = paso < 80f;
            for (int i = 0; i < entradas.Count; i++)
            {
                var e = entradas[i];
                bool ok = e.titulo != null; if (ok) vistos++;
                var fila = Caja(lista, new Vector2(0.5f, 1f), new Vector2(0, -i * paso), new Vector2(1300, alto), new Color(1, 1, 1, ok ? 0.06f : 0.03f));
                Caja(fila, new Vector2(0f, 0.5f), new Vector2(0, 0), new Vector2(6, alto), ok ? new Color(0.95f, 0.75f, 0.2f) : new Color(1, 1, 1, 0.15f)).pivot = new Vector2(0, 0.5f);
                Texto(fila, ok ? e.cifra : "?", compacto ? 26 : 34, true, ok ? new Color(0.95f, 0.75f, 0.2f) : new Color(1, 1, 1, 0.3f), new Vector2(20, 0), new Vector2(240, alto), TextAnchor.MiddleCenter);
                Texto(fila, ok ? e.titulo : "Lugar por descubrir", compacto ? 20 : 24, true, ok ? Color.white : new Color(1, 1, 1, 0.35f), new Vector2(280, -4), new Vector2(1000, 30), TextAnchor.UpperLeft);
                Texto(fila, ok ? e.texto + (string.IsNullOrEmpty(e.fuente) ? "" : "   (" + e.fuente + ")") : "Recorre el sendero de esta zona para encontrarlo.",
                      compacto ? 15 : 18, false, new Color(1, 1, 1, ok ? 0.8f : 0.3f), new Vector2(280, compacto ? -28 : -38), new Vector2(1000, alto - (compacto ? 30 : 40)), TextAnchor.UpperLeft);
            }
            tTitulo.text = "BITÁCORA  ·  " + zona.ToUpperInvariant();
            tProgreso.text = entradas.Count > 0 ? vistos + " de " + entradas.Count + " datos descubiertos" : "Aún no visitas esta zona.";
            Pintar(zona);
        }

        void Pintar(string vista)
        {
            for (int i = 0; i < pestanas.Count; i++)
            {
                string z = i < Zonas.Length ? Zonas[i] : Coleccion;
                pestanas[i].GetComponent<Image>().color = z == vista ? new Color(0.95f, 0.75f, 0.2f) : new Color(1, 1, 1, i >= Zonas.Length || porZona.ContainsKey(z) ? 0.35f : 0.12f);
            }
        }

        const string Coleccion = "Colección";

        /// Coleccionables de las tres zonas: fotos, datos, leyendas, curiosidades, historia del glaciar y cultura.
        void MostrarColeccion()
        {
            zonaVista = Coleccion;
            for (int i = lista.childCount - 1; i >= 0; i--) Destroy(lista.GetChild(i).gameObject);
            var escenas = Guardianes.Integracion.Exploracion.Escenas;
            for (int c = 0; c < escenas.Length; c++)
            {
                float x = -433f + c * 433f;
                Texto(lista, Zonas[c].ToUpperInvariant(), 20, true, new Color(0.95f, 0.75f, 0.2f), new Vector2(650f + x - 210f, 4f), new Vector2(420, 26), TextAnchor.MiddleLeft);
                var defs = Guardianes.Integracion.Exploracion.Definiciones(escenas[c]);
                for (int f = 0; f < defs.Length; f++)
                {
                    var d = defs[f];
                    bool ok = Guardianes.Integracion.Exploracion.Encontrado(escenas[c], d.id);
                    var card = Caja(lista, new Vector2(0.5f, 1f), new Vector2(x, -30f - f * 89f), new Vector2(420, 84), new Color(1, 1, 1, ok ? 0.07f : 0.03f));
                    Caja(card, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5, 84), ok ? new Color(0.95f, 0.75f, 0.2f) : new Color(1, 1, 1, 0.12f)).pivot = new Vector2(0, 0.5f);
                    Texto(card, (d.tipo ?? "").ToUpperInvariant(), 12, true, new Color(0.95f, 0.75f, 0.2f, ok ? 0.9f : 0.35f), new Vector2(16, -6), new Vector2(395, 18), TextAnchor.UpperLeft);
                    Texto(card, ok ? d.nombre : "???", 18, true, ok ? Color.white : new Color(1, 1, 1, 0.35f), new Vector2(16, -24), new Vector2(395, 24), TextAnchor.UpperLeft);
                    Texto(card, ok ? d.dato : "Busca los destellos dorados cerca del sendero de " + Zonas[c].ToLowerInvariant() + ".", 13, false,
                          new Color(1, 1, 1, ok ? 0.75f : 0.3f), new Vector2(16, -46), new Vector2(395, 36), TextAnchor.UpperLeft);
                }
            }
            int tot = Guardianes.Integracion.Exploracion.TotalColeccion, enc = Guardianes.Integracion.Exploracion.EncontradosColeccion;
            tTitulo.text = "BITÁCORA  ·  COLECCIÓN";
            tProgreso.text = enc + " de " + tot + " coleccionables  ·  " + (tot > 0 ? Mathf.RoundToInt(100f * enc / tot) : 0) + " % completado";
            Pintar(Coleccion);
        }

        static readonly string[] Zonas = { "Puna", "Laderas", "Glaciar" };

        void Construir()
        {
            ui = new GameObject("UI_Bitacora", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.transform.SetParent(transform, false);
            var c = ui.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 60;
            var sc = ui.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            Caja(ui.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, 0.6f));
            var p = Caja(ui.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400, 940), new Color(0.04f, 0.05f, 0.08f, 0.97f));
            p.gameObject.AddComponent<AparecerUI>().desde = new Vector2(0, -40);
            Caja(p, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1400, 10), new Color(0.95f, 0.75f, 0.2f));
            tTitulo = Texto(p, "BITÁCORA", 42, true, Color.white, new Vector2(50, -30), new Vector2(680, 60), TextAnchor.MiddleLeft);
            tProgreso = Texto(p, "", 22, false, new Color(1, 1, 1, 0.6f), new Vector2(50, -86), new Vector2(900, 30), TextAnchor.MiddleLeft);
            for (int i = 0; i < Zonas.Length; i++)
            {
                string z = Zonas[i];
                var b = Boton(p, z.ToUpperInvariant(), new Vector2(1400 - 4 * 160 - 30 + i * 160, -40), new Vector2(150, 50), () => Mostrar(z));
                pestanas.Add(b);
            }
            pestanas.Add(Boton(p, "COLECCIÓN", new Vector2(1400 - 4 * 160 - 30 + 3 * 160, -40), new Vector2(150, 50), MostrarColeccion));
            var l = new GameObject("Lista", typeof(RectTransform)); var rl = (RectTransform)l.transform; rl.SetParent(p, false);
            rl.anchorMin = rl.anchorMax = rl.pivot = new Vector2(0.5f, 1f); rl.anchoredPosition = new Vector2(0, -140); rl.sizeDelta = new Vector2(1300, 650);
            lista = rl;
            var cerrar = Boton(p, "CERRAR  (J)", new Vector2(520, -860), new Vector2(360, 60), Cerrar);
            cerrar.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.2f);
        }

        // ------------------------------------------------------------------ piezas
        static RectTransform Caja(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color col)
        {
            var go = new GameObject("Caja", typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = col; im.raycastTarget = col.a > 0.5f && tam.x > 3000;
            return r;
        }

        static Text Texto(Transform padre, string s, int tam, bool negrita, Color col, Vector2 pos, Vector2 caja, TextAnchor al)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = GestorFuente.Fuente(negrita); t.text = s; t.fontSize = tam; t.color = col; t.alignment = al;
            t.fontStyle = negrita && !GestorFuente.TieneNegrita ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false;
            return t;
        }

        static Button Boton(Transform padre, string s, Vector2 pos, Vector2 tam, UnityEngine.Events.UnityAction accion)
        {
            var go = new GameObject("Boton_" + s, typeof(RectTransform), typeof(Image), typeof(Button)); var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = tam;
            go.GetComponent<Image>().color = new Color(1, 1, 1, 0.3f);
            var b = go.GetComponent<Button>(); b.onClick.AddListener(accion);
            var t = Texto(r, s, 20, true, new Color(0.06f, 0.07f, 0.1f), Vector2.zero, tam, TextAnchor.MiddleCenter);
            return b;
        }
    }
}
