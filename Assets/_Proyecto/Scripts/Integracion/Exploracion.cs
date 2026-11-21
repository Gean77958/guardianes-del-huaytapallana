using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Ambiente;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.Integracion
{
    /// <summary>
    /// Hallazgos opcionales fuera del sendero y un mirador panorámico por zona. Cada hallazgo brilla de lejos con
    /// motas doradas; al acercarse aparece «E · Examinar» y una tarjeta cuenta un dato con su fuente, suma al índice
    /// y queda en la bitácora (J). En la apacheta el Guardián deja su piedra. El mirador mueve la cámara hacia el
    /// nevado con una frase sobre lo que se ve. Encontrar todo lo de una zona da el logro «Explorador del apu».
    /// Se arma solo al cargar cada zona; lo encontrado se guarda con la partida.
    /// </summary>
    public class Exploracion : MonoBehaviour
    {
        public enum Forma { Apacheta, Huellas, Cojin, Fibra, Liquen, RocaPulida, Quenual, Nido, NieveSucia, Baliza, Serac, HieloAzul, Mirador, Leyenda, Ilustracion, Ofrenda, Destello, Cueva, Campamento, Refugio }

        public class Def { public string id, nombre, dato, fuente, tipo; public Forma forma; }

        class Hallazgo
        {
            public Def def; public Transform t; public ParticleSystem brillo; public bool hecho, temporal;
        }

        public static Exploracion Instancia { get; private set; }
        static readonly HashSet<string> encontrados = new HashSet<string>();
        public static void Reiniciar() => encontrados.Clear();
        public static List<string> Exportar() => encontrados.ToList();
        public static void Importar(IEnumerable<string> ids) { encontrados.Clear(); if (ids != null) foreach (var i in ids) encontrados.Add(i); }

        public int Total => lista.Count(h => !h.temporal);
        public int Hechos => lista.Count(h => h.hecho && !h.temporal);
        public string Indicacion { get; private set; } = "";

        readonly List<Hallazgo> lista = new List<Hallazgo>();
        string zona;
        Hallazgo cercano;
        bool ocupado;
        CanvasGroup gTarjeta, gIndicacion, gFranjas; Text tCabecera, tTitulo, tDato, tFuente, tIndicacion, tFrase;
        RectTransform franjaSup, franjaInf;
        float finTarjeta;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive) return;
            if (s.name.StartsWith("Menu")) return;
            if (!IntegracionZonas.EsZona(s.name) || FindFirstObjectByType<Exploracion>() != null) return;
            new GameObject("Exploracion (runtime)").AddComponent<Exploracion>();
        }

        void Awake() { Instancia = this; zona = SceneManager.GetActiveScene().name; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        // ------------------------------------------------------------------ contenido por zona
        public static Def[] Definiciones(string z)
        {
            if (z.StartsWith("Zona2")) return new[]
            {
                new Def { id = "liquen", tipo = "Datos científicos", forma = Forma.Liquen, nombre = "Líquenes sobre la roca",
                    dato = "Los líquenes crecen apenas milímetros por año. Midiendo su tamaño sobre una roca se calcula cuánto tiempo lleva libre de hielo: es la liquenometría.",
                    fuente = "Wikipedia, «Liquenometría»" },
                new Def { id = "aborregada", tipo = "Historia del glaciar", forma = Forma.RocaPulida, nombre = "Roca pulida por el hielo",
                    dato = "Esta roca está lisa y redondeada de un lado: el glaciar pasó por encima y la lijó con la arena y las piedras que arrastraba.",
                    fuente = "Wikipedia, «Roca aborregada»" },
                new Def { id = "quenual", tipo = "Datos científicos", forma = Forma.Quenual, nombre = "Corteza de queñual",
                    dato = "Los bosques de queñual (Polylepis) crecen más alto que casi cualquier otro árbol del mundo. Su corteza en muchas capas finas lo protege de las heladas.",
                    fuente = "Wikipedia, «Polylepis»" },
                new Def { id = "nido", tipo = "Curiosidades del Huaytapallana", forma = Forma.Nido, nombre = "Nido de gaviota andina",
                    dato = "La gaviota andina (Chroicocephalus serranus) anida en las orillas de las lagunas altoandinas. Si encuentras un nido, míralo de lejos y sigue tu camino.",
                    fuente = "Wikipedia, «Chroicocephalus serranus»" },
                new Def { id = "campamento", tipo = "Historia local", forma = Forma.Campamento, nombre = "Campamento abandonado",
                    dato = "Restos de una carpa, latas y botellas. Tras la peregrinación al apu de 2024 se sacaron más de 80 toneladas de basura de la montaña: lo que se sube, se baja.",
                    fuente = "Diario Correo (01/10/2024)" },
                new Def { id = "foto1976", tipo = "Fotografías históricas", forma = Forma.Ilustracion, nombre = "Postal del glaciar en 1976",
                    dato = "Ilustración hecha con las mediciones del INGEMMET: en 1976 el hielo del Huaytapallana cubría 40,2 km²; en 2006 quedaban 17,1 km². La línea blanca muestra lo que había.",
                    fuente = "INGEMMET, boletín CPG15-086" },
                new Def { id = "mirador", tipo = "Historia del glaciar", forma = Forma.Mirador, nombre = "Mirador de la morrena",
                    dato = "Abajo, la laguna Lasuntay. La represa una morrena de piedras sueltas: si cede, el agua baja por el mismo cauce del aluvión de 1990.",
                    fuente = "INGEMMET, boletín CPG15-086" },
            };
            if (z.StartsWith("Zona3")) return new[]
            {
                new Def { id = "hollin", tipo = "Datos científicos", forma = Forma.NieveSucia, nombre = "Nieve manchada de hollín",
                    dato = "Esta mancha oscura es hollín. El carbono negro de la quema de pastizales y del humo de los carros se pega a la nieve, absorbe calor y acelera el deshielo.",
                    fuente = "INAIGEM, en Panamericana (2024)" },
                new Def { id = "baliza", tipo = "Datos científicos", forma = Forma.Baliza, nombre = "Estaca de medición",
                    dato = "Los glaciólogos clavan estacas en el hielo y vuelven cada año a medir cuánto se derritió. Así calculan el balance de masa del glaciar.",
                    fuente = "Wikipedia, «Balance de masa glaciar»" },
                new Def { id = "serac", tipo = "Historia del glaciar", forma = Forma.Serac, nombre = "Serac caído",
                    dato = "Un serac es un bloque de hielo que se forma donde el glaciar se rompe al bajar por una pendiente. Puede caer sin aviso: por eso el sendero los rodea.",
                    fuente = "Wikipedia, «Serac»" },
                new Def { id = "azul", tipo = "Curiosidades del Huaytapallana", forma = Forma.HieloAzul, nombre = "Hielo azul",
                    dato = "El hielo del glaciar es tan compacto y tiene tan pocas burbujas que absorbe la luz roja y deja pasar la azul. Por eso se ve de ese color.",
                    fuente = "Wikipedia, «Hielo glaciar»" },
                new Def { id = "refugio", tipo = "Cultura local", forma = Forma.Refugio, nombre = "Refugio de piedra",
                    dato = "Pastores y andinistas levantan refugios de piedra seca, sin mortero, para pasar la noche. A esta altura hiela casi todas las noches del año.",
                    fuente = "Wikipedia, «Refugio de montaña»" },
                new Def { id = "ofrenda", tipo = "Cultura local", forma = Forma.Ofrenda, nombre = "Ofrenda al apu",
                    dato = "En los Andes se hacen ofrendas a los apus y a la Pachamama, con hojas de coca y otros productos, para pedir permiso y agradecer el agua y las cosechas. Se respetan: no se tocan.",
                    fuente = "Wikipedia, «Pago a la tierra»" },
                new Def { id = "mirador", tipo = "Historia del glaciar", forma = Forma.Mirador, nombre = "Mirador del hielo",
                    dato = "Lo blanco que ves es lo que queda. Según el INAIGEM, el nevado ya perdió cerca del 70 % de su masa glaciar.",
                    fuente = "Panamericana (18/06/2025)" },
            };
            return new[]
            {
                new Def { id = "apacheta", tipo = "Cultura local", forma = Forma.Apacheta, nombre = "Apacheta",
                    dato = "Los caminantes andinos levantan estos montículos en los abras y caminos. Cada viajero suma una piedra como ofrenda a los apus. Acabas de dejar la tuya.",
                    fuente = "Wikipedia, «Apacheta»" },
                new Def { id = "huellas", tipo = "Datos científicos", forma = Forma.Huellas, nombre = "Huellas de vicuña",
                    dato = "La vicuña camina sobre almohadillas blandas y no sobre cascos duros: pisa la puna sin romper el pasto ni apisonar el suelo.",
                    fuente = "Wikipedia, «Vicugna vicugna»" },
                new Def { id = "cojin", tipo = "Datos científicos", forma = Forma.Cojin, nombre = "Planta cojín del bofedal",
                    dato = "Plantas como la Distichia forman cojines tan apretados que se puede caminar encima. Guardan agua como una esponja y así nace el bofedal.",
                    fuente = "Wikipedia, «Bofedal»" },
                new Def { id = "fibra", tipo = "Curiosidades del Huaytapallana", forma = Forma.Fibra, nombre = "Mechón de fibra de vicuña",
                    dato = "La fibra de la vicuña mide unas 12 micras, de las más finas del mundo. Se esquila en el chaccu, una captura tradicional que luego la deja libre.",
                    fuente = "Wikipedia, «Vicugna vicugna»" },
                new Def { id = "cueva", tipo = "Historia local", forma = Forma.Cueva, nombre = "Abrigo con pinturas rupestres",
                    dato = "En las cuevas de Lauricocha, en la sierra central, cazadores de hace más de 9000 años pintaron camélidos y escenas de caza en las paredes de roca.",
                    fuente = "Wikipedia, «Lauricocha culture»; A. Cardich (1960)" },
                new Def { id = "leyenda", tipo = "Leyendas andinas", forma = Forma.Leyenda, nombre = "La lucha de Pariacaca",
                    dato = "En el Manuscrito de Huarochirí (siglo XVII) se cuenta que Pariacaca, señor de las aguas y la lluvia, venció a Huallallo Carhuincho, dios del fuego. En la sierra central los apus nevados se asocian con el agua que da vida.",
                    fuente = "Dioses y hombres de Huarochirí, trad. de J. M. Arguedas (1966)" },
                new Def { id = "mirador", tipo = "Curiosidades del Huaytapallana", forma = Forma.Mirador, nombre = "Mirador del Shullcas",
                    dato = "Desde aquí se ve el nevado. El agua de sus lagunas baja por el río Shullcas y llega a las casas de Huancayo.",
                    fuente = "RPP (2013)" },
            };
        }

        public static readonly string[] Escenas = { "Zona1_Puna", "Zona2_Laderas", "Zona3_Glaciar" };
        /// <summary>Todo lo coleccionable del juego, por escena (lo usa la Bitácora).</summary>
        public static IEnumerable<(string escena, Def def)> Catalogo()
        {
            foreach (var e in Escenas) foreach (var d in Definiciones(e)) yield return (e, d);
        }
        public static bool Encontrado(string escena, string id) => encontrados.Contains(escena + ":" + id);
        public static int TotalColeccion => Escenas.Sum(e => Definiciones(e).Length);
        public static int EncontradosColeccion => Catalogo().Count(x => Encontrado(x.escena, x.def.id));

        /// <summary>Un hallazgo que aparece por un evento: se examina igual, suma al índice, pero no es de la colección.</summary>
        public void AgregarTemporal(string nombre, string dato, string fuente, Vector3 pos)
        {
            var d = new Def { id = "temp" + lista.Count, nombre = nombre, dato = dato, fuente = fuente, tipo = "Hallazgo científico", forma = Forma.Destello };
            var h = new Hallazgo { def = d, temporal = true };
            h.t = Construir(Forma.Destello, pos, lista.Count); h.t.name = "Temporal_" + d.id;
            h.brillo = Brillo(h.t);
            lista.Add(h);
            StartCoroutine(Caducar(h, 90f));
        }

        IEnumerator Caducar(Hallazgo h, float seg)
        {
            yield return new WaitForSeconds(seg);
            if (!h.hecho && h.t != null) { Destroy(h.t.gameObject); lista.Remove(h); }
        }

        // ------------------------------------------------------------------ armado
        IEnumerator Start()
        {
            yield return null;
            var t = Terrain.activeTerrain;
            var hitos = FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None).Where(h => h.radio > 0f)
                        .OrderBy(h => h.name, System.StringComparer.Ordinal).Select(h => h.transform.position).ToList();
            if (t == null || hitos.Count < 3) { enabled = false; yield break; }
            var defs = Definiciones(zona);
            var grietas = FindObjectsByType<Grieta>(FindObjectsSortMode.None).Select(g => g.transform.position).ToList();
            Vector2 lago; float lagoR;
            if (zona.StartsWith("Zona2")) { lago = new Vector2(-20f, 225f); lagoR = 72f; }
            else if (zona.StartsWith("Zona3")) { lago = new Vector2(-250f, -90f); lagoR = 78f; }
            else { lago = new Vector2(-90f, 60f); lagoR = 55f; }

            int huecos = hitos.Count - 1;
            int[] orden = { 0, 1, 2, 3, 5, 6, 4 };   // tramo del recorrido para cada hallazgo; el último es el mirador
            for (int i = 0; i < defs.Length; i++)
            {
                int tramo = Mathf.Min(orden[i % orden.Length], huecos - 1);
                var a = hitos[tramo]; var b = hitos[tramo + 1];
                var medio = new Vector2((a.x + b.x) * 0.5f, (a.z + b.z) * 0.5f);
                var dir = new Vector2(b.x - a.x, b.z - a.z); dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.up;
                var perp = new Vector2(-dir.y, dir.x);
                Vector2 pos = medio;
                if (defs[i].forma == Forma.Mirador) pos = PuntoAlto(t, medio, lago, lagoR);
                else
                {
                    float mejor = float.MinValue;
                    foreach (float lado in new[] { 1f, -1f })
                        foreach (float dist in new[] { 22f, 17f, 28f, 12f })
                        {
                            var q = medio + perp * lado * dist * (i % 2 == 0 ? 1f : -1f);
                            float puntos = -Pendiente(t, q) - (Vector2.Distance(q, lago) < lagoR * 1.15f ? 999f : 0f)
                                           - (grietas.Any(g => (new Vector2(g.x, g.z) - q).sqrMagnitude < 14f * 14f) ? 999f : 0f);
                            if (defs[i].forma == Forma.Nido) puntos -= Mathf.Abs(Vector2.Distance(q, lago) - lagoR * 1.25f) * 0.5f;
                            if (puntos > mejor) { mejor = puntos; pos = q; }
                        }
                }
                var p3 = IntegracionZonas.Suelo(t, pos);
                var h = new Hallazgo { def = defs[i], hecho = encontrados.Contains(Clave(defs[i].id)) };
                h.t = Construir(defs[i].forma, p3, i);
                h.t.name = "Hallazgo_" + defs[i].id;
                if (!h.hecho) h.brillo = Brillo(h.t);
                lista.Add(h);
                LimiteRecorrido.Alcanzable(p3);
                if (h.hecho && h.def.forma == Forma.Apacheta) PiedraNueva(h.t, false);
            }
            ConstruirUI();
        }

        string Clave(string id) => zona + ":" + id;

        static float Pendiente(Terrain t, Vector2 q)
        {
            var td = t.terrainData; var tp = t.transform.position;
            float u = (q.x - tp.x) / td.size.x, v = (q.y - tp.z) / td.size.z;
            if (u < 0.02f || u > 0.98f || v < 0.02f || v > 0.98f) return 90f;
            return td.GetSteepness(u, v);
        }

        static Vector2 PuntoAlto(Terrain t, Vector2 c, Vector2 lago, float lagoR)
        {
            Vector2 mejor = c; float hm = float.MinValue;
            for (int a = 0; a < 16; a++)
                foreach (float r in new[] { 14f, 22f, 30f })
                {
                    float an = a * Mathf.PI / 8f;
                    var q = c + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * r;
                    if (Pendiente(t, q) > 24f || Vector2.Distance(q, lago) < lagoR * 1.1f) continue;
                    float h = IntegracionZonas.Suelo(t, q).y;
                    if (h > hm) { hm = h; mejor = q; }
                }
            return mejor;
        }

        // ------------------------------------------------------------------ bucle
        void Update()
        {
            if (lista.Count == 0 || ocupado) { Indicacion = ""; Pintar(); return; }
            var j = RecorridoHUD.Jugador;
            if (j == null) return;
            cercano = null; float dm = 3.6f * 3.6f;
            foreach (var h in lista)
            {
                if (h.hecho || h.t == null) continue;
                float d = (h.t.position - j.position).sqrMagnitude;
                if (d < dm) { dm = d; cercano = h; }
            }
            bool otro = (RecolectorResiduos.Instancia != null && RecolectorResiduos.Instancia.Indicacion.StartsWith("E ·")) ||
                        (MisionDeshielo.Instancia != null && !string.IsNullOrEmpty(MisionDeshielo.Instancia.Indicacion));
            string tecla = Mando.Conectado ? "Y" : "E";
            Indicacion = cercano != null && !otro
                ? tecla + " · " + (cercano.def.forma == Forma.Mirador ? "Mirar el paisaje" : cercano.def.forma == Forma.Apacheta ? "Dejar una piedra en la apacheta" : "Examinar: " + cercano.def.nombre.ToLowerInvariant())
                : "";
            if (cercano != null && !otro && Time.timeScale > 0f && Entrada.Interactuar) StartCoroutine(Descubrir(cercano));
            Pintar();
        }

        void Pintar()
        {
            if (gIndicacion == null) return;
            if (!string.IsNullOrEmpty(Indicacion)) tIndicacion.text = Indicacion;
            gIndicacion.alpha = Mathf.MoveTowards(gIndicacion.alpha, string.IsNullOrEmpty(Indicacion) ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            gTarjeta.alpha = Mathf.MoveTowards(gTarjeta.alpha, Time.time < finTarjeta ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        }

        IEnumerator Descubrir(Hallazgo h)
        {
            ocupado = true;
            h.hecho = true; if (!h.temporal) encontrados.Add(Clave(h.def.id));
            if (h.brillo != null) { h.brillo.Stop(true, ParticleSystemStopBehavior.StopEmitting); Destroy(h.brillo.gameObject, 3f); }
            Guardianes.Audio.GestorAudio.SfxClip(Guardianes.Audio.SintesisAudio.Campanita(), 0.55f);
            if (h.def.forma == Forma.Apacheta) PiedraNueva(h.t, true);
            if (h.def.forma == Forma.Mirador) yield return Panorama(h);
            int hechos = Hechos;
            tCabecera.text = h.temporal ? "HALLAZGO CIENTÍFICO" :
                (h.def.forma == Forma.Mirador ? "MIRADOR" : "COLECCIÓN") + "  ·  " + (h.def.tipo ?? "").ToUpperInvariant() + "  ·  " + hechos + " / " + Total;
            tTitulo.text = h.def.nombre; tDato.text = h.def.dato; tFuente.text = "Fuente: " + h.def.fuente;
            finTarjeta = Time.time + 10f;
            if (IndiceSalud.Instancia != null) IndiceSalud.Instancia.Sumar(1.5f, "Aprendiste algo nuevo del apu");
            Guardianes.UI.Rangos.Sumar(h.temporal ? 8 : 15);
            if (h.temporal) { lista.Remove(h); if (h.t != null) Destroy(h.t.gameObject, 4f); }
            if (!h.temporal && hechos == Total)
            {
                Guardianes.UI.Logros.Desbloquear("explorador");
                if (EncontradosColeccion >= TotalColeccion) Guardianes.UI.Logros.Desbloquear("coleccion");
                if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso("¡Encontraste todos los hallazgos de esta zona!", 4f);
            }
            Guardianes.Recorrido.PartidaGuardada.Marcar();
            yield return new WaitForSeconds(0.6f);
            ocupado = false;
        }

        // ------------------------------------------------------------------ mirador panorámico
        IEnumerator Panorama(Hallazgo h)
        {
            var camT = FindFirstObjectByType<CamaraTerceraPersona>();
            var g = FindFirstObjectByType<GuardianJugador>();
            var cam = Camera.main;
            if (camT == null || cam == null) yield break;
            if (g != null) g.puedeMoverse = false;
            camT.enabled = false;
            var t = Terrain.activeTerrain;
            // el punto más alto hacia el norte (el nevado)
            Vector3 ver = h.t.position + new Vector3(0f, 60f, 400f); float hm = float.MinValue;
            for (int i = 0; i <= 40; i++)
            {
                var q = h.t.position + new Vector3(Mathf.Sin((i - 20) * 0.03f) * 300f, 0f, 120f + i * 9f);
                float y = t != null ? t.SampleHeight(q) + t.transform.position.y : q.y;
                if (y > hm) { hm = y; ver = new Vector3(q.x, y, q.z); }
            }
            Vector3 ini = cam.transform.position; Quaternion rIni = cam.transform.rotation;
            var dirV = ver - h.t.position; dirV.y = 0f; dirV.Normalize();
            Vector3 fin = h.t.position - dirV * 6f + Vector3.up * 7f;
            // música propia del mirador: la del juego baja y entra un colchón suave
            Guardianes.Audio.GestorAudio.Atenuar(0.12f, 13f);
            var pad = gameObject.AddComponent<AudioSource>();
            pad.clip = Guardianes.Audio.SintesisAudio.PadMirador(); pad.loop = true; pad.spatialBlend = 0f; pad.volume = 0f; pad.Play();
            // un cóndor cruza la vista
            Condor mejor = null; float dmc = float.MaxValue;
            foreach (var c in Condor.Todos) { float dd = (c.transform.position - h.t.position).sqrMagnitude; if (dd < dmc) { dmc = dd; mejor = c; } }
            if (mejor != null) mejor.PasarSobre(h.t.position + dirV * 60f);
            tFrase.text = "";
            float dur = 11f;
            for (float k = 0f; k < dur; k += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 2.5f));
                float orb = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 2f) / (dur - 2f)));
                // sube, y luego gira despacio alrededor del mirador mientras mira el nevado
                var giro = Quaternion.AngleAxis(Mathf.Lerp(-12f, 18f, orb), Vector3.up);
                var objetivo = h.t.position + giro * (fin - h.t.position) + Vector3.up * orb * 4f;
                var pos = Vector3.Lerp(ini, objetivo, u);
                var rot = Quaternion.Slerp(rIni, Quaternion.LookRotation((ver + Vector3.up * 20f) - pos), u);
                cam.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = Mathf.Lerp(60f, 48f, orb);
                gFranjas.alpha = Mathf.Clamp01(Mathf.Min(k, dur - k) * 1.5f);
                pad.volume = Mathf.Clamp01(Mathf.Min(k, dur - k) * 0.6f) * 0.5f * Guardianes.Audio.GestorAudio.VolMusica;
                // narración letra por letra
                int letras = Mathf.Clamp(Mathf.FloorToInt((k - 1.5f) * 40f), 0, h.def.dato.Length);
                tFrase.text = h.def.nombre.ToUpperInvariant() + "\n<size=22>" + h.def.dato.Substring(0, letras) + "</size>";
                if (Entrada.Continuar && k > 1.5f) k = Mathf.Max(k, dur - 0.8f);
                yield return null;
            }
            Destroy(pad);
            cam.fieldOfView = 60f;
            gFranjas.alpha = 0f;
            camT.enabled = true;
            if (g != null) g.puedeMoverse = true;
        }

        // ------------------------------------------------------------------ modelos (primitivas)
        Transform Construir(Forma f, Vector3 p, int semilla)
        {
            var raiz = new GameObject("Hallazgo").transform; raiz.position = p;
            var r = new System.Random(semilla * 31 + zona.Length);
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            Material M(string n, Color c, float e = 0f) => IntegracionZonas.Mat(n, c, e);
            var piedra = M("Hallazgo_Piedra", new Color(0.46f, 0.44f, 0.41f));
            switch (f)
            {
                case Forma.Apacheta:
                    for (int i = 0; i < 9; i++)
                    {
                        float y = i < 4 ? 0.18f : i < 7 ? 0.5f : 0.8f; float rad = i < 4 ? 0.55f : i < 7 ? 0.32f : 0.12f;
                        float an = i * 2.1f;
                        var s = P(PrimitiveType.Sphere, raiz, new Vector3(Mathf.Cos(an) * rad, y, Mathf.Sin(an) * rad), new Vector3(R(0.45f, 0.6f), R(0.25f, 0.35f), R(0.4f, 0.55f)), piedra);
                        s.localRotation = Quaternion.Euler(R(-15, 15), R(0, 360), R(-15, 15));
                    }
                    break;
                case Forma.Huellas:
                    var huella = M("Hallazgo_Huella", new Color(0.18f, 0.15f, 0.11f));
                    for (int i = 0; i < 10; i++)
                    {
                        float z = i * 0.55f - 2.5f; float x = (i % 2 == 0 ? 0.13f : -0.13f) + Mathf.Sin(i * 0.4f) * 0.3f;
                        foreach (float dx in new[] { -0.035f, 0.035f })
                            P(PrimitiveType.Sphere, raiz, new Vector3(x + dx, 0.01f, z), new Vector3(0.05f, 0.012f, 0.09f), huella);
                    }
                    break;
                case Forma.Cojin:
                    var verde = M("Hallazgo_Cojin", new Color(0.24f, 0.45f, 0.18f));
                    var verde2 = M("Hallazgo_Cojin2", new Color(0.36f, 0.56f, 0.22f));
                    for (int i = 0; i < 6; i++)
                        P(PrimitiveType.Sphere, raiz, new Vector3(R(-1.2f, 1.2f), 0.05f, R(-1.2f, 1.2f)), new Vector3(R(0.8f, 1.4f), R(0.3f, 0.45f), R(0.8f, 1.4f)), i % 2 == 0 ? verde : verde2);
                    P(PrimitiveType.Cylinder, raiz, new Vector3(0, -0.02f, 0), new Vector3(3.2f, 0.02f, 3.2f), M("Hallazgo_AguaCharco", new Color(0.35f, 0.55f, 0.62f), 0.05f));
                    break;
                case Forma.Fibra:
                    var fibra = M("Hallazgo_Fibra", new Color(0.78f, 0.58f, 0.36f));
                    P(PrimitiveType.Sphere, raiz, new Vector3(0, 0.35f, 0), new Vector3(0.9f, 0.6f, 0.8f), piedra);
                    for (int i = 0; i < 5; i++) P(PrimitiveType.Sphere, raiz, new Vector3(R(-0.3f, 0.3f), 0.62f + R(0, 0.1f), R(-0.25f, 0.25f)), new Vector3(0.22f, 0.07f, 0.12f), fibra);
                    break;
                case Forma.Liquen:
                    P(PrimitiveType.Sphere, raiz, new Vector3(0, 0.6f, 0), new Vector3(2.2f, 1.3f, 1.8f), piedra);
                    var nar = M("Hallazgo_Liquen", new Color(0.92f, 0.55f, 0.12f)); var ama = M("Hallazgo_Liquen2", new Color(0.86f, 0.82f, 0.3f));
                    for (int i = 0; i < 14; i++)
                    {
                        var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.8f + 0.2f;
                        var lp = new Vector3(d.x * 1.08f, 0.6f + d.y * 0.64f, d.z * 0.9f);
                        var s = P(PrimitiveType.Sphere, raiz, lp, new Vector3(R(0.18f, 0.4f), 0.03f, R(0.18f, 0.4f)), i % 3 == 0 ? ama : nar);
                        s.localRotation = Quaternion.FromToRotation(Vector3.up, d);
                    }
                    break;
                case Forma.RocaPulida:
                    var pulida = M("Hallazgo_RocaPulida", new Color(0.52f, 0.52f, 0.5f));
                    var c = P(PrimitiveType.Capsule, raiz, new Vector3(0, 0.55f, 0), new Vector3(1.6f, 1.6f, 1.2f), pulida);
                    c.localRotation = Quaternion.Euler(0, R(0, 360), 90f);
                    break;
                case Forma.Quenual:
                    var corteza = M("Hallazgo_Corteza", new Color(0.55f, 0.27f, 0.17f)); var hoja = M("Hallazgo_HojaQuenual", new Color(0.22f, 0.36f, 0.2f));
                    var tr = P(PrimitiveType.Cylinder, raiz, new Vector3(0, 1.2f, 0), new Vector3(0.28f, 1.2f, 0.28f), corteza); tr.localRotation = Quaternion.Euler(8f, 0, 6f);
                    for (int i = 0; i < 8; i++) P(PrimitiveType.Cube, raiz, new Vector3(R(-0.12f, 0.12f) + 0.15f, R(0.4f, 2f), R(-0.12f, 0.12f)), new Vector3(0.02f, R(0.15f, 0.3f), 0.12f), corteza).localRotation = Quaternion.Euler(0, R(0, 360), R(-20, 20));
                    for (int i = 0; i < 5; i++) P(PrimitiveType.Sphere, raiz, new Vector3(R(-0.9f, 0.9f), R(2.3f, 2.9f), R(-0.9f, 0.9f)), Vector3.one * R(0.8f, 1.2f), hoja);
                    break;
                case Forma.Nido:
                    var paja = M("Hallazgo_Paja", new Color(0.66f, 0.56f, 0.32f)); var huevo = M("Hallazgo_Huevo", new Color(0.78f, 0.74f, 0.6f));
                    P(PrimitiveType.Cylinder, raiz, new Vector3(0, 0.06f, 0), new Vector3(0.7f, 0.06f, 0.7f), paja);
                    for (int i = 0; i < 2; i++) P(PrimitiveType.Sphere, raiz, new Vector3(i * 0.14f - 0.07f, 0.15f, 0.02f), new Vector3(0.12f, 0.09f, 0.1f), huevo);
                    break;
                case Forma.NieveSucia:
                    P(PrimitiveType.Cylinder, raiz, new Vector3(0, 0.02f, 0), new Vector3(3.4f, 0.02f, 2.6f), M("Hallazgo_Hollin", new Color(0.24f, 0.23f, 0.24f)));
                    for (int i = 0; i < 6; i++) P(PrimitiveType.Cylinder, raiz, new Vector3(R(-1.6f, 1.6f), 0.03f, R(-1.2f, 1.2f)), new Vector3(R(0.4f, 0.9f), 0.02f, R(0.4f, 0.9f)), M("Hallazgo_Hollin2", new Color(0.12f, 0.11f, 0.12f)));
                    break;
                case Forma.Baliza:
                    var nj = M("Hallazgo_BalizaNaranja", new Color(1f, 0.42f, 0.08f), 0.3f); var bl = M("Hallazgo_BalizaBlanca", new Color(0.95f, 0.95f, 0.95f));
                    for (int i = 0; i < 6; i++) P(PrimitiveType.Cylinder, raiz, new Vector3(0, 0.2f + i * 0.4f, 0), new Vector3(0.07f, 0.2f, 0.07f), i % 2 == 0 ? nj : bl);
                    break;
                case Forma.Serac:
                    var hielo = M("Hallazgo_Hielo", new Color(0.62f, 0.85f, 0.95f), 0.15f);
                    for (int i = 0; i < 3; i++)
                    {
                        var s = P(PrimitiveType.Cube, raiz, new Vector3(R(-1f, 1f), R(0.6f, 1.2f), R(-1f, 1f)), new Vector3(R(1.2f, 2f), R(1.4f, 2.6f), R(1f, 1.8f)), hielo);
                        s.localRotation = Quaternion.Euler(R(-20, 20), R(0, 360), R(-25, 25));
                    }
                    break;
                case Forma.HieloAzul:
                    var azul = M("Hallazgo_HieloAzul", new Color(0.25f, 0.55f, 0.95f), 0.35f);
                    var b = P(PrimitiveType.Cube, raiz, new Vector3(0, 0.7f, 0), new Vector3(1.6f, 1.4f, 1.3f), azul); b.localRotation = Quaternion.Euler(0, R(0, 360), 8f);
                    break;
                case Forma.Leyenda:
                {
                    // piedra tallada con un sol y ondas de agua (Pariacaca, señor de las aguas)
                    var talla = M("Hallazgo_Talla", new Color(0.36f, 0.34f, 0.31f));
                    var est = P(PrimitiveType.Cube, raiz, new Vector3(0, 0.9f, 0), new Vector3(0.9f, 1.8f, 0.35f), piedra);
                    est.localRotation = Quaternion.Euler(0, R(0, 360), R(-4, 4));
                    P(PrimitiveType.Cylinder, est, new Vector3(0, 0.2f, -0.52f), new Vector3(0.45f, 0.02f, 0.25f), talla).localRotation = Quaternion.Euler(90, 0, 0);
                    for (int i = 0; i < 3; i++) P(PrimitiveType.Cube, est, new Vector3(0, -0.12f - i * 0.1f, -0.52f), new Vector3(0.6f, 0.025f, 0.05f), talla);
                    break;
                }
                case Forma.Ilustracion:
                {
                    var madera = M("Hallazgo_Marco", new Color(0.4f, 0.28f, 0.17f));
                    P(PrimitiveType.Cylinder, raiz, new Vector3(-0.7f, 0.7f, 0), new Vector3(0.08f, 0.7f, 0.08f), madera);
                    P(PrimitiveType.Cylinder, raiz, new Vector3(0.7f, 0.7f, 0), new Vector3(0.08f, 0.7f, 0.08f), madera);
                    P(PrimitiveType.Cube, raiz, new Vector3(0, 1.45f, 0), new Vector3(1.7f, 1.1f, 0.08f), madera);
                    var lam = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(lam.GetComponent<Collider>());
                    lam.transform.SetParent(raiz, false); lam.transform.localPosition = new Vector3(0, 1.45f, -0.05f); lam.transform.localScale = new Vector3(1.55f, 0.95f, 1f);
                    var mi = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture")) { name = "Postal_1976" };
                    if (mi.HasProperty("_BaseMap")) mi.SetTexture("_BaseMap", Postal()); else mi.mainTexture = Postal();
                    lam.GetComponent<Renderer>().sharedMaterial = mi;
                    break;
                }
                case Forma.Ofrenda:
                {
                    var tela = M("Hallazgo_Manta", new Color(0.75f, 0.12f, 0.18f)); var coca = M("Hallazgo_Coca", new Color(0.25f, 0.45f, 0.15f));
                    var franja = M("Hallazgo_MantaFranja", new Color(0.95f, 0.7f, 0.15f));
                    P(PrimitiveType.Cube, raiz, new Vector3(0, 0.02f, 0), new Vector3(1.1f, 0.02f, 1.1f), tela);
                    P(PrimitiveType.Cube, raiz, new Vector3(0, 0.035f, 0), new Vector3(1.1f, 0.01f, 0.12f), franja);
                    for (int i = 0; i < 12; i++) P(PrimitiveType.Sphere, raiz, new Vector3(R(-0.3f, 0.3f), 0.05f, R(-0.3f, 0.3f)), new Vector3(0.08f, 0.01f, 0.05f), coca).localRotation = Quaternion.Euler(0, R(0, 360), 0);
                    P(PrimitiveType.Cylinder, raiz, new Vector3(0.35f, 0.12f, 0.35f), new Vector3(0.12f, 0.1f, 0.12f), M("Hallazgo_Cantaro", new Color(0.6f, 0.35f, 0.2f)));
                    for (int i = 0; i < 6; i++) { float an = i * 1.05f; P(PrimitiveType.Sphere, raiz, new Vector3(Mathf.Cos(an) * 0.75f, 0.08f, Mathf.Sin(an) * 0.75f), new Vector3(0.22f, 0.15f, 0.2f), piedra); }
                    break;
                }
                case Forma.Cueva:
                {
                    var roca = M("Hallazgo_RocaCueva", new Color(0.38f, 0.35f, 0.32f)); var ocre = M("Hallazgo_Ocre", new Color(0.62f, 0.25f, 0.12f));
                    var oscuro = M("Hallazgo_Sombra", new Color(0.05f, 0.05f, 0.05f));
                    P(PrimitiveType.Sphere, raiz, new Vector3(0, 1.3f, 0.6f), new Vector3(4.2f, 2.8f, 2.6f), roca);
                    P(PrimitiveType.Sphere, raiz, new Vector3(0, 0.75f, -0.55f), new Vector3(1.6f, 1.4f, 0.4f), oscuro);
                    for (int i = 0; i < 4; i++)
                    {
                        var an = P(PrimitiveType.Cube, raiz, new Vector3(-1.2f + i * 0.5f, 1.7f + (i % 2) * 0.15f, -0.68f), new Vector3(0.3f, 0.14f, 0.02f), ocre);
                        P(PrimitiveType.Cube, an, new Vector3(0.45f, 0.6f, 0), new Vector3(0.2f, 0.9f, 1f), ocre);
                        P(PrimitiveType.Cube, an, new Vector3(-0.3f, -0.8f, 0), new Vector3(0.12f, 0.9f, 1f), ocre);
                        P(PrimitiveType.Cube, an, new Vector3(0.3f, -0.8f, 0), new Vector3(0.12f, 0.9f, 1f), ocre);
                    }
                    break;
                }
                case Forma.Campamento:
                {
                    var lona = M("Hallazgo_Lona", new Color(0.2f, 0.45f, 0.3f)); var lata = M("Hallazgo_Lata", new Color(0.7f, 0.7f, 0.72f));
                    var carpa = P(PrimitiveType.Cube, raiz, new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.05f, 1.4f), lona);
                    carpa.localRotation = Quaternion.Euler(0, 0, 28f);
                    P(PrimitiveType.Cube, raiz, new Vector3(-0.5f, 0.45f, 0), new Vector3(1.6f, 0.05f, 1.4f), lona).localRotation = Quaternion.Euler(0, 0, -28f);
                    for (int i = 0; i < 5; i++) P(PrimitiveType.Cylinder, raiz, new Vector3(R(-1.2f, 1.2f), 0.06f, R(0.9f, 1.8f)), new Vector3(0.07f, 0.06f, 0.07f), lata).localRotation = Quaternion.Euler(90, R(0, 360), 0);
                    for (int i = 0; i < 6; i++) { float an = i * 1.05f; P(PrimitiveType.Sphere, raiz, new Vector3(1.4f + Mathf.Cos(an) * 0.35f, 0.06f, Mathf.Sin(an) * 0.35f), new Vector3(0.16f, 0.1f, 0.14f), piedra); }
                    break;
                }
                case Forma.Refugio:
                {
                    var muro = M("Hallazgo_PiedraSeca", new Color(0.48f, 0.46f, 0.43f)); var techo = M("Hallazgo_Paja", new Color(0.72f, 0.62f, 0.38f));
                    for (int k = 0; k < 4; k++)
                        for (int i = 0; i < 10; i++)
                        {
                            float an = i / 10f * Mathf.PI * 2f; if (k < 3 && i == 0) continue;   // puerta
                            P(PrimitiveType.Sphere, raiz, new Vector3(Mathf.Cos(an) * 1.4f, 0.2f + k * 0.32f, Mathf.Sin(an) * 1.4f), new Vector3(0.55f, 0.36f, 0.45f), muro).localRotation = Quaternion.Euler(0, R(0, 360), 0);
                        }
                    P(PrimitiveType.Cylinder, raiz, new Vector3(0, 1.55f, 0), new Vector3(3.4f, 0.35f, 3.4f), techo);
                    break;
                }
                case Forma.Destello:
                    P(PrimitiveType.Sphere, raiz, new Vector3(0, 0.15f, 0), new Vector3(0.5f, 0.3f, 0.45f), piedra);
                    P(PrimitiveType.Cube, raiz, new Vector3(0, 0.38f, 0), Vector3.one * 0.14f, M("Hallazgo_Muestra", new Color(0.4f, 0.8f, 1f), 1.2f)).localRotation = Quaternion.Euler(45, 0, 45);
                    break;
                case Forma.Mirador:
                    var losa = M("Hallazgo_Losa", new Color(0.5f, 0.47f, 0.42f)); var metal = M("Hallazgo_Metal", new Color(0.25f, 0.27f, 0.3f));
                    P(PrimitiveType.Cylinder, raiz, new Vector3(0, 0.1f, 0), new Vector3(3.2f, 0.1f, 3.2f), losa);
                    for (int i = 0; i < 10; i++) { float an = i * 0.628f; P(PrimitiveType.Sphere, raiz, new Vector3(Mathf.Cos(an) * 1.7f, 0.25f, Mathf.Sin(an) * 1.7f), new Vector3(0.5f, 0.35f, 0.4f), piedra); }
                    P(PrimitiveType.Cylinder, raiz, new Vector3(0, 0.75f, 0.6f), new Vector3(0.08f, 0.6f, 0.08f), metal);
                    var cuerpoTel = P(PrimitiveType.Cylinder, raiz, new Vector3(0, 1.4f, 0.6f), new Vector3(0.16f, 0.3f, 0.16f), metal);
                    cuerpoTel.localRotation = Quaternion.Euler(75f, 0, 0);
                    break;
            }
            return raiz;
        }

        static Transform P(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Material m) => IntegracionZonas.Prim(tipo, padre, pos, esc, m);

        /// Ilustración del nevado con la extensión del hielo en 1976 (línea blanca) y en 2006 (relleno), hecha por código.
        static Texture2D Postal()
        {
            const int W = 256, H = 160;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = y / (float)H;
                    float cima = 0.25f + 0.55f * Mathf.Max(0f, 1f - Mathf.Abs(u - 0.5f) * 2.2f) + 0.04f * Mathf.Sin(u * 40f);
                    Color c = Color.Lerp(new Color(0.78f, 0.72f, 0.6f), new Color(0.55f, 0.7f, 0.85f), v);   // cielo sepia
                    if (v < cima)
                    {
                        c = new Color(0.42f, 0.38f, 0.33f);                                                    // roca
                        float hielo2006 = cima - 0.18f, hielo1976 = cima - 0.42f;
                        if (v > hielo2006) c = new Color(0.92f, 0.94f, 0.95f);
                        else if (v > hielo1976) c = Color.Lerp(c, new Color(0.75f, 0.8f, 0.85f), 0.35f);
                        if (Mathf.Abs(v - hielo1976) < 0.008f) c = Color.white;
                    }
                    float grano = (Mathf.PerlinNoise(x * 0.3f, y * 0.3f) - 0.5f) * 0.08f;
                    c = new Color(c.r + grano, c.g + grano, c.b + grano);
                    if (x < 6 || x > W - 7 || y < 6 || y > H - 7) c = new Color(0.94f, 0.9f, 0.8f);         // borde de postal
                    px[y * W + x] = c;
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        void PiedraNueva(Transform apacheta, bool animar)
        {
            var s = P(PrimitiveType.Sphere, apacheta, new Vector3(0.05f, animar ? 2.2f : 1.02f, 0f), new Vector3(0.22f, 0.13f, 0.19f), IntegracionZonas.Mat("Hallazgo_PiedraGuardian", new Color(0.62f, 0.6f, 0.55f), 0f));
            if (animar) StartCoroutine(Caer(s));
        }

        IEnumerator Caer(Transform s)
        {
            for (float k = 0f; k < 1f; k += Time.deltaTime * 2f)
            {
                s.localPosition = new Vector3(0.05f, Mathf.Lerp(2.2f, 1.02f, k * k), 0f);
                yield return null;
            }
            s.localPosition = new Vector3(0.05f, 1.02f, 0f);
            Guardianes.Audio.GestorAudio.SfxEn("paso_grava_2", s.position, 0.7f, 40f);
        }

        ParticleSystem Brillo(Transform padre)
        {
            var mat = Resources.Load<Material>("Mota_Polvo");
            var go = new GameObject("Brillo");
            go.transform.SetParent(padre, false); go.transform.localPosition = Vector3.up * 1.2f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f); m.maxParticles = 40; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f, 0.9f), new Color(1f, 0.95f, 0.7f, 0.7f));
            m.gravityModifier = -0.02f;
            var e = ps.emission; e.rateOverTime = 9f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.9f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var r = go.GetComponent<ParticleSystemRenderer>(); if (mat != null) r.sharedMaterial = mat;
            ps.Play();
            return ps;
        }

        // ------------------------------------------------------------------ interfaz
        void ConstruirUI()
        {
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var cv = new GameObject("Canvas_Hallazgos", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 13;
            var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

            // tarjeta a la derecha, a media altura
            var tar = Caja(cv.transform, "Tarjeta", new Vector2(1f, 0.5f), new Vector2(-32f, -40f), new Vector2(520f, 250f), new Color(0.04f, 0.05f, 0.07f, 0.86f));
            gTarjeta = tar.gameObject.AddComponent<CanvasGroup>(); gTarjeta.alpha = 0f; gTarjeta.blocksRaycasts = false;
            Caja(tar, "Franja", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 250f), new Color(0.95f, 0.75f, 0.2f));
            tCabecera = Txt(tar, fuente, 16, true, new Color(0.95f, 0.75f, 0.2f), new Vector2(24f, -14f), new Vector2(470f, 22f));
            tTitulo = Txt(tar, fuente, 26, true, Color.white, new Vector2(24f, -40f), new Vector2(470f, 34f));
            tDato = Txt(tar, fuente, 19, false, new Color(1f, 1f, 1f, 0.92f), new Vector2(24f, -82f), new Vector2(470f, 130f));
            tFuente = Txt(tar, fuente, 15, false, new Color(1f, 1f, 1f, 0.5f), new Vector2(24f, -216f), new Vector2(470f, 24f));

            // indicación de tecla, abajo al centro (la apila GestorHUD)
            var ind = Caja(cv.transform, "Indicacion", new Vector2(0.5f, 0f), new Vector2(0f, 440f), new Vector2(520f, 48f), new Color(0f, 0f, 0f, 0.6f));
            gIndicacion = ind.gameObject.AddComponent<CanvasGroup>(); gIndicacion.alpha = 0f; gIndicacion.blocksRaycasts = false;
            tIndicacion = Txt(ind, fuente, 21, true, Color.white, Vector2.zero, new Vector2(520f, 48f));
            tIndicacion.alignment = TextAnchor.MiddleCenter;

            // franjas de cine y frase del mirador
            var fr = new GameObject("Franjas_Mirador", typeof(RectTransform), typeof(CanvasGroup));
            var rf = (RectTransform)fr.transform; rf.SetParent(cv.transform, false); rf.anchorMin = Vector2.zero; rf.anchorMax = Vector2.one; rf.offsetMin = rf.offsetMax = Vector2.zero;
            gFranjas = fr.GetComponent<CanvasGroup>(); gFranjas.alpha = 0f; gFranjas.blocksRaycasts = false;
            franjaSup = Caja(rf, "Sup", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000f, 120f), Color.black);
            franjaInf = Caja(rf, "Inf", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4000f, 150f), Color.black);
            tFrase = Txt(franjaInf, fuente, 24, false, Color.white, new Vector2(-700f, -20f), new Vector2(1400f, 110f));
            tFrase.alignment = TextAnchor.UpperCenter;
            var rt = (RectTransform)tFrase.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2(0f, -20f);
        }

        static RectTransform Caja(Transform padre, string n, Vector2 ancla, Vector2 pos, Vector2 tam, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
            var im = go.GetComponent<Image>(); im.color = c; im.raycastTarget = false;
            return r;
        }

        static Text Txt(Transform padre, Font f, int tam, bool negrita, Color c, Vector2 pos, Vector2 caja)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = pos; r.sizeDelta = caja;
            var t = go.GetComponent<Text>(); t.font = f; t.fontSize = tam; t.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal; t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }
    }
}
