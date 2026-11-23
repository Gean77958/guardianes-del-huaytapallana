using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Recorrido;

namespace Guardianes.Integracion
{
    /// <summary>
    /// Clima que cambia poco a poco en cada zona, siempre con transiciones lentas:
    ///  · Puna: viento que sube y baja, nubes que tapan el sol a ratos y polvo fino cuando sopla fuerte.
    ///  · Laderas: neblina de la mañana que se levanta al empezar, luz que cambia con las nubes y la humedad
    ///    (neblina) que va y viene.
    ///  · Glaciar: nevada ligera casi siempre, ventiscas de vez en cuando (más nieve, viento y niebla) y niebla de altura.
    /// Otros sistemas leen <see cref="Viento"/> (0–1) y pueden pedir más niebla o viento un rato (<see cref="Pulso"/>).
    /// </summary>
    public class ClimaZona : MonoBehaviour
    {
        public static ClimaZona Instancia { get; private set; }
        /// <summary>Fuerza del viento ahora (0 calma · 1 ventisca).</summary>
        public static float Viento => Instancia != null ? Instancia.viento : 0.3f;
        public bool EnVentisca { get; private set; }

        enum Zona { Puna, Laderas, Glaciar }
        Zona zona;
        Light sol;
        Quaternion rotSol0; ParticleSystem lluvia;
        /// <summary>Hora del día de 0 (amanecer) a 1 (atardecer): avanza con la zona y con el tiempo de juego.</summary>
        public static float Hora => Instancia != null ? Instancia.hora : 0.4f;
        float hora;
        float sol0, niebla0, viento, nubes, humedad, extraNiebla, extraViento, finExtra, proximaVentisca, finVentisca, inicio;
        bool niebla0Activa;
        Color colorSol0;
        ParticleSystem polvo, nieve;
        Transform cam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !IntegracionZonas.EsZona(s.name) || FindFirstObjectByType<ClimaZona>() != null) return;
            new GameObject("ClimaZona (runtime)").AddComponent<ClimaZona>();
        }

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// <summary>Más niebla y viento durante unos segundos (eventos ambientales). Valores 0–1.</summary>
        public void Pulso(float niebla, float vientoExtra, float segundos)
        {
            extraNiebla = Mathf.Max(extraNiebla, niebla); extraViento = Mathf.Max(extraViento, vientoExtra);
            finExtra = Mathf.Max(finExtra, Time.time + segundos);
        }

        IEnumerator Start()
        {
            yield return null;   // AmbienteZona ajusta la niebla en su Start
            string n = SceneManager.GetActiveScene().name;
            zona = n.StartsWith("Zona3") ? Zona.Glaciar : n.StartsWith("Zona2") ? Zona.Laderas : Zona.Puna;
            sol = RenderSettings.sun;
            if (sol == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional && l.isActiveAndEnabled) { sol = l; break; }
            if (sol != null) { sol0 = sol.intensity; colorSol0 = sol.color; rotSol0 = sol.transform.rotation; }
            niebla0Activa = RenderSettings.fog;
            niebla0 = RenderSettings.fog ? RenderSettings.fogDensity : 0.0015f;
            if (!RenderSettings.fog) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = niebla0; }
            inicio = Time.time;
            proximaVentisca = Time.time + Random.Range(90f, 160f);
            var mat = Resources.Load<Material>("Mota_Polvo");
            if (zona == Zona.Puna) polvo = Particulas("Clima_Polvo", mat, new Color(0.85f, 0.76f, 0.58f, 0.35f), 0.04f, 0.12f);
            if (zona == Zona.Glaciar) nieve = Particulas("Clima_Nieve", mat, new Color(1f, 1f, 1f, 0.85f), 0.05f, 0.14f);
            if (zona == Zona.Laderas)
            {
                lluvia = Particulas("Clima_Lluvia", mat, new Color(0.75f, 0.82f, 0.9f, 0.45f), 0.02f, 0.035f);
                var r = lluvia.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 2f;
                var vl = lluvia.velocityOverLifetime; vl.x = new ParticleSystem.MinMaxCurve(0.3f, 0.8f); vl.y = new ParticleSystem.MinMaxCurve(-9f, -7f); vl.z = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
                var ml = lluvia.main; ml.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            }
        }

        ParticleSystem Particulas(string nombre, Material mat, Color c, float t0, float t1)
        {
            var go = new GameObject(nombre); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f); m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(t0, t1); m.maxParticles = 2500; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = c;
            var e = ps.emission; e.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(55f, 12f, 55f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0f, 0f); v.y = new ParticleSystem.MinMaxCurve(-0.4f, 0.2f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var no = ps.noise; no.enabled = true; no.strength = 0.5f; no.frequency = 0.25f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (mat != null) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            ps.Play();
            return ps;
        }

        void Update()
        {
            if (sol == null && Time.time - inicio < 0.1f) return;
            float dt = Time.deltaTime, t = Time.time;
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (Time.time > finExtra) { extraNiebla = Mathf.MoveTowards(extraNiebla, 0f, dt * 0.1f); extraViento = Mathf.MoveTowards(extraViento, 0f, dt * 0.1f); }

            // valores base que cambian despacio (ruido de Perlin: nunca saltan)
            float baseViento = Mathf.PerlinNoise(t * 0.025f, 1.3f);
            nubes = Mathf.SmoothStep(0f, 1f, Mathf.PerlinNoise(t * 0.018f, 7.7f));
            humedad = Mathf.PerlinNoise(t * 0.012f, 4.2f);

            float metaViento, metaNiebla, metaSol;
            switch (zona)
            {
                case Zona.Laderas:
                {
                    // neblina matutina: densa al llegar y se levanta en ~3 minutos
                    float manana = Mathf.Clamp01(1f - (t - inicio) / 180f);
                    metaViento = 0.2f + 0.45f * baseViento;
                    metaNiebla = niebla0 * (1f + 2.2f * manana + 0.9f * humedad);
                    metaSol = sol0 * (0.72f + 0.28f * (1f - nubes)) * (0.85f + 0.15f * (1f - manana));
                    break;
                }
                case Zona.Glaciar:
                {
                    if (!EnVentisca && t > proximaVentisca) { EnVentisca = true; finVentisca = t + Random.Range(18f, 30f); }
                    if (EnVentisca && t > finVentisca) { EnVentisca = false; proximaVentisca = t + Random.Range(120f, 200f); }
                    float vent = EnVentisca ? 1f : 0f;
                    metaViento = Mathf.Max(0.35f + 0.35f * baseViento, vent);
                    metaNiebla = niebla0 * (0.45f + 0.3f * humedad + 2.5f * vent);   // despejado por defecto: se ve el nevado
                    metaSol = sol0 * (0.8f + 0.2f * (1f - nubes)) * (1f - 0.35f * vent);
                    break;
                }
                default:
                    metaViento = 0.15f + 0.65f * baseViento;
                    metaNiebla = niebla0 * (1f + 0.3f * humedad);
                    metaSol = sol0 * (0.62f + 0.38f * (1f - nubes));   // nubes que tapan el sol a ratos
                    break;
            }
            metaViento = Mathf.Clamp01(metaViento + extraViento);
            metaNiebla *= 1f + extraNiebla * 2.5f;
            viento = Mathf.MoveTowards(viento, metaViento, dt * 0.12f);
            RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, metaNiebla, dt * niebla0 * 0.25f);
            // la hora avanza: 25 minutos de juego recorren el tramo del día de cada zona
            float baseHora = zona == Zona.Puna ? 0.12f : zona == Zona.Laderas ? 0.42f : 0.68f;
            hora = Mathf.Clamp01(baseHora + (t - inicio) / 1500f * 0.28f);
            float tarde = Mathf.Abs(hora - 0.5f) * 2f;   // 0 al mediodía, 1 al amanecer o al atardecer
            metaSol *= Mathf.Lerp(1.05f, 0.8f, tarde);
            if (lluvia != null)
            {
                var em = lluvia.emission; em.rateOverTime = humedad > 0.62f ? (humedad - 0.62f) * 1400f : 0f;
                lluvia.transform.position = cam != null ? cam.position + Vector3.up * 9f + cam.forward * 6f : lluvia.transform.position;
            }
            if (sol != null)
            {
                sol.transform.rotation = Quaternion.Euler(0f, Mathf.Lerp(-35f, 35f, hora), 0f) * rotSol0 * Quaternion.Euler(Mathf.Lerp(-6f, 4f, 1f - tarde), 0f, 0f);
                sol.intensity = Mathf.MoveTowards(sol.intensity, metaSol, dt * sol0 * 0.08f);
                // con nubes la luz se enfría un poco
                var c = Color.Lerp(colorSol0, colorSol0 * new Color(0.88f, 0.93f, 1.05f, 1f), (1f - sol.intensity / Mathf.Max(0.01f, sol0)) * 2f);
                sol.color = Color.Lerp(c, c * new Color(1.08f, 0.86f, 0.68f, 1f), Mathf.Pow(tarde, 2.5f));   // luz dorada al amanecer y al atardecer
            }

            // partículas que siguen a la cámara
            if (cam != null)
            {
                var dir = Quaternion.Euler(0f, t * 3f % 360f, 0f) * Vector3.forward;
                if (polvo != null)
                {
                    polvo.transform.position = cam.position + cam.forward * 15f;
                    var e = polvo.emission; e.rateOverTime = Mathf.Clamp01((viento - 0.45f) * 2.2f) * 120f;
                    var v = polvo.velocityOverLifetime; v.x = new ParticleSystem.MinMaxCurve(dir.x * viento * 5f, dir.x * viento * 7f); v.z = new ParticleSystem.MinMaxCurve(dir.z * viento * 5f, dir.z * viento * 7f);
                }
                if (nieve != null)
                {
                    nieve.transform.position = cam.position + Vector3.up * 8f + cam.forward * 10f;
                    var e = nieve.emission; e.rateOverTime = (EnVentisca ? 900f : 60f + 80f * humedad);
                    var v = nieve.velocityOverLifetime;
                    v.x = new ParticleSystem.MinMaxCurve(dir.x * viento * (EnVentisca ? 12f : 2.5f), dir.x * viento * (EnVentisca ? 16f : 3.5f));
                    v.y = new ParticleSystem.MinMaxCurve(-1.2f, -0.6f);
                    v.z = new ParticleSystem.MinMaxCurve(dir.z * viento * (EnVentisca ? 12f : 2.5f), dir.z * viento * (EnVentisca ? 16f : 3.5f));
                }
            }
            if (EnVentisca && Random.value < dt * 0.4f) Guardianes.Jugador.CamaraTerceraPersona.Sacudir(0.12f);
        }

        void OnDisable()
        {
            if (sol != null) { sol.intensity = sol0; sol.color = colorSol0; }
            RenderSettings.fogDensity = niebla0; RenderSettings.fog = niebla0Activa || RenderSettings.fog;
        }
    }
}
