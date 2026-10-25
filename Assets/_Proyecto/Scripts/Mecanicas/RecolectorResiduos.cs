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
        public IReadOnlyList<TipoResiduo> Carga => carga;
        /// <summary>Índice dentro de <see cref="Carga"/> del residuo que se depositará.</summary>
        public int Seleccion { get; private set; }
        /// <summary>Qué pasa si se pulsa E ahora (vacío si nada). Lo muestra el HUD.</summary>
        public string Indicacion { get; private set; } = "";

        /// <summary>Cambió lo que lleva el Guardián o la selección.</summary>
        public event Action OnCargaCambio;
        /// <summary>Resultado de un depósito: (título, texto, correcto).</summary>
        public event Action<string, string, bool> OnDeposito;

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

            var contenedor = carga.Count > 0 ? MasCercano(Contenedor.Todos, radioDepositar) : null;
            var residuo = contenedor == null ? MasCercano(Residuo.Activos, radioRecoger) : null;

            if (contenedor != null)
                Indicacion = "E · Depositar " + Nombre(carga[Seleccion]) + " en " + Categorias.Nombre(contenedor.categoria).ToUpperInvariant();
            else if (residuo != null && carga.Count >= capacidad)
                Indicacion = "Llevas " + capacidad + " residuos: llévalos a los contenedores";
            else if (residuo != null)
                Indicacion = "E · Recoger " + Nombre(residuo.tipo);
            else
                Indicacion = "";

            if (!Pulsado(Accion.Interact)) return;
            if (contenedor != null) Depositar(contenedor);
            else if (residuo != null && carga.Count < capacidad) Recoger(residuo);
        }

        void Recoger(Residuo r)
        {
            carga.Add(r.tipo);
            Seleccion = carga.Count - 1;
            r.Recoger();
            if (KPIsPartida.Instancia != null) KPIsPartida.Instancia.RegistrarRecogido(r.tipo);
            OnCargaCambio?.Invoke();
        }

        void Depositar(Contenedor c)
        {
            var tipo = carga[Seleccion];
            carga.RemoveAt(Seleccion);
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
