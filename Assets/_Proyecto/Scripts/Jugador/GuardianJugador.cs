using System;
using UnityEngine;

namespace Guardianes.Jugador
{
    /// <summary>
    /// Guardián en tercera persona. WASD / stick mover · Shift / L3 correr · Espacio / A saltar.
    /// Movimiento con inercia: acelera y frena suave, gira hacia donde avanza y se inclina al correr y al doblar.
    /// Salto con margen al borde (coyote), salto guardado un instante antes de tocar suelo, altura variable según
    /// cuánto se mantiene el botón y caída más pesada que la subida. Al aterrizar avisa con su intensidad.
    /// A 4 400 m correr gasta el "aliento": si se agota, el Guardián pasa poco a poco a un paso cansado y
    /// se recupera con el tiempo (la falta de aire en la altura).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class GuardianJugador : MonoBehaviour
    {
        public float velCaminar = 3.2f, velCorrer = 6.5f, alturaSalto = 1.1f, gravedad = -18f, giro = 12f;
        [Range(0f, 1f)] public float aliento = 1f;
        public float gastoCorrer = 0.22f, recuperacion = 0.12f;
        public float limiteMundo = 490f;
        public Transform cuerpo;
        public CamaraTerceraPersona camara;
        public bool puedeMoverse = true;

        [Header("Sensación de movimiento")]
        public float aceleracion = 16f;
        public float frenado = 22f;
        [Range(0f, 1f)] public float controlAire = 0.35f;
        public float tiempoCoyote = 0.13f, tiempoBufferSalto = 0.16f;
        public float multCaida = 1.65f, multSoltarSalto = 2.2f;
        public float inclinacionCorrer = 7f, inclinacionGiro = 9f;
        [Tooltip("Factor de velocidad con el Guardián agotado.")]
        public float factorAgotado = 0.62f;

        public bool Corriendo { get; private set; }
        public bool Agotado { get; private set; }
        public bool SeMueve { get; private set; }
        public bool EnSuelo { get; private set; } = true;
        /// <summary>Velocidad horizontal real (m/s).</summary>
        public float Rapidez { get; private set; }
        /// <summary>0 = descansado, 1 = del todo agotado (sube y baja suave).</summary>
        public float Cansancio { get; private set; }
        /// <summary>Fase del paso (radianes); la usan la cámara y el sonido para ir al mismo ritmo.</summary>
        public float FasePaso { get; private set; }

        /// <summary>Se dispara al tocar suelo tras estar en el aire. Recibe la intensidad (0–1).</summary>
        public event Action<float> OnAterrizaje;
        public event Action OnSalto;

        CharacterController cc;
        Vector3 velH;
        float vy, ultimoSuelo = -1f, ultimoPulsoSalto = -1f, tiempoAire, inclinX, inclinZ, yawPrevio, aplaste;
        bool saltando;
        Vector3 escalaBase = Vector3.one; Quaternion rotBase = Quaternion.identity;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (camara == null) camara = FindFirstObjectByType<CamaraTerceraPersona>();
            yawPrevio = transform.eulerAngles.y;
            if (cuerpo != null) { escalaBase = cuerpo.localScale; rotBase = cuerpo.localRotation; }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 entrada = puedeMoverse ? Entrada.Mover : Vector2.zero;
            bool correr = puedeMoverse && Entrada.Correr;
            if (puedeMoverse && Entrada.Saltar) ultimoPulsoSalto = Time.time;
            bool mantieneSalto = puedeMoverse && Entrada.SaltarMantenido;

            float yaw = camara != null ? camara.yaw : transform.eulerAngles.y;
            Vector3 dir = Quaternion.Euler(0, yaw, 0) * new Vector3(entrada.x, 0, entrada.y);
            bool quiere = dir.sqrMagnitude > 0.01f;

            // ---------------- aliento y cansancio
            if (aliento <= 0.01f) Agotado = true;
            if (Agotado && aliento > 0.35f) Agotado = false;
            Corriendo = correr && !Agotado && quiere && velH.magnitude > velCaminar * 0.6f;
            aliento = Mathf.Clamp01(aliento + (Corriendo ? -gastoCorrer : recuperacion * (quiere ? 0.8f : 1.25f)) * dt);
            Cansancio = Mathf.MoveTowards(Cansancio, Agotado ? 1f : Mathf.Clamp01((0.25f - aliento) / 0.25f) * 0.4f, dt * (Agotado ? 1.5f : 0.6f));

            // ---------------- velocidad horizontal con inercia
            float velMax = (correr && !Agotado ? velCorrer : velCaminar) * Mathf.Lerp(1f, factorAgotado, Cansancio);
            Vector3 meta = dir * velMax;
            float acel = quiere ? aceleracion : frenado;
            if (!EnSuelo) acel *= controlAire;
            velH = Vector3.MoveTowards(velH, meta, acel * dt);
            Rapidez = velH.magnitude;
            SeMueve = Rapidez > 0.15f && quiere;

            // ---------------- suelo, salto y gravedad
            bool suelo = cc.isGrounded;
            if (suelo) { ultimoSuelo = Time.time; if (vy < 0f) vy = -4f; saltando = false; }
            bool coyote = Time.time - ultimoSuelo <= tiempoCoyote;
            bool buffer = Time.time - ultimoPulsoSalto <= tiempoBufferSalto;
            if (buffer && coyote && !saltando && aliento > 0.12f)
            {
                vy = Mathf.Sqrt(alturaSalto * -2f * gravedad);
                aliento = Mathf.Max(0f, aliento - 0.08f);
                saltando = true; ultimoPulsoSalto = -1f; ultimoSuelo = -1f;
                aplaste = -0.08f;
                OnSalto?.Invoke();
            }
            float g = gravedad;
            if (vy < 0f) g *= multCaida;
            else if (saltando && !mantieneSalto) g *= multSoltarSalto;
            else if (saltando && Mathf.Abs(vy) < 1.2f) g *= 0.6f;   // un instante de suspensión arriba
            vy += g * dt;
            vy = Mathf.Max(vy, -40f);

            float vyAntes = vy;
            var flags = cc.Move((velH + Vector3.up * vy) * dt);
            bool ahoraSuelo = (flags & CollisionFlags.Below) != 0 || cc.isGrounded;
            if (!ahoraSuelo) tiempoAire += dt;
            else
            {
                if (!EnSuelo && tiempoAire > 0.12f)
                {
                    float intensidad = Mathf.Clamp01((-vyAntes - 3f) / 14f);
                    aplaste = 0.06f + 0.14f * intensidad;
                    if (intensidad > 0.6f) velH *= 0.55f;
                    OnAterrizaje?.Invoke(intensidad);
                }
                tiempoAire = 0f;
            }
            EnSuelo = ahoraSuelo;
            if ((flags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;

            // ---------------- giro hacia donde avanza
            if (velH.sqrMagnitude > 0.04f && quiere)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(velH.x, 0f, velH.z)), giro * dt);
            float yawAhora = transform.eulerAngles.y;
            float giroVel = Mathf.DeltaAngle(yawPrevio, yawAhora) / dt;
            yawPrevio = yawAhora;

            // ---------------- cuerpo: paso, inclinación al correr y al doblar, aplaste al caer
            FasePaso += dt * (EnSuelo ? Mathf.Lerp(0f, Corriendo ? 14f : 9f, Mathf.Clamp01(Rapidez / velCaminar)) * Mathf.Lerp(1f, 0.8f, Cansancio) : 0f);
            if (cuerpo != null)
            {
                float metaX = Mathf.Clamp01(Rapidez / velCorrer) * inclinacionCorrer * (Corriendo ? 1f : 0.35f) + Cansancio * 10f;
                float metaZ = Mathf.Clamp(-giroVel / 360f, -1f, 1f) * inclinacionGiro * Mathf.Clamp01(Rapidez / velCaminar);
                inclinX = Mathf.Lerp(inclinX, metaX, dt * 6f);
                inclinZ = Mathf.Lerp(inclinZ, metaZ, dt * 5f);
                aplaste = Mathf.MoveTowards(aplaste, 0f, dt * 0.9f);
                float paso = SeMueve && EnSuelo ? Mathf.Abs(Mathf.Sin(FasePaso)) * (Corriendo ? 0.07f : 0.045f) : 0f;
                float resp = Cansancio * Mathf.Sin(Time.time * 7f) * 0.025f;
                cuerpo.localPosition = new Vector3(0f, paso + resp - Mathf.Max(0f, aplaste) * 0.6f, 0f);
                cuerpo.localRotation = rotBase * Quaternion.Euler(inclinX, 0f, inclinZ);
                cuerpo.localScale = Vector3.Scale(escalaBase, new Vector3(1f + aplaste * 0.5f, 1f - aplaste, 1f + aplaste * 0.5f));
            }

            // ---------------- límites del mapa y rescate si se cae bajo el terreno
            var p = transform.position;
            bool mover = false;
            if (Mathf.Abs(p.x) > limiteMundo || Mathf.Abs(p.z) > limiteMundo)
            {
                p.x = Mathf.Clamp(p.x, -limiteMundo, limiteMundo); p.z = Mathf.Clamp(p.z, -limiteMundo, limiteMundo); mover = true;
            }
            var t = Terrain.activeTerrain;
            if (t != null)
            {
                float s = t.SampleHeight(p) + t.transform.position.y;
                if (p.y < s - 2f) { p.y = s + 0.5f; mover = true; vy = 0; }
            }
            if (mover) Teletransportar(p);
        }

        /// <summary>Mueve al Guardián sin que el CharacterController lo devuelva (rescates, guardado).</summary>
        public void Teletransportar(Vector3 p)
        {
            if (cc == null) cc = GetComponent<CharacterController>();
            cc.enabled = false; transform.position = p; cc.enabled = true;
            velH = Vector3.zero; vy = 0f;
        }
    }
}
