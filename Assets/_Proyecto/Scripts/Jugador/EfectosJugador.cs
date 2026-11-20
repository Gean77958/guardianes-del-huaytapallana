using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guardianes.Audio;

namespace Guardianes.Jugador
{
    /// <summary>
    /// Lo que el jugador siente del Guardián además de verlo moverse: el borde de la pantalla se oscurece y late
    /// cuando se queda sin aliento (más en el glaciar), se oye el corazón y el aire al correr, y cada aterrizaje
    /// fuerte suena y sacude la cámara. Se arma solo en cada zona.
    /// </summary>
    public class EfectosJugador : MonoBehaviour
    {
        GuardianJugador g;
        Image vineta;
        AudioSource aire, corazon;
        float proximoLatido, altura;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
            AlCargar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AlCargar(Scene s, LoadSceneMode m)
        {
            if (FindFirstObjectByType<EfectosJugador>() != null || FindFirstObjectByType<GuardianJugador>() == null) return;
            new GameObject("EfectosJugador (runtime)").AddComponent<EfectosJugador>();
        }

        void Start()
        {
            g = FindFirstObjectByType<GuardianJugador>();
            string n = SceneManager.GetActiveScene().name;
            altura = n.StartsWith("Zona3") ? 1f : n.StartsWith("Zona2") ? 0.6f : 0.35f;

            var cv = new GameObject("UI_Vineta", typeof(Canvas), typeof(CanvasScaler));
            cv.transform.SetParent(transform, false);
            var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 5;
            var go = new GameObject("Vineta", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(cv.transform, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            vineta = go.GetComponent<Image>(); vineta.raycastTarget = false;
            vineta.sprite = Sprite.Create(TexturaVineta(), new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));
            vineta.color = new Color(0.12f, 0.02f, 0.04f, 0f);

            aire = Fuente(SintesisAudio.AireCorrer(), true);
            corazon = Fuente(SintesisAudio.Latido(), false);
            if (g != null) { g.OnAterrizaje += Aterrizar; g.OnSalto += Saltar; }
        }

        void OnDestroy() { if (g != null) { g.OnAterrizaje -= Aterrizar; g.OnSalto -= Saltar; } }

        AudioSource Fuente(AudioClip c, bool bucle)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.clip = c; a.loop = bucle; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f;
            if (bucle) a.Play();
            return a;
        }

        void Aterrizar(float k)
        {
            // AudioGuardian ya suena el aterrizaje; aquí solo el golpe grave de las caídas largas
            if (k > 0.55f) GestorAudio.SfxTono("aterrizaje", 0.35f * k, 0.7f);
        }

        void Saltar() { }

        void Update()
        {
            if (g == null) return;
            float dt = Time.deltaTime;
            float vol = GestorAudio.VolEfectos;
            // aire al correr
            float metaAire = g.Corriendo ? Mathf.Clamp01(g.Rapidez / g.velCorrer) * 0.22f : 0f;
            aire.volume = Mathf.MoveTowards(aire.volume, metaAire * vol, dt * 0.6f);
            aire.pitch = 0.9f + 0.25f * Mathf.Clamp01(g.Rapidez / g.velCorrer);
            // cansancio: viñeta que late y corazón
            float c = g.Cansancio * (0.6f + 0.4f * altura);
            float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(5f, 9f, c));
            float alfa = c * (0.42f + 0.18f * pulso) + (1f - g.aliento) * 0.12f * altura;
            vineta.color = new Color(0.12f, 0.02f, 0.04f, Mathf.MoveTowards(vineta.color.a, Mathf.Clamp01(alfa), dt * 1.5f));
            if (c > 0.25f && Time.time > proximoLatido)
            {
                proximoLatido = Time.time + Mathf.Lerp(0.95f, 0.55f, c);
                corazon.volume = c * 0.55f * vol; corazon.pitch = 1f + c * 0.1f; corazon.Play();
            }
        }

        static Texture2D TexturaVineta()
        {
            var t = new Texture2D(256, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[256 * 256];
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float dx = (x - 127.5f) / 127.5f, dy = (y - 127.5f) / 127.5f;
                    float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d));
                    px[y * 256 + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }
    }
}
