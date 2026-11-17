using UnityEngine;
using UnityEngine.Audio;
using Guardianes.Animacion;
using Guardianes.Jugador;

namespace Guardianes.Audio
{
    /// <summary>
    /// Sonidos del Guardián: pasos (más seguidos al correr, nunca en el aire), salto, aterrizaje y
    /// respiración agitada en bucle mientras <see cref="GuardianJugador.Agotado"/>.
    /// Solo lee GuardianJugador (SeMueve, Corriendo, Agotado) y su CharacterController (isGrounded, velocity);
    /// vive en "=== AUDIO (generado) ===/Audio_Guardian" y sigue al Guardián cada frame.
    /// Los clips vacíos se sustituyen por efectos provisionales generados por código: basta con asignar
    /// archivos con licencia adecuada (o volver a ejecutar el menú) para reemplazarlos.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class AudioGuardian : MonoBehaviour
    {
        public GuardianJugador guardian;
        public AudioMixerGroup salida;
        [Tooltip("Pasos, salto y aterrizaje (PlayOneShot).")]
        public AudioSource fuenteEfectos;
        [Tooltip("Respiración en bucle.")]
        public AudioSource fuenteRespiracion;

        [Header("Clips (vacío = efecto provisional generado por código)")]
        public AudioClip[] pasos;
        public AudioClip salto, aterrizaje, respiracion;

        [Header("Pasos (mismo ritmo que AnimacionGuardian si existe)")]
        public float ritmoCaminar = 9f;
        public float ritmoCorrer = 14f;
        [Range(0.5f, 1f)] public float ritmoAgotado = 0.78f;
        [Range(0f, 1f)] public float volumenCaminar = 0.35f, volumenCorrer = 0.5f;
        [Tooltip("Velocidad horizontal mínima (m/s) para que suenen pasos; evita pasos contra una pared.")]
        public float velocidadMinima = 0.4f;

        [Header("Salto y aterrizaje")]
        [Range(0f, 1f)] public float volumenSalto = 0.4f, volumenAterrizaje = 0.6f;
        [Tooltip("Segundos en el aire para que suene el aterrizaje (ignora pequeños baches).")]
        public float aireMinimo = 0.2f;

        [Header("Respiración")]
        [Range(0f, 1f)] public float volumenRespiracion = 0.4f;
        [Tooltip("Segundos para llegar al volumen al agotarse / para apagarse al recuperarse.")]
        public float fundidoEntrada = 0.8f, fundidoSalida = 2f;

        [Range(0f, 0.3f)] public float variacionTono = 0.08f;

        CharacterController cc;
        float temporizador, tiempoAire, vyMin, siguienteBusqueda;
        bool enSuelo = true;
        int ultimoPaso = -1;
        AudioClip[] generados = new AudioClip[0];

        void Awake()
        {
            PrepararFuentes();
            PrepararClips();
        }

        void Start()
        {
            Buscar();
            // mismo ritmo que la animación procedural, para que los pasos encajen con las piernas
            var anim = FindFirstObjectByType<AnimacionGuardian>();
            if (anim != null) { ritmoCaminar = anim.ritmoCaminar; ritmoCorrer = anim.ritmoCorrer; ritmoAgotado = anim.ritmoAgotado; }
            temporizador = Mathf.PI / ritmoCaminar * 0.6f;
        }

        void OnDisable()
        {
            if (fuenteRespiracion != null) { fuenteRespiracion.Stop(); fuenteRespiracion.volume = 0f; }
        }

        void OnDestroy()
        {
            foreach (var c in generados) if (c != null) Destroy(c);
        }

        void Buscar()
        {
            siguienteBusqueda = Time.unscaledTime + 1f;
            if (guardian == null) guardian = FindFirstObjectByType<GuardianJugador>();
            cc = guardian != null ? guardian.GetComponent<CharacterController>() : null;
        }

        void PrepararFuentes()
        {
            var lista = GetComponents<AudioSource>();
            if (fuenteEfectos == null) fuenteEfectos = lista.Length > 0 ? lista[0] : gameObject.AddComponent<AudioSource>();
            if (fuenteRespiracion == null || fuenteRespiracion == fuenteEfectos)
                fuenteRespiracion = lista.Length > 1 ? lista[1] : gameObject.AddComponent<AudioSource>();
            Configurar(fuenteEfectos, false);
            Configurar(fuenteRespiracion, true);
        }

        void Configurar(AudioSource a, bool bucle)
        {
            a.playOnAwake = false;
            a.loop = bucle;
            a.outputAudioMixerGroup = salida;   // null = salida directa (válida)
            a.spatialBlend = 0.5f;              // algo de posición, sin perder volumen a la distancia de la cámara
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 8f; a.maxDistance = 40f;
            a.dopplerLevel = 0f;
            if (bucle) a.volume = 0f;
        }

        void PrepararClips()
        {
            var nuevos = new System.Collections.Generic.List<AudioClip>();
            // clips del pack de audio (Resources/Audio/Efectos): pisada según la zona (pasto, grava, nieve)
            if (pasos == null || pasos.Length == 0 || System.Array.TrueForAll(pasos, p => p == null))
                pasos = GestorAudio.PasosDeEscena();
            if (salto == null) salto = GestorAudio.Clip("salto");
            if (aterrizaje == null) aterrizaje = GestorAudio.Clip("aterrizaje");
            if (respiracion == null) respiracion = GestorAudio.Clip("respiracion");
            // si el pack no está importado, efectos provisionales generados por código
            if (pasos == null || pasos.Length == 0 || System.Array.TrueForAll(pasos, p => p == null))
            {
                pasos = new AudioClip[4];
                for (int i = 0; i < pasos.Length; i++) nuevos.Add(pasos[i] = SonidosProvisionales.Paso(i));
            }
            if (salto == null) nuevos.Add(salto = SonidosProvisionales.Salto());
            if (aterrizaje == null) nuevos.Add(aterrizaje = SonidosProvisionales.Aterrizaje());
            if (respiracion == null) nuevos.Add(respiracion = SonidosProvisionales.Respiracion());
            generados = nuevos.ToArray();
            fuenteRespiracion.clip = respiracion;
        }

        void LateUpdate()
        {
            if (guardian == null || cc == null)
            {
                if (Time.unscaledTime >= siguienteBusqueda) Buscar();   // como mucho una vez por segundo
                if (guardian == null || cc == null) return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float vfx = GestorAudio.VolEfectos;   // volumen de efectos de Ajustes
            fuenteEfectos.volume = vfx;
            transform.position = guardian.transform.position + Vector3.up * 0.5f;

            bool suelo = cc.isGrounded;
            Vector3 v = cc.velocity;

            // ---------- salto y aterrizaje
            if (enSuelo && !suelo && v.y > 1.5f) Uno(salto, volumenSalto);
            if (!suelo)
            {
                tiempoAire += dt;
                vyMin = Mathf.Min(vyMin, v.y);
            }
            else
            {
                if (!enSuelo && tiempoAire >= aireMinimo)
                {
                    float fuerza = Mathf.InverseLerp(2f, 12f, -vyMin);
                    Uno(aterrizaje, volumenAterrizaje * Mathf.Lerp(0.6f, 1f, fuerza));
                    temporizador = 0f;   // el siguiente paso no se monta sobre el aterrizaje
                }
                tiempoAire = 0f; vyMin = 0f;
            }
            enSuelo = suelo;

            // ---------- pasos (solo con suelo; tolera el parpadeo de isGrounded en pendientes)
            bool sueloEstable = suelo || tiempoAire < 0.1f;
            float horizontal = new Vector2(v.x, v.z).magnitude;
            float ritmo = (guardian.Corriendo ? ritmoCorrer : ritmoCaminar) * (guardian.Agotado ? ritmoAgotado : 1f);
            float intervalo = Mathf.PI / Mathf.Max(ritmo, 0.1f);   // dos pasos por ciclo de piernas
            if (guardian.SeMueve && sueloEstable && horizontal > velocidadMinima)
            {
                temporizador += dt;
                if (temporizador >= intervalo)
                {
                    temporizador = Mathf.Min(temporizador - intervalo, intervalo * 0.5f);
                    Paso();
                }
            }
            else temporizador = intervalo * 0.6f;   // al arrancar, el primer paso llega pronto

            // ---------- respiración agitada (un bucle que se funde; nunca se reinicia cada frame)
            var r = fuenteRespiracion;
            bool cansado = guardian.Agotado;
            float seg = Mathf.Max(0.05f, cansado ? fundidoEntrada : fundidoSalida);
            r.volume = Mathf.MoveTowards(r.volume, cansado ? volumenRespiracion : 0f, volumenRespiracion / seg * dt);
            if (cansado && !r.isPlaying) r.Play();
            else if (!cansado && r.isPlaying && r.volume <= 0.001f) r.Stop();
        }

        void Paso()
        {
            if (pasos == null || pasos.Length == 0) return;
            int i = Random.Range(0, pasos.Length);
            if (pasos.Length > 1 && i == ultimoPaso) i = (i + 1) % pasos.Length;   // sin repetir el mismo dos veces
            ultimoPaso = i;
            float vol = guardian.Corriendo ? volumenCorrer : volumenCaminar;
            if (guardian.Agotado) vol *= 0.85f;
            Uno(pasos[i], vol);
        }

        void Uno(AudioClip clip, float volumen)
        {
            if (clip == null || fuenteEfectos == null) return;
            fuenteEfectos.pitch = 1f + Random.Range(-variacionTono, variacionTono);
            fuenteEfectos.PlayOneShot(clip, volumen);
        }
    }

    /// <summary>
    /// Efectos PROVISIONALES generados por código (sin archivos ni licencias): pisada sobre ichu y tierra
    /// seca, impulso de salto, golpe de aterrizaje y respiración agitada. Sustituibles por clips reales.
    /// </summary>
    public static class SonidosProvisionales
    {
        const int SR = 44100;

        public static AudioClip Paso(int variante)
        {
            var r = new System.Random(101 + variante);
            int n = (int)(SR * 0.17f);
            var d = new float[n];
            float lp = 0f, bp = 0f, grano = 0f, f0 = 72f + variante * 9f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float x = (float)(r.NextDouble() * 2 - 1);
                lp += 0.30f * (x - lp); bp += 0.45f * ((x - lp) - bp);              // ruido en banda media: crujido
                if (r.NextDouble() < 0.02 * Mathf.Exp(-t * 22f)) grano += (float)(r.NextDouble() * 2 - 1);
                grano *= 0.86f;                                                      // ramitas de ichu seco
                float ataque = 1f - Mathf.Exp(-t * 800f);
                float golpe = Mathf.Sin(2f * Mathf.PI * f0 * t) * Mathf.Exp(-t * 48f); // pie sobre tierra
                d[i] = ataque * (bp * Mathf.Exp(-t * 32f) * 1.1f + grano * 0.45f * Mathf.Exp(-t * 18f) + golpe * 0.6f);
            }
            return Crear("Provisional_Paso_" + variante, d, 0.8f);
        }

        public static AudioClip Salto()
        {
            var r = new System.Random(7);
            int n = (int)(SR * 0.30f);
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, u = t / 0.30f;
                float x = (float)(r.NextDouble() * 2 - 1);
                float a = Mathf.Lerp(0.04f, 0.22f, u);                               // ropa que se mueve: soplido que sube
                lp += a * (x - lp);
                lp2 += 0.4f * ((x - lp2));
                float soplo = lp * Mathf.Pow(Mathf.Sin(Mathf.PI * u), 2f) * 1.6f;
                float impulso = (x - lp2 * 0.5f) * Mathf.Exp(-t * 55f) * 0.5f;      // pie que empuja la tierra
                d[i] = soplo + impulso;
            }
            return Crear("Provisional_Salto", d, 0.7f);
        }

