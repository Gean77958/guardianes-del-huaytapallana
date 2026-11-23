using System.Collections.Generic;
using UnityEngine;

namespace Guardianes.Audio
{
    /// <summary>
    /// Sonidos de la naturaleza andina generados por código (sin archivos ni licencias de terceros):
    /// viento de altura, ráfagas silbantes, agua que corre, trinos, silbido de alarma de la vicuña,
    /// latido, crujido de hielo y piedras que ruedan. Cada clip se crea una sola vez y se reutiliza.
    /// </summary>
    public static class SintesisAudio
    {
        const int FS = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => cache.Clear();

        static AudioClip Crear(string nombre, float segundos, System.Func<float[], int, float[]> llenar)
        {
            if (cache.TryGetValue(nombre, out var c) && c != null) return c;
            int n = Mathf.CeilToInt(segundos * FS);
            var datos = llenar(new float[n], n);
            Normalizar(datos, 0.9f);
            c = AudioClip.Create(nombre, n, 1, FS, false);
            c.SetData(datos, 0);
            cache[nombre] = c;
            return c;
        }

        static void Normalizar(float[] d, float pico)
        {
            float m = 0.0001f; foreach (var v in d) m = Mathf.Max(m, Mathf.Abs(v));
            float k = pico / m; for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        /// Hace que un bucle empalme sin chasquido (fundido cruzado del final sobre el principio).
        static void Empalmar(float[] d, float seg)
        {
            int f = Mathf.Min(d.Length / 3, (int)(seg * FS));
            for (int i = 0; i < f; i++)
            {
                float a = i / (float)f;
                d[i] = d[i] * a + d[d.Length - f + i] * (1f - a);
            }
            System.Array.Resize(ref d, d.Length);
        }

        /// <summary>Viento de altura en bucle: ruido rosado filtrado con ráfagas lentas.</summary>
        public static AudioClip VientoAltura() => Crear("sint_viento_altura", 12f, (d, n) =>
        {
            var r = new System.Random(11); float b0 = 0, b1 = 0, b2 = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)r.NextDouble() * 2f - 1f;
                b0 = 0.99765f * b0 + w * 0.0990460f; b1 = 0.96300f * b1 + w * 0.2965164f; b2 = 0.57000f * b2 + w * 1.0526913f;
                float rosa = b0 + b1 + b2 + w * 0.1848f;
                float t = i / (float)FS;
                float rafaga = 0.45f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI / 12f) + 0.2f * Mathf.Sin(t * 2f * Mathf.PI / 4f + 1.3f);
                float corte = 0.02f + 0.05f * rafaga;
                lp += (rosa - lp) * corte;
                d[i] = lp * rafaga;
            }
            Empalmar(d, 1.5f); return d;
        });

        /// <summary>Silbido del viento entre rocas (banda estrecha que sube y baja).</summary>
        public static AudioClip SilbidoViento() => Crear("sint_silbido_viento", 4.5f, (d, n) =>
        {
            var r = new System.Random(5); float y1 = 0, y2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS, u = t / 4.5f;
                float f = 520f + 380f * Mathf.Sin(u * Mathf.PI) + 60f * Mathf.Sin(t * 5f);
                float w = (float)r.NextDouble() * 2f - 1f;
                float q = 0.996f, c = 2f * q * Mathf.Cos(2f * Mathf.PI * f / FS);
                float y = w * (1f - q) + c * y1 - q * q * y2; y2 = y1; y1 = y;
                d[i] = y * Mathf.Sin(u * Mathf.PI);
            }
            return d;
        });

        /// <summary>Agua que corre (arroyo) en bucle.</summary>
        public static AudioClip Agua() => Crear("sint_agua", 6f, (d, n) =>
        {
            var r = new System.Random(3); float pardo = 0, hp = 0, prev = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)r.NextDouble() * 2f - 1f;
                pardo = Mathf.Clamp(pardo + w * 0.02f, -1f, 1f);
                float burbuja = r.NextDouble() < 0.0009 ? 1f : 0f;
                hp = 0.97f * (hp + w - prev); prev = w;
                d[i] = pardo * 0.6f + hp * 0.08f + burbuja * 0.4f;
            }
            Empalmar(d, 0.8f); return d;
        });

        /// <summary>Trino corto de ave andina (variante 0–3).</summary>
        public static AudioClip Trino(int v) => Crear("sint_trino_" + v, 0.9f, (d, n) =>
        {
            float f0 = 2400f + v * 450f; int notas = 3 + v % 3; float fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS;
                float nota = t * notas / 0.75f; int k = Mathf.FloorToInt(nota); float u = nota - k;
                if (k >= notas) { d[i] = 0f; continue; }
                float f = f0 * (1f + 0.25f * Mathf.Sin(u * Mathf.PI)) * (k % 2 == 0 ? 1f : 1.18f);
                fase += 2f * Mathf.PI * f / FS;
                float env = Mathf.Sin(u * Mathf.PI); env *= env;
                d[i] = Mathf.Sin(fase) * env;
            }
            return d;
        });

        /// <summary>Silbido de alarma de la vicuña: trino agudo y vibrante.</summary>
        public static AudioClip AlarmaVicuna() => Crear("sint_alarma_vicuna", 1.1f, (d, n) =>
        {
            float fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS;
                float f = 1650f - 500f * (t / 1.1f) + 120f * Mathf.Sin(t * 2f * Mathf.PI * 28f);
                fase += 2f * Mathf.PI * f / FS;
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((1.1f - t) / 0.4f);
                d[i] = (Mathf.Sin(fase) + 0.3f * Mathf.Sin(fase * 2f)) * env;
            }
            return d;
        });

        /// <summary>Latido (dos golpes graves).</summary>
        public static AudioClip Latido() => Crear("sint_latido", 0.8f, (d, n) =>
        {
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS, v = 0f;
                foreach (float t0 in new[] { 0f, 0.28f })
                {
                    float u = t - t0; if (u < 0f) continue;
                    v += Mathf.Sin(2f * Mathf.PI * 55f * u) * Mathf.Exp(-u * 18f) * (t0 > 0f ? 0.7f : 1f);
                }
                d[i] = v;
            }
            return d;
        });

        /// <summary>Crujido de hielo (chasquidos con eco).</summary>
        public static AudioClip CrujidoHielo(int v) => Crear("sint_crujido_" + v, 1.6f, (d, n) =>
        {
            var r = new System.Random(20 + v);
            for (int k = 0; k < 7 + v * 2; k++)
            {
                int ini = (int)(r.NextDouble() * n * 0.6f); float f = 180f + (float)r.NextDouble() * 900f;
                for (int i = ini; i < n; i++)
                {
                    float u = (i - ini) / (float)FS; if (u > 0.4f) break;
                    d[i] += Mathf.Sin(2f * Mathf.PI * f * u) * Mathf.Exp(-u * 30f) * ((float)r.NextDouble() * 0.6f + 0.4f);
                }
            }
            return d;
        });

        /// <summary>Piedras que ruedan ladera abajo, a lo lejos.</summary>
        public static AudioClip Piedras() => Crear("sint_piedras", 3f, (d, n) =>
        {
            var r = new System.Random(8); float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS;
                float densidad = 0.002f * Mathf.Sin(Mathf.Clamp01(t / 3f) * Mathf.PI);
                float golpe = r.NextDouble() < densidad ? ((float)r.NextDouble() * 2f - 1f) : 0f;
                lp += (golpe * 6f - lp) * 0.08f;
                d[i] = lp + ((float)r.NextDouble() * 2f - 1f) * 0.03f * Mathf.Sin(Mathf.Clamp01(t / 3f) * Mathf.PI);
            }
            return d;
        });

        /// <summary>Aire que pasa por los oídos al correr (bucle).</summary>
        public static AudioClip AireCorrer() => Crear("sint_aire_correr", 3f, (d, n) =>
        {
            var r = new System.Random(4); float lp = 0, hp = 0, prev = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)r.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.12f; hp = 0.9f * (hp + lp - prev); prev = lp;
                d[i] = hp;
            }
            Empalmar(d, 0.5f); return d;
        });

        /// <summary>Campanita suave para descubrimientos opcionales.</summary>
        public static AudioClip Campanita() => Crear("sint_campanita", 1.4f, (d, n) =>
        {
            float[] fs = { 1318.5f, 1975.5f, 2637f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS, v = 0f;
                for (int k = 0; k < fs.Length; k++) { float u = t - k * 0.09f; if (u > 0) v += Mathf.Sin(2f * Mathf.PI * fs[k] * u) * Mathf.Exp(-u * 4f); }
                d[i] = v;
            }
            return d;
        });

        /// <summary>Trueno lejano (retumbo grave).</summary>
        public static AudioClip Trueno() => Crear("sint_trueno", 5f, (d, n) =>
        {
            var r = new System.Random(9); float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS;
                float env = Mathf.Clamp01(t / 0.15f) * Mathf.Exp(-t * 0.9f) * (1f + 0.5f * Mathf.Sin(t * 7f));
                float w = (float)r.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.02f; lp2 += (lp - lp2) * 0.05f;
                d[i] = lp2 * env;
            }
            return d;
        });

        /// <summary>Colchón armónico suave para los miradores (acordes lentos de quena y cuerdas, en bucle).</summary>
        public static AudioClip PadMirador() => Crear("sint_pad_mirador", 16f, (d, n) =>
        {
            // La menor pentatónica: A2-E3-A3-C4 / G2-D3-G3-B3 / F2-C3-F3-A3 / G2 ...
            float[][] acordes = {
                new[] { 110f, 164.8f, 220f, 261.6f }, new[] { 98f, 146.8f, 196f, 246.9f },
                new[] { 87.3f, 130.8f, 174.6f, 220f }, new[] { 98f, 146.8f, 196f, 293.7f } };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS; int k = Mathf.FloorToInt(t / 4f) % 4; float u = (t % 4f) / 4f;
                float env = Mathf.Sin(u * Mathf.PI); env = 0.35f + 0.65f * env;
                float v = 0f;
                foreach (var f in acordes[k]) v += Mathf.Sin(2f * Mathf.PI * f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * f * 2.003f * t) * 0.15f;
                // quena: nota larga que sube al final de cada acorde
                float fq = acordes[k][3] * 2f * (u > 0.6f ? 1.122f : 1f);
                v += Mathf.Sin(2f * Mathf.PI * fq * t + Mathf.Sin(t * 30f) * 0.05f) * 0.25f * Mathf.Clamp01((u - 0.2f) * 3f);
                d[i] = v * env;
            }
            Empalmar(d, 1.5f); return d;
        });

        /// <summary>Cencerros de alpacas a lo lejos.</summary>
        public static AudioClip Cencerros() => Crear("sint_cencerros", 3.5f, (d, n) =>
        {
            var r = new System.Random(12);
            for (int g = 0; g < 9; g++)
            {
                int ini = (int)(r.NextDouble() * n * 0.8f); float f = 900f + (float)r.NextDouble() * 500f;
                for (int i = ini; i < n; i++)
                {
                    float u = (i - ini) / (float)FS; if (u > 0.9f) break;
                    float e = Mathf.Exp(-u * 6f);
                    d[i] += (Mathf.Sin(2f * Mathf.PI * f * u) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * u) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * u)) * e * 0.5f;
                }
            }
            return d;
        });

        /// <summary>Quena lejana: una frase corta en pentatónica, con eco.</summary>
        public static AudioClip QuenaLejana() => Crear("sint_quena", 6f, (d, n) =>
        {
            float[] notas = { 440f, 523.3f, 587.3f, 659.3f, 587.3f, 523.3f, 440f, 392f, 440f };
            float[] dur = { 0.4f, 0.4f, 0.6f, 0.9f, 0.4f, 0.4f, 0.6f, 0.4f, 1.2f };
            float t0 = 0f, fase = 0f;
            for (int k = 0; k < notas.Length; k++)
            {
                int ini = (int)(t0 * FS), fin = Mathf.Min(n, (int)((t0 + dur[k]) * FS));
                for (int i = ini; i < fin; i++)
                {
                    float u = (i - ini) / (float)(fin - ini);
                    fase += 2f * Mathf.PI * notas[k] * (1f + 0.006f * Mathf.Sin(i / (float)FS * 32f)) / FS;
                    float env = Mathf.Clamp01(u * 8f) * Mathf.Clamp01((1f - u) * 5f);
                    d[i] += (Mathf.Sin(fase) + 0.2f * Mathf.Sin(fase * 2f)) * env * 0.6f;
                }
                t0 += dur[k];
            }
            // eco de la quebrada
            int eco = (int)(0.38f * FS);
            for (int i = n - 1; i >= eco; i--) d[i] += d[i - eco] * 0.35f;
            return d;
        });

        /// <summary>Susurro del pasto y las hojas con el viento (bucle).</summary>
        public static AudioClip Susurro() => Crear("sint_susurro", 8f, (d, n) =>
        {
            var r = new System.Random(21); float hp = 0, prev = 0, env = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)r.NextDouble() * 2f - 1f;
                hp = 0.6f * (hp + w - prev); prev = w;
                float t = i / (float)FS;
                env += ((0.5f + 0.5f * Mathf.PerlinNoise(t * 0.8f, 1.7f)) - env) * 0.001f;
                d[i] = hp * env;
            }
            Empalmar(d, 1f); return d;
        });
    
        /// <summary>Zumbido nasal de alpaca o llama (el "hmmm" con el que se comunican en el rebaño).</summary>
        public static AudioClip ZumbidoAlpaca(int v) => Crear("sint_zumbido_alpaca_" + v, 1.3f, (d, n) =>
        {
            float f0 = 210f + v * 35f, fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS;
                float f = f0 * (1f + 0.06f * Mathf.Sin(t * 2f * Mathf.PI * 5.5f) + (v % 2 == 0 ? 0.08f : -0.05f) * t);
                fase += 2f * Mathf.PI * f / FS;
                float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1.3f - t) / 0.5f);
                // timbre nasal: armónicos impares fuertes
                d[i] = (Mathf.Sin(fase) + 0.55f * Mathf.Sin(fase * 3f) + 0.25f * Mathf.Sin(fase * 5f) + 0.1f * Mathf.Sin(fase * 2f)) * env;
            }
            return d;
        });

        /// <summary>Gota de deshielo que cae en un charco.</summary>
        public static AudioClip Goteo(int v) => Crear("sint_goteo_" + v, 0.35f, (d, n) =>
        {
            float f0 = 900f + v * 260f, fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS;
                float f = f0 * (1f + 1.4f * Mathf.Exp(-t * 40f));
                fase += 2f * Mathf.PI * f / FS;
                d[i] = Mathf.Sin(fase) * Mathf.Exp(-t * 18f);
            }
            return d;
        });

        /// <summary>Aleteo y paso del cóndor: soplo grave de aire que sube y se va.</summary>
        public static AudioClip Aleteo() => Crear("sint_aleteo", 2.2f, (d, n) =>
        {
            var r = new System.Random(7); float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FS;
                float ruido = (float)(r.NextDouble() * 2.0 - 1.0);
                lp += (ruido - lp) * 0.05f; lp2 += (lp - lp2) * 0.08f;
                float env = Mathf.Sin(Mathf.Clamp01(t / 2.2f) * Mathf.PI);
                float batida = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 1.6f);
                d[i] = lp2 * env * env * batida;
            }
            return d;
        });
}
}
