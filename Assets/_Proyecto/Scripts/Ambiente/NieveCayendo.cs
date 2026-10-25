using UnityEngine;

namespace Guardianes.Ambiente
{
    /// <summary>Copos de nieve que caen alrededor de la cámara (sistema de partículas armado por código).</summary>
    public class NieveCayendo : MonoBehaviour
    {
        public Material material;
        public int copos = 900;
        ParticleSystem ps; Transform cam;

        void Start()
        {
            var go = new GameObject("_Copos"); go.transform.SetParent(transform, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 9f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            m.maxParticles = copos * 2; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 0.04f;
            m.startColor = new Color(1f, 1f, 1f, 0.9f);
            var e = ps.emission; e.rateOverTime = copos / 9f;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(60f, 1f, 60f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0.4f, 1.6f); v.y = new ParticleSystem.MinMaxCurve(-1.6f, -0.8f); v.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var n = ps.noise; n.enabled = true; n.strength = 0.4f; n.frequency = 0.3f;
            var r = go.GetComponent<ParticleSystemRenderer>(); if (material != null) r.sharedMaterial = material;
            ps.Play();
        }

        void LateUpdate()
        {
            if (cam == null) { var c = Camera.main; if (c != null) cam = c.transform; else return; }
            if (ps != null) ps.transform.position = cam.position + Vector3.up * 14f;
        }
    }
}