        public static AudioClip Aterrizaje()
        {
            var r = new System.Random(13);
            int n = (int)(SR * 0.38f);
            var d = new float[n];
            float lp = 0f, bp = 0f, grano = 0f, fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float x = (float)(r.NextDouble() * 2 - 1);
                lp += 0.22f * (x - lp); bp += 0.4f * ((x - lp) - bp);
                if (r.NextDouble() < 0.035 * Mathf.Exp(-t * 12f)) grano += (float)(r.NextDouble() * 2 - 1);
                grano *= 0.88f;
                fase += 2f * Mathf.PI * (48f + 30f * Mathf.Exp(-t * 25f)) / SR;      // golpe grave que cae de tono
                float golpe = Mathf.Sin(fase) * Mathf.Exp(-t * 16f);
                float ataque = 1f - Mathf.Exp(-t * 900f);
                d[i] = ataque * (golpe * 0.9f + bp * Mathf.Exp(-t * 14f) * 1.2f + grano * 0.5f * Mathf.Exp(-t * 10f));
            }
            return Crear("Provisional_Aterrizaje", d, 0.9f);
        }

        // Bucle de 4 respiraciones rápidas (≈ 0,9 s cada una); empieza y acaba en silencio para unirse sin chasquidos.
        public static AudioClip Respiracion()
        {
            var r = new System.Random(29);
            const float ciclo = 0.9f, inhala = 0.36f, pausa = 0.05f, exhala = 0.42f;
            int n = (int)(SR * ciclo * 4);
            var d = new float[n];
            float lp = 0f, bp = 0f;
            float[] fuerza = { 1f, 0.85f, 0.95f, 0.8f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                int c = Mathf.Min(3, (int)(t / ciclo));
                float u = t - c * ciclo, env = 0f, brillo = 0.12f;
                if (u < inhala) { env = Mathf.Pow(Mathf.Sin(Mathf.PI * u / inhala), 1.5f) * 0.55f; brillo = 0.20f; }
                else if (u > inhala + pausa && u < inhala + pausa + exhala)
                {
                    float w = (u - inhala - pausa) / exhala;
                    env = Mathf.Pow(Mathf.Sin(Mathf.PI * w), 1.3f) * 0.8f; brillo = 0.12f;  // exhalación más grave
                }
                float x = (float)(r.NextDouble() * 2 - 1);
                lp += brillo * (x - lp); bp += 0.5f * ((x - lp * 0.6f) - bp);
                d[i] = bp * env * fuerza[c];
            }
            return Crear("Provisional_Respiracion", d, 0.6f);
        }

        static AudioClip Crear(string nombre, float[] d, float pico)
        {
            float max = 0.0001f;
            foreach (var s in d) max = Mathf.Max(max, Mathf.Abs(s));
            float k = pico / max;
            int fin = Mathf.Min(d.Length, SR / 200);   // 5 ms de salida sin chasquido
            for (int i = 0; i < d.Length; i++)
            {
                d[i] *= k;
                int resto = d.Length - 1 - i;
                if (resto < fin) d[i] *= resto / (float)fin;
            }
            var clip = AudioClip.Create(nombre, d.Length, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
