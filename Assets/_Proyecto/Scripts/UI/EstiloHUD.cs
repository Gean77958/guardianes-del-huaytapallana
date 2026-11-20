using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Guardianes.UI
{
    /// <summary>
    /// Estilo común de toda la interfaz: los paneles y botones que los sistemas crean por código como rectángulos
    /// planos pasan a tener esquinas redondeadas y una sombra suave, así todo se ve de una misma familia.
    /// No cambia tamaños, colores ni lógica: solo el contorno. Revisa la interfaz nueva cada medio segundo.
    /// Respeta barras de progreso, imágenes con su propio dibujo, franjas finas y fondos de pantalla completa.
    /// </summary>
    public class EstiloHUD : MonoBehaviour
    {
        static Sprite redondo;
        readonly HashSet<int> vistos = new HashSet<int>();
        float proximo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Crear()
        {
            if (FindFirstObjectByType<EstiloHUD>() != null) return;
            var go = new GameObject("=== EstiloHUD ===");
            DontDestroyOnLoad(go);
            go.AddComponent<EstiloHUD>();
        }

        void Awake() { SceneManager.sceneLoaded += (s, m) => vistos.Clear(); }

        public static Sprite Redondo
        {
            get
            {
                if (redondo != null) return redondo;
                const int N = 64, R = 18;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float cx = Mathf.Clamp(x + 0.5f, R, N - R), cy = Mathf.Clamp(y + 0.5f, R, N - R);
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        float a = Mathf.Clamp01(R - d + 0.5f);
                        px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                t.SetPixels32(px); t.Apply();
                redondo = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R + 2, R + 2, R + 2, R + 2));
                redondo.name = "Panel_Redondeado";
                return redondo;
            }
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 0.5f;
            foreach (var img in FindObjectsByType<Image>(FindObjectsSortMode.None))
            {
                int id = img.GetInstanceID();
                if (vistos.Contains(id)) continue;
                vistos.Add(id);
                if (img.sprite != null || img.type != Image.Type.Simple) continue;
                var r = img.rectTransform; var tam = r.rect.size;
                if (tam.x < 60f || tam.y < 30f) continue;          // franjas, marcas, iconos
                if (tam.x > 1700f && tam.y > 900f) continue;       // fondos de pantalla completa
                if (r.anchorMin != r.anchorMax) continue;          // estirados (velos, rellenos)
                if (img.GetComponent<Mask>() != null || img.GetComponentInParent<Mask>() != null) continue;
                if (img.name.StartsWith("Barra") || img.name.Contains("Relleno") || img.name.Contains("Fondo_Barra")) continue;
                img.sprite = Redondo;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = tam.y < 70f ? 2.2f : 1.2f;
                if (img.color.a > 0.5f && img.GetComponent<Shadow>() == null && img.GetComponent<Button>() == null)
                {
                    var s = img.gameObject.AddComponent<Shadow>();
                    s.effectColor = new Color(0f, 0f, 0f, 0.35f); s.effectDistance = new Vector2(0f, -4f);
                }
            }
        }
    }
}
