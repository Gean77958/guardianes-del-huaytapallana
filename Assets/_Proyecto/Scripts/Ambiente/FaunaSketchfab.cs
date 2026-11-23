using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Cambia el aspecto de la fauna hecha con primitivas por modelos descargados de Sketchfab (CC BY 4.0,
    /// ver Terceros/CREDITOS.md): vicuña, alpaca, llama, vizcacha y cóndor. El comportamiento no cambia,
    /// el modelo nuevo se cuelga de la raíz del animal y toma su tamaño.
    /// </summary>
    public class FaunaSketchfab : MonoBehaviour
    {
        // giro del modelo para que mire hacia +Z (ajustado a ojo en cada zona)
        static readonly Dictionary<string, float> Giro = new Dictionary<string, float>
        { { "vicuna", 0f }, { "alpaca", 0f }, { "vizcacha", 0f }, { "condor", 0f } };

        static readonly Dictionary<string, string> Solo = new Dictionary<string, string> { { "vicuna", "vicuna5" } };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !Guardianes.Integracion.IntegracionZonas.EsZona(s.name) || FindFirstObjectByType<FaunaSketchfab>() != null) return;
            new GameObject("FaunaSketchfab (runtime)").AddComponent<FaunaSketchfab>();
        }

        readonly Dictionary<string, GameObject> modelos = new Dictionary<string, GameObject>();
        GameObject Modelo(string n)
        {
            if (!modelos.TryGetValue(n, out var g)) { g = Resources.Load<GameObject>("Fauna/" + n); modelos[n] = g; }
            return g;
        }

        IEnumerator Start()
        {
            if (Modelo("alpaca") == null) { Debug.LogWarning("[Fauna] No se encontraron los modelos de Sketchfab en Resources/Fauna (¿falta el paquete glTFast?)."); yield break; }
            var espera = new WaitForSeconds(1f);
            for (int i = 0; i < 90; i++)
            {
                foreach (var v in FindObjectsByType<Vicuna>(FindObjectsSortMode.None)) Cambiar(v.transform, "vicuna", false, null);
                foreach (var v in FindObjectsByType<Vizcacha>(FindObjectsSortMode.None)) Cambiar(v.transform, "vizcacha", false, null);
                foreach (var c in FindObjectsByType<Condor>(FindObjectsSortMode.None)) Cambiar(c.transform, "condor", true, null);
                foreach (var f in FaunaRebano.Todos.ToArray())
                {
                    if (f == null || f.tipo == FaunaRebano.Tipo.Huallata) continue;
                    // la llama usa el mismo modelo, más alta y con lana más oscura
                    Color? tinte = f.tipo == FaunaRebano.Tipo.Llama ? new Color(0.62f, 0.48f, 0.36f) : (Color?)null;
                    Cambiar(f.transform, "alpaca", false, tinte);
                }
                yield return espera;
            }
        }

        class Cambiado : MonoBehaviour
        {
            public List<Renderer> viejos = new List<Renderer>();
            public Transform nuevo;
            void LateUpdate()
            {
                // algunos animales prenden y apagan sus renderers (madriguera, vuelo): el modelo nuevo sigue ese estado
                bool ver = false;
                foreach (var r in viejos) if (r != null && r.enabled) { ver = true; r.enabled = false; }
                if (ver && nuevo != null && !nuevo.gameObject.activeSelf) nuevo.gameObject.SetActive(true);
            }
        }

        static bool Medible(Renderer r) => !(r is ParticleSystemRenderer) && !(r is LineRenderer) && !(r is TrailRenderer) && r.GetComponentInParent<Canvas>() == null;

        void Cambiar(Transform raiz, string modelo, bool alas, Color? tinte)
        {
            if (raiz == null || raiz.GetComponent<Cambiado>() != null) return;
            var viejos = new List<Renderer>();
            Bounds? b = null;
            // se mide con el animal derecho para que el giro no infle la caja
            var rotOrig = raiz.rotation; raiz.rotation = Quaternion.identity;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (!Medible(r)) continue;
                viejos.Add(r);
                var lb = Local(raiz, r.bounds);
                if (b == null) b = lb; else { var x = b.Value; x.Encapsulate(lb); b = x; }
            }
            var pref = Modelo(modelo);
            if (b == null || pref == null) { raiz.rotation = rotOrig; return; }

            var go = Instantiate(pref, raiz);
            go.name = "Sketchfab_" + modelo;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(0f, Giro[modelo], 0f);
            go.transform.localScale = Vector3.one;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            // el modelo de la vicuña viene en un diorama con rocas, pasto y una cría: solo se usa el animal adulto
            if (Solo.TryGetValue(modelo, out var solo))
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var t = r.transform; bool ok = false;
                    while (t != null && t != go.transform) { if (t.name.Contains(solo)) { ok = true; break; } t = t.parent; }
                    if (!ok) DestroyImmediate(r.gameObject);
                    // la pieza viene acostada 90° (eje del FBX original): se endereza
                    else r.transform.rotation = go.transform.rotation;
                }

            Bounds? nb = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var lb = Local(raiz, r.bounds);
                if (nb == null) nb = lb; else { var x = nb.Value; x.Encapsulate(lb); nb = x; }
            }
            if (nb == null) { Destroy(go); raiz.rotation = rotOrig; return; }
            // tamaño: el cóndor por la envergadura, los demás por la altura
            float viejo = alas ? Mathf.Max(b.Value.size.x, b.Value.size.z) : b.Value.size.y;
            float nuevo = alas ? Mathf.Max(nb.Value.size.x, nb.Value.size.z) : nb.Value.size.y;
            float esc = nuevo > 0.001f ? viejo / nuevo : 1f;
            go.transform.localScale = Vector3.one * esc;
            var centro = nb.Value.center * esc;
            go.transform.localPosition = new Vector3(b.Value.center.x - centro.x, b.Value.min.y - nb.Value.min.y * esc, b.Value.center.z - centro.z);

            raiz.rotation = rotOrig;
            if (tinte.HasValue)
            {
                var mpb = new MaterialPropertyBlock();
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("baseColorFactor", tinte.Value); mpb.SetColor("_BaseColor", tinte.Value);
                    r.SetPropertyBlock(mpb);
                }
            }
            Animar(go, modelo);

            foreach (var r in viejos) r.enabled = false;
            var c2 = raiz.gameObject.AddComponent<Cambiado>(); c2.viejos = viejos; c2.nuevo = go.transform;
