using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Ambiente;
using Guardianes.Jugador;
using Guardianes.Recorrido;

namespace Guardianes.Mecanicas
{
    public enum EspecieSector { Ninguna, Vicuna, Vizcacha, Condor, Quenual, Ichu }

    /// <summary>Un sector de la zona: sus hitos, los residuos que caen en él y una especie que observar.</summary>
    [Serializable]
    public class Sector
    {
        public string nombre;
        [Tooltip("Hitos del sector. El mapa se reparte por el hito más cercano: residuos y fauna van al sector de su hito.")]
        public PuntoInfo[] hitos;
        public EspecieSector especie;
        [TextArea(2, 3)] public string alCompletar;

        [NonSerialized] public readonly List<Residuo> residuos = new List<Residuo>();
        [NonSerialized] public readonly HashSet<Residuo> bienClasificados = new HashSet<Residuo>();
        [NonSerialized] public readonly List<Transform> ejemplares = new List<Transform>();
        [NonSerialized] public bool especieVista, completo;
        [NonSerialized] public string especieDetalle = "";   // qué ejemplar se observó y a qué distancia (diagnóstico)

        public int HitosTotal => hitos != null ? hitos.Length : 0;
        public int HitosVistos { get { int n = 0; if (hitos != null) foreach (var h in hitos) if (h != null && h.descubierto) n++; return n; } }
        public int ResiduosTotal => residuos.Count;
        /// Recogidos del suelo (en la mochila o ya clasificados bien).
        public int ResiduosRecogidos { get { int n = 0; foreach (var r in residuos) if (r == null || !r.gameObject.activeSelf || bienClasificados.Contains(r)) n++; return n; } }
        public int ResiduosBien => bienClasificados.Count;
        public bool HitosOk => HitosVistos >= HitosTotal;
        public bool ResiduosOk => ResiduosBien >= ResiduosTotal;
        public bool EspecieOk => especie == EspecieSector.Ninguna || especieVista;
        public bool Listo => HitosOk && ResiduosOk && EspecieOk;
    }

    /// <summary>
    /// Misiones por sector (prototipo de Carlos_ArtTest). Un sector se completa al descubrir sus hitos, recoger y
    /// clasificar bien todos sus residuos y observar su especie. Al completarlo: +recompensa al índice de salud (una sola
    /// vez), aviso y sonido. Si un residuo del sector va al contenedor equivocado (−2, regla de siempre), vuelve a quedar
    /// en el suelo junto a ese contenedor para separarlo bien: la misión nunca queda imposible.
    /// Reutiliza PuntoInfo.descubierto, Residuo, RecolectorResiduos.OnClasificado, IndiceSalud.Sumar,
    /// RecorridoHUD.MostrarAviso y los componentes de fauna. El panel lo dibuja <see cref="HUDSectores"/>.
    /// </summary>
    public class SectoresZona : MonoBehaviour
    {
        public static SectoresZona Instancia { get; private set; }

        public Sector[] sectores;
        [Tooltip("Puntos de índice de salud al restaurar un sector.")]
        public float recompensa = 5f;

        [Header("Cóndor: observación intencional")]
        [Tooltip("Distancia máxima (3D) desde el Guardián para poder observarlo.")]
        public float distanciaObservar = 160f;
        [Tooltip("Segundos que hay que mantener Interact (E / Y) con el cóndor a la vista.")]
        public float tiempoObservar = 1.5f;
        [Tooltip("Zona central-superior de la pantalla (coordenadas de visor 0–1) donde debe verse el cóndor.")]
        public Rect zonaPantalla = new Rect(0.15f, 0.45f, 0.70f, 0.52f);

        /// <summary>Progreso 0–1 de la observación en curso (se reinicia al soltar o si deja de verse).</summary>
        public float ProgresoObservar { get; private set; }
        /// <summary>El cóndor pendiente está ahora mismo en la zona central-superior de la pantalla, a ≤ distanciaObservar y sin nada delante.</summary>
        public bool CondorEnVista { get; private set; }
        /// <summary>Indicación para el HUD («Mantén E · Observar cóndor andino») o vacío.</summary>
        public string IndicacionObservar { get; private set; } = "";

        public Sector Actual { get; private set; }
        public int Completos { get; private set; }

        /// <summary>
        /// Parada activa del recorrido guiado: el primer sector sin completar en el orden del array (Pampa de la
        /// Apacheta → Laguna y bofedal → Mirador del apu). No depende de dónde esté el Guardián, así que no cambia al
        /// caminar. Solo sirve para guiar (HUD y rumbo): lo que se haga en cualquier sector sigue contando igual.
        /// Null cuando todos están completos.
        /// </summary>
        public Sector ParadaActiva
        {
            get { if (sectores != null) foreach (var s in sectores) if (s != null && !s.completo) return s; return null; }
        }

