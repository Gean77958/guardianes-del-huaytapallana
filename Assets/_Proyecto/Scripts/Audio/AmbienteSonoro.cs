using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Recorrido;

namespace Guardianes.Audio
{
    /// <summary>
    /// Capas de sonido de la montaña que se suman al ambiente de cada zona, todas generadas por código:
    /// viento de altura que crece con la zona (más fuerte y más frío en el glaciar), silbidos del viento entre las
    /// rocas, trinos de aves en la puna y las laderas, el agua de arroyos y laguna que se oye al acercarse
    /// (sigue al punto de agua más cercano) y crujidos sueltos del hielo bajo los pies en el glaciar.
    /// Respeta el volumen de Ambiente de Ajustes y baja en la pausa.
    /// </summary>
    public class AmbienteSonoro : MonoBehaviour
    {
        AudioSource viento, agua, susurro, cencerros;
        Vector3 rebano; float proximoRebano;
        AudioLowPassFilter filtroViento;
        float proximoZumbido, proximoGoteo, proximoCondor, ultimoAleteo = -99f;
        float nivelZona, proximoTrino, proximoSilbido, proximoCrujido, proximaAgua;
        bool aves, glaciar;
        readonly List<Renderer> aguas = new List<Renderer>();
        Transform jugador;
        Guardianes.Jugador.GuardianJugador guardian;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive) return;
            if (!s.name.StartsWith("Zona") || FindFirstObjectByType<AmbienteSonoro>() != null) return;
            new GameObject("AmbienteSonoro (runtime)").AddComponent<AmbienteSonoro>();
        }

        void Start()
        {
            string z = SceneManager.GetActiveScene().name;
            glaciar = z.StartsWith("Zona3");
            aves = !glaciar;
            nivelZona = glaciar ? 0.42f : z.StartsWith("Zona2") ? 0.26f : 0.14f;

            viento = Fuente(SintesisAudio.VientoAltura(), true, 0f);
            filtroViento = viento.gameObject.AddComponent<AudioLowPassFilter>();
            filtroViento.cutoffFrequency = glaciar ? 5200f : 2600f;
            viento.time = Random.Range(0f, 10f);

            agua = Fuente(SintesisAudio.Agua(), true, 1f);
            agua.rolloffMode = AudioRolloffMode.Linear; agua.minDistance = 6f; agua.maxDistance = 55f;

            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.name.ToLowerInvariant();
                if ((n.StartsWith("arroyo") || n.StartsWith("desague") || n.Contains("laguna")) && !n.Contains("lecho")) aguas.Add(r);
            }
            // ichu y arbustos que suenan con el viento (cerca del jugador, en 3D suave)
            if (!glaciar) { susurro = Fuente(SintesisAudio.Susurro(), true, 0.6f); susurro.minDistance = 4f; susurro.maxDistance = 30f; susurro.time = Random.Range(0f, 7f); }
            // rebaño de alpacas con cencerros a lo lejos: suena en un punto fijo que cambia cada tanto
            if (!glaciar) { cencerros = Fuente(SintesisAudio.Cencerros(), true, 1f); cencerros.rolloffMode = AudioRolloffMode.Linear; cencerros.minDistance = 15f; cencerros.maxDistance = 160f; }
            proximoTrino = Time.time + Random.Range(3f, 8f);
            proximoSilbido = Time.time + Random.Range(15f, 30f);
            proximoCrujido = Time.time + Random.Range(8f, 16f);
        }

        Guardianes.Ambiente.FaunaRebano RebanoCercano(out float dist)
        {
            Guardianes.Ambiente.FaunaRebano mejor = null; dist = float.MaxValue;
            foreach (var f in Guardianes.Ambiente.FaunaRebano.Todos)
            {
                if (f == null || f.tipo == Guardianes.Ambiente.FaunaRebano.Tipo.Huallata) continue;
                float d = (f.transform.position - jugador.position).magnitude;
                if (d < dist) { dist = d; mejor = f; }
            }
            return mejor;
        }

        AudioSource Fuente(AudioClip c, bool bucle, float espacial)
        {
            var go = new GameObject("Capa_" + c.name);
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.clip = c; a.loop = bucle; a.playOnAwake = false; a.spatialBlend = espacial; a.volume = 0f; a.dopplerLevel = 0f;
            if (bucle) a.Play();
            return a;
        }

        void Update()
        {
            if (jugador == null) { jugador = RecorridoHUD.Jugador; if (jugador == null) return; guardian = jugador.GetComponent<Guardianes.Jugador.GuardianJugador>(); }
            float dt = Time.unscaledDeltaTime;
            bool pausa = Time.timeScale <= 0.0001f;
            float vol = GestorAudio.VolAmbiente * (pausa ? 0.3f : 1f);

            // viento: ráfagas lentas y algo más fuerte cuanto más alto está el Guardián dentro de la zona
            float rafaga = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 0.07f, 3.1f) + 0.15f * Mathf.Sin(Time.time * 0.31f);
            float altura = Mathf.Clamp01((jugador.position.y - 4000f) / 1500f) * 0.25f;
            viento.volume = Mathf.MoveTowards(viento.volume, (nivelZona + altura) * rafaga * vol, dt * 0.3f);
            viento.pitch = 0.92f + 0.12f * rafaga;

            // agua: la fuente se pone en el punto de agua más cercano
            if (Time.time >= proximaAgua)
            {
                proximaAgua = Time.time + 0.4f;
                float dm = float.MaxValue; Vector3 pm = jugador.position + Vector3.up * 999f;
                foreach (var r in aguas)
                {
                    if (r == null) continue;
                    var q = r.bounds.ClosestPoint(jugador.position);
                    float d = (q - jugador.position).sqrMagnitude;
                    if (d < dm) { dm = d; pm = q; }
                }
                agua.transform.position = pm;
            }
            agua.volume = Mathf.MoveTowards(agua.volume, 0.55f * vol, dt * 0.5f);

            float vientoClima = Guardianes.Integracion.ClimaZona.Viento;
            if (susurro != null)
            {
                susurro.transform.position = jugador.position + new Vector3(Mathf.Sin(Time.time * 0.13f) * 6f, 0.3f, Mathf.Cos(Time.time * 0.11f) * 6f);
                susurro.volume = Mathf.MoveTowards(susurro.volume, (0.12f + 0.38f * vientoClima) * vol, dt * 0.4f);
                susurro.pitch = 0.9f + 0.2f * vientoClima;
            }
            if (cencerros != null)
            {
                if (Time.time >= proximoRebano)
                {
                    // los cencerros suenan donde está de verdad el rebaño más cercano
                    proximoRebano = Time.time + 4f;
                    var cerca = RebanoCercano(out float dr);
                    if (cerca != null) rebano = cerca.transform.position + Vector3.up;
                    else if (rebano == Vector3.zero)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        rebano = jugador.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(70f, 120f);
                    }
                }
                cencerros.transform.position = Vector3.MoveTowards(cencerros.transform.position == Vector3.zero ? rebano : cencerros.transform.position, rebano, Time.deltaTime * 1.2f);
                // no siempre suenan: el rebaño se mueve, se detiene, vuelve a sonar
                float sonando = Mathf.PerlinNoise(Time.time * 0.03f, 7.7f) > 0.5f ? 1f : 0f;
                cencerros.volume = Mathf.MoveTowards(cencerros.volume, 0.45f * sonando * vol, dt * 0.15f);
            }

            if (pausa) return;
            // aves de la puna y las laderas
            if (aves && Time.time >= proximoTrino)
            {
                proximoTrino = Time.time + Random.Range(5f, 14f);
                var p = jugador.position + Random.insideUnitSphere * 30f; p.y = jugador.position.y + Random.Range(1f, 8f);
                GestorAudio.SfxClipEn(SintesisAudio.Trino(Random.Range(0, 4)), p, 0.35f, 70f);
            }
            // alpacas y llamas zumban entre ellas cuando el Guardián se acerca al rebaño
            if (!glaciar && Time.time >= proximoZumbido)
            {
                proximoZumbido = Time.time + Random.Range(3.5f, 9f);
                var f = RebanoCercano(out float d);
                if (f != null && d < 30f) GestorAudio.SfxClipEn(SintesisAudio.ZumbidoAlpaca(Random.Range(0, 3)), f.transform.position + Vector3.up * 1.4f, 0.4f, 35f);
            }
            // gotas de deshielo cerca del hielo en el glaciar (más seguidas con sol)
            if (glaciar && Time.time >= proximoGoteo)
            {
                proximoGoteo = Time.time + Random.Range(0.6f, 2.5f);
                var p = jugador.position + new Vector3(Random.Range(-14f, 14f), Random.Range(-1f, 1.5f), Random.Range(-14f, 14f));
                GestorAudio.SfxClipEn(SintesisAudio.Goteo(Random.Range(0, 4)), p, 0.18f, 20f);
            }
            // el cóndor se oye al pasar cerca
            if (Time.time >= proximoCondor)
            {
                proximoCondor = Time.time + 0.5f;
                foreach (var c in FindObjectsByType<Guardianes.Ambiente.Condor>(FindObjectsSortMode.None))
                {
                    float d = (c.transform.position - jugador.position).magnitude;
                    if (d < 28f && Time.time > ultimoAleteo + 9f)
                    {
                        ultimoAleteo = Time.time;
                        GestorAudio.SfxClipEn(SintesisAudio.Aleteo(), c.transform.position, 0.55f, 60f);
                    }
                }
            }
            // silbido del viento entre las rocas
            if (Time.time >= proximoSilbido)
            {
                proximoSilbido = Time.time + Random.Range(18f, 40f);
                var p = jugador.position + Random.insideUnitSphere * 25f;
                GestorAudio.SfxClipEn(SintesisAudio.SilbidoViento(), p, (glaciar ? 0.5f : 0.3f), 90f);
            }
            // el hielo cruje bajo los pies al caminar por el glaciar
            if (glaciar && guardian != null && guardian.SeMueve && Time.time >= proximoCrujido)
            {
                proximoCrujido = Time.time + Random.Range(9f, 20f);
                GestorAudio.SfxClipEn(SintesisAudio.CrujidoHielo(Random.Range(0, 3)), jugador.position - Vector3.up * 0.5f, 0.35f, 30f);
            }
        }
    }
}
