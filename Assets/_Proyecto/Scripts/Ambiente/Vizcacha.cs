using UnityEngine;
using Guardianes.Recorrido;

namespace Guardianes.Ambiente
{
    /// <summary>
    /// Vizcacha (Lagidium peruanum): roedor de los canchales andinos. Toma sol sentada sobre una roca,
    /// mueve orejas y cola; si el Guardián se acerca se para alerta, y si llega muy cerca salta a esconderse
    /// entre las piedras y reaparece en su roca cuando el Guardián se aleja. Modelo hecho con primitivas.
    /// </summary>
    public class Vizcacha : MonoBehaviour
    {
        public float distAlerta = 15f, distHuida = 7f;
        public Transform cuerpo, cabeza, orejaI, orejaD, cola;

        enum Estado { Sentada, Alerta, Huye, Escondida, Vuelve }
        Estado estado;
        Vector3 hogar, huida;
        Quaternion giroHogar;
        float t0, fase;
        static Transform jugador;

        void Start()
        {
            hogar = transform.position; giroHogar = transform.rotation;
            fase = Random.value * 10f;
        }

        float proximaBusqueda;

        void Update()
        {
            if (jugador == null)
            {
                var j = RecorridoHUD.Jugador != null ? RecorridoHUD.Jugador.gameObject : null;
                if (j == null && Time.time >= proximaBusqueda) { proximaBusqueda = Time.time + 1f; j = GameObject.FindGameObjectWithTag("Player"); }
                if (j != null) jugador = j.transform; else return;
            }
            float dt = Time.deltaTime;
            var aJ = transform.position - jugador.position; aJ.y = 0f;
            float d = aJ.magnitude;
            float desdeHogar = Vector3.Distance(new Vector3(jugador.position.x, 0, jugador.position.z), new Vector3(hogar.x, 0, hogar.z));

            switch (estado)
            {
                case Estado.Sentada:
                case Estado.Alerta:
                    estado = d < distAlerta ? Estado.Alerta : Estado.Sentada;
                    if (estado == Estado.Alerta)
                    {
                        var mirar = -aJ; if (mirar.sqrMagnitude > 0.01f)
                            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mirar), 4f * dt);
                    }
                    else transform.rotation = Quaternion.Slerp(transform.rotation, giroHogar, 1.5f * dt);
                    if (estado == Estado.Alerta && !silbo) { silbo = true; Silbar(); }
                    if (estado == Estado.Sentada && d > distAlerta + 5f) silbo = false;
                    if (d < distHuida)
                    {
                        estado = Estado.Huye; t0 = Time.time;
                        var dir = aJ.sqrMagnitude > 0.01f ? aJ.normalized : transform.forward;
                        dir = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * dir;
                        huida = hogar + dir * Random.Range(6f, 9f);
                        var t = Terrain.activeTerrain;
                        if (t != null) huida.y = t.SampleHeight(huida) + t.transform.position.y;
                        transform.rotation = Quaternion.LookRotation(dir);
                    }
                    break;

                case Estado.Huye:   // tres saltos hasta su escondite
                {
                    float k = Mathf.Clamp01((Time.time - t0) / 0.9f);
                    var p = Vector3.Lerp(hogar, huida, k);
                    p.y += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.45f;
                    if (k >= 1f) p.y -= Mathf.Clamp01((Time.time - t0 - 0.9f) / 0.3f) * 0.6f;   // se mete entre las piedras
                    transform.position = p;
                    if (Time.time - t0 > 1.2f) { estado = Estado.Escondida; t0 = Time.time; SetVisible(false); }
                    break;
                }

                case Estado.Escondida:
                    if (Time.time - t0 > 6f && desdeHogar > distAlerta + 3f)
                    {
                        estado = Estado.Vuelve; t0 = Time.time;
                        transform.SetPositionAndRotation(hogar - Vector3.up * 0.5f, giroHogar);
                        SetVisible(true);
                    }
                    break;

                case Estado.Vuelve:   // asoma de nuevo sobre su roca
                {
                    float k = Mathf.Clamp01((Time.time - t0) / 1.2f);
                    transform.position = hogar - Vector3.up * 0.5f * (1f - k);
                    if (k >= 1f) estado = Estado.Sentada;
                    break;
                }
            }

            // animación
            fase += dt;
            bool alerta = estado == Estado.Alerta;
            if (cuerpo != null)
            {
                float erguir = alerta ? 1f : 0f;
                cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(-35f * erguir, 0, 0), 6f * dt);
                cuerpo.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(fase * 3f));   // respira
            }
            if (cabeza != null)
            {
                float giro = alerta ? 0f : Mathf.Sin(fase * 0.6f) * 35f * Mathf.Clamp01(Mathf.Sin(fase * 0.23f) * 2f);
                cabeza.localRotation = Quaternion.Euler(0, giro, 0);
            }
            float oreja = alerta ? 0f : Mathf.Max(0f, Mathf.Sin(fase * 1.7f) - 0.85f) * 120f;
            if (orejaI != null) orejaI.localRotation = Quaternion.Euler(-oreja, 0, -12f);
            if (orejaD != null) orejaD.localRotation = Quaternion.Euler(-oreja * 0.6f, 0, 12f);
            if (cola != null) cola.localRotation = Quaternion.Euler(-20f + Mathf.Sin(fase * (alerta ? 9f : 1.3f)) * (alerta ? 14f : 6f), 0, 0);
        }

        // ------------------------------------------------------------------ silbido de alarma (sintetizado)
        bool silbo;
        AudioSource fuente;
        static AudioClip clipSilbido;

        void Silbar()
        {
            if (clipSilbido == null) clipSilbido = CrearSilbido();
            if (fuente == null)
            {
                fuente = gameObject.AddComponent<AudioSource>();
                fuente.spatialBlend = 1f; fuente.rolloffMode = AudioRolloffMode.Linear;
                fuente.minDistance = 4f; fuente.maxDistance = 45f; fuente.playOnAwake = false;
            }
            fuente.pitch = Random.Range(0.92f, 1.08f);
            fuente.PlayOneShot(clipSilbido, 0.55f * Guardianes.Audio.GestorAudio.VolEfectos);
        }

        // Dos silbidos cortos y agudos que suben de tono, como el aviso de las vizcachas a su colonia.
        static AudioClip CrearSilbido()
        {
            const int hz = 44100; float dur = 0.62f;
            int n = (int)(hz * dur);
            var d = new float[n];
            float fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)hz;
                float local = t < 0.24f ? t : t - 0.34f;              // segundo silbido a los 0,34 s
                if (local < 0f || local > 0.24f) { d[i] = 0f; continue; }
                float k = local / 0.24f;
                float f = Mathf.Lerp(2300f, 3300f, Mathf.Sqrt(k)) + Mathf.Sin(t * 60f) * 40f;
                fase += 2f * Mathf.PI * f / hz;
                float env = Mathf.Sin(Mathf.PI * k); env *= env;
                d[i] = (Mathf.Sin(fase) * 0.85f + Mathf.Sin(fase * 2f) * 0.1f) * env * 0.6f;
            }
            var c = AudioClip.Create("Silbido_Vizcacha", n, 1, hz, false);
            c.SetData(d, 0);
            return c;
        }

        void SetVisible(bool v)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = v;
        }
    }
}
