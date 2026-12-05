using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Ambiente;
using Guardianes.Jugador;
using Guardianes.Recorrido;
using Guardianes.UI;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Misión «El secreto del deshielo» (prototipo de Zona 2 en Carlos_Laderas_ArtTest).
    /// 1) Seguir el arroyo aguas arriba: 3 muestras en orden (mantener E / Y), ficha de campo y una pregunta de razonamiento.
    /// 2) Observar 2 vizcachas sin asustarlas (mantener E / Y con el animal en el visor; correr cerca las espanta).
    /// 3) Encontrar 3 pistas en las morrenas (destellan solo de cerca; el panel dice si vas «frío» o «caliente»).
    /// 4) Presentar las conclusiones a la guía (Rosa sube junto a la laguna) y tomar una decisión ambiental.
    /// 5) Proyección de la decisión: las malas se pueden reconsiderar; la buena instala un sensor en el dique.
    /// Reutiliza: Bitácora (cada hallazgo es un PuntoInfo ya descubierto, así no cambia contador, brújula ni salida),
    /// RecorridoHUD.MostrarAviso, GestorAudio.Sfx, IndiceSalud.Sumar (una sola vez, al final), DialogoGuia y Vizcacha
    /// (solo sus campos públicos), y cede E / Y al recolector cuando hay un residuo o contenedor al alcance.
    /// </summary>
    public class MisionDeshielo : MonoBehaviour, IEstadoHUD
    {
        public static MisionDeshielo Instancia { get; private set; }
        public enum Etapa { SinEmpezar, Investigando, Conclusion, Completa }

        public PuntoInvestigacion[] muestras;
        public PuntoInvestigacion[] pistas;
        [Tooltip("Dónde espera la guía para escuchar las conclusiones.")]
        public Transform puntoEncuentro;
        [Tooltip("Sensor que aparece en el dique si la decisión es la informada (empieza inactivo).")]
        public GameObject estacionMonitoreo;
        public Transform luzEstacion;

        [Header("Ritmo")]
        public float tiempoMuestra = 1.6f;
        public float tiempoObservar = 2.5f;
        public int vizcachasObjetivo = 2;
        public float distObservar = 24f;
        public float radioGuia = 4.5f;
        public Rect zonaPantalla = new Rect(0.2f, 0.2f, 0.6f, 0.7f);

        [Header("Puntaje de conservación (solo al final, una vez)")]
        public float recompensaInformada = 4f;
        public float recompensaReconsiderada = 2f;

        public Etapa EtapaActual { get; private set; }
        public int MuestrasHechas { get; private set; }
        public int PistasHechas { get; private set; }
        public int VizcachasObservadas => observadas.Count;
        public int Sustos { get; private set; }
        public int AciertosPrimera { get; private set; }
        public int Hallazgos => MuestrasHechas + Mathf.Min(VizcachasObservadas, vizcachasObjetivo) + PistasHechas;
        public int TotalHallazgos => (muestras != null ? muestras.Length : 0) + vizcachasObjetivo + (pistas != null ? pistas.Length : 0);
        public float ProgresoAccion { get; private set; }
        public string Indicacion { get; private set; } = "";
        public readonly List<int> decisiones = new List<int>();

        HUDMisionDeshielo hud;
        Transform jugador; GuardianJugador guardian;
        RecolectorResiduos recolector;
        DialogoGuia guia; bool guiaHablo;
        Vector3 inicio;
        bool ocupado, esperarSoltar;
        PuntoInvestigacion muestraEnCurso; Vizcacha vizcachaEnCurso;
        readonly HashSet<Vizcacha> observadas = new HashSet<Vizcacha>();
        readonly List<Vizcacha> vizcachas = new List<Vizcacha>();
        readonly Dictionary<Vizcacha, Vector2> distOriginal = new Dictionary<Vizcacha, Vector2>();
        readonly Dictionary<Vizcacha, bool> visibleAntes = new Dictionary<Vizcacha, bool>();
        readonly Dictionary<PuntoInvestigacion, bool> primerIntento = new Dictionary<PuntoInvestigacion, bool>();
        float proximoPanel, proximoSusto, inicioMision;
        string cacheTitulo = "", cacheLineas = "", cachePie = "";

        static readonly Color Celeste = new Color(0.45f, 0.78f, 1f), Verde = new Color(0.5f, 0.84f, 0.48f),
                              Rojo = new Color(0.95f, 0.45f, 0.35f), Ambar = new Color(0.95f, 0.75f, 0.2f);
        const string cVerde = "#7FD67A", cGris = "#C9CDD2", cAmbar = "#F2C14E", cTenue = "#8A9096";

        void Awake()
        {
            if (Instancia != null && Instancia != this) { enabled = false; return; }
            Instancia = this;
        }

        void OnDestroy()
        {
            foreach (var kv in distOriginal) if (kv.Key != null) { kv.Key.distAlerta = kv.Value.x; kv.Key.distHuida = kv.Value.y; }
            if (Instancia == this) Instancia = null;
        }

        void Start()
        {
            if (muestras == null || muestras.Length == 0 || pistas == null)
            {
                var todas = FindObjectsByType<PuntoInvestigacion>(FindObjectsSortMode.None);
                var m = new List<PuntoInvestigacion>(); var p = new List<PuntoInvestigacion>();
                foreach (var x in todas) (x.tipo == TipoInvestigacion.Muestra ? m : p).Add(x);
                m.Sort((a, b) => a.orden.CompareTo(b.orden)); p.Sort((a, b) => a.orden.CompareTo(b.orden));
                muestras = m.ToArray(); pistas = p.ToArray();
            }
            foreach (var v in FindObjectsByType<Vizcacha>(FindObjectsSortMode.None))
            {
                vizcachas.Add(v); distOriginal[v] = new Vector2(v.distAlerta, v.distHuida); visibleAntes[v] = true;
            }
            guia = FindFirstObjectByType<DialogoGuia>();
            if (estacionMonitoreo != null) estacionMonitoreo.SetActive(false);
            hud = gameObject.AddComponent<HUDMisionDeshielo>();
            hud.Mostrar(false);
            ActivarMuestras();
        }

        // ------------------------------------------------------------------ bucle
        void Update()
        {
            if (jugador == null)
            {
                guardian = FindFirstObjectByType<GuardianJugador>();
                if (guardian == null) return;
                jugador = guardian.transform; inicio = jugador.position;
            }
            if (recolector == null) recolector = RecolectorResiduos.Instancia;
            var p = jugador.position;

            if (EtapaActual == Etapa.SinEmpezar) { EsperarInicio(p); return; }

            Sigilo(p);
            ActualizarPanel(p);

            Indicacion = ""; bool observando = false;
            if (hud.ModalAbierto || Time.timeScale == 0f || ocupado || (guia != null && guia.Hablando))
            {
                SoltarAccion(); hud.Indicacion("", 0f); hud.Visor(false, 0f); return;
            }
            if (RecolectorOcupado()) { SoltarAccion(); hud.Indicacion("", 0f); hud.Visor(false, 0f); return; }

            string tecla = Mando.Conectado ? "Y" : "E";
            // 1) presentar conclusiones a la guía
            if (EtapaActual == Etapa.Conclusion && guia != null && Plano(guia.transform.position - p) < radioGuia)
            {
                Indicacion = tecla + " · Presentar tus conclusiones a " + guia.nombre;
                if (Pulsado()) StartCoroutine(Conclusion());
            }
            // 2) muestra activa al alcance: mantener
            else if (MuestraCerca(p) is PuntoInvestigacion m)
            {
                Indicacion = "Mantén " + tecla + " · Tomar muestra de agua y sedimento";
                Mantener(tiempoMuestra, () =>
                {
                    if (muestraEnCurso != m) { muestraEnCurso = m; StartCoroutine(m.EscenaMuestra(jugador, () => muestraEnCurso == m ? ProgresoAccion : 0f)); }
                }, () => StartCoroutine(TomarMuestra(m)));
            }
            // 3) pista al alcance: pulsar
            else if (PistaCerca(p) is PuntoInvestigacion pi)
            {
                Indicacion = tecla + " · Examinar";
                if (Pulsado()) StartCoroutine(ExaminarPista(pi));
            }
            // 4) vizcacha en el visor: mantener sin acercarse
            else if (observadas.Count < vizcachasObjetivo && VizcachaObservable(p, out float dv) is Vizcacha v)
            {
                observando = true;
                Indicacion = "Mantén " + tecla + " · Observar vizcacha (" + Mathf.RoundToInt(dv) + " m)";
                if (vizcachaEnCurso != v) { vizcachaEnCurso = v; ProgresoAccion = 0f; }
                bool mantiene = Mantenido();
                if (!mantiene) esperarSoltar = false;
                if (mantiene && !esperarSoltar) ProgresoAccion += Time.deltaTime / tiempoObservar; else ProgresoAccion = 0f;
                if (ProgresoAccion >= 1f) { ProgresoAccion = 0f; RegistrarVizcacha(v, dv); }
            }
            else SoltarAccion();

            hud.Indicacion(Indicacion, ProgresoAccion);
            hud.Visor(observando && ProgresoAccion > 0f, ProgresoAccion);
        }

        void Mantener(float tiempo, System.Action alEmpezar, System.Action alCompletar)
        {
            if (!Mantenido()) { SoltarAccion(); return; }
            ProgresoAccion += Time.deltaTime / Mathf.Max(0.1f, tiempo);
            alEmpezar();
            if (ProgresoAccion < 1f) return;
            ProgresoAccion = 1f;
            alCompletar();
        }

        void SoltarAccion() { ProgresoAccion = 0f; muestraEnCurso = null; vizcachaEnCurso = null; }

        // ------------------------------------------------------------------ inicio
        void EsperarInicio(Vector3 p)
        {
            // empieza cuando la guía termina su presentación, o si el Guardián se aleja sin hablarle
            if (guia != null && guia.Hablando) { guiaHablo = true; return; }
            bool listo = guia == null ? Time.timeSinceLevelLoad > 5f : guiaHablo || Plano(p - inicio) > 30f;
            if (!listo || Time.timeScale == 0f) return;
            EtapaActual = Etapa.Investigando; inicioMision = Time.time;
            hud.Mostrar(true);
            string nombre = guia != null ? guia.nombre : "La guía";
            hud.AbrirModal(new HUDMisionDeshielo.Modal
            {
                cabecera = "NUEVA MISIÓN  ·  ZONA 2 · LADERAS", titulo = "El secreto del deshielo", color = Celeste,
                cuerpo = nombre + ": «El arroyo de este valle no se seca ni en la época sin lluvias. ¿De dónde viene su agua… y qué la pone en riesgo? " +
                         "Investígalo como un científico de campo:»\n\n" +
                         "1.  Sigue el arroyo aguas arriba y toma 3 muestras de agua y sedimento.\n" +
                         "2.  Observa 2 vizcachas sin asustarlas: camina despacio, sin correr.\n" +
                         "3.  Busca 3 pistas en las morrenas: brillan solo cuando estás cerca.\n" +
                         "4.  Preséntame tus conclusiones. Todo queda en tu bitácora (J).",
                alElegir = _ => { Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 0.6f, 0f); }
            });
        }

        // ------------------------------------------------------------------ muestras
        void ActivarMuestras()
        {
            for (int i = 0; i < muestras.Length; i++) muestras[i].Activo = i == MuestrasHechas;
        }

        PuntoInvestigacion MuestraCerca(Vector3 p)
        {
            if (MuestrasHechas >= muestras.Length) return null;
            var m = muestras[MuestrasHechas];
            return Plano(m.transform.position - p) < m.radio && Mathf.Abs(m.transform.position.y - p.y) < 4f ? m : null;
        }

        IEnumerator TomarMuestra(PuntoInvestigacion m)
        {
            ocupado = true;
            yield return new WaitForSeconds(1.1f);   // el frasco sube a las manos
            muestraEnCurso = null; ProgresoAccion = 0f;
            primerIntento[m] = true;
            PreguntarMuestra(m, new bool[m.opciones.Length]);
            ocupado = false;
        }

        void PreguntarMuestra(PuntoInvestigacion m, bool[] tachadas)
        {
            hud.AbrirModal(new HUDMisionDeshielo.Modal
            {
                cabecera = "FICHA DE CAMPO  ·  MUESTRA " + m.orden + " DE " + muestras.Length, titulo = m.titulo, color = Celeste,
                lecturas = m, cuerpo = m.pregunta, opciones = m.opciones, tachadas = tachadas,
                alElegir = i =>
                {
                    if (i == m.correcta)
                    {
                        Guardianes.Audio.GestorAudio.Sfx("depositar_bien", 0.7f, 0f);
                        if (primerIntento[m]) AciertosPrimera++;
                        m.MarcarHecho(); MuestrasHechas++; ActivarMuestras();
                        Registrar(m.titulo, m.cifra, m.hallazgo, m.fuente, Celeste);
                        hud.AbrirModal(new HUDMisionDeshielo.Modal
                        {
                            cabecera = "REGISTRADO EN LA BITÁCORA", titulo = m.titulo, color = Verde, cuerpo = m.explicacion,
                            alElegir = _ => DespuesDeHallazgo(MuestrasHechas < muestras.Length
                                ? "Sigue el arroyo aguas arriba: muestra " + (MuestrasHechas + 1) + " de " + muestras.Length + "."
                                : "Ya seguiste el arroyo hasta donde permite el área protegida.")
                        });
                    }
                    else
                    {
                        Guardianes.Audio.GestorAudio.Sfx("depositar_mal", 0.6f, 0f);
                        primerIntento[m] = false; tachadas[i] = true;
                        hud.AbrirModal(new HUDMisionDeshielo.Modal
                        {
                            cabecera = "REVISA TUS LECTURAS", titulo = "Eso no encaja con lo que mediste", color = Ambar,
                            cuerpo = "Mira otra vez la temperatura, el color del agua y la forma de los granos del sedimento. " +
                                     "Un buen científico de campo saca conclusiones de lo que mide, no de lo que supone.",
                            alElegir = _ => PreguntarMuestra(m, tachadas)
                        });
                    }
                }
            });
        }

        // ------------------------------------------------------------------ pistas
        PuntoInvestigacion PistaCerca(Vector3 p)
        {
            foreach (var x in pistas)
                if (x != null && !x.Hecho && Plano(x.transform.position - p) < x.radio && Mathf.Abs(x.transform.position.y - p.y) < 5f) return x;
            return null;
        }

        IEnumerator ExaminarPista(PuntoInvestigacion x)
        {
            ocupado = true;
            x.MarcarHecho();
            StartCoroutine(x.EscenaPista());
            Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 0.5f, 0f);
            yield return new WaitForSeconds(1.8f);
            PistasHechas++;
            Registrar(x.titulo, x.cifra, x.hallazgo, x.fuente, Ambar);
            hud.AbrirModal(new HUDMisionDeshielo.Modal
            {
                cabecera = "PISTA EN LAS MORRENAS  ·  " + PistasHechas + " DE " + pistas.Length, titulo = x.titulo, color = Ambar, cuerpo = x.hallazgo,
                alElegir = _ => DespuesDeHallazgo(PistasHechas < pistas.Length ? (pistas.Length - PistasHechas == 1 ? "Queda 1 pista" : "Quedan " + (pistas.Length - PistasHechas) + " pistas") + " en las morrenas." : "Tienes todas las pistas de las morrenas.")
            });
            ocupado = false;
        }

        // ------------------------------------------------------------------ vizcachas
        void Sigilo(Vector3 p)
        {
            bool corre = guardian != null && guardian.Corriendo;
            foreach (var v in vizcachas)
            {
                if (v == null) continue;
                var d0 = distOriginal[v];
                // correr hace ruido: la colonia se espanta desde más lejos (solo se ajustan sus campos públicos)
                v.distAlerta = corre ? Mathf.Max(d0.x, 26f) : d0.x;
                v.distHuida = corre ? Mathf.Max(d0.y, 17f) : d0.y;
                bool vis = Visible(v);
                if (visibleAntes[v] && !vis && Plano(v.transform.position - p) < 30f && observadas.Count < vizcachasObjetivo)
                {
                    Sustos++;
                    if (Time.time > proximoSusto && RecorridoHUD.Instancia != null)
                    {
                        proximoSusto = Time.time + 6f;
                        RecorridoHUD.Instancia.MostrarAviso("¡La vizcacha huyó a su escondite! " + (corre ? "Correr la asusta: camina despacio." : "Te acercaste demasiado: obsérvala desde más lejos.") +
                                                            " Volverá a su roca si te alejas.", 5f);
                    }
                }
                visibleAntes[v] = vis;
            }
        }

        static bool Visible(Vizcacha v)
        {
            var r = v.GetComponentInChildren<Renderer>();
            return r != null && r.enabled && v.gameObject.activeInHierarchy;
        }

        Vizcacha VizcachaObservable(Vector3 p, out float dist)
        {
            dist = 0f;
            var cam = Camera.main; if (cam == null) return null;
            Vizcacha mejor = null; float dm = float.MaxValue;
            foreach (var v in vizcachas)
            {
                if (v == null || observadas.Contains(v) || !Visible(v)) continue;
                var pos = v.transform.position + Vector3.up * 0.35f;
                float d = Vector3.Distance(p, pos);
                if (d > distObservar) continue;
                var vp = cam.WorldToViewportPoint(pos);
                if (vp.z <= 0f || !zonaPantalla.Contains(new Vector2(vp.x, vp.y))) continue;
                if (Physics.Linecast(cam.transform.position, pos, out var hit, ~Guardianes.Jugador.OclusoresCamara.Mascara, QueryTriggerInteraction.Ignore) &&
                    !hit.transform.IsChildOf(v.transform) && !hit.transform.IsChildOf(jugador)) continue;
                float centro = Vector2.Distance(new Vector2(vp.x, vp.y), new Vector2(0.5f, 0.5f));
                if (centro < dm) { dm = centro; mejor = v; dist = d; }
            }
            return mejor;
        }

        void RegistrarVizcacha(Vizcacha v, float d)
        {
            observadas.Add(v); vizcachaEnCurso = null; esperarSoltar = true;   // cada observación empieza al volver a pulsar
            bool alerta = d < distOriginal[v].x;
            Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 0.5f, 0f);
            string titulo = "Vizcacha " + observadas.Count + " · " + (alerta ? "alerta en su roca" : "tomando sol");
            string texto = alerta
                ? "Se irguió y te miró fijo: está en alerta. Si te acercas más, silba para avisar a su colonia y salta a esconderse entre las piedras."
                : "Sentada sobre la roca, toma sol sin moverse. En la mañana helada de altura, el sol de las rocas la ayuda a mantener el calor.";
            Registrar(titulo, Mathf.RoundToInt(d) + " m", texto + " La observaste a " + Mathf.RoundToInt(d) + " m, sin asustarla.", "Lagidium peruanum", Verde);
            if (RecorridoHUD.Instancia != null)
                RecorridoHUD.Instancia.MostrarAviso("Vizcacha observada (" + observadas.Count + "/" + vizcachasObjetivo + "): " + (alerta ? "alerta en su roca." : "tomando sol.") +
                    (observadas.Count < vizcachasObjetivo ? " Busca otra." : Sustos == 0 ? " ¡Las observaste sin asustarlas!" : " Ya tienes tus observaciones."), 4f);
            DespuesDeHallazgo(null);
        }

        // ------------------------------------------------------------------ bitácora y avance
        /// <summary>
        /// Guarda el hallazgo en la Bitácora (J). La bitácora no tiene desplazamiento y la zona ya llena su lista con
        /// los hitos, así que la misión usa UNA sola entrada —un PuntoInfo ya descubierto, que no cuenta como lugar
        /// pendiente— con el resumen acumulado del cuaderno de campo; cada hallazgo se anuncia aparte con un aviso.
        /// </summary>
        void Registrar(string titulo, string cifra, string texto, string fuente, Color color)
        {
            if (cuaderno == null)
            {
                var go = new GameObject("Z_Deshielo_Cuaderno_de_campo");
                go.transform.SetParent(transform, false);
                cuaderno = go.AddComponent<PuntoInfo>();
                cuaderno.descubierto = true; cuaderno.radio = 0f; cuaderno.color = Celeste;
            }
            bool fin = EtapaActual == Etapa.Completa;
            cuaderno.titulo = fin ? "El secreto del deshielo · Guardián del agua" : "El secreto del deshielo · cuaderno de campo";
            cuaderno.cifra = fin ? "Insignia" : Hallazgos + "/" + TotalHallazgos;
            cuaderno.texto = ResumenCuaderno();
            cuaderno.fuente = "Tu investigación de campo";
            hud.Toast("BITÁCORA (J)  ·  " + titulo);
        }

        PuntoInfo cuaderno;
        bool secretoDescubierto;

        /// Resumen corto (cabe en las dos líneas de una fila de la bitácora).
        string ResumenCuaderno()
        {
            string t = "";
            for (int i = 0; i < MuestrasHechas && i < muestras.Length; i++) t += (t == "" ? "" : "→") + muestras[i].temperatura.ToString("0");
            string agua = MuestrasHechas == 0 ? "sin muestras" : t + " °C" + (MuestrasHechas >= 2 ? " aguas arriba" : "") + ", harina glaciar";
            int nv = Mathf.Min(VizcachasObservadas, vizcachasObjetivo);
            string viz = (nv == 0 ? "ninguna aún" : nv + (nv == 1 ? " observada" : " observadas")) + (Sustos == 0 ? (nv > 0 ? " sin asustarlas" : "") : ", " + Huidas());
            var ps = new List<string>(); foreach (var x in pistas) if (x != null && x.Hecho) ps.Add(string.IsNullOrEmpty(x.corto) ? x.titulo.ToLowerInvariant() : x.corto);
            string s = "Agua: " + agua + "  ·  Vizcachas: " + viz + "  ·  Morrenas: " + (ps.Count == 0 ? "sin pistas" : string.Join(", ", ps));
            if (secretoDescubierto) s += "  ·  Origen: el glaciar";
            return s + ".";
        }

        void DespuesDeHallazgo(string siguiente)
        {
            if (EtapaActual == Etapa.Investigando && Hallazgos >= TotalHallazgos)
            {
                EtapaActual = Etapa.Conclusion;
                if (guia != null && puntoEncuentro != null)
                {
                    guia.transform.SetPositionAndRotation(puntoEncuentro.position, puntoEncuentro.rotation);
                }
                Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 0.9f, 0f);
                if (RecorridoHUD.Instancia != null)
                    RecorridoHUD.Instancia.MostrarAviso("¡Investigación completa! " + (guia != null ? guia.nombre : "La guía") +
                                                        " te espera junto a la laguna, sobre el arroyo: preséntale tus conclusiones.", 7f, RecorridoHUD.PrioImportante);
                return;
            }
            if (!string.IsNullOrEmpty(siguiente) && RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso(siguiente, 4f);
        }

        // ------------------------------------------------------------------ conclusión y decisión
        IEnumerator Conclusion()
        {
            ocupado = true;
            string nombre = guia != null ? guia.nombre : "Guía";
            string temps = "";
            foreach (var m in muestras) temps += (temps == "" ? "" : " → ") + m.temperatura.ToString("0") + " °C";
            bool fin = false;
            hud.AbrirModal(new HUDMisionDeshielo.Modal
            {
                cabecera = nombre.ToUpperInvariant() + "  ·  TUS EVIDENCIAS", titulo = "¿Qué descubriste?", color = Celeste,
                cuerpo = "•  Aguas arriba el agua está cada vez más fría: " + temps + ".\n" +
                         "•  Lleva harina glaciar: polvo de roca que solo muele el hielo.\n" +
                         "•  Las piedras son redondas abajo y angulosas cerca de la laguna.\n" +
                         "•  Estrías en un bloque errático, una morrena lateral y un dique de piedras sueltas.\n" +
                         "•  Vizcachas observadas: " + VizcachasObservadas + (Sustos == 0 ? ", sin asustar a ninguna." : " (" + Huidas() + ")."),
                alElegir = _ => fin = true
            });
            while (!fin) yield return null;
            ocupado = false;
            PreguntarOrigen(new bool[3], true);
        }

        void PreguntarOrigen(bool[] tachadas, bool primera)
        {
            string nombre = guia != null ? guia.nombre : "Guía";
            hud.AbrirModal(new HUDMisionDeshielo.Modal
            {
                cabecera = nombre.ToUpperInvariant() + "  ·  TU CONCLUSIÓN", titulo = "¿De dónde viene el agua del arroyo?", color = Celeste,
                cuerpo = nombre + ": «Con todo lo que mediste y encontraste, dime: ¿cuál es el secreto del deshielo?»",
                opciones = new[] {
                    "Del glaciar: el hielo se derrite, se junta en la laguna detrás de la morrena y baja por el arroyo.",
                    "De la lluvia que cae en la ciudad y sube por el valle.",
                    "De aguas termales que brotan bajo la tierra." },
                tachadas = tachadas,
                alElegir = i =>
                {
                    if (i == 0)
                    {
                        Guardianes.Audio.GestorAudio.Sfx("depositar_bien", 0.7f, 0f);
                        if (primera) AciertosPrimera++;
                        secretoDescubierto = true;
                        Registrar("El secreto del deshielo", "Glaciar", "El arroyo nace del deshielo: el glaciar se derrite, el agua se junta en la laguna que represa la morrena y baja por el valle. " +
                                  "El glaciar guarda agua como hielo y la suelta poco a poco, también en la época seca.", "Tu investigación de campo", Celeste);
                        hud.AbrirModal(new HUDMisionDeshielo.Modal
                        {
                            cabecera = nombre.ToUpperInvariant(), titulo = "¡Ese es el secreto!", color = Verde,
                            cuerpo = nombre + ": «Exacto. El glaciar es una reserva de agua: guarda la nieve como hielo y la va soltando poco a poco, incluso cuando no llueve. " +
                                     "Pero tus pistas también muestran el riesgo: la laguna crece con el deshielo y la sostiene un dique de piedras sueltas.»",
                            alElegir = _ => Decidir(new bool[3])
                        });
                    }
                    else
                    {
                        Guardianes.Audio.GestorAudio.Sfx("depositar_mal", 0.6f, 0f);
                        tachadas[i] = true;
                        hud.AbrirModal(new HUDMisionDeshielo.Modal
                        {
                            cabecera = nombre.ToUpperInvariant(), titulo = "Mira tus evidencias", color = Ambar,
                            cuerpo = i == 1 ? nombre + ": «La ciudad está abajo y el agua no sube por el valle. Tus lecturas dicen otra cosa: cuanto más arriba, más fría.»"
                                            : nombre + ": «Si fuera agua termal saldría tibia. Tú mediste " + muestras[muestras.Length - 1].temperatura.ToString("0") + " °C junto a la laguna.»",
                            alElegir = _ => PreguntarOrigen(tachadas, false)
                        });
                    }
                }
            });
        }

        static readonly string[] Opciones = {
            "Represar el arroyo con un muro para guardar más agua en la laguna.",
            "Vigilar la laguna y su dique con sensores, y preparar con la comunidad un plan de aviso.",
            "No hacer nada: el glaciar siempre dará agua." };

        void Decidir(bool[] tachadas)
        {
            string nombre = guia != null ? guia.nombre : "Guía";
            hud.AbrirModal(new HUDMisionDeshielo.Modal
            {
                cabecera = "LA DECISIÓN", titulo = "La comunidad del valle pide un consejo", color = Ambar,
                cuerpo = nombre + ": «Abajo viven familias que usan esta agua. Me preguntan qué hacer con la laguna. ¿Qué les recomendamos, con tus pruebas en la mano?»",
                opciones = Opciones, tachadas = tachadas,
                alElegir = i => { decisiones.Add(i); Proyectar(i, tachadas); }
            });
        }

        void Proyectar(int i, bool[] tachadas)
        {
            string nombre = guia != null ? guia.nombre : "Guía";
            if (i == 1)
            {
                Guardianes.Audio.GestorAudio.Sfx("depositar_bien", 0.7f, 0f);
                hud.AbrirModal(new HUDMisionDeshielo.Modal
                {
                    cabecera = "PROYECCIÓN  ·  DENTRO DE 25 AÑOS", titulo = "El valle sabe a tiempo", color = Verde,
                    cuerpo = "Sensores en la laguna miden su nivel cada día. Si el agua sube de golpe, la alarma suena abajo y las familias tienen tiempo de subir a zonas seguras. " +
                             "Así ya se vigilan otras lagunas glaciares de los Andes del Perú.\n\nY cuidar el glaciar —menos contaminación, respetar el área protegida— es cuidar el agua de mañana.",
                    alElegir = _ => StartCoroutine(Final())
                });
                return;
            }
            Guardianes.Audio.GestorAudio.Sfx("depositar_mal", 0.6f, 0f);
            tachadas[i] = true;
            hud.AbrirModal(new HUDMisionDeshielo.Modal
            {
                cabecera = "PROYECCIÓN  ·  DENTRO DE 25 AÑOS", titulo = i == 0 ? "Más agua, más peso sobre el dique" : "Un arroyo cada vez más flaco", color = Rojo,
                cuerpo = i == 0
                    ? "La laguna, más llena, empuja un dique que ya es de piedras sueltas: tú las viste rodar. Si un bloque de hielo cae al agua, la ola sería más grande y el valle tendría menos tiempo para escapar.\n\nGuardar agua no sirve si pone en riesgo a quienes viven abajo."
                    : "El glaciar sigue retrocediendo: entre 1976 y 2006 su frente subió 548 m, lo marcan las piedras del sendero. Cuando ya no quede hielo, en la época seca el arroyo llevará mucha menos agua.\n\nY sin nadie vigilando la laguna, una crecida tomaría al valle por sorpresa.",
                pie = nombre + ": «¿Lo pensamos otra vez?»   ·   " + (Mando.Conectado ? "A / Y" : "E / Enter") + " · continuar",
                alElegir = _ => Decidir(tachadas)
            });
        }

        IEnumerator Final()
        {
            ocupado = true;
            EtapaActual = Etapa.Completa;
            // escena: el sensor de monitoreo sube en el dique y su luz empieza a parpadear
            if (estacionMonitoreo != null)
            {
                estacionMonitoreo.SetActive(true);
                var t = estacionMonitoreo.transform; var destino = t.position;
                float k = 0f;
                while (k < 1f)
                {
                    k += Time.deltaTime / 2.2f;
                    t.position = destino - Vector3.up * 3.5f * (1f - Mathf.SmoothStep(0f, 1f, k));
                    yield return null;
                }
                t.position = destino;
                Guardianes.Audio.GestorAudio.Sfx("aviso", 0.5f, 0f);
                StartCoroutine(Parpadeo());
                if (jugador != null && guia != null) { var d = t.position - guia.transform.position; d.y = 0; if (d.sqrMagnitude > 0.1f) guia.transform.rotation = Quaternion.LookRotation(d); }
                yield return new WaitForSeconds(1.5f);
            }
            bool informada = decisiones.Count > 0 && decisiones[0] == 1;
            float puntos = informada ? recompensaInformada : recompensaReconsiderada;
            Guardianes.UI.Rangos.Sumar(60);
            if (IndiceSalud.Instancia != null) IndiceSalud.Instancia.Sumar(puntos, informada ? "Decisión informada: vigilar la laguna" : "Reconsideraste: vigilar la laguna");
            string nombre = guia != null ? guia.nombre : "La guía";
            Registrar("Guardián del agua", "Insignia", "Investigaste el deshielo, presentaste tus pruebas y recomendaste vigilar la laguna y avisar a tiempo a la comunidad.", "Misión «El secreto del deshielo»", Verde);
            int minutos = Mathf.Max(1, Mathf.RoundToInt((Time.time - inicioMision) / 60f));
            Guardianes.Audio.GestorAudio.Sfx("hito_descubierto", 1f, 0f);
            hud.AbrirModal(new HUDMisionDeshielo.Modal
            {
                cabecera = "MISIÓN COMPLETA  ·  EL SECRETO DEL DESHIELO", titulo = "Insignia: Guardián del agua", color = Verde,
                cuerpo = nombre + " y tú instalan la primera estación de alerta sobre el arroyo: medirá el agua que baja de la laguna y su sirena avisará al valle. «Gracias a tu investigación, la comunidad sabrá a tiempo si la laguna crece. Eso es ser guardián del apu.»\n\n" +
                         "•  Preguntas acertadas a la primera: " + AciertosPrimera + " de " + (muestras.Length + 1) + "\n" +
                         "•  Vizcachas: " + (Sustos == 0 ? "las observaste sin asustar a ninguna. Así se mira la fauna." : Huidas() + ". La próxima vez, camina despacio y obsérvalas de lejos.") + "\n" +
                         "•  Decisión: " + (informada ? "informada a la primera." : "la reconsideraste con tus pruebas: también es de científicos.") + "\n" +
                         "•  Puntaje de conservación: +" + puntos.ToString("0") + "  ·  Tiempo: " + minutos + " min",
                alElegir = _ =>
                {
                    if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso("Misión completa: El secreto del deshielo. Tus hallazgos están en la bitácora (J).", 6f, RecorridoHUD.PrioImportante);
                }
            });
            ocupado = false;
        }

        IEnumerator Parpadeo()
        {
            if (luzEstacion == null) yield break;
            var r = luzEstacion.GetComponent<Renderer>();
            var luz = luzEstacion.GetComponentInChildren<Light>();
            while (true)
            {
                bool on = Mathf.Repeat(Time.time, 1.2f) < 0.25f;
                if (r != null) r.enabled = on;
                if (luz != null) luz.enabled = on;
                yield return null;
            }
        }

        // ------------------------------------------------------------------ panel
        void ActualizarPanel(Vector3 p)
        {
            if (Time.unscaledTime >= proximoPanel)
            {
                proximoPanel = Time.unscaledTime + 0.25f;
                bool mOk = MuestrasHechas >= muestras.Length, vOk = VizcachasObservadas >= vizcachasObjetivo, pOk = PistasHechas >= pistas.Length;
                cacheTitulo = "<color=" + (EtapaActual == Etapa.Completa ? cVerde : cAmbar) + ">EL SECRETO DEL DESHIELO" + (EtapaActual == Etapa.Completa ? "  ✓" : "") + "</color>";
                string l1 = Linea(mOk, "Sigue el arroyo: muestras " + MuestrasHechas + "/" + muestras.Length +
                                  (mOk ? "" : "  <color=" + cTenue + ">" + Direccion(muestras[MuestrasHechas].transform.position, p) + "</color>"));
                string l2 = Linea(vOk, "Observa vizcachas sin asustarlas " + Mathf.Min(VizcachasObservadas, vizcachasObjetivo) + "/" + vizcachasObjetivo +
                                  (vOk ? "" : "  <color=" + cTenue + ">" + VizcachaPista(p) + "</color>"));
                string l3 = Linea(pOk, "Pistas de las morrenas " + PistasHechas + "/" + pistas.Length + (pOk ? "" : "  " + Rastro(p)));
                string nombre = guia != null ? guia.nombre : "la guía";
                string l4 = EtapaActual == Etapa.Investigando
                    ? "<color=" + cTenue + ">○ Presenta tus conclusiones a " + nombre + "</color>"
                    : Linea(EtapaActual == Etapa.Completa, "Presenta tus conclusiones a " + nombre +
                        (EtapaActual == Etapa.Conclusion && guia != null ? "  <color=" + cTenue + ">" + Direccion(guia.transform.position, p) + "</color>" : ""));
                cacheLineas = l1 + "\n" + l2 + "\n" + l3 + "\n" + l4;
                cachePie = EtapaActual == Etapa.Completa ? "Insignia: Guardián del agua  ·  Bitácora (J)"
                         : "Investigación " + Hallazgos + "/" + TotalHallazgos + "  ·  Bitácora (J)";
            }
            float prog = EtapaActual == Etapa.Completa ? 1f : (float)Hallazgos / Mathf.Max(1, TotalHallazgos);
            hud.Panel(cacheTitulo, cacheLineas, prog, cachePie);
        }

        static string Linea(bool ok, string s) => "<color=" + (ok ? cVerde : cGris) + ">" + (ok ? "✓ " : "○ ") + s + "</color>";

        string VizcachaPista(Vector3 p)
        {
            Vizcacha mejor = null; float dm = float.MaxValue;
            foreach (var v in vizcachas)
            {
                if (v == null || observadas.Contains(v)) continue;
                float d = Plano(v.transform.position - p);
                if (d < dm) { dm = d; mejor = v; }
            }
            return mejor == null ? "" : Direccion(mejor.transform.position, p);
        }

        /// Las pistas no se marcan en el mapa: solo se dice si el Guardián va frío o caliente.
        string Rastro(Vector3 p)
        {
            float dm = float.MaxValue;
            foreach (var x in pistas) if (x != null && !x.Hecho) dm = Mathf.Min(dm, Plano(x.transform.position - p));
            if (dm < 25f) return "<color=#FF8A5B>¡muy cerca!</color>";
            if (dm < 60f) return "<color=#F2C14E>caliente</color>";
            if (dm < 130f) return "<color=#C9CDD2>tibio</color>";
            return "<color=#7FB8E6>frío</color>";
        }

        static readonly string[] Flechas = { "↑", "↗", "→", "↘", "↓", "↙", "←", "↖" };

        string Direccion(Vector3 objetivo, Vector3 p)
        {
            var dir = objetivo - p; dir.y = 0f;
            var cam = Camera.main != null ? Camera.main.transform : jugador;
            var f = cam.forward; f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            float ang = Vector3.SignedAngle(f, dir, Vector3.up);
            return Mathf.RoundToInt(dir.magnitude) + " m " + Flechas[((Mathf.RoundToInt(ang / 45f) % 8) + 8) % 8];
        }

        // ------------------------------------------------------------------ entrada
        bool RecolectorOcupado() => recolector != null && recolector.Indicacion.StartsWith("E ·");

        bool Pulsado() => Entrada.Interactuar || (simularPulsar && !(simularPulsar = false));

        bool Mantenido() => Entrada.InteractuarMantenido || simularMantener;

        /// <summary>Estado de la misión para el guardado: etapa|muestras|pistas hechas (0/1 por pista)|vizcachas.</summary>
        public string ExportarEstado()
        {
            string bits = "";
            if (pistas != null) foreach (var x in pistas) bits += x != null && x.Hecho ? "1" : "0";
            return (int)EtapaActual + "|" + MuestrasHechas + "|" + bits + "|" + VizcachasObservadas;
        }

        /// <summary>Vuelve a dejar la misión como estaba en una partida guardada (sin repetir avisos ni recompensas).</summary>
        public void RestaurarEstado(string estado)
        {
            if (string.IsNullOrEmpty(estado)) return;
            var p = estado.Split('|');
            if (p.Length < 4) return;
            int.TryParse(p[0], out int etapa); int.TryParse(p[1], out int nm); int.TryParse(p[3], out int nv);
            if (etapa == (int)Etapa.Completa) { RestaurarCompleta(); return; }
            EtapaActual = (Etapa)Mathf.Clamp(etapa, 0, 2);
            if (muestras != null)
            {
                MuestrasHechas = Mathf.Clamp(nm, 0, muestras.Length);
                for (int i = 0; i < MuestrasHechas; i++) if (muestras[i] != null) muestras[i].MarcarHecho();
                ActivarMuestras();
            }
            if (pistas != null)
            {
                PistasHechas = 0;
                for (int i = 0; i < pistas.Length && i < p[2].Length; i++)
                    if (p[2][i] == '1' && pistas[i] != null) { pistas[i].MarcarHecho(); PistasHechas++; }
            }
            for (int i = 0; i < vizcachas.Count && observadas.Count < nv; i++) if (vizcachas[i] != null) observadas.Add(vizcachas[i]);
            if (EtapaActual != Etapa.SinEmpezar)
            {
                guiaHablo = true;
                if (hud != null) hud.Mostrar(true);
                if (inicioMision <= 0f) inicioMision = Time.time;
            }
            if (EtapaActual == Etapa.Conclusion && guia != null && puntoEncuentro != null)
                guia.transform.SetPositionAndRotation(puntoEncuentro.position, puntoEncuentro.rotation);
        }

        /// <summary>Deja la misión terminada sin repetirla (partida guardada con la misión ya resuelta).</summary>
        public void RestaurarCompleta()
        {
            EtapaActual = Etapa.Completa;
            if (muestras != null) { MuestrasHechas = muestras.Length; foreach (var m in muestras) if (m != null) { m.MarcarHecho(); m.Activo = false; } }
            if (pistas != null) { PistasHechas = pistas.Length; foreach (var x in pistas) if (x != null) { x.MarcarHecho(); x.Activo = false; } }
            if (estacionMonitoreo != null) estacionMonitoreo.SetActive(true);
            if (hud != null) hud.Mostrar(false);
            if (guia != null && puntoEncuentro != null) guia.transform.SetPositionAndRotation(puntoEncuentro.position, puntoEncuentro.rotation);
        }

        // pruebas en Play (desde el editor): simulan E / Y
        [System.NonSerialized] public bool simularMantener, simularPulsar;
        public HUDMisionDeshielo HUD => hud;

        string Huidas() => Sustos == 1 ? "una huyó por tu culpa" : "huyeron " + Sustos + " veces";

        // ------------------------------------------------------------------ lo que ve el GestorHUD
        public bool VentanaAbierta => hud != null && hud.ModalAbierto;
        public string Progreso => EtapaActual == Etapa.SinEmpezar ? "" :
            "El secreto del deshielo  ·  " + (EtapaActual == Etapa.Completa ? "misión completa" : "investigación " + Hallazgos + "/" + TotalHallazgos);
        public float ProgresoNormalizado => EtapaActual == Etapa.Completa ? 1f : (float)Hallazgos / Mathf.Max(1, TotalHallazgos);
        public int Version => Hallazgos * 10 + (int)EtapaActual;
        public bool TieneDestino => DestinoActual(out _);
        public Vector3 Destino { get { DestinoActual(out var d); return d; } }

        /// Siguiente paso sugerido: la muestra que toca, una vizcacha, las pistas (sin destino: se buscan) o la guía.
        public string Objetivo
        {
            get
            {
                if (muestras == null) return "";
                switch (EtapaActual)
                {
                    case Etapa.Investigando:
                        if (MuestrasHechas < muestras.Length) return "Toma la muestra " + (MuestrasHechas + 1) + " del arroyo";
                        if (VizcachasObservadas < vizcachasObjetivo) return "Observa una vizcacha sin asustarla";
                        if (PistasHechas < pistas.Length) return "Busca pistas en las morrenas: vas " + RastroPlano();
                        return "";
                    case Etapa.Conclusion: return "Presenta tus conclusiones a " + (guia != null ? guia.nombre : "la guía");
                    default: return "";
                }
            }
        }

        bool DestinoActual(out Vector3 d)
        {
            d = Vector3.zero;
            if (EtapaActual == Etapa.Conclusion && guia != null) { d = guia.transform.position; return true; }
            if (EtapaActual != Etapa.Investigando || muestras == null || jugador == null) return false;
            if (MuestrasHechas < muestras.Length) { d = muestras[MuestrasHechas].transform.position; return true; }
            if (VizcachasObservadas < vizcachasObjetivo)
            {
                float dm = float.MaxValue; bool hay = false;
                foreach (var v in vizcachas)
                {
                    if (v == null || observadas.Contains(v)) continue;
                    float x = Plano(v.transform.position - jugador.position);
                    if (x < dm) { dm = x; d = v.transform.position; hay = true; }
                }
                return hay;
            }
            return false;
        }

        string RastroPlano()
        {
            if (jugador == null) return "frío";
            float dm = float.MaxValue;
            foreach (var x in pistas) if (x != null && !x.Hecho) dm = Mathf.Min(dm, Plano(x.transform.position - jugador.position));
            return dm < 25f ? "¡muy cerca!" : dm < 60f ? "caliente" : dm < 130f ? "tibio" : "frío";
        }

        static float Plano(Vector3 d) { d.y = 0f; return d.magnitude; }
    }
}
