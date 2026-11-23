using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Guardianes.Ambiente;

namespace Guardianes.Recorrido
{
    /// <summary>
    /// Guía de especies: la primera vez que el Guardián se acerca a una especie andina aparece la tarjeta
    /// "NUEVA ESPECIE REGISTRADA" con un dato verificado y su fuente, y sube el contador ESPECIES n/5.
    /// El registro dura toda la partida (pasa de una zona a otra) y se reinicia al volver al menú.
    /// Se arma solo al dar Play en las zonas.
    /// </summary>
    public class GuiaEspecies : MonoBehaviour
    {
        class Especie
        {
            public string id, nombre, cientifico, dato, fuente; public float radio;
            public System.Func<IEnumerable<Transform>> buscar;
        }

        static readonly List<Especie> especies = new List<Especie>
        {
            new Especie { id = "vicuna", nombre = "Vicuña", cientifico = "Vicugna vicugna", radio = 24f,
                dato = "Está en el escudo nacional. El Perú tiene la mayor población del planeta: unas 360 mil (censo 2025). La falta de pasto por las sequías es una de sus amenazas.",
                fuente = "SERFOR, censo nacional de vicuñas 2025 (Actualidad Ambiental)",
                buscar = () => Componentes<Vicuna>() },
            new Especie { id = "vizcacha", nombre = "Vizcacha", cientifico = "Lagidium peruanum", radio = 16f,
                dato = "Vive en colonias entre las rocas, hasta los 5 000 m. Cuando ve un peligro silba para avisar a las demás… y hasta las vicuñas se ponen alerta.",
                fuente = "Lagidium peruanum, northern viscacha (Wikipedia)",
                buscar = () => Componentes<Vizcacha>() },
            new Especie { id = "condor", nombre = "Cóndor andino", cientifico = "Vultur gryphus", radio = 150f,
                dato = "Sus alas abiertas miden hasta 3,3 m. Es carroñero: limpia la montaña de restos que podrían causar infecciones. En el Perú está en peligro de extinción.",
                fuente = "Andina / SERFOR, 2021",
                buscar = () => Componentes<Condor>() },
            new Especie { id = "alpaca", nombre = "Alpaca", cientifico = "Vicugna pacos", radio = 22f,
                dato = "El Perú tiene alrededor de 4,6 millones de alpacas, más del 80 % de las del mundo. En 2025 el país produjo 4 713 toneladas de su fibra, la más fina después de la de vicuña.",
                fuente = "Midagri, vía Agraria.pe y La República (agosto 2026)",
                buscar = () => Rebano(FaunaRebano.Tipo.Alpaca) },
            new Especie { id = "llama", nombre = "Llama", cientifico = "Lama glama", radio = 22f,
                dato = "Es la más grande de los camélidos andinos. Se domesticó a partir del guanaco y por siglos fue el animal de carga de los Andes. Se le reconoce por sus orejas largas y curvas.",
                fuente = "Lama glama (Wikipedia)",
                buscar = () => Rebano(FaunaRebano.Tipo.Llama) },
            new Especie { id = "quenual", nombre = "Queñual", cientifico = "Polylepis", radio = 12f,
                dato = "Es de los árboles que crecen más alto en el mundo: algunos bosques pasan los 4 800 m. Su corteza en capas lo protege de las heladas y del sol fuerte.",
                fuente = "Polylepis (Wikipedia)",
                buscar = () => PorNombre("Quenua") },
            new Especie { id = "ichu", nombre = "Ichu", cientifico = "Jarava ichu", radio = 6f,
                dato = "El pasto que dora la puna. Es alimento de llamas, alpacas y vicuñas, y sus matas sujetan el suelo frente al viento y la lluvia.",
                fuente = "Jarava ichu (Wikipedia)",
                buscar = () => PorNombre("Ichu") },
        };

