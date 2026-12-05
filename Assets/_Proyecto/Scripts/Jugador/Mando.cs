using UnityEngine;

namespace Guardianes.Jugador
{
    /// <summary>
    /// Nombres de siempre para los controles (los usan varios sistemas). Todo se lee de <see cref="Entrada"/>,
    /// así teclado y mando funcionan igual en cualquier parte del juego.
    ///  Stick izq. mover · Stick der. mirar · L3 o LT correr · A/Cruz saltar y avanzar diálogo
    ///  Y/Triángulo recoger-depositar · X/Cuadrado hablar con el guía · Cruceta ←/→ cambiar residuo
    ///  Cruceta ↑ minimapa · Cruceta ↓ KPIs · LB/RB alejar-acercar · Start pausa · Select/View bitácora
    ///  RT (mantener) HUD completo, igual que F1 en teclado (Entrada.Ayuda)
    /// </summary>
    public static class Mando
    {
        public static bool Conectado => Entrada.MandoConectado;
        public static Vector2 Mover => Entrada.Mover;
        public static Vector2 Mirar => Entrada.MirarStick;
        public static bool Correr => Entrada.Correr;
        public static bool Saltar => Entrada.Saltar;
        public static bool Avanzar => Entrada.Avanzar;
        public static bool Hablar => Entrada.Hablar;
        public static bool Pausa => Entrada.Pausa;
        public static bool Bitacora => Entrada.Bitacora;
        public static bool Mapa => Entrada.Mapa;
        public static bool KPIs => Entrada.KPIs;
        public static float Zoom => Entrada.ZoomMando;
    }
}