        /// <summary>Número de la parada (1, 2, 3…) según el orden del array; 0 si no está.</summary>
        public int NumeroParada(Sector s) { if (sectores != null) for (int i = 0; i < sectores.Length; i++) if (sectores[i] == s) return i + 1; return 0; }
        public event Action<Sector> OnSectorCompleto;

        Transform jugador;
        RecolectorResiduos recolector;
        float proximoIchu, proximoAvisoSector;
        readonly HashSet<Sector> presentados = new HashSet<Sector>();
        readonly Dictionary<Residuo, Sector> sectorDe = new Dictionary<Residuo, Sector>();

        void Awake()
        {
            if (Instancia != null && Instancia != this) { enabled = false; return; }
            Instancia = this;
        }

        void OnDestroy()
        {
            if (recolector != null) recolector.OnClasificado -= AlClasificar;
            if (Instancia == this) Instancia = null;
        }

        void Start()
        {
            if (sectores == null || sectores.Length == 0) { enabled = false; return; }
            foreach (var r in Residuo.Activos)
            {
                var s = SectorEn(r.transform.position);
                if (s == null) continue;
                s.residuos.Add(r); sectorDe[r] = s;
            }
            Ejemplares();
            if (GetComponent<HUDSectores>() == null) gameObject.AddComponent<HUDSectores>();
        }

        /// <summary>Sector del hito más cercano a esa posición (en planta).</summary>
        public Sector SectorEn(Vector3 p)
        {
            Sector mejor = null; float dm = float.MaxValue;
            foreach (var s in sectores)
            {
                if (s.hitos == null) continue;
                foreach (var h in s.hitos)
                {
                    if (h == null) continue;
                    var d3 = h.transform.position - p; d3.y = 0f;
                    float d = d3.sqrMagnitude;
                    if (d < dm) { dm = d; mejor = s; }
                }
            }
            return mejor;
        }

        /// <summary>Distancia para dar por observada la especie en la misión (no cambia la Guía de especies).</summary>
        public static float Radio(EspecieSector e)
        {
            switch (e)
            {
                case EspecieSector.Vicuna: return 24f;     // como la Guía de especies
                case EspecieSector.Vizcacha: return 16f;   // como la Guía de especies
                case EspecieSector.Condor: return 60f;     // no se usa para registrar: el cóndor se observa en pantalla (ObservarCondor)
                case EspecieSector.Quenual: return 12f;    // como la Guía de especies
                case EspecieSector.Ichu: return 6f;        // como la Guía de especies
                default: return 0f;
            }
        }

        /// <summary>Los ejemplares a menos de esta distancia (en planta) de un hito no cuentan para la misión.</summary>
        public const float LejosDeHito = 15f;

        public float DistHito(Vector3 p)
        {
            float dm = float.MaxValue;
            foreach (var s in sectores)
                if (s.hitos != null)
                    foreach (var h in s.hitos)
                        if (h != null) { var d = h.transform.position - p; d.y = 0f; dm = Mathf.Min(dm, d.magnitude); }
            return dm;
        }

        /// El cóndor vuela a ~80 m de altura: para él la distancia se mide en planta (estar bajo su vuelo).
        public static bool EnPlanta(EspecieSector e) => e == EspecieSector.Condor;

        public static string Nombre(EspecieSector e)
        {
            switch (e)
            {
                case EspecieSector.Vicuna: return "Vicuña";
                case EspecieSector.Vizcacha: return "Vizcacha";
                case EspecieSector.Condor: return "Cóndor andino";
                case EspecieSector.Quenual: return "Queñual";
                case EspecieSector.Ichu: return "Ichu";
                default: return "—";
            }
        }

