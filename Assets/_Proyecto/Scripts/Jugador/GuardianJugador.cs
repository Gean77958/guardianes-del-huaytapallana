using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Guardianes.Jugador
{
    /// <summary>
    /// Guardián en tercera persona. WASD / flechas mover · Shift correr · Espacio saltar.
    /// A 4 400 m correr gasta el "aliento" rápido: si se agota, el Guardián camina más lento
    /// hasta recuperarse (representa la falta de aire en la altura).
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

        public bool Corriendo { get; private set; }
        public bool Agotado { get; private set; }
        public bool SeMueve { get; private set; }

        CharacterController cc;
        float vy;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (camara == null) camara = FindFirstObjectByType<CamaraTerceraPersona>();
        }

        void Update()
        {
            Vector2 entrada = Vector2.zero; bool correr = false, saltar = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && puedeMoverse)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) entrada.y += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) entrada.y -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) entrada.x += 1;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) entrada.x -= 1;
                correr = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                saltar = k.spaceKey.wasPressedThisFrame;
            }
#endif
            if (puedeMoverse)
            {
                var st = Mando.Mover;
                if (st.sqrMagnitude > entrada.sqrMagnitude) entrada = st;
                correr |= Mando.Correr;
                saltar |= Mando.Saltar;
            }
            entrada = Vector2.ClampMagnitude(entrada, 1f);
            float yaw = camara != null ? camara.yaw : transform.eulerAngles.y;
            Vector3 dir = Quaternion.Euler(0, yaw, 0) * new Vector3(entrada.x, 0, entrada.y);
            SeMueve = dir.sqrMagnitude > 0.01f;

            if (aliento <= 0.01f) Agotado = true;
            if (Agotado && aliento > 0.35f) Agotado = false;
            Corriendo = correr && !Agotado && SeMueve;
            aliento = Mathf.Clamp01(aliento + (Corriendo ? -gastoCorrer : recuperacion) * Time.deltaTime);

            float vel = Corriendo ? velCorrer : velCaminar;
            if (Agotado) vel *= 0.7f;

            if (cc.isGrounded)
            {
                vy = -2f;
                if (saltar && aliento > 0.15f) { vy = Mathf.Sqrt(alturaSalto * -2f * gravedad); aliento -= 0.1f; }
            }
            vy += gravedad * Time.deltaTime;
            cc.Move((dir * vel + Vector3.up * vy) * Time.deltaTime);

            if (SeMueve)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), giro * Time.deltaTime);

            if (cuerpo != null)
            {
                float paso = SeMueve && cc.isGrounded ? Mathf.Abs(Mathf.Sin(Time.time * (Corriendo ? 14f : 9f))) * 0.06f : 0f;
                cuerpo.localPosition = new Vector3(0, paso, 0);
            }

            // límites del mapa y rescate si se cae bajo el terreno
            var p = transform.position;
            bool mover = false;
            if (Mathf.Abs(p.x) > limiteMundo || Mathf.Abs(p.z) > limiteMundo)
            {
                p.x = Mathf.Clamp(p.x, -limiteMundo, limiteMundo); p.z = Mathf.Clamp(p.z, -limiteMundo, limiteMundo); mover = true;
            }
            var t = Terrain.activeTerrain;
            if (t != null)
            {
                float suelo = t.SampleHeight(p) + t.transform.position.y;
                if (p.y < suelo - 2f) { p.y = suelo + 0.5f; mover = true; vy = 0; }
            }
            if (mover) { cc.enabled = false; transform.position = p; cc.enabled = true; }
        }
    }
}
