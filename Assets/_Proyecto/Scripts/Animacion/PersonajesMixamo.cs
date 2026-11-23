using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.Animacion
{
    /// <summary>
    /// Reemplaza al Guardián, a los guías y a los personajes de las misiones secundarias por modelos de Mixamo
    /// (Brian, Peasant Man, Peasant Girl) con animaciones reales: quieto, caminar, correr, saltar, hablar y recoger.
    /// La lógica de juego no cambia: solo se ocultan los modelos de primitivas y se dibuja el personaje animado.
    /// </summary>
    public class PersonajesMixamo : MonoBehaviour
    {
        static readonly string[] Mujeres = { "Rosa", "Ana", "Lucía", "Lucia", "María", "Maria", "Juana" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !Guardianes.Integracion.IntegracionZonas.EsZona(s.name) || FindFirstObjectByType<PersonajesMixamo>() != null) return;
            new GameObject("PersonajesMixamo (runtime)").AddComponent<PersonajesMixamo>();
        }

        RuntimeAnimatorController ctrl;
        readonly Dictionary<string, GameObject> modelos = new Dictionary<string, GameObject>();

        GameObject Modelo(string n)
        {
            if (!modelos.TryGetValue(n, out var g)) { g = Resources.Load<GameObject>("Mixamo/Personajes/" + n); modelos[n] = g; }
            return g;
        }

        IEnumerator Start()
        {
            ctrl = Resources.Load<RuntimeAnimatorController>("Mixamo/Mixamo_Personaje");
            if (ctrl == null || Modelo("Brian") == null) { Debug.LogWarning("[Personajes] Falta preparar Mixamo (Guardianes/Personaje/Preparar personajes de Mixamo)."); yield break; }
            yield return null; yield return null;
            // Guardián
            var g = FindFirstObjectByType<GuardianJugador>();
            if (g != null) Guardian(g);
            // guías
            foreach (var d in FindObjectsByType<DialogoGuia>(FindObjectsSortMode.None)) Guia(d);
            // personajes de las misiones secundarias (se crean unos frames después)
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (t.name.StartsWith("NPC_") && t.GetComponent<Marca>() == null) Npc(t);
            }
        }

        class Marca : MonoBehaviour { }

        static void Log(string m)
        {
            try { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "../Logs/Personajes.txt"), System.DateTime.Now.ToString("HH:mm:ss ") + m + "\n"); } catch { }
        }

        // ------------------------------------------------------------------ piezas
        Animator Poner(Transform padre, string modelo, float alturaPies, float escala = 1f)
        {
            var pref = Modelo(modelo); if (pref == null) return null;
            var go = Instantiate(pref, padre);
            go.name = "Mixamo_" + modelo;
            go.transform.localPosition = new Vector3(0f, alturaPies, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * escala;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            AUrp(go, modelo);
            var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            an.runtimeAnimatorController = ctrl; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            return an;
        }

        /// Los FBX de Mixamo traen materiales Standard: se pasan a URP Lit conservando textura, color y normal.
        static readonly Dictionary<Material, Material> convertidos = new Dictionary<Material, Material>();
        static void AUrp(GameObject go, string modelo)
        {
            var urp = Shader.Find("Universal Render Pipeline/Lit");
            Texture2D dif = null, nor = null;
            foreach (var t in Resources.LoadAll<Texture2D>("Mixamo/Texturas/" + modelo))
            {
                string tn = t.name.ToLowerInvariant();
                if (tn.Contains("diffuse")) dif = t; else if (tn.Contains("normal")) nor = t;
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (m == null) continue;
                    if (!convertidos.TryGetValue(m, out var n))
                    {
                        n = new Material(urp) { name = m.name + "_URP" };
                        if (dif != null) n.SetTexture("_BaseMap", dif);
                        if (nor != null) { n.SetTexture("_BumpMap", nor); n.EnableKeyword("_NORMALMAP"); }
                        if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) n.SetTexture("_BaseMap", m.GetTexture("_MainTex"));
                        if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) n.SetTexture("_BaseMap", m.GetTexture("_BaseMap"));
                        n.SetColor("_BaseColor", Color.white);
                        if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) { n.SetTexture("_BumpMap", m.GetTexture("_BumpMap")); n.EnableKeyword("_NORMALMAP"); }
                        n.SetFloat("_Smoothness", 0.25f);
                        // pelo y pestañas con transparencia recortada
                        if (m.name.ToLowerInvariant().Contains("hair") || m.name.ToLowerInvariant().Contains("lash"))
                        { n.SetFloat("_AlphaClip", 1f); n.EnableKeyword("_ALPHATEST_ON"); n.SetFloat("_Cutoff", 0.4f); n.SetFloat("_Cull", 0f); }
                        convertidos[m] = n;
                    }
                    mats[i] = n;
                }
                r.sharedMaterials = mats;
            }
        }

        static void Ocultar(Transform raiz, Transform excepto)
        {
            int ocultos = 0;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (excepto != null && r.transform.IsChildOf(excepto)) continue;
                if (r.GetComponentInParent<Canvas>() != null || r is ParticleSystemRenderer || r is LineRenderer) continue;
                if (r.enabled) { r.enabled = false; ocultos++; }
            }
        }

        // ------------------------------------------------------------------ Guardián
        void Guardian(GuardianJugador g)
        {
            var cc = g.GetComponent<CharacterController>();
            float pies = cc != null ? cc.center.y - cc.height * 0.5f : 0f;
            var an = Poner(g.transform, "Brian", pies, 1.0f);
            if (an == null) return;
            Ocultar(g.transform, an.transform);
            foreach (var a in FindObjectsByType<AnimacionGuardian>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { a.enabled = false; Ocultar(a.transform, an.transform); }
            var vis = GameObject.Find("Guardian_Visual"); if (vis != null) Ocultar(vis.transform, an.transform);
            var c = an.gameObject.AddComponent<ConductorGuardian>(); c.g = g;
            RopaAndina.Poncho(an, 0, 0.6f, 1f, 1.1f);
            Abrigo(an, vis);
            Vaho(an);
#if UNITY_EDITOR
            StartCoroutine(FotoControl.Tomar(g.transform.position + g.transform.forward * 2.6f + g.transform.right * 0.8f + Vector3.up * 1.5f, g.transform.position + Vector3.up * 1.1f, "Guardian"));
#endif
        }

        /// El polo y el jean de Brian no van con 4 800 m: se le pasan el chullo y la mochila del modelo anterior,
        /// colgados de los huesos de la cabeza y la espalda para que se muevan con la animación.
        static void Abrigo(Animator an, GameObject vis)
        {
            if (vis == null || !an.isHuman) return;
            var cabeza = an.GetBoneTransform(HumanBodyBones.Head);
            var pecho = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            Transform chullo = null, mochila = null;
            foreach (var t in vis.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Chullo" && chullo == null) chullo = t;
                if (t.name == "Mochila" && mochila == null) mochila = t;
            }
            var raiz = an.transform;
            if (chullo != null && cabeza != null)
            {
                var copia = Instantiate(chullo.gameObject, cabeza);
                copia.name = "Chullo_Guardian";
                copia.transform.position = cabeza.position + raiz.up * 0.125f + raiz.forward * 0.008f;
                copia.transform.rotation = raiz.rotation * Quaternion.Euler(-6f, 0f, 0f);
                copia.transform.localScale = Vector3.one;
                var esc = chullo.lossyScale; var pe = copia.transform.lossyScale;
                copia.transform.localScale = new Vector3(esc.x / pe.x * 1.18f, esc.y / pe.y * 1.1f, esc.z / pe.z * 1.22f);
                Prender(copia);
            }
            if (mochila != null && pecho != null)
            {
                var copia = Instantiate(mochila.gameObject, pecho);
                copia.name = "Mochila_Guardian";
                copia.transform.position = pecho.position - raiz.forward * 0.27f - raiz.up * 0.1f;
                copia.transform.rotation = raiz.rotation;
                copia.transform.localScale = Vector3.one;
                var esc = mochila.lossyScale; var pe = copia.transform.lossyScale;
                copia.transform.localScale = new Vector3(esc.x / pe.x, esc.y / pe.y, esc.z / pe.z) * 0.9f;
                Prender(copia);
            }
        }

        static void Prender(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Destroy(col);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            go.SetActive(true);
        }

        /// Vaho al respirar en las zonas frías (laderas y glaciar): más seguido al correr.
        static void Vaho(Animator an)
        {
            string z = SceneManager.GetActiveScene().name;
            if (z.StartsWith("Zona1") || !an.isHuman) return;
            var cabeza = an.GetBoneTransform(HumanBodyBones.Head); if (cabeza == null) return;
            var go = new GameObject("Vaho");
            go.transform.SetParent(cabeza, false);
            go.transform.position = cabeza.position + an.transform.forward * 0.14f + an.transform.up * 0.02f;
            go.transform.rotation = Quaternion.LookRotation(an.transform.forward);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f); m.maxParticles = 60; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new Color(1f, 1f, 1f, z.StartsWith("Zona3") ? 0.32f : 0.2f); m.gravityModifier = -0.02f;
            var e = ps.emission; e.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.01f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 2.2f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var r = go.GetComponent<ParticleSystemRenderer>(); var mat = Resources.Load<Material>("Mota_Polvo"); if (mat != null) r.sharedMaterial = mat;
            ps.Play();
            go.AddComponent<Respiracion>().ps = ps;
        }

        class Respiracion : MonoBehaviour
        {
            public ParticleSystem ps; float prox; GuardianJugador g;
            void Update()
            {
                if (ps == null) return;
                if (g == null) g = GetComponentInParent<GuardianJugador>();
                if (Time.time < prox) return;
                bool corre = g != null && g.Corriendo && g.Rapidez > 4f;
                prox = Time.time + (corre ? Random.Range(0.9f, 1.3f) : Random.Range(2.6f, 3.8f));
                ps.Emit(corre ? 7 : 5);
            }
        }

        class ConductorGuardian : MonoBehaviour
        {
            public GuardianJugador g; Animator an; int carga = -1; float reloj; GameObject vis;
            void Start()
            {
                an = GetComponent<Animator>();
                g.OnSalto += () => { if (an != null) an.SetTrigger("Saltar"); };
                g.OnAterrizaje += Polvareda;
            }
            void OnDestroy() { if (g != null) g.OnAterrizaje -= Polvareda; }

            ParticleSystem polvo;
            /// Al caer levanta polvo (o nieve en el glaciar) proporcional a la fuerza del golpe.
            void Polvareda(float fuerza)
            {
                if (g == null) return;
                if (polvo == null)
                {
                    var go = new GameObject("Polvareda");
                    polvo = go.AddComponent<ParticleSystem>();
                    polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    bool nieve = SceneManager.GetActiveScene().name.StartsWith("Zona3");
                    var m = polvo.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
                    m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f); m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
                    m.gravityModifier = 0.15f; m.maxParticles = 80; m.simulationSpace = ParticleSystemSimulationSpace.World;
                    m.startColor = nieve ? new Color(1f, 1f, 1f, 0.55f) : new Color(0.72f, 0.64f, 0.5f, 0.45f);
                    var e = polvo.emission; e.rateOverTime = 0f;
                    var sh = polvo.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.25f; sh.rotation = new Vector3(-90f, 0f, 0f);
                    var col = polvo.colorOverLifetime; col.enabled = true;
                    var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                    col.color = gr;
                    var mat = Resources.Load<Material>("Mota_Polvo"); if (mat != null) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
                }
                polvo.transform.position = g.transform.position + Vector3.up * 0.05f;
                polvo.Emit(Mathf.RoundToInt(Mathf.Lerp(6f, 26f, Mathf.Clamp01(fuerza))));
            }
            void Update()
            {
                if (g == null || an == null) return;
                if ((reloj -= Time.deltaTime) <= 0f) { reloj = 0.5f; Ocultar(g.transform, transform); if (vis == null) vis = GameObject.Find("Guardian_Visual"); if (vis != null) Ocultar(vis.transform, transform); }
                an.SetFloat("Velocidad", g.Rapidez, 0.12f, Time.deltaTime);
                an.SetBool("EnSuelo", g.EnSuelo);
                an.SetBool("Hablando", DialogoGuia.AlguienHabla);
                var rec = RecolectorResiduos.Instancia;
                if (rec != null)
                {
                    int n = rec.Carga.Count;
                    if (carga >= 0 && n > carga) an.SetTrigger("Recoger");
                    carga = n;
                }
                // el cuerpo antiguo inclinaba el modelo al correr: el nuevo se mantiene derecho
                transform.localRotation = Quaternion.identity;
                // durante un diálogo el Guardián se vuelve hacia quien le habla
                if (DialogoGuia.AlguienHabla)
                    foreach (var d in DialogoGuia.Todos)
                        if (d != null && d.Hablando)
                        {
                            var dir = d.transform.position - g.transform.position; dir.y = 0f;
                            if (dir.sqrMagnitude > 0.2f) g.transform.rotation = Quaternion.Slerp(g.transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4f);
                            break;
                        }
            }
        }

        // ------------------------------------------------------------------ guías y personajes
        void Guia(DialogoGuia d)
        {
            if (d.GetComponent<Marca>() != null) return;
            d.gameObject.AddComponent<Marca>();
            bool mujer = System.Array.Exists(Mujeres, n => d.nombre != null && d.nombre.Contains(n));
            var an = Poner(d.transform, mujer ? "Peasant_Girl" : "Peasant_Man", 0f);
            if (an == null) return;
            Ocultar(d.transform, an.transform);
            foreach (var a in d.GetComponentsInChildren<AnimacionGuia>(true)) a.enabled = false;
            // poncho (o lliclla, más corta) y el sombrero que ya tenía el guía
            RopaAndina.Poncho(an, Mathf.Abs((d.nombre ?? "").GetHashCode()) + 1, mujer ? 0.42f : 0.58f, mujer ? 1.05f : 1f, mujer ? 1.4f : 1.05f);
            RopaAndina.Sombrero(d.cabeza, an);
            var c = an.gameObject.AddComponent<ConductorGuia>(); c.d = d;
#if UNITY_EDITOR
            StartCoroutine(FotoControl.Tomar(d.transform.position + d.transform.forward * 2.2f + Vector3.up * 1.5f, d.transform.position + Vector3.up * 1.2f, "Guia_" + d.nombre));
#endif
        }

        void Npc(Transform t)
        {
            t.gameObject.AddComponent<Marca>();
            string n = t.name;
            string modelo = n.Contains("Luc") ? "Peasant_Girl" : "Peasant_Man";
            var an = Poner(t, modelo, 0f);
            if (an == null) return;
            Ocultar(t, an.transform);
            RopaAndina.Poncho(an, Mathf.Abs(n.GetHashCode()), modelo == "Peasant_Girl" ? 0.42f : 0.58f, modelo == "Peasant_Girl" ? 1.05f : 1f, modelo == "Peasant_Girl" ? 1.4f : 1.05f);
            Transform cabVieja = null;
            foreach (var x in t.GetComponentsInChildren<Transform>(true)) if (x.name == "Cabeza") { cabVieja = x; break; }
            RopaAndina.Sombrero(cabVieja, an);
            an.gameObject.AddComponent<ConductorGuia>();
        }

        class ConductorGuia : MonoBehaviour
        {
            public DialogoGuia d; Animator an; Transform cabeza, cuello, camRetrato, raiz;
            float peso, proxMirada, proxGesto, finGesto; Vector3 miraLibre; Quaternion giroCabeza = Quaternion.identity;
            void Start()
            {
                an = GetComponent<Animator>(); raiz = d != null ? d.transform : transform.parent;
                if (an != null && an.isHuman) { cabeza = an.GetBoneTransform(HumanBodyBones.Head); cuello = an.GetBoneTransform(HumanBodyBones.Neck); }
                // cada personaje respira a su propio ritmo para que no se muevan todos iguales
                if (an != null) { an.speed = Random.Range(0.88f, 1.1f); an.Update(Random.Range(0f, 3f)); }
                proxMirada = Time.time + Random.Range(2f, 6f); proxGesto = Time.time + Random.Range(12f, 25f);
            }
            void Update()
            {
                if (an == null) return;
                var j = RecorridoHUD.Jugador;
                float dist = j != null ? Vector3.Distance(j.position, raiz.position) : 99f;
                bool habla = d != null && d.Hablando;
                // gesto suelto de vez en cuando cuando nadie le habla (se acomoda, explica algo al aire)
                if (!habla && Time.time > proxGesto) { finGesto = Time.time + Random.Range(1.6f, 2.6f); proxGesto = Time.time + Random.Range(18f, 35f); }
                an.SetFloat("Velocidad", 0f);
                an.SetBool("Hablando", habla || Time.time < finGesto);
                // los NPC de las misiones no tienen DialogoGuia que los gire: se giran hacia el Guardián cuando está cerca
                if (d == null && j != null && dist < 7f)
                {
                    var dir = j.position - raiz.position; dir.y = 0f;
                    if (dir.sqrMagnitude > 0.1f) raiz.rotation = Quaternion.Slerp(raiz.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 2.5f);
                }
            }
            void LateUpdate()
            {
                if (cabeza == null) return;
                var j = RecorridoHUD.Jugador;
                // mira al Guardián si está a menos de 9 m; si no, mira alrededor (el paisaje, el cielo)
                Vector3 objetivo;
                float dist = j != null ? Vector3.Distance(j.position, raiz.position) : 99f;
                if (j != null && dist < 9f) objetivo = j.position + Vector3.up * 1.6f;
                else
                {
                    if (Time.time > proxMirada)
                    {
                        proxMirada = Time.time + Random.Range(3f, 7f);
                        var ang = Random.Range(-70f, 70f);
                        miraLibre = cabeza.position + Quaternion.Euler(Random.Range(-12f, 8f), ang, 0f) * raiz.forward * 10f;
                    }
                    objetivo = miraLibre == Vector3.zero ? cabeza.position + raiz.forward * 10f : miraLibre;
                }
                var dirM = (objetivo - cabeza.position).normalized;
                var local = Quaternion.Inverse(raiz.rotation) * dirM;
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -65f, 65f);
                float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, -25f, 20f);
                bool atras = local.z < -0.2f;
                peso = Mathf.MoveTowards(peso, atras ? 0f : 1f, Time.deltaTime * 2f);
                var meta = Quaternion.Euler(pitch * peso, yaw * peso, 0f);
                giroCabeza = Quaternion.Slerp(giroCabeza, meta, 1f - Mathf.Exp(-Time.deltaTime * 4f));
                // se reparte entre cuello y cabeza, sobre la pose de la animación
                var mundo = raiz.rotation * giroCabeza * Quaternion.Inverse(raiz.rotation);
                var medio = Quaternion.Slerp(Quaternion.identity, mundo, 0.4f);
                if (cuello != null) cuello.rotation = medio * cuello.rotation;
                cabeza.rotation = Quaternion.Slerp(Quaternion.identity, mundo, 0.6f) * cabeza.rotation;

                // la cámara del retrato del diálogo encuadra la cara del modelo nuevo
                if (d == null) return;
                if (camRetrato == null) { foreach (var c in d.GetComponentsInChildren<Camera>(true)) if (c.name == "CamRetrato") camRetrato = c.transform; if (camRetrato == null) return; }
                Vector3 f = d.transform.forward;
                camRetrato.position = cabeza.position + Vector3.up * 0.06f + f * 0.9f;
                camRetrato.rotation = Quaternion.LookRotation(-f + Vector3.down * 0.05f);
            }
        }
    }
}
