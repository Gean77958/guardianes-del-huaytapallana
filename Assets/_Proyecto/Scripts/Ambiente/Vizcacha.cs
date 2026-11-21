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

        enum Estado { Sentada, Alerta, Huye, Escondida, Vuelve, Salta }
        Estado estado;
        Vector3 hogar, huida, inicioHuida, saltoDesde, saltoHasta;
        Quaternion giroHogar;
        float t0, fase;
        static Transform jugador;

        // colonia: el silbido de una pone alertas a las vecinas; si el Guardián corre cerca, huyen antes
        public static readonly System.Collections.Generic.List<Vizcacha> Todas = new System.Collections.Generic.List<Vizcacha>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarLista() => Todas.Clear();
        void OnEnable() { if (!Todas.Contains(this)) Todas.Add(this); }
        void OnDisable() { Todas.Remove(this); }
        float alarmaHasta, acicalar;
        Guardianes.Jugador.GuardianJugador guardian;

        /// <summary>Una vecina silbó: se pone alerta unos segundos aunque el Guardián esté más lejos.</summary>
        public void OirAlarma() { if (estado == Estado.Sentada || estado == Estado.Alerta) { alarmaHasta = Time.time + Random.Range(5f, 8f); silbo = true; } }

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
            if (guardian == null) guardian = jugador.GetComponent<Guardianes.Jugador.GuardianJugador>();
            bool corre = guardian != null && guardian.Corriendo;
            var aJ = transform.position - jugador.position; aJ.y = 0f;
            float d = aJ.magnitude;
            float desdeHogar = Vector3.Distance(new Vector3(jugador.position.x, 0, jugador.position.z), new Vector3(hogar.x, 0, hogar.z));

            switch (estado)
            {
                case Estado.Sentada:
                case Estado.Alerta:
                    estado = d < distAlerta || Time.time < alarmaHasta ? Estado.Alerta : Estado.Sentada;
                    if (estado == Estado.Alerta)
                    {
                        var mirar = -aJ; if (mirar.sqrMagnitude > 0.01f)
                            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mirar), 4f * dt);
                    }
                    else transform.rotation = Quaternion.Slerp(transform.rotation, giroHogar, 1.5f * dt);
                    if (estado == Estado.Alerta && !silbo) { silbo = true; Silbar(); }
                    if (estado == Estado.Sentada && d > distAlerta + 5f) silbo = false;
                    // conductas al azar cuando está tranquila: salta a otra piedra o se mete un rato en la madriguera
                    if (estado == Estado.Sentada && acicalar <= 0f && d > distAlerta + 4f)
                    {
                        if (Random.value < dt * 0.03f)
                        {
                            bool volver = (transform.position - hogar).sqrMagnitude > 0.5f;
                            var dirS = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                            saltoDesde = transform.position;
                            saltoHasta = volver ? hogar : hogar + dirS * Random.Range(1.5f, 3f);
                            var tt = Terrain.activeTerrain;
                            if (!volver && tt != null) saltoHasta.y = Mathf.Max(hogar.y, tt.SampleHeight(saltoHasta) + tt.transform.position.y);
                            var m = saltoHasta - saltoDesde; m.y = 0f;
                            if (m.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(m);
                            estado = Estado.Salta; t0 = Time.time;
                            break;
                        }
                        if (Random.value < dt * 0.006f && (transform.position - hogar).sqrMagnitude < 0.5f)
                        {
                            estado = Estado.Escondida; t0 = Time.time + Random.Range(3f, 10f); SetVisible(false);
                            break;
                        }
                    }
                    if (d < distHuida || (corre && d < distAlerta * 0.8f))
                    {
                        estado = Estado.Huye; t0 = Time.time; inicioHuida = transform.position;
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
                    var p = Vector3.Lerp(inicioHuida, huida, k);
                    p.y += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.45f;
                    if (k >= 1f) p.y -= Mathf.Clamp01((Time.time - t0 - 0.9f) / 0.3f) * 0.6f;   // se mete entre las piedras
                    transform.position = p;
                    if (Time.time - t0 > 1.2f) { estado = Estado.Escondida; t0 = Time.time; SetVisible(false); }
                    break;
                }

                case Estado.Salta:   // dos saltitos hasta otra piedra
                {
                    float k = Mathf.Clamp01((Time.time - t0) / 0.6f);
                    var p = Vector3.Lerp(saltoDesde, saltoHasta, k);
                    p.y += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * 0.3f;
                    transform.position = p;
                    if (k >= 1f) { estado = Estado.Sentada; giroHogar = transform.rotation; }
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
            // acicalarse de vez en cuando cuando está tranquila
            if (!alerta && estado == Estado.Sentada && acicalar <= 0f && Random.value < dt * 0.06f) acicalar = 1.6f;
            if (acicalar > 0f) acicalar -= dt;
            float aci = acicalar > 0f && !alerta ? Mathf.Sin(Mathf.Clamp01(acicalar / 1.6f) * Mathf.PI) : 0f;
            if (cabeza != null)
            {
                float giro = alerta ? 0f : Mathf.Sin(fase * 0.6f) * 35f * Mathf.Clamp01(Mathf.Sin(fase * 0.23f) * 2f);
                cabeza.localRotation = Quaternion.Euler(28f * aci + Mathf.Sin(fase * 14f) * 6f * aci, giro * (1f - aci), 18f * aci);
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
            foreach (var v in Todas)
                if (v != this && (v.transform.position - transform.position).sqrMagnitude < 28f * 28f) v.OirAlarma();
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
