using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Guardianes.Jugador
{
    /// <summary>Cámara que sigue al Guardián. Mouse para mirar, rueda para acercar, Esc suelta el cursor, clic lo vuelve a tomar.</summary>
    public class CamaraTerceraPersona : MonoBehaviour
    {
        public Transform objetivo;
        public float distancia = 5.5f, altura = 1.6f, sensibilidad = 0.12f;
        public float yaw, pitch = 12f;
        static int ignorar;

        void Start()
        {
            if (objetivo != null && Mathf.Approximately(yaw, 0f)) yaw = objetivo.eulerAngles.y;
            Bloquear(true);
        }

        static void Bloquear(bool b)
        {
            Cursor.lockState = b ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !b;
            if (b) ignorar = 3;   // al bloquear el cursor el primer delta llega con un salto grande
        }

        void LateUpdate()
        {
            if (objetivo == null) return;
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current; var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) Bloquear(false);
            if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) Bloquear(true);
            if (m != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var d = m.delta.ReadValue();
                if (ignorar > 0) { ignorar--; d = Vector2.zero; }
                if (d.sqrMagnitude > 250f * 250f) d = Vector2.zero;
                yaw += d.x * sensibilidad;
                pitch = Mathf.Clamp(pitch - d.y * sensibilidad, -15f, 45f);
            }
            if (m != null) distancia = Mathf.Clamp(distancia - m.scroll.ReadValue().y * 0.004f, 2.5f, 10f);
#endif
            var rs = Mando.Mirar;
            if (rs.sqrMagnitude > 0f && Time.timeScale > 0f)
            {
                yaw += rs.x * 150f * Time.unscaledDeltaTime;
                pitch = Mathf.Clamp(pitch - rs.y * 90f * Time.unscaledDeltaTime, -15f, 45f);
            }
            float zm = Mando.Zoom;
            if (zm != 0f) distancia = Mathf.Clamp(distancia - zm * 5f * Time.unscaledDeltaTime, 2.5f, 10f);
            Vector3 foco = objetivo.position + Vector3.up * altura;
            Vector3 pos = foco - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * distancia;
            var t = Terrain.activeTerrain;
            if (t != null)
            {
                float suelo = t.SampleHeight(pos) + t.transform.position.y + 0.4f;
                if (pos.y < suelo) pos.y = suelo;
            }
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(foco - pos));
        }
    }
}