#if UNITY_EDITOR
            if (fotografiados.Add(modelo + (tinte.HasValue ? "_llama" : ""))) StartCoroutine(Foto(raiz, modelo + (tinte.HasValue ? "_llama" : ""), b.Value.size.magnitude));
#endif
        }

#if UNITY_EDITOR
        readonly HashSet<string> fotografiados = new HashSet<string>();
        // foto lateral de control (solo en el editor) en Logs/Fauna_<modelo>.png
        IEnumerator Foto(Transform raiz, string n, float tam)
        {
            if (!Guardianes.Animacion.FotoControl.Activo) yield break;
            yield return new WaitForSeconds(1.5f);
            yield return new WaitForEndOfFrame();
            if (raiz == null) yield break;
            var cgo = new GameObject("CamFoto"); var cam = cgo.AddComponent<Camera>();
            var rt = new RenderTexture(640, 400, 24); cam.targetTexture = rt; cam.fieldOfView = 35f; cam.nearClipPlane = 0.05f;
            var c = raiz.position + Vector3.up * tam * 0.3f;
            cgo.transform.position = c + raiz.right * tam * 2.2f + raiz.forward * tam * 0.6f + Vector3.up * tam * 0.3f;
            cgo.transform.LookAt(c);
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(640, 400, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 640, 400), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../Logs/Fauna_" + n + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null; Destroy(rt); Destroy(tex); Destroy(cgo);
        }
#endif

        static Bounds Local(Transform raiz, Bounds mundo)
        {
            var c = raiz.InverseTransformPoint(mundo.center);
            var e = mundo.extents; var s = raiz.lossyScale;
            return new Bounds(c, new Vector3(e.x / Mathf.Max(0.0001f, s.x), e.y / Mathf.Max(0.0001f, s.y), e.z / Mathf.Max(0.0001f, s.z)) * 2f);
        }

        void Animar(GameObject go, string modelo)
        {
            var clips = Resources.LoadAll<AnimationClip>("Fauna/" + modelo);
            if (clips == null || clips.Length == 0) return;
            var clip = clips[0];
            if (clip.legacy)
            {
                var an = go.GetComponent<Animation>() ?? go.AddComponent<Animation>();
                if (an.GetClip(clip.name) == null) an.AddClip(clip, clip.name);
                an.wrapMode = WrapMode.Loop; an.clip = clip; an.Play(clip.name);
                an.cullingType = AnimationCullingType.BasedOnRenderers;   // no se calcula si nadie lo ve
                an[clip.name].time = Random.Range(0f, clip.length);
                var mc = go.AddComponent<Marcha>(); mc.estado = an[clip.name];
            }
            else
            {
                var ar = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                ar.cullingMode = AnimatorCullingMode.CullCompletely;
                var p = AnimationPlayableUtilities.PlayClip(ar, clip, out var grafo);
                p.SetTime(Random.Range(0f, clip.length));
                var gr = go.AddComponent<Grafo>(); gr.g = grafo; gr.p = p; gr.largo = clip.length;
                go.AddComponent<Marcha>().clip = p;
            }
        }

        /// La animación del modelo es un paso: avanza según lo que se mueve el animal y casi se detiene cuando pasta o descansa.
        class Marcha : MonoBehaviour
        {
            public AnimationState estado; public AnimationClipPlayable clip; Vector3 previa; float vel;
            void Start() { previa = transform.parent != null ? transform.parent.position : transform.position; }
            void Update()
            {
                var t = transform.parent != null ? transform.parent : transform;
                var d = t.position - previa; d.y = 0f; previa = t.position;
                float v = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
                vel = Mathf.Lerp(vel, v, 1f - Mathf.Exp(-Time.deltaTime * 5f));
                float ritmo = Mathf.Clamp(vel / 1.1f, 0.06f, 2.2f);
                if (estado != null) estado.speed = ritmo;
                if (clip.IsValid()) clip.SetSpeed(ritmo);
            }
        }

        class Grafo : MonoBehaviour
        {
            public PlayableGraph g; public AnimationClipPlayable p; public float largo;
            void Update() { if (largo > 0.01f && p.IsValid() && p.GetTime() > largo) p.SetTime(p.GetTime() % largo); }
            void OnDestroy() { if (g.IsValid()) g.Destroy(); }
        }
    }
}
