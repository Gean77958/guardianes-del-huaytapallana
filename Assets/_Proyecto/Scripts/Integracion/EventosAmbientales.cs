using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Ambiente;
using Guardianes.Audio;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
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

        public static EventosAmbientales Instancia { get; private set; }
        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// <summary>Prueba: lanza uno tras otro todos los eventos que existen en esta zona.</summary>
        public IEnumerator ProbarTodos(System.Action<string> informar)
        {
            if (jugador == null) jugador = RecorridoHUD.Jugador;
            var lista = new List<KeyValuePair<string, System.Func<IEnumerator>>>
            {
                new KeyValuePair<string, System.Func<IEnumerator>>("rafaga", Rafaga),
                new KeyValuePair<string, System.Func<IEnumerator>>("condor", PasaCondor),
                new KeyValuePair<string, System.Func<IEnumerator>>("trueno", Trueno),
                new KeyValuePair<string, System.Func<IEnumerator>>("crujido", Crujido),
                new KeyValuePair<string, System.Func<IEnumerator>>("piedras", Piedras),
                new KeyValuePair<string, System.Func<IEnumerator>>("vicunas", Estampida),
                new KeyValuePair<string, System.Func<IEnumerator>>("sonido", SonidoExcepcional),
                new KeyValuePair<string, System.Func<IEnumerator>>("restos", Restos),
                new KeyValuePair<string, System.Func<IEnumerator>>("cientifico", HallazgoCientifico),
                new KeyValuePair<string, System.Func<IEnumerator>>("faunarara", FaunaRara),
                new KeyValuePair<string, System.Func<IEnumerator>>("bandada", Bandada),
            };
            foreach (var e in lista)
            {
                informar?.Invoke("evento " + e.Key);
                yield return StartCoroutine(e.Value());
                yield return new WaitForSeconds(1f);
            }
            informar?.Invoke("evento neblina (corta)"); StartCoroutine(Neblina()); yield return new WaitForSeconds(3f);
            informar?.Invoke("evento nevada (corta)"); var nv = StartCoroutine(Nevada()); yield return new WaitForSeconds(3f); if (nv != null) StopCoroutine(nv);
            foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) if (ps.name == "Evento_Particulas") Destroy(ps.gameObject);
            proximo = Time.time + Random.Range(55f, 110f);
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
            Op("sonido", SonidoExcepcional);
            Op("restos", Restos);
            Op("cientifico", HallazgoCientifico);
            if (!zona.StartsWith("Zona3")) Op("faunarara", FaunaRara);
            if (Condor.Todos.Count > 0) Op("condor", PasaCondor);
            if (!zona.StartsWith("Zona1")) Op("granizo", Granizo);
            if (!zona.StartsWith("Zona3")) Op("bandada", Bandada);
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
            if (RecorridoHUD.Instancia != null) RecorridoHUD.Instancia.MostrarAviso(texto, seg, RecorridoHUD.PrioAmbiente);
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
            if (ClimaZona.Instancia != null) ClimaZona.Instancia.Pulso(0f, 0.6f, 6f);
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
            if (Random.value < 0.6f) Aviso("Sube la neblina del valle. En la puna el tiempo cambia rápido: sigue los banderines y el sendero.", 5f);
            if (ClimaZona.Instancia != null) { ClimaZona.Instancia.Pulso(1f, 0.1f, 30f); yield break; }
            yield break;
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
                if (ps == null) yield break;
                e.rateOverTime = Mathf.Sin(Mathf.Clamp01(k / 30f) * Mathf.PI) * 380f;
                if (jugador != null) ps.transform.position = jugador.position + Vector3.up * 14f;
                yield return null;
            }
            if (ps != null) { ps.Stop(); Destroy(ps.gameObject, 10f); }
        }

        IEnumerator Crujido()
        {
            var p = Alrededor(25f, 70f);
            GestorAudio.SfxClipEn(SintesisAudio.CrujidoHielo(Random.Range(0, 3)), p, 1f, 200f);
            yield return new WaitForSeconds(0.3f);
            CamaraTerceraPersona.Sacudir(0.22f);
            if (Random.value < 0.5f) Aviso("El glaciar cruje: el hielo se mueve y se agrieta mientras baja. Pisa solo por el sendero marcado.", 5f);
        }

        // ------------------------------------------------------------------ eventos raros
        IEnumerator SonidoExcepcional()
        {
            var p = Alrededor(70f, 140f) + Vector3.up * 10f;
            if (zona.StartsWith("Zona3"))
            {
                GestorAudio.SfxClipEn(SintesisAudio.CrujidoHielo(2), p, 1f, 400f);
                yield return new WaitForSeconds(1.2f);
                GestorAudio.SfxEn("hielo_desprendimiento", p, 1f, 500f);
                GestorAudio.Atenuar(0.5f, 4f);
                Aviso("Un estruendo lejano: un bloque de hielo se desprendió del nevado. Por eso el área está cerrada desde 2025.", 6f);
            }
            else if (Random.value < 0.5f)
            {
                GestorAudio.SfxClipEn(SintesisAudio.QuenaLejana(), p, 0.9f, 400f);
                GestorAudio.Atenuar(0.45f, 7f);
                Aviso("Una quena suena a lo lejos: algún pastor cuida su rebaño en las alturas.", 5f);
            }
            else
            {
                GestorAudio.SfxClipEn(SintesisAudio.Cencerros(), p, 0.9f, 300f);
                Aviso("Cencerros a lo lejos: un rebaño de alpacas baja a beber al bofedal.", 5f);
            }
            yield return new WaitForSeconds(2f);
        }

        IEnumerator Restos()
        {
            // una bolsa que el viento trae por el aire: cae cerca y se puede recoger
            var plastico = FindObjectsByType<Residuo>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                           .FirstOrDefault(r => r.tipo != null && r.tipo.categoria == CategoriaResiduo.Plastico);
            if (plastico == null) yield break;
            var dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            var fin = Alrededor(5f, 9f);
            var ini = fin - dir * 30f + Vector3.up * 6f;
            var go = Instantiate(plastico.gameObject, ini, Quaternion.identity);
            go.name = "Residuo_Viento";
            go.SetActive(true);
            var r0 = go.GetComponent<Residuo>(); if (r0 != null) r0.cercaLaguna = false;
            if (ClimaZona.Instancia != null) ClimaZona.Instancia.Pulso(0f, 0.5f, 5f);
            GestorAudio.SfxClip(SintesisAudio.SilbidoViento(), 0.5f, 1.2f);
            for (float k = 0f; k < 1f && go != null; k += Time.deltaTime / 4f)
            {
                var p = Vector3.Lerp(ini, fin, k); p.y = Mathf.Lerp(ini.y, fin.y, k * k) + Mathf.Sin(k * Mathf.PI * 3f) * 1.2f * (1f - k);
                go.transform.position = p; go.transform.Rotate(220f * Time.deltaTime, 160f * Time.deltaTime, 0f);
                yield return null;
            }
            if (go != null) { go.transform.position = fin + Vector3.up * 0.05f; go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f); }
            Aviso("El viento trajo una bolsa de plástico. Lo que se tira abajo sube con el viento hasta el apu: recógela.", 6f);
        }

        IEnumerator HallazgoCientifico()
        {
            var ex = Exploracion.Instancia;
            if (ex == null) yield break;
            var datos = zona.StartsWith("Zona3")
                ? new[] { ("Polvo en el hielo", "En la superficie del glaciar hay polvo oscuro y hollín. Las partículas oscuras absorben la luz del sol y derriten la nieve que las rodea.", "INAIGEM, en Panamericana (2024)") }
                : zona.StartsWith("Zona2")
                ? new[] { ("Sedimento fino", "El limo gris de la orilla es harina glaciar: roca molida por el hielo. Es tan fina que tarda días en asentarse en el agua.", "Wikipedia (inglés), «Rock flour»") }
                : new[] { ("Suelo del bofedal", "Bajo el bofedal hay turba: restos de plantas que se acumulan durante siglos y guardan agua y carbono.", "Wikipedia, «Bofedal»") };
            var d = datos[0];
            ex.AgregarTemporal(d.Item1, d.Item2, d.Item3, Alrededor(6f, 10f));
            Aviso("Algo brilla cerca del sendero: un hallazgo científico. Acércate y examínalo.", 5f);
            yield return new WaitForSeconds(1f);
        }

        IEnumerator Granizo()
        {
            var ps = Particulas(jugador.position + Vector3.up * 16f, new Color(0.95f, 0.97f, 1f, 1f));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 1f, 40f);
            var m = ps.main; m.startSpeed = 0f; m.gravityModifier = 2.2f; m.startLifetime = 2.2f; m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f); m.maxParticles = 2500;
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.bounce = 0.35f; col.lifetimeLoss = 0.4f; col.collidesWith = ~OclusoresCamara.Mascara;
            var e = ps.emission; e.rateOverTime = 0f;
            ps.Play();
            Aviso("¡Granizo! En la montaña las granizadas llegan de golpe y se van igual de rápido. Protégete la cabeza.", 5f);
            if (ClimaZona.Instancia != null) ClimaZona.Instancia.Pulso(0.4f, 0.4f, 18f);
            float sonido = 0f;
            for (float k = 0f; k < 18f; k += Time.deltaTime)
            {
                if (ps == null) yield break;
                e.rateOverTime = Mathf.Sin(Mathf.Clamp01(k / 18f) * Mathf.PI) * 600f;
                if (jugador != null) ps.transform.position = jugador.position + Vector3.up * 16f;
                if (k > sonido) { sonido = k + Random.Range(1.2f, 2.2f); GestorAudio.SfxClip(SintesisAudio.Piedras(), 0.18f, Random.Range(1.6f, 2f)); }
                yield return null;
            }
            if (ps != null) { ps.Stop(); Destroy(ps.gameObject, 4f); }
        }

        IEnumerator Bandada()
        {
            // una bandada de aves altoandinas cruza el cielo
            var dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, dir);
            var ini = jugador.position - dir * 90f + lado * Random.Range(-30f, 30f) + Vector3.up * Random.Range(18f, 30f);
            var raiz = new GameObject("Bandada").transform;
            var mat = Guardianes.Integracion.IntegracionZonas.Mat("Ave_Bandada", new Color(0.15f, 0.14f, 0.13f), 0f);
            var alas = new List<Transform>();
            for (int i = 0; i < 14; i++)
            {
                int fila = (i + 1) / 2; float sgn = i % 2 == 0 ? 1f : -1f;
                var ave = new GameObject("Ave").transform; ave.SetParent(raiz, false);
                ave.localPosition = -Vector3.forward * fila * 1.6f + Vector3.right * sgn * fila * 1.3f + Random.insideUnitSphere * 0.4f;
                Guardianes.Integracion.IntegracionZonas.Prim(PrimitiveType.Sphere, ave, Vector3.zero, new Vector3(0.18f, 0.14f, 0.35f), mat);
                foreach (var x in new[] { -1f, 1f })
                {
                    var a = new GameObject("Ala").transform; a.SetParent(ave, false);
                    Guardianes.Integracion.IntegracionZonas.Prim(PrimitiveType.Cube, a, new Vector3(x * 0.25f, 0, 0), new Vector3(0.45f, 0.02f, 0.18f), mat);
                    alas.Add(a);
                }
            }
            foreach (var c in raiz.GetComponentsInChildren<Collider>()) Destroy(c);
            raiz.rotation = Quaternion.LookRotation(dir);
            float trino = 0f;
            for (float k = 0f; k < 22f && raiz != null; k += Time.deltaTime)
            {
                raiz.position = ini + dir * k * 8.5f + Vector3.up * Mathf.Sin(k * 0.6f) * 2f;
                for (int i = 0; i < alas.Count; i++) alas[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 14f + i * 0.7f) * 40f * (i % 2 == 0 ? 1f : -1f));
                if (k > trino) { trino = k + Random.Range(0.8f, 1.6f); GestorAudio.SfxClipEn(SintesisAudio.Trino(Random.Range(0, 4)), raiz.position, 0.4f, 150f); }
                yield return null;
            }
            if (raiz != null) Destroy(raiz.gameObject);
        }

        IEnumerator FaunaRara()
        {
            bool taruca = zona.StartsWith("Zona2");
            var ini = Alrededor(30f, 40f);
            var dirLado = Vector3.Cross(Vector3.up, (ini - jugador.position).normalized);
            var animal = FaunaPasajera.Crear(taruca, ini, dirLado);
            Aviso(taruca
                ? "¡Una taruca! El venado andino (Hippocamelus antisensis) es tímido y vulnerable: míralo de lejos."
                : "¡Un zorro andino! (Lycalopex culpaeus) Caza roedores como la vizcacha y mantiene el equilibrio de la puna.", 6f);
            yield return new WaitForSeconds(1f);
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
