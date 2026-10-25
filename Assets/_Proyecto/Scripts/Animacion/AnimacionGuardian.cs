using System.Collections.Generic;
using UnityEngine;
using Guardianes.Jugador;

namespace Guardianes.Animacion
{
    /// <summary>
    /// Animación procedural del modelo visual del Guardián (=== PERSONAJE (generado) ===).
    /// Lee GuardianJugador (SeMueve, Corriendo, Agotado) y CharacterController (isGrounded, velocity)
    /// sin modificarlos, y aplica rotaciones aditivas sobre la pose inicial de cada articulación.
    /// Solo toca las articulaciones del modelo visual; nunca Cuerpo, el jugador, el CharacterController
    /// ni la cámara. Al desactivarse, restaura la pose inicial.
    /// Convención del modelo: +Z adelante; rotar en X positivo inclina hacia delante / lleva el pie atrás.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class AnimacionGuardian : MonoBehaviour
    {
        public static readonly string[] Articulaciones =
        {
            "Cadera", "Torso", "Cabeza", "Chullo", "Mochila",
            "Brazo_I", "Antebrazo_I", "Mano_I", "Brazo_D", "Antebrazo_D", "Mano_D",
            "Muslo_I", "Pierna_I", "Pie_I", "Muslo_D", "Pierna_D", "Pie_D"
        };

        public GuardianJugador guardian;
        [Tooltip("Raíz donde se buscan las articulaciones (por defecto, este objeto).")]
        public Transform modelo;

        [Header("Ritmo (rad/s del ciclo de pasos; el Guardián usa 9 al caminar y 14 al correr)")]
        public float ritmoCaminar = 9f;
        public float ritmoCorrer = 14f;
        [Range(0.5f, 1f)] public float ritmoAgotado = 0.78f;

        [Header("Amplitudes (grados)")]
        public float piernaCaminar = 22f, piernaCorrer = 38f;
        public float rodillaCaminar = 28f, rodillaCorrer = 58f;
        public float brazoCaminar = 18f, brazoCorrer = 34f;
        public float codoCaminar = 10f, codoCorrer = 68f;
        public float inclinacionCaminar = 2f, inclinacionCorrer = 9f;
        public float inclinacionAgotado = 7f;

        [Header("Suavizado")]
        [Tooltip("Rapidez de las transiciones entre estados (más alto = más rápido).")]
        public float suavizado = 6f;
        [Tooltip("Segundos sin suelo antes de pasar a la pose de salto (evita parpadeos en pendientes).")]
        public float margenAire = 0.08f;

        struct Art { public Transform t; public Quaternion rot0; public Vector3 pos0; }
        readonly Dictionary<string, Art> arts = new Dictionary<string, Art>();

        CharacterController cc;
        float fase, ritmo;
        float wMover, wCorrer, wAgotado, wAire, wSube, aterrizaje, tiempoAire, t;
        bool enAire;

        void OnEnable()
        {
            if (guardian == null) guardian = FindFirstObjectByType<GuardianJugador>();
            if (guardian == null) { Debug.LogWarning("[AnimacionGuardian] No se encontró GuardianJugador; la animación queda inactiva.", this); enabled = false; return; }
            cc = guardian.GetComponent<CharacterController>();
            Capturar();
            ritmo = ritmoCaminar;
        }

        void OnDisable() => Restaurar();

        /// <summary>Nombres de articulaciones que no existen bajo <paramref name="raiz"/>.</summary>
        public static List<string> Faltantes(Transform raiz)
        {
            var f = new List<string>();
            foreach (var n in Articulaciones) if (Buscar(raiz, n) == null) f.Add(n);
            return f;
        }

        static Transform Buscar(Transform raiz, string nombre)
        {
            if (raiz == null) return null;
            foreach (var tr in raiz.GetComponentsInChildren<Transform>(true))
                if (tr.name == nombre && tr != raiz) return tr;
            return null;
        }

        void Capturar()
        {
            arts.Clear();
            var raiz = modelo != null ? modelo : transform;
            var faltan = new List<string>();
            foreach (var n in Articulaciones)
            {
                var tr = Buscar(raiz, n);
                if (tr == null) { faltan.Add(n); continue; }
                arts[n] = new Art { t = tr, rot0 = tr.localRotation, pos0 = tr.localPosition };
            }
            if (faltan.Count > 0)
                Debug.LogWarning("[AnimacionGuardian] Faltan articulaciones (se omiten): " + string.Join(", ", faltan) +
                                 ". Vuelve a ejecutar Guardianes → Personaje → ★ Mejorar modelo del Guardián.", this);
        }

        void Restaurar()
        {
            foreach (var a in arts.Values)
                if (a.t != null) { a.t.localRotation = a.rot0; a.t.localPosition = a.pos0; }
        }

        void LateUpdate()
        {
            if (guardian == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;

            // ---------- estado (solo lectura)
            bool suelo = cc == null || cc.isGrounded;
            float vy = cc != null ? cc.velocity.y : 0f;
            tiempoAire = suelo ? 0f : tiempoAire + dt;
            bool aire = tiempoAire > margenAire;
            if (enAire && suelo) aterrizaje = 1f;          // acaba de tocar el suelo
            enAire = aire;

            float k = 1f - Mathf.Exp(-suavizado * dt);
            wMover = Mathf.Lerp(wMover, guardian.SeMueve && !aire ? 1f : 0f, k);
            wCorrer = Mathf.Lerp(wCorrer, guardian.Corriendo ? 1f : 0f, k);
            wAgotado = Mathf.Lerp(wAgotado, guardian.Agotado ? 1f : 0f, k * 0.6f);
            wAire = Mathf.Lerp(wAire, aire ? 1f : 0f, 1f - Mathf.Exp(-suavizado * 1.6f * dt));
            wSube = Mathf.Lerp(wSube, vy > 0.5f ? 1f : 0f, k);
            aterrizaje = Mathf.MoveTowards(aterrizaje, 0f, dt * 2.8f);
            float at = aterrizaje * aterrizaje * (3f - 2f * aterrizaje);   // suave al recuperar

            // ---------- ciclo de pasos (fase acumulada: sin saltos al cambiar de ritmo)
            float ritmoObj = Mathf.Lerp(ritmoCaminar, ritmoCorrer, wCorrer) * Mathf.Lerp(1f, ritmoAgotado, wAgotado);
            ritmo = Mathf.Lerp(ritmo, ritmoObj, k);
            fase = Mathf.Repeat(fase + ritmo * dt * Mathf.Max(wMover, 0.05f), Mathf.PI * 2f);

            float cansancio = Mathf.Lerp(1f, 0.8f, wAgotado);
            float aPierna = Mathf.Lerp(piernaCaminar, piernaCorrer, wCorrer) * wMover * cansancio;
            float aRodilla = Mathf.Lerp(rodillaCaminar, rodillaCorrer, wCorrer) * wMover * cansancio;
            float aBrazo = Mathf.Lerp(brazoCaminar, brazoCorrer, wCorrer) * wMover * cansancio;
            float codoBase = Mathf.Lerp(codoCaminar, codoCorrer, wCorrer) * wMover;

            // inactividad: respiración lenta, casi imperceptible
            float quieto = 1f - wMover;
            float respira = Mathf.Sin(t * 1.7f) * quieto * (1f + wAgotado * 1.5f);

            // ---------- tronco
            float inclina = Mathf.Lerp(inclinacionCaminar, inclinacionCorrer, wCorrer) * wMover
                          + inclinacionAgotado * wAgotado + 6f * at + 4f * wAire * (1f - wSube);
            float giro = Mathf.Sin(fase) * Mathf.Lerp(3f, 6f, wCorrer) * wMover;
            Rot("Cadera", 0f, -giro * 0.6f, 0f);
            Pos("Cadera", new Vector3(0f, -0.025f * at -0.012f * wAgotado * wMover * Mathf.Abs(Mathf.Sin(fase)), 0f));
            Rot("Torso", inclina + respira * 0.8f, giro, Mathf.Sin(fase) * 1.2f * wMover);

            // cabeza: compensa parte de la inclinación y asiente con el paso; cansada, mira algo abajo
            float paso2 = Mathf.Sin(fase * 2f);
            Rot("Cabeza", -inclina * 0.55f + 5f * wAgotado + paso2 * 1.2f * wMover + respira * 0.4f,
                -giro * 0.7f + Mathf.Sin(t * 0.37f) * 2f * quieto, 0f);
            // chullo y mochila: inercia secundaria, con un pequeño retraso respecto del paso
            Rot("Chullo", -(2f * wMover + 4f * wCorrer) + Mathf.Sin(fase * 2f - 0.9f) * 2f * wMover - 4f * wSube * wAire + 3f * at, 0f,
                Mathf.Sin(fase - 0.9f) * 1.5f * wMover);
            Rot("Mochila", Mathf.Sin(fase * 2f - 0.6f) * Mathf.Lerp(1f, 2.5f, wCorrer) * wMover - 3f * at + 2f * wAire,
                0f, Mathf.Sin(fase - 0.6f) * 1.2f * wMover);

            // ---------- brazos (opuestos a la pierna del mismo lado)
            for (int s = -1; s <= 1; s += 2)
            {
                string L = s < 0 ? "_I" : "_D";
                float p = fase + (s < 0 ? 0f : Mathf.PI);
                float sw = Mathf.Sin(p);

                float brazoX = sw * aBrazo - 22f * wAire - 6f * at + respira * 0.5f;
                float brazoZ = s * (14f * wAire + 1.2f * quieto * Mathf.Sin(t * 1.7f + 0.5f)) - s * 3f * wAgotado;
                Rot("Brazo" + L, brazoX, 0f, brazoZ);
                // hombros caídos al agotarse
                Pos("Brazo" + L, new Vector3(0f, -0.018f * wAgotado, 0f));

                float codo = codoBase + Mathf.Max(0f, -sw) * 12f * wMover + 25f * wAire + 4f * quieto;
                Rot("Antebrazo" + L, -codo, 0f, 0f);
                Rot("Mano" + L, -codo * 0.15f, 0f, 0f);
            }

            // ---------- piernas
            for (int s = -1; s <= 1; s += 2)
            {
                string L = s < 0 ? "_I" : "_D";
                float p = fase + (s < 0 ? 0f : Mathf.PI);
                float muslo = -Mathf.Sin(p) * aPierna;                         // negativo = adelante
                float rodilla = Mathf.Max(0f, Mathf.Cos(p)) * aRodilla + 4f * wMover;  // dobla en la fase de vuelo

                // salto: recoge las piernas al subir, las estira para recibir el suelo al bajar
                float recoge = Mathf.Lerp(16f, 38f, wSube) * wAire;
                muslo -= recoge * (s < 0 ? 1f : 0.85f);
                rodilla += Mathf.Lerp(28f, 62f, wSube) * wAire;
                // aterrizaje: flexión que se recupera suavemente
                muslo -= 16f * at; rodilla += 30f * at;

                Rot("Muslo" + L, muslo, 0f, 0f);
                Rot("Pierna" + L, rodilla, 0f, 0f);
                // pie casi plano respecto del suelo
                Rot("Pie" + L, -(muslo + rodilla) * 0.75f, 0f, 0f);
            }
        }

        void Rot(string n, float x, float y, float z)
        {
            if (arts.TryGetValue(n, out var a) && a.t != null) a.t.localRotation = a.rot0 * Quaternion.Euler(x, y, z);
        }

        void Pos(string n, Vector3 delta)
        {
            if (arts.TryGetValue(n, out var a) && a.t != null) a.t.localPosition = a.pos0 + delta;
        }
    }
}
