using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Guardianes.Jugador;

namespace Guardianes.Mecanicas
{
    /// <summary>
    /// Recoger y clasificar residuos. No va dentro del Guardián (que es generado): lo encuentra
    /// en tiempo de ejecución y usa su posición.
    /// Controles (InputSystem_Actions, mapa Player): Interact (E) recoge o deposita;
    /// Previous / Next (1 / 2) eligen qué residuo depositar.
    /// Depósito correcto: +3 al índice. Incorrecto: −2.
    /// </summary>
    public class RecolectorResiduos : MonoBehaviour
    {
        public static RecolectorResiduos Instancia { get; private set; }

        public int capacidad = 3;
        public float radioRecoger = 2.3f;
        public float radioDepositar = 2.6f;
        public float puntosCorrecto = 3f;
        public float puntosIncorrecto = 2f;

        readonly List<TipoResiduo> carga = new List<TipoResiduo>();
        readonly List<Residuo> origen = new List<Residuo>();   // de qué residuo del mapa viene cada elemento de la carga
        public IReadOnlyList<TipoResiduo> Carga => carga;
        /// <summary>Índice dentro de <see cref="Carga"/> del residuo que se depositará.</summary>
        public int Seleccion { get; private set; }
        /// <summary>Qué pasa si se pulsa E ahora (vacío si nada). Lo muestra el HUD.</summary>
        public string Indicacion { get; private set; } = "";

        /// <summary>Cambió lo que lleva el Guardián o la selección.</summary>
        public event Action OnCargaCambio;
        /// <summary>Resultado de un depósito: (título, texto, correcto).</summary>
        public event Action<string, string, bool> OnDeposito;
        /// <summary>Tras cada depósito: residuo del mapa del que venía, su tipo, contenedor usado y si fue correcto.</summary>
        public event Action<Residuo, TipoResiduo, Contenedor, bool> OnClasificado;

        Transform jugador;
#if ENABLE_INPUT_SYSTEM
        InputAction interact, anterior, siguiente;
#endif

        void Awake()
        {
            if (Instancia != null && Instancia != this) { enabled = false; return; }
            Instancia = this;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Start()
        {
            BuscarJugador();
#if ENABLE_INPUT_SYSTEM
            // acciones de todo el proyecto (InputSystem_Actions)
            var acciones = InputSystem.actions;
            if (acciones != null)
            {
                interact = Activar(acciones.FindAction("Player/Interact"));
                anterior = Activar(acciones.FindAction("Player/Previous"));
                siguiente = Activar(acciones.FindAction("Player/Next"));
            }
            if (interact == null) Debug.LogWarning("[Recolector] No se encontró la acción Player/Interact; se usa la tecla E.");
#endif
        }

        void BuscarJugador()
        {
            var g = FindFirstObjectByType<GuardianJugador>();
            jugador = g != null ? g.transform : null;
        }

        void Update()
        {
            if (jugador == null) { BuscarJugador(); if (jugador == null) return; }

            if (carga.Count > 1)
            {
                if (Pulsado(Accion.Anterior)) { Seleccion = (Seleccion + carga.Count - 1) % carga.Count; OnCargaCambio?.Invoke(); }
                if (Pulsado(Accion.Siguiente)) { Seleccion = (Seleccion + 1) % carga.Count; OnCargaCambio?.Invoke(); }
            }

            Evaluar(out var contenedor, out var residuo);
            if (!Pulsado(Accion.Interact)) return;
            Ejecutar(contenedor, residuo);
        }

        /// <summary>Lo mismo que pulsar Interact en la posición actual del Guardián (lo usan las pruebas en Play).</summary>
        public void Interactuar()
        {
            if (jugador == null) { BuscarJugador(); if (jugador == null) return; }
            Evaluar(out var contenedor, out var residuo);
            Ejecutar(contenedor, residuo);
        }

        void Ejecutar(Contenedor contenedor, Residuo residuo)
        {
            if (contenedor != null) Depositar(contenedor);
            else if (residuo != null && carga.Count < capacidad) Recoger(residuo);
        }

        /// Elige qué haría Interact aquí y actualiza la indicación del HUD.
        /// Los contenedores cerrados (acopio sin abrir) nunca se eligen para depositar.
        void Evaluar(out Contenedor contenedor, out Residuo residuo)
        {
            contenedor = carga.Count > 0 ? ContenedorCercano(radioDepositar, true) : null;
            var cerrado = carga.Count > 0 && contenedor == null ? ContenedorCercano(radioDepositar, false) : null;
            residuo = contenedor == null ? MasCercano(Residuo.Activos, radioRecoger) : null;
            bool hayAcopios = EstacionAcopio.Todas.Count > 0;   // solo en escenas con acopios (prototipo de Carlos_ArtTest)

            if (contenedor != null)
                Indicacion = "E · Depositar " + Nombre(carga[Seleccion]) + " en " + Categorias.Nombre(contenedor.categoria).ToUpperInvariant();
            else if (cerrado != null)
                Indicacion = cerrado.Estacion != null ? cerrado.Estacion.MotivoCerrado : "Contenedor cerrado";
            else if (hayAcopios && carga.Count >= capacidad && AcopioMasCercano(out string acopio, out float dist, out string flecha))
                Indicacion = "Mochila llena · " + acopio + ": " + Mathf.RoundToInt(dist) + " m " + flecha;
            else if (residuo != null && carga.Count >= capacidad)
                Indicacion = "Llevas " + capacidad + " residuos: llévalos a los contenedores";
            else if (residuo != null)
                Indicacion = "E · Recoger " + Nombre(residuo.tipo);
            else
                Indicacion = "";
        }

        Contenedor ContenedorCercano(float radio, bool activo)
        {
            Contenedor mejor = null; float dm = radio * radio;
            var p = jugador.position;
            foreach (var c in Contenedor.Todos)
            {
                if (c == null || c.activo != activo) continue;
                float d = (c.transform.position - p).sqrMagnitude;
                if (d <= dm) { dm = d; mejor = c; }
            }
            return mejor;
        }

        static readonly string[] Flechas = { "↑", "↗", "→", "↘", "↓", "↙", "←", "↖" };

        /// <summary>
        /// Acopio activo más cercano al Guardián (contenedores del inicio incluidos): nombre, distancia en metros y
        /// flecha relativa a la cámara (↑ = hacia donde mira la cámara).
        /// </summary>
        public bool AcopioMasCercano(out string nombre, out float distancia, out string flecha)
        {
            nombre = ""; distancia = 0f; flecha = "";
            if (jugador == null) return false;
            Contenedor mejor = null; float dm = float.MaxValue;
            var p = jugador.position;
            foreach (var c in Contenedor.Todos)
            {
                if (c == null || !c.activo) continue;
                float d = (c.transform.position - p).sqrMagnitude;
                if (d < dm) { dm = d; mejor = c; }
            }
            if (mejor == null) return false;
            nombre = mejor.Estacion != null ? mejor.Estacion.nombre : "Contenedores del inicio";
            var dir = mejor.transform.position - p; dir.y = 0f;
            distancia = dir.magnitude;
            var cam = Camera.main != null ? Camera.main.transform : jugador;
            var frente = cam.forward; frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) frente = jugador.forward;
            float ang = Vector3.SignedAngle(frente, dir, Vector3.up);          // + = a la derecha
            flecha = Flechas[((Mathf.RoundToInt(ang / 45f) % 8) + 8) % 8];
            return true;
        }

