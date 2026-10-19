using UnityEngine;

namespace Guardianes.Ambiente
{
    /// <summary>Viento de la puna generado por código (sin archivos de audio).</summary>
    [RequireComponent(typeof(AudioSource))]
    public class VientoPuna : MonoBehaviour
    {
        [Range(0f, 1f)] public float volumen = 0.35f;
        public int semilla = 3;

        void Start()
        {
            const int sr = 44100;
            int len = sr * 12, fade = sr / 2;
            var datos = new float[len + fade];
            var r = new System.Random(semilla);
            float b = 0f, lp = 0f;
            for (int i = 0; i < datos.Length; i++)
            {
                float blanco = (float)(r.NextDouble() * 2 - 1);
                b = (b + 0.02f * blanco) / 1.02f;           // ruido marrón (rumor grave)
                lp += 0.08f * (blanco - lp);                  // silbido suave
                float tt = i / (float)sr;
                float rafaga = 0.55f + 0.30f * Mathf.Sin(tt * Mathf.PI * 2f / 12f) + 0.15f * Mathf.Sin(tt * Mathf.PI * 2f / 4f + 1.3f);
                datos[i] = Mathf.Clamp((b * 3.2f + lp * 0.25f * rafaga) * rafaga, -1f, 1f);
            }
            var bucle = new float[len];
            for (int i = 0; i < len; i++) bucle[i] = datos[i];
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                bucle[i] = Mathf.Lerp(datos[len + i], datos[i], k);
            }
            var clip = AudioClip.Create("Viento_Puna", len, 1, sr, false);
            clip.SetData(bucle, 0);
            var a = GetComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.volume = volumen; a.spatialBlend = 0f; a.playOnAwake = false;
            a.Play();
        }
    }
}
