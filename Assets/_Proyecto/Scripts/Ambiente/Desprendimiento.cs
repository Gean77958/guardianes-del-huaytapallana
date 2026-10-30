using UnityEngine;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Cada cierto tiempo se desprende un bloque de hielo del frente del glaciar y cae a la laguna
    /// (representa el riesgo por el que se cerró el área en 2025). Solo efecto visual.
    /// </summary>
    public class Desprendimiento : MonoBehaviour
    {
        public Mesh malla; public Material material;
        public Vector2 cadaSegundos = new Vector2(14f, 26f);
        public Vector3 empuje = new Vector3(0f, 0f, -6f);
        public float ancho = 40f;
        float proximo;

        void Start() { proximo = Time.time + Random.Range(4f, 9f); }

        void Update()
        {
            if (Time.time < proximo || malla == null) return;
            proximo = Time.time + Random.Range(cadaSegundos.x, cadaSegundos.y);
            var b = new GameObject("Bloque_Hielo");
            b.transform.position = transform.position + transform.right * Random.Range(-ancho * 0.5f, ancho * 0.5f);
            b.transform.rotation = Random.rotation;
            float s = Random.Range(1.5f, 3.2f); b.transform.localScale = Vector3.one * s;
            b.AddComponent<MeshFilter>().sharedMesh = malla;
            b.AddComponent<MeshRenderer>().sharedMaterial = material;
            var col = b.AddComponent<BoxCollider>(); col.size = Vector3.one * 0.9f;
            var rb = b.AddComponent<Rigidbody>(); rb.mass = 200f * s;
            rb.linearVelocity = transform.TransformDirection(empuje); rb.angularVelocity = Random.insideUnitSphere * 2f;
            Destroy(b, 12f);
            Guardianes.Audio.GestorAudio.SfxEn("hielo_desprendimiento", b.transform.position, 1f, 900f);
        }
    }
}
