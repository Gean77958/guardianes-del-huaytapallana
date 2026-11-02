using System.Collections.Generic;
using UnityEngine;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Animaciones sueltas de las zonas 2 y 3, todas en un solo componente:
    ///  · Banderines: la tela (hijos llamados "Tela") flamea con el viento.
    ///  · Aves de la laguna (hijos de "Aves_Laguna"): vuelan en círculos aleteando y planeando.
    /// </summary>
    public class VidaZona : MonoBehaviour
    {
        public Vector3 viento = new Vector3(0.25f, 0f, -1f);

        class Tela { public Transform t; public Quaternion r0; public Vector3 s0; public float fase; }
        class Ave { public Transform t, alaI, alaD; public Vector3 centro; public float radio, alto, vel, fase; }
        readonly List<Tela> telas = new List<Tela>();
        readonly List<Ave> aves = new List<Ave>();

        void Start()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Tela") telas.Add(new Tela { t = t, r0 = t.localRotation, s0 = t.localScale, fase = Random.value * 6.3f });
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "Tela" && telas.Find(x => x.t == t) == null)
                    telas.Add(new Tela { t = t, r0 = t.localRotation, s0 = t.localScale, fase = Random.value * 6.3f });

            var grupo = GameObject.Find("Aves_Laguna");
            if (grupo != null)
                foreach (Transform a in grupo.transform)
                    aves.Add(new Ave
                    {
                        t = a, alaI = a.Find("Ala_I"), alaD = a.Find("Ala_D"), centro = grupo.transform.position,
                        radio = 25f + Random.value * 30f, alto = 8f + Random.value * 14f,
                        vel = (Random.value < 0.5f ? -1f : 1f) * (0.25f + Random.value * 0.15f), fase = Random.value * 6.3f,
                    });
        }

        void Update()
        {
            float t = Time.time;
            float raf = 0.6f + 0.4f * Mathf.Sin(t * 0.52f);
            foreach (var x in telas)
            {
                if (x.t == null) continue;
                float a = Mathf.Sin(t * 7.5f + x.fase) * 14f * raf, b = Mathf.Sin(t * 11f + x.fase * 1.7f) * 6f;
                x.t.localRotation = x.r0 * Quaternion.Euler(0f, a, b);
                x.t.localScale = new Vector3(x.s0.x * (1f - 0.08f * Mathf.Abs(Mathf.Sin(t * 5f + x.fase))), x.s0.y, x.s0.z);
            }
            foreach (var v in aves)
            {
                if (v.t == null) continue;
                float ang = t * v.vel + v.fase;
                var p = v.centro + new Vector3(Mathf.Cos(ang) * v.radio, v.alto + Mathf.Sin(ang * 1.7f) * 2f, Mathf.Sin(ang) * v.radio);
                var tan = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * Mathf.Sign(v.vel);
                v.t.SetPositionAndRotation(p, Quaternion.LookRotation(tan) * Quaternion.Euler(0, 0, 14f * Mathf.Sign(v.vel)));
                float ciclo = Mathf.Repeat(t + v.fase, 3.2f);
                float ala = ciclo < 1.6f ? Mathf.Sin(ciclo * Mathf.PI * 5f) * 32f : 6f;   // aletea y planea
                if (v.alaI != null) v.alaI.localRotation = Quaternion.Euler(0, 0, ala);
                if (v.alaD != null) v.alaD.localRotation = Quaternion.Euler(0, 0, -ala);
            }
        }
    }
}
