using UnityEngine;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Anima un agua hecha con malla: desplaza las texturas (color y normales) para que corra o brille,
    /// y opcionalmente hace "respirar" la transparencia (espuma de la orilla). Usa una copia del material.
    /// </summary>
    public class AguaAnimada : MonoBehaviour
    {
        public Vector2 velocidadColor = new Vector2(0f, 0.25f);
        public Vector2 velocidadNormal = new Vector2(0.02f, 0.05f);
        [Tooltip("0 = sin pulso. Amplitud del pulso de transparencia (espuma).")]
        public float pulso = 0f;
        public float ritmoPulso = 0.8f;

        Material mat; Vector2 o1, o2; float alfa0; bool tieneNormal;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BumpMap = Shader.PropertyToID("_BumpMap"), BaseColor = Shader.PropertyToID("_BaseColor");

        void Start()
        {
            var r = GetComponent<Renderer>();
            if (r == null) { enabled = false; return; }
            mat = r.material;   // copia propia
            tieneNormal = mat.HasProperty(BumpMap) && mat.GetTexture(BumpMap) != null;
            if (mat.HasProperty(BaseColor)) alfa0 = mat.GetColor(BaseColor).a;
        }

        void Update()
        {
            if (mat == null) return;
            float dt = Time.deltaTime;
            o1 += velocidadColor * dt; o2 += velocidadNormal * dt;
            o1.x %= 1f; o1.y %= 1f; o2.x %= 1f; o2.y %= 1f;
            mat.SetTextureOffset(BaseMap, o1);
            if (tieneNormal) mat.SetTextureOffset(BumpMap, o2);
            if (pulso > 0f)
            {
                var c = mat.GetColor(BaseColor);
                c.a = Mathf.Clamp01(alfa0 + Mathf.Sin(Time.time * ritmoPulso * Mathf.PI * 2f) * pulso);
                mat.SetColor(BaseColor, c);
            }
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
