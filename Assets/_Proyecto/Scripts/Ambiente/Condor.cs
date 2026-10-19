using UnityEngine;

namespace Guardianes.Ambiente
{
    /// <summary>Cóndor andino que planea en círculos sobre la puna, inclinándose en las curvas y aleteando de vez en cuando.</summary>
    public class Condor : MonoBehaviour
    {
        public Vector3 centro;
        public float radio = 120f, altura = 80f, velAngular = 0.10f, desfase;
        public Transform alaI, alaD;

        float aleteo;

        void Update()
        {
            float a = Time.time * velAngular + desfase;
            float r = radio * (1f + 0.15f * Mathf.Sin(a * 0.7f));
            float h = altura + 8f * Mathf.Sin(a * 0.5f);
            var pos = centro + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
            var tang = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(tang * Mathf.Sign(velAngular)) * Quaternion.Euler(0f, 0f, 18f * Mathf.Sign(velAngular));

            // aletea unos segundos cada cierto tiempo; el resto del tiempo planea
            aleteo = Mathf.Repeat(Time.time + desfase * 10f, 14f);
            float ang = aleteo < 2f ? Mathf.Sin(aleteo * Mathf.PI * 3f) * 22f : 4f;
            if (alaI != null) alaI.localRotation = Quaternion.Euler(0f, 0f, ang);
            if (alaD != null) alaD.localRotation = Quaternion.Euler(0f, 0f, -ang);
        }
    }
}
