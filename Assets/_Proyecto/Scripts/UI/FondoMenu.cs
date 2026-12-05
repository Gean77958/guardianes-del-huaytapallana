using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Guardianes.UI
{
    /// <summary>
    /// Fondo animado del menú: paisaje del Huaytapallana pintado por código en alta resolución
    /// (cielo de altura, sol, cordilleras con niebla y nevado con glaciar), acercamiento lento tipo
    /// "Ken Burns" y copos de nieve que caen. Va en un RawImage que ocupa toda la pantalla.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class FondoMenu : MonoBehaviour
    {
        public int ancho = 960, alto = 540;
        public int copos = 28;

        RawImage img;
        readonly List<RectTransform> nieve = new List<RectTransform>();
        readonly List<Vector2> vel = new List<Vector2>();
        RectTransform area;

        void Awake()
        {
            img = GetComponent<RawImage>();
            // imagen pre-renderizada (1920x1080); si falta, se pinta en baja resolución para no congelar el menú
            var pre = Resources.Load<Texture2D>("Fondos/Menu");   // panorámica capturada en el juego (Puna, con el Guardián)
            if (pre == null) pre = Resources.Load<Texture2D>("Fondos/FondoMenu");
            img.texture = pre != null ? pre : Pintar(480, 270);
            area = (RectTransform)transform;
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var px = new Color[64];
            for (int i = 0; i < 64; i++)
            {
                float dx = (i % 8) - 3.5f, dy = (i / 8) - 3.5f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 4f);
                px[i] = new Color(1, 1, 1, a * a);
            }
            tex.SetPixels(px); tex.Apply();
            for (int i = 0; i < copos; i++)
            {
                var go = new GameObject("Copo", typeof(RectTransform), typeof(RawImage));
                var r = (RectTransform)go.transform; r.SetParent(transform, false);
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                float s = Random.Range(4f, 12f); r.sizeDelta = new Vector2(s, s);
                var ri = go.GetComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
                ri.color = new Color(1, 1, 1, Random.Range(0.35f, 0.85f));
                r.anchoredPosition = new Vector2(Random.Range(-1000f, 1000f), Random.Range(-560f, 560f));
                nieve.Add(r);
                vel.Add(new Vector2(Random.Range(-15f, 25f), -Random.Range(25f, 70f) * (s / 8f)));
            }
        }

        void Update()
        {
            float t = Time.unscaledTime;
            // acercamiento lento de ida y vuelta (40 s)
            float z = 0.985f - 0.035f * (0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI / 40f));
            float px = 0.5f * (1f - z) + 0.012f * Mathf.Sin(t * 0.11f);
            img.uvRect = new Rect(px, (1f - z) * 0.35f, z, z);

            float dt = Time.unscaledDeltaTime;
            float h = area.rect.height * 0.5f + 20f, w = area.rect.width * 0.5f + 20f;
            if (h < 100f) { h = 560f; w = 1000f; }
            for (int i = 0; i < nieve.Count; i++)
            {
                var p = nieve[i].anchoredPosition + (vel[i] + new Vector2(Mathf.Sin(t * 0.8f + i) * 12f, 0f)) * dt;
                if (p.y < -h) p = new Vector2(Random.Range(-w, w), h);
                if (p.x > w) p.x = -w; else if (p.x < -w) p.x = w;
                nieve[i].anchoredPosition = p;
            }
        }

        // ------------------------------------------------------------------ pintura procedural
        static float Fbm(float x, float y, int oct)
        {
            float s = 0f, a = 0.5f, f = 1f;
            for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(x * f + 13.1f * i, y * f + 7.7f * i); a *= 0.5f; f *= 2.03f; }
            return s;
        }

        static Texture2D Pintar(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color[w * h];
            var cenit = new Color(0.10f, 0.20f, 0.45f); var horizonte = new Color(0.62f, 0.76f, 0.92f);
            var sol = new Vector2(0.78f, 0.80f);
            // capas: (altura base, amplitud, escala, color, niebla, nieve)
            float[] baseH = { 0.40f, 0.35f, 0.27f, 0.16f };
            float[] amp = { 0.22f, 0.16f, 0.10f, 0.05f };
            float[] esc = { 3.5f, 5f, 8f, 12f };
            Color[] col = { new Color(0.52f, 0.55f, 0.62f), new Color(0.38f, 0.40f, 0.44f), new Color(0.47f, 0.42f, 0.33f), new Color(0.63f, 0.53f, 0.32f) };
            float[] niebla = { 0.55f, 0.35f, 0.18f, 0.05f };

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                var crestas = new float[4];
                for (int k = 0; k < 4; k++)
                {
                    float pico = k == 0 ? Mathf.Max(0f, 1f - Mathf.Abs(u - 0.55f) * 2.6f) * 0.22f + Mathf.Max(0f, 1f - Mathf.Abs(u - 0.25f) * 4f) * 0.08f : 0f;
                    float ridge = 1f - Mathf.Abs(Fbm(u * esc[k], k * 3.1f, 5) * 2f - 1f);   // crestas afiladas
                    crestas[k] = baseH[k] + pico + amp[k] * (Fbm(u * esc[k], k * 1.7f, 6) * 0.5f + ridge * 0.7f - 0.3f);
                }
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)h;
                    // cielo con brillo de sol
                    float g = Mathf.Pow(Mathf.Clamp01((v - 0.25f) / 0.75f), 0.8f);
                    Color c = Color.Lerp(horizonte, cenit, g);
                    float ds = Vector2.Distance(new Vector2(u * 1.78f, v), new Vector2(sol.x * 1.78f, sol.y));
                    c += new Color(1f, 0.95f, 0.8f) * (Mathf.Exp(-ds * 9f) * 0.9f + Mathf.Exp(-ds * 2.5f) * 0.18f);
                    // nubes altas
                    float nube = Mathf.Clamp01(Fbm(u * 3f, v * 9f, 4) * 1.6f - 0.75f) * Mathf.Clamp01((v - 0.6f) * 3f);
                    c = Color.Lerp(c, new Color(0.95f, 0.97f, 1f), nube * 0.6f);

                    for (int k = 0; k < 4; k++)
                    {
                        if (v > crestas[k]) continue;
                        float prof = crestas[k] - v;
                        Color m = col[k] * (0.85f + 0.3f * Fbm(u * 40f, v * 40f, 3));
                        if (k < 2) m *= 0.8f + 0.4f * Fbm(u * 70f, v * 6f, 3);   // quebradas en las cordilleras
                        // variación de luz en las laderas
                        m *= 0.9f + 0.25f * Mathf.Clamp01(Fbm(u * esc[k] * 3f + 0.5f, k, 3));
                        if (k == 0)
                        {
                            float alturaCresta = Mathf.Clamp01((crestas[k] - 0.52f) / 0.18f);
                            float lineaNieve = (0.03f + 0.09f * alturaCresta) * (0.6f + 0.8f * Fbm(u * 50f, v * 10f, 3));
                            if (prof < lineaNieve) m = Color.Lerp(new Color(0.93f, 0.96f, 1f), new Color(0.78f, 0.86f, 0.96f), Fbm(u * 30f, v * 30f, 3));
                        }
                        float n = niebla[k] * (1f - Mathf.Clamp01(prof * 2.5f) * 0.5f);
                        c = Color.Lerp(m, horizonte, n);
                        // ichu en primer plano
                        if (k == 3) c = Color.Lerp(c, new Color(0.78f, 0.66f, 0.38f), Mathf.Clamp01(Fbm(u * 120f, v * 18f, 2) - 0.45f));
                    }
                    px[y * w + x] = c;
                }
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }
    }
}
