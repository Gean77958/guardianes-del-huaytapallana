using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Ambiente;
using Guardianes.Audio;
using Guardianes.Jugador;
using Guardianes.Recorrido;

namespace Guardianes.Integracion
{
    /// <summary>
    /// Eventos de la montaña que pasan solos cada uno o dos minutos, distintos en cada zona:
    /// ráfagas de viento que levantan polvo o nieve, el cóndor que baja a mirar al Guardián, una tropilla de vicuñas
    /// que cruza al galope, piedras que ruedan por la morrena, neblina que sube del valle, truenos lejanos con
    /// relámpago, nevadas breves y el glaciar que cruje. Algunos dejan una frase corta que explica lo que pasó.
    /// No pasan durante diálogos, ventanas, pausa ni en los primeros segundos de la zona.
    /// </summary>
    public class EventosAmbientales : MonoBehaviour
    {
        string zona;
        float proximo;
        Transform jugador;
        Light sol;
        readonly Dictionary<string, float> ultimaVez = new Dictionary<string, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !IntegracionZonas.EsZona(s.name) || FindFirstObjectByType<EventosAmbientales>() != null) return;
            new GameObject("EventosAmbientales (runtime)").AddComponent<EventosAmbientales>();
        }

        void Start()
        {
            zona = SceneManager.GetActiveScene().name;
            proximo = Time.time + Random.Range(35f, 55f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sol = l; break; }
        }

        bool Libre()
        {
            if (Time.timeScale <= 0f) return false;
            var hud = Guardianes.UI.GestorHUD.Instancia;
            if (hud != null && hud.ModoDialogo) return false;
            if (Guardianes.UI.RetoODS.Activo) return false;
            if (GameObject.Find("UI_Final") != null) return false;
            return true;
        }

        void Update()
        {
            if (jugador == null) { jugador = RecorridoHUD.Jugador; if (jugador == null) return; }
            if (Time.time < proximo) return;
            if (!Libre()) { proximo = Time.time + 5f; return; }
            proximo = Time.time + Random.Range(55f, 110f);

            var opciones = new List<KeyValuePair<string, System.Func<IEnumerator>>>();
            void Op(string n, System.Func<IEnumerator> f) => opciones.Add(new KeyValuePair<string, System.Func<IEnumerator>>(n, f));
            Op("rafaga", Rafaga);
            if (Condor.Todos.Count > 0) Op("condor", PasaCondor);
            if (zona.StartsWith("Zona3"))
            {
                Op("crujido", Crujido);
                Op("nevada", Nevada);
                Op("crujido2", Crujido);
            }
            else
            {
                Op("neblina", Neblina);
                Op("trueno", Trueno);
                if (Vicuna.Todas.Count > 0) Op("vicunas", Estampida);
                if (zona.StartsWith("Zona2")) { Op("piedras", Piedras); Op("nevada", Nevada); }
            }
            // no repetir el mismo evento seguido
            for (int intento = 0; intento < 6; intento++)
            {
                var o = opciones[Random.Range(0, opciones.Count)];
                ultimaVez.TryGetValue(o.Key, out float u);
                if (u > 0f && Time.time - u < 150f) continue;
                ultimaVez[o.Key] = Time.time;
                StartCoroutine(o.Value());
                return;
            }
        }

        void Aviso(string texto, float seg = 5f)
        {
            if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso(texto, seg);
        }

        Vector3 Alrededor(float dMin, float dMax)
        {
            var a = Random.Range(0f, Mathf.PI * 2f); var d = Random.Range(dMin, dMax);
            var p = jugador.position + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
            var t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            return p;
        }

        // ------------------------------------------------------------------ eventos
        IEnumerator Rafaga()
        {
            var dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            GestorAudio.SfxClip(SintesisAudio.SilbidoViento(), 0.7f, Random.Range(0.85f, 1.1f));
            CamaraTerceraPersona.Sacudir(0.25f);
            var ps = Particulas(jugador.position - dir * 25f + Vector3.up * 1.5f, zona.StartsWith("Zona3") ? new Color(1f, 1f, 1f, 0.8f) : new Color(0.85f, 0.75f, 0.55f, 0.5f));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 4f, 2f);
            ps.transform.rotation = Quaternion.LookRotation(dir);
            var m = ps.main; m.startSpeed = new ParticleSystem.MinMaxCurve(14f, 22f); m.startLifetime = 3.5f; m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = 260f;
            ps.Play();
            yield return new WaitForSeconds(2.5f);
            ps.Stop(); Destroy(ps.gameObject, 5f);
            if (Random.value < 0.4f)
                Aviso(zona.StartsWith("Zona3") ? "Ráfaga helada. Arriba de 5 000 m el viento puede bajar la sensación térmica bajo cero en segundos." :
                                                 "Una ráfaga baja del nevado: el aire frío de la cumbre resbala ladera abajo.", 5f);
        }

        IEnumerator PasaCondor()
        {
            Condor mejor = null; float dm = float.MaxValue;
            foreach (var c in Condor.Todos) { float d = (c.transform.position - jugador.position).sqrMagnitude; if (d < dm) { dm = d; mejor = c; } }
            if (mejor == null) yield break;
            mejor.PasarSobre(jugador.position);
            yield return new WaitForSeconds(4f);
            Aviso("Un cóndor baja a mirarte. Con más de 3 metros de alas, planea horas casi sin aletear.", 5f);
        }

        IEnumerator Estampida()
        {
            Vicuna mejor = null; float dm = float.MaxValue;
            foreach (var v in Vicuna.Todas) { if (!v.EsLider) continue; float d = (v.transform.position - jugador.position).sqrMagnitude; if (d < dm) { dm = d; mejor = v; } }
            if (mejor == null || dm > 220f * 220f) yield break;
            // algo las asusta del otro lado: cruzan a la vista del Guardián
            var desde = mejor.transform.position + (mejor.transform.position - jugador.position).normalized * 30f;
            mejor.Asustar(desde);
            yield return new WaitForSeconds(1.5f);
            if (Random.value < 0.5f) Aviso("Las vicuñas huyen en tropilla detrás del macho, que vigila y silba para avisar del peligro.", 5f);
        }

        IEnumerator Piedras()
        {
            var p = Alrededor(60f, 110f) + Vector3.up * 8f;
            GestorAudio.SfxClipEn(SintesisAudio.Piedras(), p, 1f, 260f);
            GestorAudio.Atenuar(0.6f, 3f);
            yield return new WaitForSeconds(0.6f);
            CamaraTerceraPersona.Sacudir(0.18f);
            var ps = Particulas(p, new Color(0.62f, 0.56f, 0.48f, 0.55f));
            var m = ps.main; m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3f); m.startLifetime = 4f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            var e = ps.emission; e.rateOverTime = 30f;
            ps.Play();
            yield return new WaitForSeconds(2.5f);
            ps.Stop(); Destroy(ps.gameObject, 6f);
            Aviso("Piedras rodando en la morrena. Son rocas sueltas que dejó el hielo: por eso el sendero va lejos de las laderas.", 6f);
        }

        IEnumerator Neblina()
        {
            bool niebla = RenderSettings.fog;
            float d0 = RenderSettings.fogDensity;
            if (!niebla) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0f; }
            float meta = Mathf.Max(d0, 0.004f) * 2.6f;
            if (Random.value < 0.6f) Aviso("Sube la neblina del valle. En la puna el tiempo cambia rápido: sigue los banderines y el sendero.", 5f);
            for (float k = 0f; k < 1f; k += Time.deltaTime / 8f) { RenderSettings.fogDensity = Mathf.Lerp(niebla ? d0 : 0f, meta, k); yield return null; }
            yield return new WaitForSeconds(20f);
            for (float k = 0f; k < 1f; k += Time.deltaTime / 10f) { RenderSettings.fogDensity = Mathf.Lerp(meta, niebla ? d0 : 0f, k); yield return null; }
            RenderSettings.fogDensity = d0; RenderSettings.fog = niebla;
        }

        IEnumerator Trueno()
        {
            float i0 = sol != null ? sol.intensity : 0f;
            if (sol != null) { sol.intensity = i0 * 2.6f; yield return new WaitForSeconds(0.07f); sol.intensity = i0 * 0.8f; yield return new WaitForSeconds(0.06f); sol.intensity = i0 * 2f; yield return new WaitForSeconds(0.05f); sol.intensity = i0; }
            yield return new WaitForSeconds(Random.Range(1.2f, 2.5f));
            GestorAudio.SfxClip(SintesisAudio.Trueno(), 0.85f, Random.Range(0.85f, 1f));
            GestorAudio.Atenuar(0.5f, 4f);
            CamaraTerceraPersona.Sacudir(0.12f);
            Aviso("Trueno lejano. En la puna las tormentas eléctricas son frecuentes: aléjate de cumbres y objetos altos.", 6f);
        }

        IEnumerator Nevada()
        {
            var ps = Particulas(jugador.position + Vector3.up * 14f, new Color(1f, 1f, 1f, 0.9f));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(50f, 1f, 50f);
            var m = ps.main; m.startSpeed = 0f; m.gravityModifier = 0.05f; m.startLifetime = 9f; m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f); m.maxParticles = 3000;
            var e = ps.emission; e.rateOverTime = 0f;
            ps.Play();
            if (Random.value < 0.5f) Aviso("Empieza a nevar. Cada nevada repone un poco el glaciar, pero no alcanza a compensar lo que se derrite.", 6f);
            for (float k = 0f; k < 30f; k += Time.deltaTime)
            {
                e.rateOverTime = Mathf.Sin(Mathf.Clamp01(k / 30f) * Mathf.PI) * 380f;
                if (jugador != null) ps.transform.position = jugador.position + Vector3.up * 14f;
                yield return null;
            }
            ps.Stop(); Destroy(ps.gameObject, 10f);
        }

        IEnumerator Crujido()
        {
            var p = Alrededor(25f, 70f);
            GestorAudio.SfxClipEn(SintesisAudio.CrujidoHielo(Random.Range(0, 3)), p, 1f, 200f);
            yield return new WaitForSeconds(0.3f);
            CamaraTerceraPersona.Sacudir(0.22f);
            if (Random.value < 0.5f) Aviso("El glaciar cruje: el hielo se mueve y se agrieta mientras baja. Pisa solo por el sendero marcado.", 5f);
        }

        ParticleSystem Particulas(Vector3 p, Color c)
        {
            var go = new GameObject("Evento_Particulas");
            go.transform.position = p;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startColor = c; m.maxParticles = 1500; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var n = ps.noise; n.enabled = true; n.strength = 0.6f; n.frequency = 0.3f;
            var mat = Resources.Load<Material>("Mota_Polvo");
            if (mat != null) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }
    }
}
