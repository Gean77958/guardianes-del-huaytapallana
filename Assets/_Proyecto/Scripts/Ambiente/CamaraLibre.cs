using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Cámara para recorrer la escena en Play mientras no hay personaje.
    /// WASD mover · Q/E bajar/subir · clic derecho + mouse mirar · Shift rápido.
    /// </summary>
    public class CamaraLibre : MonoBehaviour
    {
        public float velocidad = 10f, rapido = 45f, sensibilidad = 0.15f, alturaMin = 1.7f;
        float yaw, pitch;

        void Start() { var e = transform.eulerAngles; yaw = e.y; pitch = e.x > 180 ? e.x - 360 : e.x; }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; var m = Mouse.current;
            if (k == null || m == null) return;
            if (m.rightButton.isPressed)
            {
                var d = m.delta.ReadValue();
                yaw += d.x * sensibilidad; pitch = Mathf.Clamp(pitch - d.y * sensibilidad, -85f, 85f);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            Vector3 v = Vector3.zero;
            if (k.wKey.isPressed) v += transform.forward;
            if (k.sKey.isPressed) v -= transform.forward;
            if (k.dKey.isPressed) v += transform.right;
            if (k.aKey.isPressed) v -= transform.right;
            if (k.eKey.isPressed) v += Vector3.up;
            if (k.qKey.isPressed) v -= Vector3.up;
            float s = k.leftShiftKey.isPressed ? rapido : velocidad;
            transform.position += v * s * Time.deltaTime;
#endif
            var t = Terrain.activeTerrain;
            if (t != null)
            {
                float suelo = t.SampleHeight(transform.position) + t.transform.position.y + alturaMin;
                if (transform.position.y < suelo) transform.position = new Vector3(transform.position.x, suelo, transform.position.z);
            }
        }
    }
}