        void Recoger(Residuo r)
        {
            carga.Add(r.tipo);
            origen.Add(r);
            Seleccion = carga.Count - 1;
            r.Recoger();
            if (KPIsPartida.Instancia != null) KPIsPartida.Instancia.RegistrarRecogido(r.tipo);
            OnCargaCambio?.Invoke();
        }

        void Depositar(Contenedor c)
        {
            if (c == null || !c.activo || carga.Count == 0) return;   // un acopio cerrado no recibe residuos
            var tipo = carga[Seleccion];
            var deDonde = Seleccion < origen.Count ? origen[Seleccion] : null;
            carga.RemoveAt(Seleccion);
            if (Seleccion < origen.Count) origen.RemoveAt(Seleccion);
            Seleccion = Mathf.Clamp(Seleccion, 0, Mathf.Max(0, carga.Count - 1));
            OnCargaCambio?.Invoke();
            if (tipo == null) return;

            bool correcto = tipo.categoria == c.categoria;
            if (KPIsPartida.Instancia != null) KPIsPartida.Instancia.RegistrarDeposito(tipo, correcto);
            var indice = IndiceSalud.Instancia;
            string bien = Categorias.Nombre(tipo.categoria);

            if (correcto)
            {
                if (indice != null) indice.Sumar(puntosCorrecto, tipo.nombre + " en el contenedor de " + bien);
                OnDeposito?.Invoke("¡Bien clasificado!  " + tipo.nombre + " → " + bien.ToUpperInvariant(),
                    tipo.datoEducativo, true);
            }
            else
            {
                string puesto = Categorias.Nombre(c.categoria);
                if (indice != null) indice.Restar(puntosIncorrecto, tipo.nombre + " en el contenedor equivocado");
                OnDeposito?.Invoke("Contenedor equivocado:  " + tipo.nombre + " no va en " + puesto.ToUpperInvariant(),
                    "Iba en el contenedor de " + bien.ToUpperInvariant() + " (" + Categorias.NombreColor(tipo.categoria) + "). " +
                    Categorias.Porque(tipo.categoria), false);
            }
            OnClasificado?.Invoke(deDonde, tipo, c, correcto);
        }

        static string Nombre(TipoResiduo t) => t != null ? t.nombre.ToLowerInvariant() : "residuo";

        T MasCercano<T>(List<T> lista, float radio) where T : Component
        {
            T mejor = null; float dm = radio * radio;
            var p = jugador.position;
            foreach (var x in lista)
            {
                if (x == null) continue;
                float d = (x.transform.position - p).sqrMagnitude;
                if (d <= dm) { dm = d; mejor = x; }
            }
            return mejor;
        }

        enum Accion { Interact, Anterior, Siguiente }

        bool Pulsado(Accion a)
        {
#if ENABLE_INPUT_SYSTEM
            var accion = a == Accion.Interact ? interact : a == Accion.Anterior ? anterior : siguiente;
            // Interact tiene la interacción "Hold": WasPressedThisFrame responde al presionar, sin esperar.
            if (accion != null) return accion.WasPressedThisFrame();
            var k = Keyboard.current;
            if (k == null) return false;
            return a == Accion.Interact ? k.eKey.wasPressedThisFrame
                 : a == Accion.Anterior ? k.digit1Key.wasPressedThisFrame
                 : k.digit2Key.wasPressedThisFrame;
#else
            return false;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static InputAction Activar(InputAction a)
        {
            if (a != null && !a.enabled) a.Enable();
            return a;
        }
#endif
    }
}
