using System.Collections;
using UnityEngine;

namespace Guardianes.Mecanicas
{
    public enum TipoInvestigacion { Muestra, Pista }
    public enum EfectoPista { Brillo, Estrias, Piedras }

    /// <summary>
    /// Punto de la misión «El secreto del deshielo» (prototipo en Carlos_Laderas_ArtTest): una muestra de agua y
    /// sedimento del arroyo o una pista en las morrenas. Solo guarda datos y anima su marcador y su pequeña escena;
    /// la lógica (orden, preguntas, bitácora) la lleva <see cref="MisionDeshielo"/>.
    /// </summary>
    public class PuntoInvestigacion : MonoBehaviour
    {
        public TipoInvestigacion tipo;
        [Tooltip("Muestras: 1, 2, 3 (aguas arriba). Pistas: solo para ordenar.")]
        public int orden = 1;
        public string titulo;
        [Tooltip("Lo que aparece en grande en la bitácora.")]
        public string cifra;
        [TextArea(2, 4)] public string hallazgo;
        public string fuente;
        public float radio = 3.5f;

        [Header("Muestra (lecturas de campo)")]
        public float temperatura = 5f;
        public Color colorAgua = new Color(0.6f, 0.75f, 0.78f);
        public string descripcionAgua;
        public string sedimento;
        [Range(0f, 1f)] public float granoSedimento = 0.5f;
        public bool anguloso;

        [Header("Pregunta (muestras)")]
        [TextArea(2, 3)] public string pregunta;
        public string[] opciones;
        public int correcta;
        [TextArea(2, 3)] public string explicacion;

        [Header("Pista")]
        public EfectoPista efecto;
        [Tooltip("Nombre corto para el resumen del cuaderno en la bitácora.")]
        public string corto;
        [Tooltip("Dónde buscarla (lo dice el panel).")]
        public string zona;
        [Tooltip("A esta distancia empieza a verse su destello.")]
        public float radioVisible = 32f;
        public Transform objetivo;

        [Header("Visual")]
        public Transform marcador;
        public Material matFrasco, matLiquido, matRastro;

        public bool Hecho { get; private set; }
        /// <summary>Lo decide la misión: solo la siguiente muestra está activa.</summary>
        public bool Activo { get; set; } = true;

        Vector3 base0; float fase;

        void Start() { if (marcador != null) base0 = marcador.localPosition; fase = Random.value * 6f; }

