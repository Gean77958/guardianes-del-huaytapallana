using System.Collections.Generic;
using UnityEngine;
using Guardianes.Recorrido;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Fauna rara que aparece un momento (evento ambiental): un zorro andino o una taruca cruzan a lo lejos al trote,
    /// se detienen a mirar, huyen si el Guardián se acerca y se pierden tras unos segundos. Modelo de primitivas.
    /// </summary>
    public class FaunaPasajera : MonoBehaviour
    {
        Vector3 dir; float vel, vida, fase, parada;
        readonly List<Transform> patas = new List<Transform>();
        Transform cabeza;
        Terrain t;

        public static FaunaPasajera Crear(bool taruca, Vector3 pos, Vector3 direccion)
        {
            var go = new GameObject(taruca ? "Taruca (evento)" : "Zorro andino (evento)");
            go.transform.position = pos;
            var f = go.AddComponent<FaunaPasajera>();
            f.dir = direccion.normalized; f.vel = taruca ? 4f : 3.2f; f.vida = 22f; f.parada = Random.Range(4f, 7f);
            go.transform.rotation = Quaternion.LookRotation(f.dir);
            var mPelo = Guardianes.Integracion.IntegracionZonas.Mat(taruca ? "Fauna_Taruca" : "Fauna_Zorro", taruca ? new Color(0.48f, 0.36f, 0.24f) : new Color(0.66f, 0.42f, 0.24f), 0f);
            var mClaro = Guardianes.Integracion.IntegracionZonas.Mat("Fauna_Claro", new Color(0.86f, 0.82f, 0.74f), 0f);
            var mOscuro = Guardianes.Integracion.IntegracionZonas.Mat("Fauna_Oscuro", new Color(0.12f, 0.1f, 0.09f), 0f);
            float s = taruca ? 1.25f : 0.7f;
            var cuerpo = P(PrimitiveType.Capsule, go.transform, new Vector3(0, 0.75f * s, 0), new Vector3(0.45f * s, 0.55f * s, 0.45f * s), mPelo);
            cuerpo.localRotation = Quaternion.Euler(90f, 0, 0);
            f.cabeza = P(PrimitiveType.Sphere, go.transform, new Vector3(0, 1.05f * s, 0.62f * s), Vector3.one * 0.3f * s, mPelo);
            P(PrimitiveType.Sphere, f.cabeza, new Vector3(0, -0.15f, 0.55f), new Vector3(0.45f, 0.4f, 0.7f), taruca ? mPelo : mClaro);
            P(PrimitiveType.Sphere, f.cabeza, new Vector3(0, -0.1f, 0.9f), Vector3.one * 0.18f, mOscuro);
            foreach (float x in new[] { -0.35f, 0.35f })
            {
                if (taruca)
                {
                    var asta = P(PrimitiveType.Cylinder, f.cabeza, new Vector3(x * 0.6f, 0.7f, 0f), new Vector3(0.06f, 0.4f, 0.06f), mClaro);
                    asta.localRotation = Quaternion.Euler(0, 0, x * -40f);
                }
                else
                {
                    var oreja = P(PrimitiveType.Cube, f.cabeza, new Vector3(x, 0.45f, 0f), new Vector3(0.18f, 0.4f, 0.08f), mPelo);
                    oreja.localRotation = Quaternion.Euler(0, 0, x * -25f);
                }
            }
            if (!taruca)
            {
                var cola = P(PrimitiveType.Capsule, go.transform, new Vector3(0, 0.65f * s, -0.75f * s), new Vector3(0.18f * s, 0.4f * s, 0.18f * s), mPelo);
                cola.localRotation = Quaternion.Euler(-60f, 0, 0);
                P(PrimitiveType.Sphere, cola, new Vector3(0, -0.9f, 0), Vector3.one * 0.9f, mOscuro);
            }
            foreach (var z in new[] { 0.32f, -0.32f })
                foreach (var x in new[] { -0.16f, 0.16f })
                {
                    var pivote = new GameObject("Pata").transform; pivote.SetParent(go.transform, false);
                    pivote.localPosition = new Vector3(x * s, 0.6f * s, z * s);
                    P(PrimitiveType.Cylinder, pivote, new Vector3(0, -0.3f * s, 0), new Vector3(0.07f * s, 0.3f * s, 0.07f * s), mPelo);
                    f.patas.Add(pivote);
                }
            return f;
        }

        static Transform P(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Material m) =>
            Guardianes.Integracion.IntegracionZonas.Prim(tipo, padre, pos, esc, m);

        void Start() { t = Terrain.activeTerrain; }

        void Update()
        {
            float dt = Time.deltaTime;
            vida -= dt;
            var j = RecorridoHUD.Jugador;
            float v = vel;
            if (j != null)
            {
                var aJ = transform.position - j.position; aJ.y = 0f;
                if (aJ.magnitude < 16f) { dir = Vector3.Slerp(dir, aJ.normalized, dt * 3f); v = vel * 2.2f; parada = -1f; }
            }
            // se detiene un momento a mirar al Guardián
            if (parada > 0f && vida < 22f - parada && vida > 22f - parada - 2.5f)
            {
                v = 0f;
                if (j != null) { var m = j.position - transform.position; m.y = 0; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(m), dt * 3f); }
            }
            else if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 4f);
            transform.position += transform.forward * v * dt;
            if (t != null) { var p = transform.position; p.y = t.SampleHeight(p) + t.transform.position.y; transform.position = p; }
            fase += dt * v * 3f;
            for (int i = 0; i < patas.Count; i++) patas[i].localRotation = Quaternion.Euler(Mathf.Sin(fase + (i % 2 == (i / 2) % 2 ? 0f : Mathf.PI)) * (v > 0f ? 35f : 0f), 0, 0);
            if (cabeza != null) cabeza.localRotation = Quaternion.Euler(v > 0f ? 5f : -10f, 0, 0);
            if (vida < 0f) Destroy(gameObject);
        }
    }
}