        /// Cada ejemplar va al sector de su hito más cercano (el cóndor, por el centro de su vuelo).
        void Ejemplares()
        {
            foreach (var s in sectores) s.ejemplares.Clear();
            void Agregar(EspecieSector e, Transform t, Vector3 donde)
            {
                var s = SectorEn(donde);
                if (s == null || s.especie != e) return;
                // un ejemplar pegado a un hito se «observaría» solo con descubrirlo: no cuenta para la misión
                if (e != EspecieSector.Condor && DistHito(donde) < LejosDeHito) return;
                s.ejemplares.Add(t);
            }
            foreach (var v in FindObjectsByType<Vicuna>(FindObjectsSortMode.None)) Agregar(EspecieSector.Vicuna, v.transform, v.transform.position);
            foreach (var v in FindObjectsByType<Vizcacha>(FindObjectsSortMode.None)) Agregar(EspecieSector.Vizcacha, v.transform, v.transform.position);
            foreach (var c in FindObjectsByType<Condor>(FindObjectsSortMode.None)) Agregar(EspecieSector.Condor, c.transform, c.centro);
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (mr.name.StartsWith("Quenua")) Agregar(EspecieSector.Quenual, mr.transform, mr.transform.position);
                else if (mr.name.StartsWith("Ichu")) Agregar(EspecieSector.Ichu, mr.transform, mr.transform.position);
            }
        }

        void AlClasificar(Residuo r, TipoResiduo tipo, Contenedor c, bool correcto)
        {
            if (r == null || !sectorDe.TryGetValue(r, out var s)) return;
            if (correcto) { s.bienClasificados.Add(r); return; }
            // mal separado: vuelve al suelo a 3,2 m del contenedor (fuera de su radio de depósito) para corregirlo
            var t = Terrain.activeTerrain;
            var p = c.transform.position + c.transform.forward * 3.2f;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y + 0.05f;
            r.transform.position = p;
            r.cercaLaguna = false;
            r.gameObject.SetActive(true);
            if (RecorridoHUD.Instancia != null)
                RecorridoHUD.Instancia.MostrarAviso("Residuo mal separado: quedó junto al contenedor. Recógelo y llévalo al de " +
                                                    Categorias.Nombre(tipo.categoria).ToUpperInvariant() + " para restaurar el sector " + s.nombre + ".", 5f);
        }

        void Update()
        {
            if (recolector == null && RecolectorResiduos.Instancia != null)
            {
                recolector = RecolectorResiduos.Instancia;
                recolector.OnClasificado += AlClasificar;
            }
            if (jugador == null)
            {
                jugador = RecorridoHUD.Jugador;
                if (jugador == null) { var g = FindFirstObjectByType<GuardianJugador>(); if (g != null) jugador = g.transform; }
                if (jugador == null) return;
            }
            var p = jugador.position;

            // el ichu se genera al cargar: si un sector lo pide y aún no hay matas, se vuelve a buscar
            if (Time.time > proximoIchu)
            {
                proximoIchu = Time.time + 2f;
                foreach (var s in sectores) if (s.especie == EspecieSector.Ichu && s.ejemplares.Count == 0) { Ejemplares(); break; }
            }

            var actual = SectorEn(p);
            if (actual != Actual)
            {
                Actual = actual;
                // solo se presenta la parada activa: entrar de paso en otra no debe dar instrucciones de otra parada
                if (actual != null && actual == ParadaActiva && !presentados.Contains(actual) && Time.time > proximoAvisoSector && RecorridoHUD.Instancia != null)
                {
                    presentados.Add(actual);
                    proximoAvisoSector = Time.time + 6f;
                    RecorridoHUD.Instancia.MostrarAviso("Sector " + actual.nombre + ": descubre " + actual.HitosTotal + " lugares, recoge y clasifica " +
                                                        actual.ResiduosTotal + " residuos y observa " + Nombre(actual.especie).ToLowerInvariant() + ".", 5f);
                }
            }

            ObservarCondor(p);

            foreach (var s in sectores)
            {
                if (s.completo) continue;
                // el cóndor no se registra por cercanía: hay que verlo y observarlo a propósito (ObservarCondor)
                if (!s.especieVista && s.especie != EspecieSector.Ninguna && s.especie != EspecieSector.Condor)
                {
                    float r = Radio(s.especie);
                    foreach (var t in s.ejemplares)
                    {
                        if (t == null || !t.gameObject.activeInHierarchy) continue;
                        var d = t.position - p;
                        if (EnPlanta(s.especie)) d.y = 0f;
                        if (d.sqrMagnitude > r * r) continue;
                        s.especieVista = true;
                        s.especieDetalle = t.name + " a " + d.magnitude.ToString("0") + " m";
                        if (RecorridoHUD.Instancia != null && !s.Listo)
                            RecorridoHUD.Instancia.MostrarAviso("Sector " + s.nombre + ": observaste " + Nombre(s.especie).ToLowerInvariant() + ".", 3f);
                        break;
                    }
                }
                if (s.Listo) Completar(s);
            }
        }

