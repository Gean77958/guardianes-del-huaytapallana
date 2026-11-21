using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Jugador;
using Guardianes.Recorrido;

namespace Guardianes.UI
{
    /// Cada rango deja una recompensa visible en el Guardián y mejora su aguante en la montaña.
    public class RecompensasRango : MonoBehaviour
    {
        static RecompensasRango inst;
        GuardianJugador g; int aplicado = -1; float vel0, corr0, rec0; Transform raiz; ParticleSystem aura;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Instalar()
        {
            if (inst != null) return;
            var go = new GameObject("RecompensasRango"); DontDestroyOnLoad(go);
            inst = go.AddComponent<RecompensasRango>();
            SceneManager.sceneLoaded += (s, m) => { inst.g = null; inst.aplicado = -1; };
        }

        void Update()
        {
            if (g == null)
            {
                g = FindFirstObjectByType<GuardianJugador>(); if (g == null) return;
                vel0 = g.velCaminar; corr0 = g.velCorrer; rec0 = g.recuperacion; raiz = null; aura = null;
            }
            int n = Rangos.Nivel;
            if (n == aplicado) return;
            bool subio = aplicado >= 0 && n > aplicado;
            aplicado = n;
            Aplicar(n, subio);
        }

        void Aplicar(int n, bool subio)
        {
            g.velCaminar = vel0 * (1f + 0.03f * n);
            g.velCorrer = corr0 * (1f + 0.04f * n);
            g.recuperacion = rec0 * (1f + 0.15f * n);
            var cuerpo = g.cuerpo != null ? g.cuerpo : g.transform;
            if (raiz != null) Destroy(raiz.gameObject);
            foreach (var pz in piezas) if (pz != null) Destroy(pz);
            piezas.Clear();
            raiz = new GameObject("Recompensas").transform; raiz.SetParent(cuerpo, false);
            var cabeza = Buscar(cuerpo, "Cabeza") ?? cuerpo;
            var torso = Buscar(cuerpo, "Torso") ?? cuerpo;
            var oro = Guardianes.Integracion.IntegracionZonas.Mat("Recompensa_Oro", new Color(0.95f, 0.75f, 0.2f), 0.6f);
            var rojo = Guardianes.Integracion.IntegracionZonas.Mat("Recompensa_Rojo", new Color(0.75f, 0.12f, 0.15f), 0f);
            var pluma = Guardianes.Integracion.IntegracionZonas.Mat("Recompensa_Pluma", new Color(0.08f, 0.08f, 0.09f), 0f);
            var blanco = Guardianes.Integracion.IntegracionZonas.Mat("Recompensa_Blanco", new Color(0.95f, 0.95f, 0.92f), 0f);
            // 1: insignia dorada en el pecho
            if (n >= 1) P(PrimitiveType.Cylinder, torso, new Vector3(0.12f, 0.15f, 0.2f), new Vector3(0.09f, 0.01f, 0.09f), oro, Quaternion.Euler(90, 0, 0));
            // 2: faja tejida roja con franja dorada
            if (n >= 2)
            {
                P(PrimitiveType.Cylinder, torso, new Vector3(0f, -0.18f, 0f), new Vector3(0.48f, 0.04f, 0.4f), rojo, Quaternion.identity);
                P(PrimitiveType.Cylinder, torso, new Vector3(0f, -0.18f, 0f), new Vector3(0.49f, 0.012f, 0.41f), oro, Quaternion.identity);
            }
            // 3: pluma de cóndor en el chullo
            if (n >= 3)
            {
                P(PrimitiveType.Capsule, cabeza, new Vector3(0.12f, 0.32f, -0.05f), new Vector3(0.04f, 0.16f, 0.015f), pluma, Quaternion.Euler(-20f, 0, -25f));
                P(PrimitiveType.Sphere, cabeza, new Vector3(0.1f, 0.2f, -0.04f), Vector3.one * 0.05f, blanco, Quaternion.identity);
            }
            // 4: aura dorada de Defensor
            if (n >= 4)
            {
                var go = new GameObject("Aura"); go.transform.SetParent(raiz, false); go.transform.position = g.transform.position + Vector3.up * 0.9f;
                aura = go.AddComponent<ParticleSystem>();
                aura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = aura.main; m.startLifetime = 1.6f; m.startSpeed = 0.25f; m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                m.startColor = new Color(1f, 0.85f, 0.35f, 0.8f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 120;
                var e = aura.emission; e.rateOverTime = 14f;
                var sh = aura.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f;
                var r = go.GetComponent<ParticleSystemRenderer>();
                var mat = Resources.Load<Material>("Mota_Polvo"); if (mat != null) r.sharedMaterial = mat;
                aura.Play();
            }
            if (subio)
            {
                string[] premio = { "", "Insignia del Guardián: caminas un poco más rápido.", "Faja tejida: recuperas el aliento antes.",
                                    "Pluma de cóndor: corres más lejos sin cansarte.", "Aura del apu: el Huaytapallana te reconoce como su defensor." };
                if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso("Recompensa · " + premio[n], 6f);
                CamaraTerceraPersona.Sacudir(0.15f);
                var fx = new GameObject("FX_Rango"); fx.transform.position = g.transform.position + Vector3.up;
                var ps = fx.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var mm = ps.main; mm.duration = 0.5f; mm.loop = false; mm.startLifetime = 1.2f; mm.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
                mm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f); mm.startColor = new Color(1f, 0.82f, 0.3f); mm.gravityModifier = 0.4f;
                var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
                var rr = fx.GetComponent<ParticleSystemRenderer>(); var mt = Resources.Load<Material>("Mota_Polvo"); if (mt != null) rr.sharedMaterial = mt;
                ps.Play(); Destroy(fx, 3f);
            }
        }

        static Transform Buscar(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var r = Buscar(c, n); if (r != null) return r; }
            return null;
        }

        void P(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Material m, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(tipo); Destroy(go.GetComponent<Collider>());
            go.name = "Recompensa_" + tipo;
            go.transform.SetParent(padre, false); go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = esc;
            go.GetComponent<Renderer>().sharedMaterial = m;
            piezas.Add(go);
        }
        readonly System.Collections.Generic.List<GameObject> piezas = new System.Collections.Generic.List<GameObject>();
    }
}