        static readonly HashSet<string> vistas = new HashSet<string>();
        readonly List<List<Transform>> objetivos = new List<List<Transform>>();
        float proximo, finTarjeta, proximaBusqueda;
        CanvasGroup gTarjeta, gContador;
        Text tNombre, tCientifico, tDato, tFuente, tContador;
        readonly Queue<Especie> cola = new Queue<Especie>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Crear(); }
            Crear();
        }
        static bool registrado;

        static void Crear()
        {
            if (FindFirstObjectByType<PuntoInfo>() == null) { vistas.Clear(); return; }   // menú: partida nueva
            if (FindFirstObjectByType<GuiaEspecies>() != null) return;
            new GameObject("GuiaEspecies (runtime)").AddComponent<GuiaEspecies>();
        }

        /// <summary>Especies ya registradas (para PartidaGuardada).</summary>
        public static void Exportar(List<string> ids) { ids.AddRange(vistas); }

        public static void Importar(List<string> ids)
        {
            vistas.Clear();
            if (ids != null) foreach (var id in ids) vistas.Add(id);
        }

        public static int Total => especies.Count;

        public static int Registradas
        {
            get { return vistas.Count; }
        }

        void Start()
        {
            foreach (var e in especies) objetivos.Add(new List<Transform>(e.buscar()));
            ConstruirUI();
            ActualizarContador();
        }

        void Update()
        {
            if (cola.Count > 0 && Time.unscaledTime > finTarjeta) Mostrar(cola.Dequeue());
            if (gTarjeta != null)
                gTarjeta.alpha = Mathf.MoveTowards(gTarjeta.alpha, Time.unscaledTime < finTarjeta - 0.4f ? 1f : 0f, Time.unscaledDeltaTime * 3f);

            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;
            // los rebaños aparecen unos segundos después de cargar la zona: se vuelven a buscar mientras falten
            if (Time.time > proximaBusqueda)
            {
                proximaBusqueda = Time.time + 4f;
                for (int i = 0; i < especies.Count && i < objetivos.Count; i++)
                    if (objetivos[i].Count == 0 && !vistas.Contains(especies[i].id)) objetivos[i].AddRange(especies[i].buscar());
            }
            var j = RecorridoHUD.Jugador;
            if (j == null) return;
            var p = j.position;
            for (int i = 0; i < especies.Count; i++)
            {
                var e = especies[i];
                if (vistas.Contains(e.id)) continue;
                foreach (var t in objetivos[i])
                {
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    if ((t.position - p).sqrMagnitude > e.radio * e.radio) continue;
                    vistas.Add(e.id);
                    Guardianes.UI.Rangos.Sumar(15);
                    cola.Enqueue(e);
                    ActualizarContador();
                    break;
                }
            }
        }

        /// Prueba (menú del editor): registra la siguiente especie no vista y muestra su tarjeta.
        public static void Probar()
        {
            var g = FindFirstObjectByType<GuiaEspecies>();
            if (g == null) return;
            foreach (var e in especies)
                if (vistas.Add(e.id)) { g.cola.Enqueue(e); g.ActualizarContador(); return; }
        }

        void Mostrar(Especie e)
        {
            tNombre.text = e.nombre.ToUpperInvariant();
            tCientifico.text = e.cientifico;
            tDato.text = e.dato;
            tFuente.text = "Fuente: " + e.fuente;
            finTarjeta = Time.unscaledTime + 8f;
            Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 0.7f);
            if (Registradas == especies.Count && RecorridoHUD.Instancia != null)
                RecorridoHUD.Instancia.MostrarAviso("¡Guía de especies completa! Conoces a los 5 habitantes del apu.", 5f);
        }

        void ActualizarContador()
        {
            if (tContador != null) tContador.text = "ESPECIES  " + Registradas + " / " + especies.Count;
        }

        // ------------------------------------------------------------------ búsqueda
        static IEnumerable<Transform> Rebano(FaunaRebano.Tipo tipo)
        {
            foreach (var f in FaunaRebano.Todos) if (f != null && f.tipo == tipo) yield return f.transform;
        }

        static IEnumerable<Transform> Componentes<T>() where T : Component
        {
            foreach (var c in FindObjectsByType<T>(FindObjectsSortMode.None)) yield return c.transform;
        }

        static IEnumerable<Transform> PorNombre(string prefijo)
        {
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (mr.name.StartsWith(prefijo)) yield return mr.transform;
        }

        // ------------------------------------------------------------------ UI
        void ConstruirUI()
        {
            var go = new GameObject("UI_GuiaEspecies", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 25;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var fuente = Guardianes.UI.GestorFuente.Fuente(false);
            var negrita = Guardianes.UI.GestorFuente.Fuente(true);

            // contador (arriba a la izquierda, bajo "próximo lugar")
            var c = Panel(go.transform, new Vector2(0, 1), new Vector2(20, -168), new Vector2(300, 44), new Color(0.04f, 0.06f, 0.1f, 0.62f));
            gContador = c.gameObject.AddComponent<CanvasGroup>();
            Panel(c, new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 44), new Color(0.45f, 0.78f, 0.42f));
            tContador = Texto(c, negrita, 21, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, new Vector2(18, 0), new Vector2(280, 44));

            // tarjeta (derecha, al centro)
            var t = Panel(go.transform, new Vector2(1, 0.5f), new Vector2(-24, 30), new Vector2(560, 270), new Color(0.04f, 0.07f, 0.06f, 0.88f));
            gTarjeta = t.gameObject.AddComponent<CanvasGroup>(); gTarjeta.alpha = 0f; gTarjeta.blocksRaycasts = false;
            Panel(t, new Vector2(0, 1), Vector2.zero, new Vector2(560, 8), new Color(0.45f, 0.78f, 0.42f));
            var cab = Texto(t, negrita, 17, FontStyle.Bold, new Color(0.55f, 0.88f, 0.5f), TextAnchor.UpperLeft, new Vector2(24, -20), new Vector2(520, 24));
            cab.text = "NUEVA ESPECIE REGISTRADA";
            tNombre = Texto(t, negrita, 36, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, new Vector2(24, -44), new Vector2(520, 46));
            tCientifico = Texto(t, fuente, 20, FontStyle.Italic, new Color(1, 1, 1, 0.7f), TextAnchor.UpperLeft, new Vector2(24, -90), new Vector2(520, 26));
            tDato = Texto(t, fuente, 20, FontStyle.Normal, new Color(1, 1, 1, 0.93f), TextAnchor.UpperLeft, new Vector2(24, -122), new Vector2(520, 110));
            tFuente = Texto(t, fuente, 15, FontStyle.Italic, new Color(1, 1, 1, 0.5f), TextAnchor.LowerLeft, new Vector2(24, -236), new Vector2(520, 24));
        }

        static RectTransform Panel(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color fondo)
        {
            var go = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = ancla; rt.anchoredPosition = pos; rt.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = fondo; im.raycastTarget = false;
            return rt;
        }

        static Text Texto(Transform padre, Font f, int tam, FontStyle estilo, Color c, TextAnchor al, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform; rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = pos; rt.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = f; t.fontSize = tam; t.fontStyle = estilo; t.color = c; t.alignment = al;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.5f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}
