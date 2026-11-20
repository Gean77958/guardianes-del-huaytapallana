using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.Audio
{
    /// <summary>
    /// Sonido global del juego: música por zona (con fundido cruzado), ambiente en bucle y efectos.
    /// Se crea solo al iniciar el juego (no hay que ponerlo en ninguna escena) y vive entre escenas.
    /// Los clips están en Assets/_Proyecto/Audio/Resources/Audio/{Musica, Ambiente, Efectos}.
    /// Escucha el juego sin modificarlo: residuos (eventos de RecolectorResiduos), hitos descubiertos
    /// (RecorridoHUD.Vistos), paso de zona (ContinuidadPartida.ZonasCompletas), pausa (Time.timeScale)
    /// y pantalla final (UI_Final). Los volúmenes se guardan en PlayerPrefs (ver PanelAjustes).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GestorAudio : MonoBehaviour
    {
        public static GestorAudio Instancia { get; private set; }

        // ---------------------------------------------------------------- volúmenes (0..1, guardados)
        const string K_GENERAL = "vol_general", K_MUSICA = "vol_musica", K_AMBIENTE = "vol_ambiente", K_EFECTOS = "vol_efectos";
        public static float VolGeneral { get => PlayerPrefs.GetFloat(K_GENERAL, 0.9f); set { PlayerPrefs.SetFloat(K_GENERAL, Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); } }
        public static float VolMusica { get => PlayerPrefs.GetFloat(K_MUSICA, 0.55f); set => PlayerPrefs.SetFloat(K_MUSICA, Mathf.Clamp01(value)); }
        public static float VolAmbiente { get => PlayerPrefs.GetFloat(K_AMBIENTE, 0.7f); set => PlayerPrefs.SetFloat(K_AMBIENTE, Mathf.Clamp01(value)); }
        public static float VolEfectos { get => PlayerPrefs.GetFloat(K_EFECTOS, 0.85f); set => PlayerPrefs.SetFloat(K_EFECTOS, Mathf.Clamp01(value)); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Crear()
        {
            if (Instancia != null) return;
            var go = new GameObject("=== GestorAudio ===");
            DontDestroyOnLoad(go);
            go.AddComponent<GestorAudio>();
        }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] musica = new AudioSource[2];
        AudioSource[] ambiente = new AudioSource[2];
        AudioSource ui, voz;
        readonly List<AudioSource> pool3D = new List<AudioSource>();
        AudioLowPassFilter[] filtros = new AudioLowPassFilter[2];
        int musicaActiva, ambienteActivo;
        float[] metaMusica = new float[2], metaAmbiente = new float[2], nivelMusica = new float[2];
        float duck = 1f;

        /// <summary>Baja la música un momento (eventos, desprendimientos, truenos). nivel 0–1 = volumen al que baja.</summary>
        public static void Atenuar(float nivel, float segundos)
        {
            if (Instancia == null) return;
            Instancia.atenuarNivel = Mathf.Min(Instancia.atenuarHasta > Time.unscaledTime ? Instancia.atenuarNivel : 1f, nivel);
            Instancia.atenuarHasta = Mathf.Max(Instancia.atenuarHasta, Time.unscaledTime + segundos);
        }
        float atenuarNivel = 1f, atenuarHasta;
        bool tocandoFinal;

        // observadores
        RecolectorResiduos recolector; int cargaPrevia;
        int vistosPrevios = -1, zonasPrevias;
        bool pausaPrevia, finalMostrado;
        float proximoCondor, proximoEscaneo;

        void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            foreach (var c in Resources.LoadAll<AudioClip>("Audio")) clips[c.name] = c;
            for (int i = 0; i < 2; i++)
            {
                musica[i] = Fuente("Musica_" + i, true);
                filtros[i] = musica[i].gameObject.AddComponent<AudioLowPassFilter>();
                filtros[i].cutoffFrequency = 22000f;
                ambiente[i] = Fuente("Ambiente_" + i, true);
            }
            ui = Fuente("Efectos_UI", false);
            ui.ignoreListenerPause = true;
            voz = Fuente("Voz_Guias", false);
            AudioListener.volume = VolGeneral;
            SceneManager.sceneLoaded += AlCargarEscena;
            zonasPrevias = ContinuidadPartida.ZonasCompletas;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            if (Instancia == this) Instancia = null;
        }

        AudioSource Fuente(string nombre, bool bucle)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false; a.loop = bucle; a.spatialBlend = 0f; a.volume = 0f; a.priority = bucle ? 10 : 64;
            return a;
        }

        public static AudioClip Clip(string nombre)
        {
            if (Instancia == null || string.IsNullOrEmpty(nombre)) return null;
            Instancia.clips.TryGetValue(nombre, out var c);
            return c;
        }

        // ---------------------------------------------------------------- escenas
        void AlCargarEscena(Scene escena, LoadSceneMode modo)
        {
            if (modo == LoadSceneMode.Additive) return;
            tocandoFinal = false; finalMostrado = false; vistosPrevios = -1; recolector = null;
            proximoCondor = Time.time + Random.Range(15f, 30f);
            string n = escena.name;
            string m, a;
            if (n.StartsWith("Menu")) { m = "musica_menu"; a = null; }
            else if (n.StartsWith("Zona2")) { m = "musica_zona2_laderas"; a = "amb_laderas"; }
            else if (n.StartsWith("Zona3")) { m = "musica_zona3_glaciar"; a = "amb_glaciar"; }
            else { m = "musica_zona1_puna"; a = "amb_puna"; }
            TocarMusica(m);
            TocarAmbiente(a);
            AgregarSonidoABotones();
        }

        /// <summary>Superficie de los pasos según la zona: pasto, grava o nieve.</summary>
        public static string SuperficieDeEscena()
        {
            string n = SceneManager.GetActiveScene().name;
            if (n.StartsWith("Zona2")) return "grava";
            if (n.StartsWith("Zona3")) return "nieve";
            return "pasto";
        }

        /// <summary>Los 4 clips de pasos de la zona actual (o null si no están importados).</summary>
        public static AudioClip[] PasosDeEscena()
        {
            string s = SuperficieDeEscena();
            var lista = new List<AudioClip>();
            for (int i = 1; i <= 4; i++) { var c = Clip("paso_" + s + "_" + i); if (c != null) lista.Add(c); }
            return lista.Count > 0 ? lista.ToArray() : null;
        }

        public void TocarMusica(string nombre, bool bucle = true)
        {
            var c = Clip(nombre);
            var actual = musica[musicaActiva];
            if (c != null && actual.clip == c && actual.isPlaying && actual.loop == bucle) return;
            metaMusica[musicaActiva] = 0f;
            if (c == null) return;
            musicaActiva = 1 - musicaActiva;
            var s = musica[musicaActiva];
            s.clip = c; s.loop = bucle; s.volume = 0f; s.time = 0f; s.Play(); nivelMusica[musicaActiva] = 0f;
            metaMusica[musicaActiva] = 1f;
        }

        public void TocarAmbiente(string nombre)
        {
            var c = Clip(nombre);
            var actual = ambiente[ambienteActivo];
            if (c != null && actual.clip == c && actual.isPlaying) return;
            metaAmbiente[ambienteActivo] = 0f;
            if (c == null) return;
            ambienteActivo = 1 - ambienteActivo;
            var s = ambiente[ambienteActivo];
            s.clip = c; s.volume = 0f; s.time = Random.Range(0f, c.length * 0.9f); s.Play();
            metaAmbiente[ambienteActivo] = 1f;
        }

        /// <summary>Música de la pantalla final (no en bucle).</summary>
        public static void TocarFinal(bool bueno)
        {
            if (Instancia == null) return;
            Instancia.tocandoFinal = true;
            Instancia.TocarMusica(bueno ? "musica_final_bueno" : "musica_final_triste", false);
            Instancia.TocarAmbiente(null);
        }

        // ---------------------------------------------------------------- efectos
        /// <summary>Efecto 2D (interfaz, avisos, residuos).</summary>
        public static void Sfx(string nombre, float volumen = 1f, float variacionTono = 0.04f)
        {
            if (Instancia == null) return;
            var c = Clip(nombre); if (c == null) return;
            var s = Instancia.ui;
            s.pitch = 1f + Random.Range(-variacionTono, variacionTono);
            s.PlayOneShot(c, volumen * VolEfectos);
        }

        /// <summary>Efecto 2D con un tono fijo (voz de los guías).</summary>
        public static void SfxTono(string nombre, float volumen, float tono)
        {
            if (Instancia == null) return;
            var c = Clip(nombre); if (c == null) return;
            var s = Instancia.voz;
            s.pitch = tono;
            s.PlayOneShot(c, volumen * VolEfectos);
        }

        /// <summary>Efecto con posición en el mundo (hielo, cóndor...).</summary>
        public static void SfxEn(string nombre, Vector3 posicion, float volumen = 1f, float distanciaMax = 250f)
        {
            if (Instancia == null) return;
            SfxClipEn(Clip(nombre), posicion, volumen, distanciaMax);
        }

        /// <summary>Efecto 2D a partir de un clip (sonidos generados por código).</summary>
        public static void SfxClip(AudioClip c, float volumen = 1f, float tono = 1f)
        {
            if (Instancia == null || c == null) return;
            var s = Instancia.ui;
            s.pitch = tono;
            s.PlayOneShot(c, volumen * VolEfectos);
        }

        /// <summary>Efecto en el mundo a partir de un clip (sonidos generados por código).</summary>
        public static void SfxClipEn(AudioClip c, Vector3 posicion, float volumen = 1f, float distanciaMax = 250f)
        {
            if (Instancia == null || c == null) return;
            AudioSource libre = null;
            foreach (var p in Instancia.pool3D) if (!p.isPlaying) { libre = p; break; }
            if (libre == null)
            {
                if (Instancia.pool3D.Count >= 12) libre = Instancia.pool3D[0];
                else
                {
                    libre = Instancia.Fuente("Efecto3D_" + Instancia.pool3D.Count, false);
                    libre.spatialBlend = 1f; libre.rolloffMode = AudioRolloffMode.Linear; libre.dopplerLevel = 0f;
                    Instancia.pool3D.Add(libre);
                }
            }
            libre.transform.position = posicion;
            libre.minDistance = 15f; libre.maxDistance = distanciaMax;
            libre.clip = c; libre.volume = volumen * VolEfectos; libre.pitch = 1f + Random.Range(-0.05f, 0.05f);
            libre.Play();
        }

        // ---------------------------------------------------------------- bucle
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool pausa = Time.timeScale <= 0.0001f;
            // la música baja en la pausa, mientras habla un guía o hay una ventana de misión, y en los eventos
            bool dialogo = Guardianes.UI.GestorHUD.Instancia != null && Guardianes.UI.GestorHUD.Instancia.ModoDialogo;
            float metaDuck = pausa ? 0.45f : dialogo ? 0.55f : 1f;
            if (Time.unscaledTime < atenuarHasta) metaDuck = Mathf.Min(metaDuck, atenuarNivel);
            duck = Mathf.MoveTowards(duck, metaDuck, dt * 0.8f);
            for (int i = 0; i < 2; i++)
            {
                // fundido cruzado de potencia constante: la que entra sube como seno, la que sale baja como coseno
                nivelMusica[i] = Mathf.MoveTowards(nivelMusica[i], metaMusica[i], dt / 3.2f);
                musica[i].volume = Mathf.Sin(nivelMusica[i] * Mathf.PI * 0.5f) * VolMusica * duck;
                if (metaMusica[i] <= 0f && nivelMusica[i] <= 0.001f && musica[i].isPlaying) musica[i].Stop();
                filtros[i].cutoffFrequency = Mathf.MoveTowards(filtros[i].cutoffFrequency, pausa ? 900f : 22000f, dt * 40000f);
                float va = metaAmbiente[i] * VolAmbiente * (pausa ? 0.3f : 1f);
                ambiente[i].volume = Mathf.MoveTowards(ambiente[i].volume, va, dt / 2.5f);
                if (metaAmbiente[i] <= 0f && ambiente[i].volume <= 0.001f && ambiente[i].isPlaying) ambiente[i].Stop();
            }
            if (pausa != pausaPrevia) { pausaPrevia = pausa; Sfx("pausa", 0.7f, 0f); }
            Observar();
        }

        void Observar()
        {
            // residuos
            var r = RecolectorResiduos.Instancia;
            if (r != recolector)
            {
                if (recolector != null) { recolector.OnCargaCambio -= CargaCambio; recolector.OnDeposito -= Deposito; }
                recolector = r;
                if (r != null) { r.OnCargaCambio += CargaCambio; r.OnDeposito += Deposito; cargaPrevia = r.Carga.Count; }
            }
            // hitos
            var hud = RecorridoHUD.Instancia;
            if (hud != null)
            {
                if (vistosPrevios < 0) vistosPrevios = hud.Vistos;
                else if (hud.Vistos > vistosPrevios) { vistosPrevios = hud.Vistos; Sfx("hito_descubierto", 0.9f, 0f); }
            }
            // paso a la siguiente zona
            if (ContinuidadPartida.ZonasCompletas > zonasPrevias)
            {
                zonasPrevias = ContinuidadPartida.ZonasCompletas;
                Sfx("portal_zona", 1f, 0f);
                metaMusica[musicaActiva] = 0f;   // la música se funde con la pantalla negra
            }
            else if (ContinuidadPartida.ZonasCompletas < zonasPrevias) zonasPrevias = ContinuidadPartida.ZonasCompletas;

            if (Time.unscaledTime < proximoEscaneo) return;
            proximoEscaneo = Time.unscaledTime + 0.5f;
            AgregarSonidoABotones();
            // pantalla final
            if (!finalMostrado && GameObject.Find("UI_Final") != null)
            {
                finalMostrado = true;
                float indice = IndiceSalud.Instancia != null ? IndiceSalud.Instancia.Valor : 100f;
                TocarFinal(indice >= 40f);
            }
            // cóndor lejano, de vez en cuando
            if (!tocandoFinal && Time.time > proximoCondor)
            {
                proximoCondor = Time.time + Random.Range(35f, 70f);
                var condor = FindFirstObjectByType<Guardianes.Ambiente.Condor>();
                if (condor != null) SfxEn("condor", condor.transform.position, 0.8f, 600f);
            }
        }

        void CargaCambio()
        {
            if (recolector == null) return;
            int n = recolector.Carga.Count;
            if (n > cargaPrevia) Sfx("recoger", 0.8f);
            else if (n == cargaPrevia) Sfx("seleccionar", 0.6f);
            cargaPrevia = n;
        }

        void Deposito(string titulo, string texto, bool correcto)
        {
            Sfx(correcto ? "depositar_bien" : "depositar_mal", 0.9f, 0f);
            if (recolector != null) cargaPrevia = recolector.Carga.Count;
        }

        static void AgregarSonidoABotones()
        {
            foreach (var b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b.GetComponent<SonidoBoton>() == null) b.gameObject.AddComponent<SonidoBoton>();
        }
    }
}
