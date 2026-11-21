using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Recorrido;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Fauna de los pastores y de las lagunas: alpacas, llamas y sus crías en rebaño, y parejas de huallatas
    /// (Oressochen melanopterus) junto al agua. Pastan, caminan, se echan, se apartan del Guardián y las huallatas
    /// vuelan si se les acerca. Modelos de primitivas.
    /// </summary>
    public class FaunaRebano : MonoBehaviour
    {
        public enum Tipo { Alpaca, Llama, Huallata }
        public Tipo tipo; public bool cria; public FaunaRebano madre;
        public Vector3 centro; public float radio = 14f;
        public static readonly List<FaunaRebano> Todos = new List<FaunaRebano>();
        public string Especie => tipo == Tipo.Huallata ? "huallata" : tipo == Tipo.Llama ? "llama" : "alpaca";

        enum Estado { Pastar, Caminar, Echado, Apartarse, Volar }
        Estado estado; Vector3 destino; float espera, fase, vel, echada, alto, vueloT;
        Vector3 vueloDesde, vueloHasta;
        readonly List<Transform> patas = new List<Transform>();
        Transform cuello; Terrain t;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reiniciar() => Todos.Clear();
        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single); }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive || !Guardianes.Integracion.IntegracionZonas.EsZona(s.name)) return;
            if (s.name.StartsWith("Zona3")) return;
            new GameObject("FaunaRebano (runtime)").AddComponent<Poblador>().llamas = s.name.StartsWith("Zona2");
        }

        class Poblador : MonoBehaviour
        {
            public bool llamas;
            System.Collections.IEnumerator Start()
            {
                for (int i = 0; i < 30 && (RecorridoHUD.Instancia == null || RecorridoHUD.Instancia.Puntos == null || RecorridoHUD.Instancia.Puntos.Length < 3); i++) yield return null;
                var t = Terrain.activeTerrain; var hud = RecorridoHUD.Instancia;
                if (t == null || hud == null || hud.Puntos == null || hud.Puntos.Length < 3) yield break;
                var hitos = new List<Vector3>(); foreach (var p in hud.Puntos) if (p != null) hitos.Add(p.transform.position);
                // rebaño principal cerca del segundo hito, otro más lejos
                Rebano(t, Lado(hitos, 1, 26f), llamas ? Tipo.Llama : Tipo.Alpaca, Random.Range(5, 8));
                Rebano(t, Lado(hitos, hitos.Count - 3, -30f), llamas ? Tipo.Alpaca : Tipo.Llama, Random.Range(3, 5));
                // huallatas en las orillas de las lagunas
                int parejas = 0;
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (parejas >= 2 || !r.name.ToLowerInvariant().Contains("laguna") || r.name.ToLowerInvariant().Contains("lecho")) continue;
                    var b = r.bounds; var ang = Random.Range(0f, Mathf.PI * 2f);
                    var orilla = b.center + new Vector3(Mathf.Cos(ang) * b.extents.x * 1.05f, 0f, Mathf.Sin(ang) * b.extents.z * 1.05f);
                    orilla = Guardianes.Integracion.IntegracionZonas.Suelo(t, new Vector2(orilla.x, orilla.z));
                    for (int k = 0; k < 2; k++) Crear(Tipo.Huallata, false, orilla + new Vector3(k * 1.2f, 0, k * 0.7f), orilla, 8f, null);
                    parejas++;
                }
                Destroy(gameObject);
            }

            static Vector3 Lado(List<Vector3> h, int i, float d)
            {
                i = Mathf.Clamp(i, 0, h.Count - 2);
                var a = h[i]; var b = h[i + 1]; var dir = (b - a); dir.y = 0; dir.Normalize();
                var p = (a + b) * 0.5f + Vector3.Cross(Vector3.up, dir) * d;
                LimiteRecorrido.Alcanzable(p);
                return p;
            }

            static void Rebano(Terrain t, Vector3 c, Tipo tipo, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    var p = c + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
                    var adulto = Crear(tipo, false, p, c, 14f, null);
                    if (Random.value < 0.35f) Crear(tipo, true, p + Vector3.right * 1.2f, c, 14f, adulto);
                }
            }
        }

        public static FaunaRebano Crear(Tipo tipo, bool cria, Vector3 pos, Vector3 centro, float radio, FaunaRebano madre)
        {
            var go = new GameObject(tipo + (cria ? " (cría)" : ""));
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var f = go.AddComponent<FaunaRebano>();
            f.tipo = tipo; f.cria = cria; f.centro = centro; f.radio = radio; f.madre = madre;
            float s = (tipo == Tipo.Llama ? 1.15f : tipo == Tipo.Alpaca ? 0.9f : 0.42f) * (cria ? 0.55f : 1f) * Random.Range(0.92f, 1.08f);
            Color[] alpacas = { new Color(0.95f, 0.93f, 0.88f), new Color(0.55f, 0.38f, 0.25f), new Color(0.25f, 0.2f, 0.18f), new Color(0.78f, 0.65f, 0.48f) };
            Color pelo = tipo == Tipo.Huallata ? Color.white : alpacas[Random.Range(0, alpacas.Length)];
            var m = Guardianes.Integracion.IntegracionZonas.Mat("Rebano_" + tipo + "_" + ColorUtility.ToHtmlStringRGB(pelo), pelo, 0f);
            var oscuro = Guardianes.Integracion.IntegracionZonas.Mat("Rebano_Oscuro", new Color(0.1f, 0.09f, 0.08f), 0f);
            var rosa = Guardianes.Integracion.IntegracionZonas.Mat("Rebano_Borla", new Color(0.85f, 0.15f, 0.4f), 0f);
            var naranja = Guardianes.Integracion.IntegracionZonas.Mat("Rebano_Pico", new Color(0.95f, 0.45f, 0.15f), 0f);
            var raiz = go.transform;
            if (tipo == Tipo.Huallata)
            {
                P(PrimitiveType.Sphere, raiz, new Vector3(0, 0.5f, 0) * s, new Vector3(0.6f, 0.5f, 0.85f) * s, m);
                P(PrimitiveType.Sphere, raiz, new Vector3(0, 0.55f, -0.1f) * s, new Vector3(0.62f, 0.35f, 0.7f) * s, oscuro);   // alas negras
                f.cuello = new GameObject("Cuello").transform; f.cuello.SetParent(raiz, false); f.cuello.localPosition = new Vector3(0, 0.65f, 0.35f) * s;
                P(PrimitiveType.Capsule, f.cuello, new Vector3(0, 0.15f, 0) * s, new Vector3(0.18f, 0.2f, 0.18f) * s, m);
                P(PrimitiveType.Sphere, f.cuello, new Vector3(0, 0.38f, 0.05f) * s, Vector3.one * 0.22f * s, m);
                P(PrimitiveType.Cube, f.cuello, new Vector3(0, 0.36f, 0.2f) * s, new Vector3(0.08f, 0.06f, 0.14f) * s, naranja);
                foreach (var x in new[] { -0.12f, 0.12f })
                {
                    var pv = new GameObject("Pata").transform; pv.SetParent(raiz, false); pv.localPosition = new Vector3(x, 0.32f, 0) * s;
                    P(PrimitiveType.Cylinder, pv, new Vector3(0, -0.16f, 0) * s, new Vector3(0.05f, 0.16f, 0.05f) * s, naranja); f.patas.Add(pv);
                }
            }
            else
            {
                var cuerpo = P(PrimitiveType.Capsule, raiz, new Vector3(0, 1.0f, 0) * s, new Vector3(0.62f, 0.62f, 0.62f) * s, m);
                cuerpo.localRotation = Quaternion.Euler(90, 0, 0); cuerpo.localScale = new Vector3(0.62f, 0.62f, 0.62f) * s;
                f.cuello = new GameObject("Cuello").transform; f.cuello.SetParent(raiz, false); f.cuello.localPosition = new Vector3(0, 1.15f, 0.42f) * s;
                P(PrimitiveType.Capsule, f.cuello, new Vector3(0, 0.38f, 0) * s, new Vector3(0.26f, 0.42f, 0.26f) * s, m);
                P(PrimitiveType.Sphere, f.cuello, new Vector3(0, 0.82f, 0.08f) * s, new Vector3(0.28f, 0.28f, 0.38f) * s, m);
                P(PrimitiveType.Sphere, f.cuello, new Vector3(0, 0.78f, 0.27f) * s, new Vector3(0.16f, 0.14f, 0.18f) * s, oscuro);
                foreach (var x in new[] { -0.09f, 0.09f })
                {
                    var o = P(PrimitiveType.Capsule, f.cuello, new Vector3(x, 1.0f, 0.02f) * s, new Vector3(0.06f, tipo == Tipo.Llama ? 0.14f : 0.09f, 0.04f) * s, m);
                    o.localRotation = Quaternion.Euler(0, 0, x * -150f);
                    if (tipo == Tipo.Llama && !cria) P(PrimitiveType.Sphere, f.cuello, new Vector3(x, 1.12f, 0.02f) * s, Vector3.one * 0.07f * s, rosa);   // borlas
                }
                foreach (var z in new[] { 0.32f, -0.32f })
                    foreach (var x in new[] { -0.17f, 0.17f })
                    {
                        var pv = new GameObject("Pata").transform; pv.SetParent(raiz, false); pv.localPosition = new Vector3(x, 0.72f, z) * s;
                        P(PrimitiveType.Cylinder, pv, new Vector3(0, -0.36f, 0) * s, new Vector3(0.1f, 0.36f, 0.1f) * s, m); f.patas.Add(pv);
                    }
                P(PrimitiveType.Sphere, raiz, new Vector3(0, 1.05f, -0.55f) * s, new Vector3(0.18f, 0.22f, 0.18f) * s, m);
            }
            f.alto = s;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return f;
        }

        static Transform P(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Material m) =>
            Guardianes.Integracion.IntegracionZonas.Prim(tipo, padre, pos, esc, m);

        void Start()
        {
            t = Terrain.activeTerrain; fase = Random.value * 10f; espera = Random.Range(1f, 8f);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            var j = RecorridoHUD.Jugador;
            float dj = j != null ? Vector3.Distance(new Vector3(j.position.x, 0, j.position.z), new Vector3(transform.position.x, 0, transform.position.z)) : 999f;
            float v0 = 0f; Vector3 objetivo = transform.position;

            if (tipo == Tipo.Huallata && estado != Estado.Volar && dj < 7f)
            {
                estado = Estado.Volar; vueloT = 0f; vueloDesde = transform.position;
                var lejos = (transform.position - j.position); lejos.y = 0f;
                vueloHasta = centro + lejos.normalized * radio * 2.5f;
                Guardianes.Audio.GestorAudio.SfxClipEn(Guardianes.Audio.SintesisAudio.Trino(3), transform.position, 0.6f, 80f);
            }
            else if (tipo != Tipo.Huallata && estado != Estado.Apartarse && dj < (cria ? 7f : 5f)) { estado = Estado.Apartarse; espera = Random.Range(2f, 4f); }

            switch (estado)
            {
                case Estado.Volar:
                {
                    vueloT += dt / 6f;
                    var p = Vector3.Lerp(vueloDesde, vueloHasta, vueloT);
                    float h = Mathf.Sin(Mathf.Clamp01(vueloT) * Mathf.PI) * 14f;
                    var g = t != null ? t.SampleHeight(p) + t.transform.position.y : p.y;
                    var d = vueloHasta - vueloDesde; d.y = 0; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
                    transform.position = new Vector3(p.x, g + h, p.z);
                    foreach (var pt in patas) pt.localRotation = Quaternion.Euler(70f, 0, 0);
                    if (vueloT >= 1f)
                    {
                        // aterriza y luego vuelve caminando a su orilla
                        estado = Estado.Caminar; destino = centro; espera = 0f;
                    }
                    return;
                }
                case Estado.Apartarse:
                {
                    var lejos = transform.position - j.position; lejos.y = 0;
                    objetivo = transform.position + lejos.normalized * 4f; v0 = cria ? 2.6f : 1.8f;
                    espera -= dt; if (espera <= 0f && dj > 8f) { estado = Estado.Pastar; espera = Random.Range(3f, 8f); }
                    break;
                }
                case Estado.Echado:
                    espera -= dt; if (espera <= 0f) { estado = Estado.Pastar; espera = Random.Range(3f, 7f); }
                    break;
                case Estado.Caminar:
                    objetivo = destino; v0 = tipo == Tipo.Huallata ? 0.6f : 0.9f;
                    if ((destino - transform.position).sqrMagnitude < 1.5f) { estado = Estado.Pastar; espera = Random.Range(4f, 12f); }
                    break;
                default:
                    espera -= dt;
                    if (cria && madre != null)
                    {
                        // la cría sigue a su madre
                        var dm = madre.transform.position + madre.transform.right * 1.2f - transform.position; dm.y = 0;
                        if (dm.sqrMagnitude > 4f) { objetivo = transform.position + dm; v0 = Mathf.Clamp(dm.magnitude * 0.6f, 0.6f, 2.4f); }
                        if (madre.estado == Estado.Echado && estado != Estado.Echado) { estado = Estado.Echado; espera = madre.espera; }
                    }
                    else if (espera <= 0f)
                    {
                        float r = Random.value;
                        if (r < 0.15f && tipo != Tipo.Huallata) { estado = Estado.Echado; espera = Random.Range(20f, 45f); }
                        else { estado = Estado.Caminar; var a = Random.insideUnitCircle * radio; destino = centro + new Vector3(a.x, 0, a.y); }
                    }
                    break;
            }

            vel = Mathf.MoveTowards(vel, v0, 4f * dt);
            var dir = objetivo - transform.position; dir.y = 0f;
            if (vel > 0.05f && dir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 3f * dt);
                transform.position += transform.forward * vel * dt;
            }
            echada = Mathf.MoveTowards(echada, estado == Estado.Echado ? 1f : 0f, dt * 0.8f);
            if (t != null) { var p = transform.position; p.y = t.SampleHeight(p) + t.transform.position.y - echada * 0.45f * alto; transform.position = p; }
            fase += dt * vel * 3.5f;
            for (int i = 0; i < patas.Count; i++)
                patas[i].localRotation = Quaternion.Euler(Mathf.Sin(fase + (i % 2 == 0 ? 0f : Mathf.PI)) * Mathf.Min(35f, vel * 25f) + echada * (i < 2 ? -80f : 80f), 0, 0);
            if (cuello != null)
            {
                bool comiendo = estado == Estado.Pastar && vel < 0.1f;
                float meta = comiendo ? (tipo == Tipo.Huallata ? 70f : 80f) + Mathf.Sin(Time.time * 2f + fase) * 5f : estado == Estado.Apartarse ? -10f : 0f;
                var e = cuello.localEulerAngles.x; if (e > 180f) e -= 360f;
                cuello.localRotation = Quaternion.Euler(Mathf.MoveTowards(e, meta, 90f * dt), 0, 0);
            }
        }
    }
}
