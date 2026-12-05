using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Guardianes.Jugador
{
    /// <summary>
    /// Entrada única del juego (New Input System). Todas las teclas y botones del mando están aquí:
    /// ningún otro script lee Keyboard.current, Mouse.current ni Gamepad.current.
    /// Las acciones se crean una sola vez al arrancar y viven toda la partida.
    /// </summary>
    public static class Entrada
    {
        static InputActionMap mapa;
        static InputAction mover, mirarRaton, mirarStick, zoomRueda, zoomHombros, correr, saltar, interactuar, hablar,
            avanzar, pausa, bitacora, mapaTecla, kpis, anterior, siguiente, objetivos, ayuda, opcion1, opcion2, opcion3,
            tomarCursor, continuar, foto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() { mapa?.Disable(); mapa?.Dispose(); mapa = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Iniciar() => Asegurar();

        static void Asegurar()
        {
            if (mapa != null) return;
            mapa = new InputActionMap("Guardian");

            mover = mapa.AddAction("Mover", InputActionType.Value, expectedControlLayout: "Vector2");
            mover.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            mover.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            mover.AddBinding("<Gamepad>/leftStick").WithProcessor("stickDeadzone(min=0.18,max=0.95)");

            mirarRaton = mapa.AddAction("MirarRaton", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            mirarStick = mapa.AddAction("MirarStick", InputActionType.Value, "<Gamepad>/rightStick", processors: "stickDeadzone(min=0.18,max=0.95)", expectedControlLayout: "Vector2");
            zoomRueda = mapa.AddAction("ZoomRueda", InputActionType.Value, "<Mouse>/scroll/y", expectedControlLayout: "Axis");
            zoomHombros = mapa.AddAction("ZoomHombros", InputActionType.Value, expectedControlLayout: "Axis");
            zoomHombros.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/leftShoulder").With("Positive", "<Gamepad>/rightShoulder");

            correr = Boton("Correr", "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/leftStickPress", "<Gamepad>/leftTrigger");
            saltar = Boton("Saltar", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            interactuar = Boton("Interactuar", "<Keyboard>/e", "<Gamepad>/buttonNorth");
            hablar = Boton("Hablar", "<Keyboard>/t", "<Gamepad>/buttonWest");
            avanzar = Boton("Avanzar", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space", "<Mouse>/leftButton", "<Gamepad>/buttonSouth");
            continuar = Boton("Continuar", "<Keyboard>/e", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space", "<Gamepad>/buttonSouth", "<Gamepad>/buttonNorth");
            pausa = Boton("Pausa", "<Keyboard>/escape", "<Gamepad>/start");
            bitacora = Boton("Bitacora", "<Keyboard>/j", "<Gamepad>/select");
            mapaTecla = Boton("Mapa", "<Keyboard>/m", "<Gamepad>/dpad/up");
            kpis = Boton("KPIs", "<Keyboard>/tab", "<Gamepad>/dpad/down");
            anterior = Boton("Anterior", "<Keyboard>/1", "<Keyboard>/numpad1", "<Gamepad>/dpad/left");
            siguiente = Boton("Siguiente", "<Keyboard>/2", "<Keyboard>/numpad2", "<Gamepad>/dpad/right");
            objetivos = Boton("Objetivos", "<Keyboard>/o");
            ayuda = Boton("Ayuda", "<Keyboard>/f1", "<Gamepad>/rightTrigger");   // HUD completo mientras se mantiene: F1 (teclado) o RT (mando)
            opcion1 = Boton("Opcion1", "<Keyboard>/1", "<Keyboard>/numpad1", "<Gamepad>/buttonWest");
            opcion2 = Boton("Opcion2", "<Keyboard>/2", "<Keyboard>/numpad2", "<Gamepad>/buttonSouth");
            opcion3 = Boton("Opcion3", "<Keyboard>/3", "<Keyboard>/numpad3", "<Gamepad>/buttonEast");
            tomarCursor = Boton("TomarCursor", "<Mouse>/leftButton");
            foto = Boton("Foto", "<Keyboard>/f", "<Gamepad>/dpad/up");

            mapa.Enable();
        }

        static InputAction Boton(string nombre, params string[] rutas)
        {
            var a = mapa.AddAction(nombre, InputActionType.Button);
            foreach (var r in rutas)
            {
                if (r.EndsWith("Trigger")) a.AddBinding(r).WithInteraction("press(pressPoint=0.5)");
                else a.AddBinding(r);
            }
            return a;
        }

        static bool Pulsado(InputAction a)
        {
            Asegurar();
            if (a == null) return false;
            return a.WasPressedThisFrame() || (pulsosSimulados.TryGetValue(a.name, out int f) && f == Time.frameCount);
        }
        static bool Mantenido(InputAction a) { Asegurar(); return a != null && (a.IsPressed() || mantenidosSimulados.Contains(a.name)); }

        // ------------------------------------------------------------------ pruebas automáticas
        static readonly Dictionary<string, int> pulsosSimulados = new Dictionary<string, int>();
        static readonly HashSet<string> mantenidosSimulados = new HashSet<string>();
        /// <summary>Simula pulsar una acción en el siguiente frame (pruebas automáticas). Nombre: "Interactuar", "Continuar", "Opcion1"…</summary>
        public static void SimularPulsar(string accion) => pulsosSimulados[accion] = Time.frameCount + 1;
        /// <summary>Simula mantener (o soltar) una acción (pruebas automáticas).</summary>
        public static void SimularMantener(string accion, bool mantener) { if (mantener) mantenidosSimulados.Add(accion); else mantenidosSimulados.Remove(accion); }

        public static bool MandoConectado => Gamepad.current != null;

        public static Vector2 Mover { get { Asegurar(); return Vector2.ClampMagnitude(mover.ReadValue<Vector2>(), 1f); } }
        /// <summary>Movimiento del ratón en píxeles de este frame.</summary>
        public static Vector2 MirarRaton { get { Asegurar(); return mirarRaton.ReadValue<Vector2>(); } }
        public static Vector2 MirarStick { get { Asegurar(); return mirarStick.ReadValue<Vector2>(); } }
        public static float ZoomRueda { get { Asegurar(); return zoomRueda.ReadValue<float>(); } }
        public static float ZoomMando { get { Asegurar(); return zoomHombros.ReadValue<float>(); } }

        public static bool Correr => Mantenido(correr);
        public static bool Saltar => Pulsado(saltar);
        public static bool SaltarMantenido => Mantenido(saltar);
        public static bool Interactuar => Pulsado(interactuar);
        public static bool InteractuarMantenido => Mantenido(interactuar);
        public static bool Hablar => Pulsado(hablar);
        public static bool Avanzar => Pulsado(avanzar);
        public static bool Continuar => Pulsado(continuar);
        public static bool Pausa => Pulsado(pausa);
        public static bool Bitacora => Pulsado(bitacora);
        public static bool Mapa => Pulsado(mapaTecla);
        public static bool KPIs => Pulsado(kpis);
        public static bool Anterior => Pulsado(anterior);
        public static bool Siguiente => Pulsado(siguiente);
        public static bool Objetivos => Pulsado(objetivos);
        public static bool Ayuda => Mantenido(ayuda);
        public static bool TomarCursor => Pulsado(tomarCursor);
        public static bool Foto => Pulsado(foto);
        /// <summary>Opción 0, 1 o 2 pulsada este frame en una pregunta; −1 si ninguna.</summary>
        public static int Opcion => Pulsado(opcion1) ? 0 : Pulsado(opcion2) ? 1 : Pulsado(opcion3) ? 2 : -1;
    }
}
