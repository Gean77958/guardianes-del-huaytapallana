using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Ambiente vivo de las 3 zonas, armado al dar Play (no cambia las escenas guardadas):
    ///  · Post-procesado URP por zona (tono fílmico ACES, bloom en la nieve, color y viñeta) + antialiasing SMAA.
    ///    Puna cálida y dorada, Laderas neutra, Glaciar fría. Basado en el pulido de iluminación de Carlos.
    ///  · Sombras de nubes que recorren el terreno (cookie animado en el sol).
    ///  · Viento: el ichu y los queñuales de la flora andina se mecen con ráfagas que recorren el campo como una ola;
    ///    el ichu generado por IchuPuna usa MovimientoVegetacionPuna (de Carlos).
    ///  · Motas de polvo y semillas de ichu flotando al sol (Puna y Laderas).
    /// Si la escena ya trae su propio volumen global, se respeta y no se crea otro.
    /// </summary>
    public class AmbienteZona : MonoBehaviour
    {
        public enum Zona { Puna, Laderas, Glaciar }
        public Zona zona;
        public Vector3 viento = new Vector3(0.25f, 0f, -1f);

        static bool registrado;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            if (!registrado) { registrado = true; SceneManager.sceneLoaded += (s, m) => Preparar(); }
            Preparar();
        }

        static void Preparar()
        {
            if (FindFirstObjectByType<AmbienteZona>() != null) return;
            Zona z;
            if (GameObject.Find("=== PUNA (generado) ===") != null) z = Zona.Puna;
            else if (GameObject.Find("=== LADERAS (generado) ===") != null) z = Zona.Laderas;
            else if (GameObject.Find("=== GLACIAR (generado) ===") != null) z = Zona.Glaciar;
            else return;
            var go = new GameObject("AmbienteZona (runtime)");
            go.AddComponent<AmbienteZona>().zona = z;
        }

        Light sol; UniversalAdditionalLightData datosSol;
        Texture2D cookie;
        Vector2 offsetNubes;
        Transform cam;

        void Start()
        {
            viento.y = 0f; viento.Normalize();
            Camara();
            Volumen();
            if (zona == Zona.Glaciar && RenderSettings.fog && RenderSettings.fogMode == FogMode.Exponential)
                RenderSettings.fogDensity *= 0.55f;   // niebla más ligera: que se lean el nevado y las grietas
            Nubes();
            Viento();
            if (zona != Zona.Glaciar) Motas();
        }

        // ------------------------------------------------------------------ cámara
        void Camara()
        {
            var c = Camera.main;
            if (c == null) { var t = FindFirstObjectByType<Guardianes.Jugador.CamaraTerceraPersona>(); if (t != null) c = t.GetComponent<Camera>(); }
            if (c == null) return;
            cam = c.transform;
            var d = c.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true;
            d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            d.antialiasingQuality = AntialiasingQuality.Medium;
        }

        // ------------------------------------------------------------------ post-procesado
        void Volumen()
        {
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.isGlobal && v.sharedProfile != null) return;

            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            p.name = "Perfil_" + zona;

            var tono = p.Add<Tonemapping>(true);
            tono.mode.Override(TonemappingMode.ACES);

            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(zona == Zona.Glaciar ? 1.4f : 1.15f);
            bloom.intensity.Override(zona == Zona.Glaciar ? 0.2f : 0.28f);
            bloom.scatter.Override(0.6f);
            bloom.tint.Override(new Color(0.94f, 0.97f, 1f));

            var wb = p.Add<WhiteBalance>(true);
            wb.temperature.Override(zona == Zona.Puna ? 1f : zona == Zona.Laderas ? -2f : -6f);
            wb.tint.Override(zona == Zona.Glaciar ? 3f : 0f);

            var col = p.Add<ColorAdjustments>(true);
            col.postExposure.Override(zona == Zona.Glaciar ? 0.35f : zona == Zona.Laderas ? 0.5f : 0.3f);   // ACES oscurece algo: se compensa
            col.contrast.Override(zona == Zona.Laderas ? 4f : zona == Zona.Glaciar ? 8f : 12f);

            // levanta un poco los negros: ACES aplasta las sombras del valle
            var lgg = p.Add<LiftGammaGain>(true);
            lgg.lift.Override(new Vector4(1f, 1f, 1f, zona == Zona.Puna ? 0.05f : 0.09f));
            col.saturation.Override(zona == Zona.Puna ? 14f : zona == Zona.Laderas ? 16f : 4f);   // dirección de arte low poly: color más vivo

            // sombras frías y luces cálidas: aspecto de luz de altura
            var split = p.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.5f, 0.53f, 0.6f));
            split.highlights.Override(zona == Zona.Glaciar ? new Color(0.62f, 0.66f, 0.72f) : new Color(0.72f, 0.64f, 0.52f));
            split.balance.Override(10f);

            var vin = p.Add<Vignette>(true);
            vin.intensity.Override(0.22f);
            vin.smoothness.Override(0.45f);

            var go = new GameObject("Volumen_" + zona);
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 5f; vol.sharedProfile = p;
        }

        // ------------------------------------------------------------------ sombras de nubes
        void Nubes()
        {
            sol = RenderSettings.sun;
            if (sol == null)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional && l.isActiveAndEnabled) { sol = l; break; }
            if (sol == null || sol.cookie != null) return;

            const int N = 256;
            float cobertura = zona == Zona.Glaciar ? 0.48f : 0.56f;   // más nubes en el glaciar
            float sombra = zona == Zona.Glaciar ? 0.64f : 0.7f;      // luz que queda bajo la nube
            cookie = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "Nubes_Cookie" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float n = 0f, amp = 0.55f, f = 3f;
                    for (int o = 0; o < 4; o++) { n += amp * Periodico(u, v, f, o * 17.3f); amp *= 0.5f; f *= 2f; }
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(cobertura, cobertura + 0.16f, n));
                    byte b = (byte)(Mathf.Lerp(1f, sombra, k) * 255f);
                    px[y * N + x] = new Color32(b, b, b, b);
                }
            cookie.SetPixels32(px); cookie.Apply(true, false);
            sol.cookie = cookie;
            datosSol = sol.GetUniversalAdditionalLightData();
            datosSol.lightCookieSize = new Vector2(900f, 900f);
        }

        // Perlin que se repite en los bordes (mezcla de 4 muestras), para que las nubes no muestren costuras.
        static float Periodico(float u, float v, float f, float s)
        {
            float a = Mathf.PerlinNoise(u * f + s, v * f + s);
            float b = Mathf.PerlinNoise((u - 1f) * f + s, v * f + s);
            float c = Mathf.PerlinNoise(u * f + s, (v - 1f) * f + s);
            float d = Mathf.PerlinNoise((u - 1f) * f + s, (v - 1f) * f + s);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        // ------------------------------------------------------------------ viento en la vegetación
        class Planta { public Transform t; public Quaternion rot0; public float fase, amp; public bool ichu; }
        readonly List<Planta> plantas = new List<Planta>();
        float acum;

        void Viento()
        {
            var flora = GameObject.Find("=== FLORA ANDINA (generado) ===");
            if (flora != null)
                foreach (var mr in flora.GetComponentsInChildren<MeshRenderer>())
                {
                    var t = mr.transform;
                    bool ichu = t.name.StartsWith("Ichu");
                    plantas.Add(new Planta
                    {
                        t = t, rot0 = t.localRotation, ichu = ichu,
                        fase = Random.value * 6.28f,
                        amp = (ichu ? 5.5f : 1.3f) * Random.Range(0.75f, 1.25f),
                    });
                }

            // ichu generado por IchuPuna (miles de briznas): lo anima el componente de Carlos
            if (FindFirstObjectByType<IchuPuna>() != null && FindFirstObjectByType<MovimientoVegetacionPuna>() == null)
            {
                var go = new GameObject("Viento_Vegetacion");
                go.SetActive(false);
                go.transform.SetParent(transform, false);
                var mv = go.AddComponent<MovimientoVegetacionPuna>();
                mv.direccion = viento;
                if (zona == Zona.Laderas) mv.raizPuna = "=== LADERAS (generado) ===";
                go.SetActive(true);
            }
        }

        // Misma envolvente de ráfagas que el audio del viento (ciclo de 12 s).
        static float Rafaga(float t)
        {
            float c = Mathf.Repeat(t, 12f) / 12f;
            return 0.45f + 0.55f * Mathf.Pow(Mathf.Sin(c * Mathf.PI), 2f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (datosSol != null)
            {
                offsetNubes += new Vector2(viento.x, viento.z) * (zona == Zona.Glaciar ? 7f : 5f) * dt;
                datosSol.lightCookieOffset = offsetNubes;
            }

            acum += dt;
            if (acum < 1f / 30f || plantas.Count == 0) return;   // 30 veces por segundo basta
            acum = 0f;
            if (cam == null) { var c = Camera.main; if (c == null) return; cam = c.transform; }
            float t = Time.time, raf = Rafaga(t);
            var eje = Vector3.Cross(Vector3.up, viento);
            var cp = cam.position;
            foreach (var p in plantas)
            {
                if (p.t == null) continue;
                var pos = p.t.position;
                float lim = p.ichu ? 90f : 160f;
                if ((pos - cp).sqrMagnitude > lim * lim) continue;
                float ola = Vector3.Dot(pos, viento) * 0.06f;
                float w = p.ichu ? 2.1f : 1.1f;
                float ang = p.amp * (raf * 0.7f + 0.3f * Mathf.Sin(t * w + p.fase - ola) + 0.15f * Mathf.Sin(t * w * 2.7f + p.fase));
                p.t.localRotation = Quaternion.AngleAxis(ang, p.t.parent != null ? p.t.parent.InverseTransformDirection(eje) : eje) * p.rot0;
            }
        }

        // ------------------------------------------------------------------ motas en el aire
        void Motas()
        {
            var mat = Resources.Load<Material>("Mota_Polvo");
            if (mat == null) return;
            var go = new GameObject("Motas_Polvo");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f); m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f); m.maxParticles = 400;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = -0.002f;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.8f, 0.55f), new Color(1f, 0.88f, 0.6f, 0.35f));
            var e = ps.emission; e.rateOverTime = 30f;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(36f, 6f, 36f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(viento.x * 0.6f, viento.x * 1.4f);
            v.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.15f);
            v.z = new ParticleSystem.MinMaxCurve(viento.z * 0.6f, viento.z * 1.4f);
            var n = ps.noise; n.enabled = true; n.strength = 0.35f; n.frequency = 0.25f;
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            ps.Play();
            motas = ps.transform;
        }
        Transform motas;

        void LateUpdate()
        {
            if (motas != null && cam != null) motas.position = cam.position + cam.forward * 8f + Vector3.up * 1.5f;
        }

        void OnDestroy()
        {
            if (sol != null && sol.cookie == cookie) sol.cookie = null;
            if (cookie != null) Destroy(cookie);
        }
    }
}
