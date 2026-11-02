using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Guardianes.Jugador
{
    /// <summary>
    /// Lectura del mando (Xbox / PlayStation / genérico) en un solo lugar.
    ///  Stick izq. mover · Stick der. mirar · L3 o LT correr · A/Cruz saltar y avanzar diálogo
    ///  Y/Triángulo recoger-depositar · X/Cuadrado hablar con el guía · Cruceta ←/→ cambiar residuo
    ///  Cruceta ↑ minimapa · Cruceta ↓ KPIs · LB/RB alejar-acercar · Start pausa · Select/View bitácora
    /// Si no hay mando conectado todo devuelve cero/falso y el teclado sigue funcionando igual.
    /// </summary>
    public static class Mando
    {
        const float ZONA_MUERTA = 0.18f;

#if ENABLE_INPUT_SYSTEM
        static Gamepad G => Gamepad.current;
        public static bool Conectado => G != null;

        static Vector2 Stick(Vector2 v)
        {
            float m = v.magnitude;
            if (m < ZONA_MUERTA) return Vector2.zero;
            return v / m * Mathf.Clamp01((m - ZONA_MUERTA) / (1f - ZONA_MUERTA));
        }

        public static Vector2 Mover => G != null ? Stick(G.leftStick.ReadValue()) : Vector2.zero;
        public static Vector2 Mirar => G != null ? Stick(G.rightStick.ReadValue()) : Vector2.zero;
        public static bool Correr => G != null && (G.leftStickButton.isPressed || G.leftTrigger.ReadValue() > 0.5f);
        public static bool Saltar => G != null && G.buttonSouth.wasPressedThisFrame;
        public static bool Avanzar => G != null && G.buttonSouth.wasPressedThisFrame;
        public static bool Hablar => G != null && G.buttonWest.wasPressedThisFrame;
        public static bool Pausa => G != null && G.startButton.wasPressedThisFrame;
        public static bool Bitacora => G != null && G.selectButton.wasPressedThisFrame;
        public static bool Mapa => G != null && G.dpad.up.wasPressedThisFrame;
        public static bool KPIs => G != null && G.dpad.down.wasPressedThisFrame;
        public static float Zoom => G == null ? 0f : (G.rightShoulder.isPressed ? 1f : 0f) - (G.leftShoulder.isPressed ? 1f : 0f);
#else
        public static bool Conectado => false;
        public static Vector2 Mover => Vector2.zero;
        public static Vector2 Mirar => Vector2.zero;
        public static bool Correr => false;
        public static bool Saltar => false;
        public static bool Avanzar => false;
        public static bool Hablar => false;
        public static bool Pausa => false;
        public static bool Bitacora => false;
        public static bool Mapa => false;
        public static bool KPIs => false;
        public static float Zoom => 0f;
#endif
    }
}
