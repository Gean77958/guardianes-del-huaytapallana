using UnityEngine;
using Guardianes.Recorrido;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Vicuña de la puna: pasea cerca de su zona, se detiene a pastar y huye si el Guardián se acerca demasiado.
    /// Las patas y el cuello se animan por código (modelo hecho con primitivas).
    /// </summary>
    public class Vicuna : MonoBehaviour
    {
        public float radio = 25f, velocidad = 1.3f, velHuida = 8f, distanciaMiedo = 14f;
        public Transform cuello;
        public Transform[] patas;

        Vector3 hogar, destino;
        float espera, fase, angCuello;
        Terrain t;
        static Transform jugador;

        void Start()
        {
            t = Terrain.activeTerrain;
            hogar = transform.position;
            fase = Random.value * 10f;
            espera = Random.Range(0f, 5f);
            NuevoDestino();
        }

        void NuevoDestino()
        {
            var r = Random.insideUnitCircle * radio;
            destino = hogar + new Vector3(r.x, 0f, r.y);
        }

        float proximaBusqueda;

        void Update()
        {
            if (jugador == null)
            {
                var j = RecorridoHUD.Jugador != null ? RecorridoHUD.Jugador.gameObject : null;
                if (j == null && Time.time >= proximaBusqueda) { proximaBusqueda = Time.time + 1f; j = GameObject.FindGameObjectWithTag("Player"); }
                if (j != null) jugador = j.transform;
            }
            float dt = Time.deltaTime, v;
            Vector3 objetivo;
            var aJugador = jugador != null ? transform.position - jugador.position : Vector3.one * 999f;
            aJugador.y = 0f;
            bool huye = aJugador.sqrMagnitude < distanciaMiedo * distanciaMiedo;
            if (huye)
            {
                objetivo = transform.position + aJugador.normalized * 10f;
                v = velHuida; espera = 0f;
                destino = transform.position + aJugador.normalized * 18f;
            }
            else if (espera > 0f) { espera -= dt; v = 0f; objetivo = transform.position; }
            else
            {
                objetivo = destino; v = velocidad;
                var d = destino - transform.position; d.y = 0f;
                if (d.sqrMagnitude < 1f || (transform.position - hogar).sqrMagnitude > radio * radio * 4f)
                {
                    espera = Random.Range(3f, 9f);
                    destino = hogar; if ((transform.position - hogar).sqrMagnitude < radio * radio) NuevoDestino();
                }
            }

            var dir = objetivo - transform.position; dir.y = 0f;
            if (v > 0f && dir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 5f * dt);
                transform.position += transform.forward * v * dt;
            }
            if (t != null)
            {
                var p = transform.position;
                p.y = t.SampleHeight(p) + t.transform.position.y;
                transform.position = p;
            }

            // animación
            fase += dt * v * 3.2f;
            float amp = v > 0f ? (huye ? 38f : 24f) : 0f;
            if (patas != null)
                for (int i = 0; i < patas.Length; i++)
                {
                    float s = Mathf.Sin(fase + ((i == 0 || i == 3) ? 0f : Mathf.PI));
                    patas[i].localRotation = Quaternion.Euler(s * amp, 0f, 0f);
                }
            if (cuello != null)
            {
                float meta = v <= 0f && espera > 0f ? 75f : (huye ? -10f : 0f);
                angCuello = Mathf.MoveTowards(angCuello, meta, 90f * dt);
                cuello.localRotation = Quaternion.Euler(angCuello + (v <= 0f ? Mathf.Sin(Time.time * 2f + fase) * 4f : 0f), 0f, 0f);
            }
        }
    }
}