        void Update()
        {
            if (marcador == null) return;
            bool ver = !Hecho && Activo;
            if (ver && tipo == TipoInvestigacion.Pista)
            {
                var j = Guardianes.Recorrido.RecorridoHUD.Jugador;
                ver = j != null && (j.position - transform.position).sqrMagnitude < radioVisible * radioVisible;
            }
            if (marcador.gameObject.activeSelf != ver) marcador.gameObject.SetActive(ver);
            if (!ver) return;
            fase += Time.deltaTime;
            marcador.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            marcador.localPosition = base0 + Vector3.up * Mathf.Sin(fase * 2f) * 0.2f;
            if (tipo == TipoInvestigacion.Pista)   // destello intermitente: se nota de reojo, no desde lejos
                marcador.localScale = Vector3.one * (0.7f + 0.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(fase * 3f)), 6f));
        }

        public void MarcarHecho() { Hecho = true; if (marcador != null) marcador.gameObject.SetActive(false); }

        // ------------------------------------------------------------------ pequeñas escenas
        /// <summary>Muestra: un frasco baja al agua, se llena del color del arroyo y el sedimento se asienta.</summary>
        public IEnumerator EscenaMuestra(Transform jugador, System.Func<float> progreso)
        {
            var raiz = new GameObject("Escena_Muestra").transform;
            var frente = jugador.forward; frente.y = 0f; if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            Vector3 manos = jugador.position + frente.normalized * 0.7f + Vector3.up * 1.1f;
            Vector3 agua = transform.position + Vector3.up * 0.1f;
            raiz.position = agua;
            var vidrio = Pieza(PrimitiveType.Cylinder, raiz, new Vector3(0f, 0.18f, 0f), new Vector3(0.16f, 0.18f, 0.16f), matFrasco, new Color(0.85f, 0.95f, 1f));
            var liquido = Pieza(PrimitiveType.Cylinder, raiz, new Vector3(0f, 0.02f, 0f), new Vector3(0.14f, 0.001f, 0.14f), matLiquido, colorAgua);
            Pieza(PrimitiveType.Cylinder, raiz, new Vector3(0f, 0.38f, 0f), new Vector3(0.17f, 0.03f, 0.17f), matFrasco, new Color(0.25f, 0.3f, 0.35f));
            var granos = new Transform[7];
            var colGrano = Color.Lerp(new Color(0.55f, 0.5f, 0.45f), new Color(0.35f, 0.33f, 0.32f), granoSedimento);
            for (int i = 0; i < granos.Length; i++)
            {
                float s = Mathf.Lerp(0.012f, 0.045f, granoSedimento) * Random.Range(0.7f, 1.3f);
                granos[i] = Pieza(anguloso ? PrimitiveType.Cube : PrimitiveType.Sphere, raiz,
                    new Vector3(Random.Range(-0.04f, 0.04f), 0.3f, Random.Range(-0.04f, 0.04f)), Vector3.one * s, matLiquido, colGrano);
                granos[i].localRotation = Random.rotation;
            }
            vidrio.gameObject.SetActive(true);
            // mientras se mantiene E: el frasco está en el agua y se llena
            while (progreso() > 0f && progreso() < 1f)
            {
                float k = progreso();
                liquido.localScale = new Vector3(0.14f, 0.17f * k, 0.14f);
                liquido.localPosition = new Vector3(0f, 0.02f + 0.17f * k, 0f);
                raiz.position = agua + Vector3.up * Mathf.Sin(Time.time * 6f) * 0.01f;
                yield return null;
            }
            if (progreso() <= 0f) { Destroy(raiz.gameObject); yield break; }
            liquido.localScale = new Vector3(0.14f, 0.17f, 0.14f); liquido.localPosition = new Vector3(0f, 0.19f, 0f);
            // sube a las manos y el sedimento cae al fondo
            float t = 0f;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.8f));
                raiz.position = Vector3.Lerp(agua, manos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.3f;
                raiz.Rotate(0f, 90f * Time.deltaTime, 0f);
                float caer = Mathf.Clamp01((t - 0.6f) / 1.4f);
                for (int i = 0; i < granos.Length; i++)
                {
                    var p = granos[i].localPosition;
                    p.y = Mathf.Lerp(0.3f, 0.035f + (i % 3) * 0.012f, caer * caer * (1f + 0.15f * i) > 1f ? 1f : caer * caer * (1f + 0.15f * i));
                    granos[i].localPosition = p;
                }
                yield return null;
            }
            yield return new WaitForSeconds(4f);
            Destroy(raiz.gameObject);
        }

        /// <summary>Pista: el objeto se resalta y aparece la evidencia (estrías, piedras que ruedan o destellos).</summary>
        public IEnumerator EscenaPista()
        {
            var o = objetivo != null ? objetivo : transform;
            var raiz = new GameObject("Escena_Pista").transform;
            raiz.position = transform.position;
            var piezas = new System.Collections.Generic.List<Transform>();
            var r0 = o.GetComponentInChildren<Renderer>();
            Bounds b = r0 != null ? r0.bounds : new Bounds(transform.position, Vector3.one);
            if (efecto == EfectoPista.Estrias)
            {
                // rayas paralelas sobre la cara de arriba de la roca, en la dirección en que bajaba el hielo (valle abajo, −z)
                for (int i = 0; i < 6; i++)
                {
                    var p = Pieza(PrimitiveType.Cube, raiz, Vector3.zero, new Vector3(0.07f, 0.05f, 0f), matRastro, new Color(0.18f, 0.15f, 0.13f));
                    p.position = new Vector3(b.center.x + (i - 2.5f) * b.extents.x * 0.22f, b.max.y + 0.01f, b.center.z);
                    p.rotation = Quaternion.Euler(0f, 8f, 0f);
                    piezas.Add(p);
                }
            }
            else if (efecto == EfectoPista.Piedras)
            {
                for (int i = 0; i < 8; i++)
                {
                    var p = Pieza(PrimitiveType.Cube, raiz, new Vector3(Random.Range(-1.2f, 1.2f), 1.4f + Random.value, Random.Range(-1.2f, 1.2f)),
                        Vector3.one * Random.Range(0.12f, 0.3f), matRastro, new Color(0.45f, 0.42f, 0.4f));
                    p.localRotation = Random.rotation; piezas.Add(p);
                }
            }
            // anillo de destellos que gira alrededor de la evidencia
            var chispas = new Transform[10];
            for (int i = 0; i < chispas.Length; i++)
                chispas[i] = Pieza(PrimitiveType.Cube, raiz, Vector3.zero, Vector3.one * 0.12f, matRastro, new Color(1f, 0.85f, 0.35f));
            Vector3 escala0 = o.localScale;
            float t = 0f;
            while (t < 3.5f)
            {
                t += Time.deltaTime;
                float pulso = 1f + 0.05f * Mathf.Sin(t * 9f) * Mathf.Clamp01(1.5f - t);
                if (o != transform) o.localScale = escala0 * pulso;
                float rad = Mathf.Max(b.extents.x, b.extents.z) + 0.8f;
                for (int i = 0; i < chispas.Length; i++)
                {
                    float a = t * 1.6f + i * Mathf.PI * 2f / chispas.Length;
                    chispas[i].position = b.center + new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(t * 2f + i) * 0.4f, Mathf.Sin(a) * rad);
                    chispas[i].localScale = Vector3.one * 0.12f * Mathf.Clamp01(3.5f - t);
                }
                if (efecto == EfectoPista.Estrias)
                    foreach (var p in piezas)   // se dibujan de a poco, como si el hielo arrastrara la roca
                    {
                        var e = p.localScale; e.z = Mathf.Lerp(0f, b.extents.z * 1.5f, Mathf.Clamp01(t / 1.4f)); p.localScale = e;
                        var top = TopeEn(b, p.position); p.position = new Vector3(p.position.x, top + 0.02f, p.position.z);
                    }
                if (efecto == EfectoPista.Piedras)
                    foreach (var p in piezas)
                    {   // piedras sueltas que ruedan cuesta abajo: el dique no está cementado
                        var lp = p.localPosition;
                        lp.y = Mathf.Max(0.1f, lp.y - Time.deltaTime * 2.2f);
                        if (lp.y <= 0.1f) { lp += new Vector3(0.6f, 0f, -0.9f) * Time.deltaTime; p.Rotate(200f * Time.deltaTime, 0f, 0f); }
                        p.localPosition = lp;
                    }
                yield return null;
            }
            if (o != transform) o.localScale = escala0;
            foreach (var c in chispas) Destroy(c.gameObject);
            if (efecto == EfectoPista.Estrias) yield break;   // las estrías quedan a la vista
            yield return new WaitForSeconds(3f);
            Destroy(raiz.gameObject);
        }

        /// Altura de la roca bajo ese punto (rayo hacia abajo); si no hay collider, la cara de arriba del volumen.
        static float TopeEn(Bounds b, Vector3 p)
        {
            var desde = new Vector3(p.x, b.max.y + 2f, p.z);
            return Physics.Raycast(desde, Vector3.down, out var h, b.size.y + 4f, ~Guardianes.Jugador.OclusoresCamara.Mascara, QueryTriggerInteraction.Ignore) && h.point.y > b.min.y ? h.point.y : b.max.y;
        }

        static Transform Pieza(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Material mat, Color color)
        {
            var go = GameObject.CreatePrimitive(tipo);
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localScale = escala;
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color); mpb.SetColor("_Color", color);
            r.SetPropertyBlock(mpb);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = tipo == TipoInvestigacion.Muestra ? new Color(0.3f, 0.7f, 1f) : new Color(1f, 0.8f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, radio);
        }
    }
}
