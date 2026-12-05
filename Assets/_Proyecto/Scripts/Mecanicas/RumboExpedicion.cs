using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Jugador;
using Guardianes.Recorrido;
using Guardianes.UI;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// «Rumbo de expedición». Se crea en las escenas que EstiloExpedicion.Admite(…, Capacidad.Rumbo) (Carlos_ArtTest,
    /// Zona1_Puna, Zona2_Laderas y Zona3_Glaciar) que tengan sectores.
    /// Le dice al HUD cuál es el siguiente paso de la misión por sectores y hacia dónde queda. No crea paneles ni
    /// brújulas: implementa <see cref="IEstadoHUD"/>, la misma vía que usa la misión de Laderas, y el
    /// <see cref="GestorHUD"/> ya dibuja el objetivo con su flecha y la distancia en metros (arriba a la izquierda).
    ///
    /// Guía por PARADAS fijas: la parada activa es el primer sector sin completar en orden
    /// (<see cref="SectoresZona.ParadaActiva"/>: Pampa de la Apacheta → Laguna y bofedal → Mirador del apu) y no cambia
    /// al caminar. Lo hecho en otras paradas sigue contando (SectoresZona no cambia); solo la guía es lineal.
    /// Orden de los pasos dentro de la parada activa:
    ///   1. el lugar sin descubrir más cercano (su gema destaca a menos de 120 m: ver «señal»);
    ///   Sector con síntesis (modalidad A, <see cref="Sector.TieneSintesis"/>): con los lugares descubiertos, abrir el cuaderno
    ///   y registrar la síntesis, si es válida y la escena tiene cuaderno; si no, «datos por revisar» (nunca una tarea
    ///   que no se pueda hacer). Residuos y fauna son opcionales y NO se guían.
    ///   Sector sin síntesis (modalidad B, requisitos históricos):
    ///   2. el residuo de la parada en el suelo más cercano, si cabe en la mochila;
    ///   3. con la mochila llena, o sin residuos de la parada en el suelo y con carga, el acopio más cercano;
    ///   4. la especie de la parada (el ejemplar válido más cercano; el cóndor se busca en el cielo, sin destino).
    /// Prioridad con la misión de Laderas: mientras la misión tiene un objetivo, el rumbo calla (GestorHUD.MisionManda);
    /// al terminarla (Etapa.Completa no tiene objetivo) el rumbo vuelve. Solo se muestra una orientación a la vez.
    /// Si el Guardián está fuera de la parada activa, el objetivo dice «Ve a …» y la flecha apunta a esa misma tarea;
    /// sin avisos ni penalización. Al completarla, pasa a la siguiente parada.
    /// El destino se mantiene hasta resolverse, salvo que aparezca otro del mismo tipo a menos del 60 % de la distancia
    /// (así no salta de un residuo a otro al caminar). Cerca del destino el texto cambia a una pista corta; con
    /// residuos, acopio y especie la flecha se oculta (los últimos metros se buscan mirando el entorno); con un lugar
    /// se mantiene hasta descubrirlo.
    ///
    /// Solo lee el estado de SectoresZona, PuntoInfo, Residuo, RecolectorResiduos y Contenedor: no cambia misiones,
    /// recompensas ni el índice de salud. Recalcula 4 veces por segundo, sin buscar objetos en la escena.
    /// </summary>
    public class RumboExpedicion : MonoBehaviour, IEstadoHUD
    {
        /// <summary>Obsoleta: ya no decide dónde se crea el rumbo (ver <see cref="EstiloExpedicion.Admite"/>). Se conserva por compatibilidad.</summary>
        public const string Escena = "Carlos_ArtTest";

        public static RumboExpedicion Instancia { get; private set; }

        [Tooltip("Segundos entre recálculos del objetivo.")]
        public float intervalo = 0.25f;
        [Tooltip("Metros a los que un residuo se considera cerca (la flecha se oculta).")]
        public float cercaResiduo = 10f;
        [Tooltip("Metros a los que un lugar se considera cerca.")]
        public float cercaLugar = 25f;
        [Tooltip("Metros a los que el acopio se considera cerca.")]
        public float cercaAcopio = 7f;
        [Tooltip("Fracción de la distancia actual a la que otro candidato pasa a ser el destino.")]
        [Range(0.2f, 1f)] public float cambioSiMasCerca = 0.6f;

        [Header("Señal del lugar pendiente (solo el que es objetivo)")]
        [Tooltip("Metros (en planta) a los que la gema del hito objetivo empieza a destacar.")]
        public float distanciaSenal = 120f;
        [Tooltip("Escala de la gema cuando destaca de lejos (1 = tamaño original, unos 0,9 m); a ≤ 15 m vuelve a 1.")]
        public float escalaSenal = 2.4f;
        [Tooltip("Cuánto aumenta el brillo de la gema en el pulso (0 = sin pulso).")]
        public float pulsoSenal = 0.6f;

        enum Paso { Ninguno, Lugar, Residuo, Acopio, Especie, Condor, Sintesis, Bloqueado }

        SectoresZona zona;
        Paso paso;
        Transform destino;
        Sector sectorObjetivo;
        bool cerca;
        bool fuera, fueraCalculado;   // el Guardián está fuera de la parada activa (se decide en Calcular)
        string objetivo = "";
        float proximo, proximaBusquedaCuaderno;
        CuadernoExpedicion cuaderno;
        int version;

        // ------------------------------------------------------------------ IEstadoHUD (lo lee GestorHUD cada frame)
        // con el cuaderno de expedición abierto el HUD se recoge (GestorHUD: «modo ventana», como con los diálogos)
        public bool VentanaAbierta => Guardianes.UI.CuadernoExpedicion.AbiertoAhora;
        public string Objetivo => objetivo;
        // cerca de un lugar la flecha se mantiene: el hito se descubre a 9 m y la pista no debe dejar al jugador sin rumbo
        public bool TieneDestino => destino != null && (fuera || !cerca || paso == Paso.Lugar) && destino.gameObject.activeInHierarchy;
        public Vector3 Destino => destino != null ? destino.position : Vector3.zero;
        public string Progreso => "";              // el detalle ya lo muestra el panel de sectores: no se duplica
        public float ProgresoNormalizado => 0f;
        public int Version => version;

        /// <summary>
        /// Tipo del objetivo para el icono del HUD (solo lectura): «Lugar», «Residuo», «Acopio», «Observar» (especie o
        /// cóndor), «Parada» (fuera de la parada activa) o «» sin objetivo.
        /// </summary>
        public string Tipo
        {
            get
            {
                if (paso == Paso.Ninguno || paso == Paso.Bloqueado) return "";
                if (fuera) return "Parada";
                if (paso == Paso.Sintesis) return "Lugar";
                return paso == Paso.Especie || paso == Paso.Condor ? "Observar" : paso.ToString();
            }
        }
        /// <summary>El Guardián está cerca del destino (la pista de cercanía está activa).</summary>
        public bool Cerca => cerca;

        /// <summary>Paso y destino actuales (para pruebas y diagnóstico).</summary>
        public string Diagnostico => paso + (destino != null ? " → " + destino.name : "") + (cerca ? " (cerca)" : "") + (fuera ? " (fuera de la parada)" : "");

        // ------------------------------------------------------------------ arranque (escenas con Capacidad.Rumbo)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Agregar(); }
            Agregar();
        }
        static bool registrado;

        static void Agregar() => Asegurar(SectoresZona.Instancia);

        /// <summary>
        /// Crea el rumbo junto a los sectores si la escena lo admite. Lo llama también SectoresZona al arrancar: las zonas
        /// oficiales arman sus sectores al cargar y el orden respecto de este registro no está garantizado.
        /// </summary>
        public static void Asegurar(SectoresZona z)
        {
            if (z == null || !EstiloExpedicion.Admite(SceneManager.GetActiveScene().name, EstiloExpedicion.Capacidad.Rumbo)) return;
            if (z.GetComponent<RumboExpedicion>() != null) return;
            z.gameObject.AddComponent<RumboExpedicion>();
        }

        void Awake()
        {
            if (Instancia == null) Instancia = this;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Start()
        {
            zona = GetComponent<SectoresZona>();
            if (zona == null || zona.sectores == null || zona.sectores.Length == 0) enabled = false;
        }

        void OnDisable() => SoltarSenal();

        void Update()
        {
            ActualizarSenal();
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + intervalo;
            var j = RecorridoHUD.Jugador;
            if (j == null) return;
            Calcular(j.position);
        }

        // ------------------------------------------------------------------ cálculo
        void Calcular(Vector3 p)
        {
            // la misión de Laderas manda mientras tenga objetivo: aquí no queda ni destino ni señal en el hito
            if (GestorHUD.MisionManda) { fueraCalculado = false; Fijar(Paso.Ninguno, null, null, p); return; }

            // la parada activa es fija (primer sector sin completar en orden); no depende de dónde se camine
            var s = zona.ParadaActiva;
            if (s == null) { fueraCalculado = false; Fijar(Paso.Ninguno, null, null, p); return; }
            // fuera de la parada el texto invita a ir o volver, y la flecha apunta a su siguiente tarea
            fueraCalculado = zona.Actual != s;

            var rec = RecolectorResiduos.Instancia;
            int carga = rec != null ? rec.Carga.Count : 0;
            bool llena = rec != null && carga >= rec.capacidad;

            // 1. lugares pendientes del sector: primero, porque son el punto de referencia fijo del sector (antes
            //    competían con los residuos por cercanía y el lugar casi nunca llegaba a ser el objetivo)
            {
                Transform mejor = null; Paso tipo = Paso.Ninguno; float dm = float.MaxValue;
                if (s.hitos != null)
                    foreach (var h in s.hitos)
                        if (h != null && !h.descubierto) Considerar(h.transform, Paso.Lugar, p, ref mejor, ref tipo, ref dm);
                if (mejor != null) { Fijar(Paso.Lugar, ConHisteresis(s, Paso.Lugar, mejor, dm, p), s, p); return; }
            }

            // sector con síntesis (modalidad A): con los lugares descubiertos solo falta registrar la síntesis; los
            // residuos y la fauna son opcionales y no se guían (SectoresZona: Listo = HitosOk && síntesis registrada)
            if (s.TieneSintesis)
            {
                fueraCalculado = false;   // el cuaderno se abre desde cualquier punto: no hay que volver a la parada
                if (s.SintesisRegistrada) { Fijar(Paso.Ninguno, null, null, p); return; }   // a la espera de que se complete
                // síntesis inválida o sin cuaderno: no se presenta como algo que se pueda registrar (SectoresZona ya lo avisa en consola)
                Fijar(s.SintesisValida(out _) && HayCuaderno() ? Paso.Sintesis : Paso.Bloqueado, null, s, p);
                return;
            }

            // 2. residuos del sector en el suelo (el más cercano, con histéresis) si cabe alguno más en la mochila
            if (!llena)
            {
                Transform mejor = null; Paso tipo = Paso.Ninguno; float dm = float.MaxValue;
                foreach (var r in s.residuos)
                    if (EnElSuelo(s, r)) Considerar(r.transform, Paso.Residuo, p, ref mejor, ref tipo, ref dm);
                if (mejor != null) { Fijar(Paso.Residuo, ConHisteresis(s, Paso.Residuo, mejor, dm, p), s, p); return; }
            }

            // 3. acopio: mochila llena o ya no quedan residuos del sector en el suelo (sirve cualquier acopio: no es
            //    una tarea «de la parada», así que no se dice «vuelve a…»)
            if (carga > 0 && (llena || !s.ResiduosOk)) { fueraCalculado = false; Fijar(Paso.Acopio, AcopioMasCercano(p), s, p); return; }

            // 4. especie del sector
            if (!s.EspecieOk)
            {
                if (s.especie == EspecieSector.Condor)
                {   // el cóndor no tiene destino; fuera de la parada se orienta hacia su lugar más cercano
                    Fijar(Paso.Condor, fueraCalculado ? HitoMasCercano(s, p, false) : null, s, p);
                    return;
                }
                Fijar(Paso.Especie, EjemplarMasCercano(s, p), s, p);
                return;
            }

            // a la espera de que SectoresZona dé el sector por completo (ocurre en su siguiente Update)
            Fijar(Paso.Ninguno, null, null, p);
        }

        /// La escena admite el cuaderno y lo tiene creado (sin él no se manda al jugador a abrirlo).
        bool HayCuaderno()
        {
            if (!EstiloExpedicion.Admite(SceneManager.GetActiveScene().name, EstiloExpedicion.Capacidad.Cuaderno)) return false;
            if (cuaderno == null && Time.unscaledTime >= proximaBusquedaCuaderno)
            {
                proximaBusquedaCuaderno = Time.unscaledTime + 2f;
                cuaderno = FindFirstObjectByType<CuadernoExpedicion>();
            }
            return cuaderno != null;
        }

        /// El destino actual sigue mientras sea válido y del mismo tipo, salvo que el nuevo esté claramente más cerca.
        Transform ConHisteresis(Sector s, Paso tipo, Transform mejor, float dm, Vector3 p)
        {
            if (paso == tipo && mejor != destino && Vigente(s) &&
                dm > Plano(destino.position - p) * cambioSiMasCerca * cambioSiMasCerca) return destino;
            return mejor;
        }

        void Considerar(Transform t, Paso tipo, Vector3 p, ref Transform mejor, ref Paso mejorTipo, ref float dm)
        {
            float d = Plano(t.position - p);
            if (d < dm) { dm = d; mejor = t; mejorTipo = tipo; }
        }

        /// El destino actual todavía es un lugar sin descubrir o un residuo del sector en el suelo.
        bool Vigente(Sector s)
        {
            if (destino == null || sectorObjetivo != s) return false;
            if (paso == Paso.Lugar) { var h = destino.GetComponent<PuntoInfo>(); return h != null && !h.descubierto; }
            if (paso == Paso.Residuo) { var r = destino.GetComponent<Residuo>(); return r != null && EnElSuelo(s, r); }
            return false;
        }

        static bool EnElSuelo(Sector s, Residuo r) => r != null && r.gameObject.activeInHierarchy && !s.bienClasificados.Contains(r);

        static float Plano(Vector3 d) { d.y = 0f; return d.sqrMagnitude; }


        static Transform HitoMasCercano(Sector s, Vector3 p, bool soloPendientes)
        {
            Transform mejor = null; float dm = float.MaxValue;
            if (s.hitos == null) return null;
            foreach (var h in s.hitos)
            {
                if (h == null || (soloPendientes && h.descubierto)) continue;
                float d = Plano(h.transform.position - p);
                if (d < dm) { dm = d; mejor = h.transform; }
            }
            return mejor;
        }

        static Transform AcopioMasCercano(Vector3 p)
        {
            Transform mejor = null; float dm = float.MaxValue;
            foreach (var c in Contenedor.Todos)
            {
                if (c == null || !c.activo) continue;
                float d = Plano(c.transform.position - p);
                if (d < dm) { dm = d; mejor = c.transform; }
            }
            return mejor;
        }

        static Transform EjemplarMasCercano(Sector s, Vector3 p)
        {
            Transform mejor = null; float dm = float.MaxValue;
            foreach (var t in s.ejemplares)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                float d = Plano(t.position - p);
                if (d < dm) { dm = d; mejor = t; }
            }
            return mejor;
        }

        float RadioCerca(Paso pa, Sector s)
        {
            switch (pa)
            {
                case Paso.Residuo: return cercaResiduo;
                case Paso.Lugar: return cercaLugar;
                case Paso.Acopio: return cercaAcopio;
                case Paso.Especie: return s != null ? SectoresZona.Radio(s.especie) * 1.5f : 0f;
                default: return 0f;
            }
        }

        // ------------------------------------------------------------------ estado y textos
        void Fijar(Paso nuevo, Transform t, Sector s, Vector3 p)
        {
            bool nuevoFuera = nuevo != Paso.Ninguno && fueraCalculado;
            bool cambio = nuevo != paso || t != destino || s != sectorObjetivo || nuevoFuera != fuera;
            if (cambio)
            {
                bool otroDestino = t != destino;
                paso = nuevo; destino = t; sectorObjetivo = s; fuera = nuevoFuera; cerca = false; version++;
                // la señal pasa al hito del nuevo destino (si lo es y sigue pendiente) y se quita del anterior
                if (otroDestino || senalHito == null)
                {
                    var h = paso == Paso.Lugar && destino != null ? destino.GetComponent<PuntoInfo>() : null;
                    if (h != senalHito) { SoltarSenal(); if (h != null && !h.descubierto) TomarSenal(h); }
                }
            }

            // proximidad con histéresis (entra a R, sale a 1,3 R) para que el texto no parpadee en el borde;
            // fuera de la parada no hay pista de cercanía (el texto es «Ve a / Vuelve a…»)
            float r = fuera ? 0f : RadioCerca(paso, s);
            bool antes = cerca;
            if (destino != null && r > 0f)
            {
                float d = Plano(destino.position - p);
                cerca = cerca ? d < (r * 1.3f) * (r * 1.3f) : d < r * r;
            }
            else cerca = false;
            if (cerca && !antes) Guardianes.Audio.GestorAudio.Sfx("seleccionar", 0.35f, 0f);   // un aviso suave, una vez

            if (cambio || cerca != antes) objetivo = Texto(s);
        }

        string Texto(Sector s)
        {
            // fuera de la parada: un solo mensaje para ir o volver (sin avisos ni penalización). «Ve a» y no «Vuelve a»:
            // con «Pampa de la Apacheta · 221 m» el texto largo no cabe en una línea del panel de objetivo
            if (fuera && s != null) return "Ve a " + s.nombre;
            switch (paso)
            {
                case Paso.Lugar: return cerca ? "Acércate al hito" : "Descubre un lugar";
                case Paso.Residuo: return cerca ? "Residuo cerca: míralo en el suelo" : "Recoge un residuo";
                case Paso.Acopio:
                    if (destino == null) return "Lleva los residuos a un acopio";
                    return cerca ? "Deposita en el contenedor correcto" : "Lleva los residuos al acopio";
                case Paso.Especie:
                    if (destino == null) return "Observa: " + SectoresZona.Nombre(s.especie).ToLowerInvariant();
                    return cerca ? SectoresZona.Nombre(s.especie) + " cerca: acércate a observar"
                                 : "Observa: " + SectoresZona.Nombre(s.especie).ToLowerInvariant();
                case Paso.Condor: return "Busca el cóndor planeando en el cielo";
                case Paso.Sintesis: return "Abre el cuaderno" + (Mando.Conectado ? "" : " (J)") + " y registra la síntesis";
                case Paso.Bloqueado: return "Esta parada tiene datos por revisar";
                default: return "";
            }
        }

        // ------------------------------------------------------------------ señal del lugar objetivo
        // El marcador del hito (su «gema» de color, ~0,9 m a 3 m de altura) apenas ocupa unos píxeles a 60 m sobre la
        // pampa. Solo el hito que es el objetivo, y solo a menos de distanciaSenal, crece y late con su propio color de
        // emisión (MaterialPropertyBlock: el material compartido no cambia). PuntoInfo sigue moviéndolo, girándolo y
        // descubriéndolo como siempre (no se toca su posición); al descubrirse, la gema vuelve a su tamaño.
        static readonly int IdEmision = Shader.PropertyToID("_EmissionColor");
        PuntoInfo senalHito;
        Transform senalMarca;
        Vector3 senalEscala0;
        Renderer[] senalRends;
        Color[] senalEmision0;
        float senalK;
        MaterialPropertyBlock senalBloque;

        /// <summary>Hito que destaca ahora (o null) y cuánto (0–1), para las pruebas.</summary>
        public string DiagnosticoSenal => senalHito != null ? senalHito.name + " " + senalK.ToString("0.00") : "";

        void TomarSenal(PuntoInfo h)
        {
            if (h.marcador == null) return;   // sin marcador no hay nada que destacar: queda la flecha
            senalHito = h; senalMarca = h.marcador; senalEscala0 = senalMarca.localScale; senalK = 0f;
            senalRends = senalMarca.GetComponentsInChildren<Renderer>();
            senalEmision0 = new Color[senalRends.Length];
            for (int i = 0; i < senalRends.Length; i++)
            {
                var m = senalRends[i].sharedMaterial;
                senalEmision0[i] = m != null && m.HasProperty(IdEmision) ? m.GetColor(IdEmision) : Color.black;
            }
            if (senalBloque == null) senalBloque = new MaterialPropertyBlock();
        }

        void SoltarSenal()
        {
            if (senalMarca != null) senalMarca.localScale = senalEscala0;
            if (senalRends != null) foreach (var r in senalRends) if (r != null) r.SetPropertyBlock(null);
            senalHito = null; senalMarca = null; senalRends = null; senalEmision0 = null; senalK = 0f;
        }

        void ActualizarSenal()
        {
            if (senalHito == null) return;
            if (senalHito.descubierto || senalMarca == null) { SoltarSenal(); return; }   // descubierto: vuelve a su estado
            var j = RecorridoHUD.Jugador;
            float d = j != null ? Mathf.Sqrt(Plano(senalHito.transform.position - j.position)) : float.MaxValue;
            senalK = Mathf.MoveTowards(senalK, d <= distanciaSenal ? 1f : 0f, Time.deltaTime * 1.5f);
            float k = Mathf.SmoothStep(0f, 1f, senalK);
            // grande de lejos (donde la gema original no se distingue) y de su tamaño natural de cerca (≤ 15 m),
            // para que al llegar el hito se vea como es y no como un icono
            float lejania = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 60f, d));
            senalMarca.localScale = senalEscala0 * Mathf.Lerp(1f, escalaSenal, k * lejania);
            float brillo = 1f + pulsoSenal * k * (0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f));
            for (int i = 0; i < senalRends.Length; i++)
            {
                var r = senalRends[i]; if (r == null) continue;
                r.GetPropertyBlock(senalBloque);
                senalBloque.SetColor(IdEmision, senalEmision0[i] * brillo);
                r.SetPropertyBlock(senalBloque);
            }
        }
    }
}