        // ------------------------------------------------------------------ cóndor: observación intencional
        void ObservarCondor(Vector3 p)
        {
            IndicacionObservar = ""; CondorEnVista = false;
            Sector objetivo = null;
            foreach (var s in sectores) if (!s.completo && !s.especieVista && s.especie == EspecieSector.Condor) { objetivo = s; break; }
            var cam = Camera.main;
            if (objetivo == null || cam == null) { ProgresoObservar = 0f; return; }
            var t = CondorVisible(objetivo, cam, p, out float dist);
            CondorEnVista = t != null;
            // si E/Y recogería o depositaría algo aquí, manda el recolector
            if (t == null || RecolectorOcupado(p)) { ProgresoObservar = 0f; return; }
            IndicacionObservar = "Mantén " + (Mando.Conectado ? "Y" : "E") + " · Observar cóndor andino";
            if (!MantieneInteract()) { ProgresoObservar = 0f; return; }   // soltar cancela
            ProgresoObservar += Time.deltaTime / Mathf.Max(0.1f, tiempoObservar);
            if (ProgresoObservar < 1f) return;
            ProgresoObservar = 0f; IndicacionObservar = "";
            objetivo.especieVista = true;
            objetivo.especieDetalle = t.name + " observado en pantalla a " + dist.ToString("0") + " m";
            if (RecorridoHUD.Instancia != null && !objetivo.Listo)
                RecorridoHUD.Instancia.MostrarAviso("Sector " + objetivo.nombre + ": observaste el cóndor andino planeando sobre la puna.", 3f);
        }

        /// Un cóndor del sector dentro de la zona central-superior del visor, a ≤ distanciaObservar del Guardián y sin
        /// terreno ni objetos delante (el cóndor no tiene collider: cualquier choque del rayo es algo que lo tapa).
        Transform CondorVisible(Sector s, Camera cam, Vector3 p, out float dist)
        {
            dist = 0f;
            foreach (var t in s.ejemplares)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                var vp = cam.WorldToViewportPoint(t.position);
                if (vp.z <= 0f || !zonaPantalla.Contains(new Vector2(vp.x, vp.y))) continue;
                float d = Vector3.Distance(p, t.position);
                if (d > distanciaObservar) continue;
                // la línea de vista se corta 3 m antes del ave para no chocar con su propio cuerpo
                var hasta = t.position - (t.position - cam.transform.position).normalized * 3f;
                if (Physics.Linecast(cam.transform.position, hasta, ~Guardianes.Jugador.OclusoresCamara.Mascara, QueryTriggerInteraction.Ignore)) continue;
                dist = d; return t;
            }
            return null;
        }

        bool RecolectorOcupado(Vector3 p)
        {
            if (recolector == null) return false;
            float rr = recolector.radioRecoger * recolector.radioRecoger, rd = recolector.radioDepositar * recolector.radioDepositar;
            foreach (var r in Residuo.Activos) if (r != null && (r.transform.position - p).sqrMagnitude <= rr) return true;
            if (recolector.Carga.Count > 0)
                foreach (var c in Contenedor.Todos) if (c != null && c.activo && (c.transform.position - p).sqrMagnitude <= rd) return true;
            return false;
        }

        /// La misma tecla que recoger/depositar (E / Y), mantenida.
        static bool MantieneInteract() => Entrada.InteractuarMantenido;

        /// <summary>Marca un sector como ya restaurado (partida guardada), sin recompensa ni aviso.</summary>
        public void RestaurarCompleto(string nombre)
        {
            if (sectores == null) return;
            foreach (var s in sectores)
                if (s.nombre == nombre && !s.completo) { s.completo = true; s.especieVista = true; Completos++; }
        }

        /// <summary>Sector del residuo (o null).</summary>
        public Sector SectorDe(Residuo r) => r != null && sectorDe.TryGetValue(r, out var s) ? s : null;

        void Completar(Sector s)
        {
            s.completo = true;
            Completos++;
            Guardianes.UI.Rangos.Sumar(25);
            if (IndiceSalud.Instancia != null) IndiceSalud.Instancia.Sumar(recompensa, "Sector " + s.nombre + " restaurado");
            string texto = "¡Sector " + s.nombre + " restaurado! +" + recompensa.ToString("0") + " al índice." +
                           (string.IsNullOrEmpty(s.alCompletar) ? "" : " " + s.alCompletar);
            if (Completos == sectores.Length) texto += "  Restauraste los " + sectores.Length + " sectores de la zona.";
            if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso(texto, 6f);
            Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 0.9f, 0f);
            OnSectorCompleto?.Invoke(s);
        }
    }
}
