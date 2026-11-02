using UnityEngine;
using UnityEngine.UI;

namespace Guardianes.UI
{
    /// <summary>
    /// Tipografía del juego: cambia la fuente por defecto de Unity (Arial "LegacyRuntime") por Inter
    /// (licencia SIL OFL, en Assets/_Proyecto/UI/Resources/Fuentes). Los textos en negrita usan el archivo
    /// Inter-Bold real en vez de la negrita simulada. Se crea solo y revisa los textos nuevos cada 0,2 s,
    /// así que no hay que tocar los scripts que arman la interfaz.
    /// </summary>
    public class GestorFuente : MonoBehaviour
    {
        static Font regular, negrita;
        static bool cargado;

        public static bool TieneNegrita { get { Cargar(); return negrita != null; } }

        public static Font Fuente(bool enNegrita)
        {
            Cargar();
            var f = enNegrita && negrita != null ? negrita : regular;
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static void Cargar()
        {
            if (cargado) return;
            cargado = true;
            regular = Resources.Load<Font>("Fuentes/Inter-Regular");
            negrita = Resources.Load<Font>("Fuentes/Inter-Bold");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Crear()
        {
            Cargar();
            if (regular == null) return;   // sin fuentes importadas: se queda Arial
            var go = new GameObject("=== GestorFuente ===");
            DontDestroyOnLoad(go);
            go.AddComponent<GestorFuente>();
        }

        float proximo;

        void LateUpdate()
        {
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 0.2f;
            Aplicar();
        }

        /// <summary>Reemplaza la fuente de todos los textos que aún usan Arial de Unity.</summary>
        public static void Aplicar()
        {
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.font != null && t.font != regular && t.font != negrita && !t.font.name.StartsWith("LegacyRuntime") && !t.font.name.StartsWith("Arial")) continue;
                if (t.font == regular || t.font == negrita) continue;
                bool b = t.fontStyle == FontStyle.Bold || t.fontStyle == FontStyle.BoldAndItalic;
                if (b && negrita != null)
                {
                    t.font = negrita;
                    t.fontStyle = t.fontStyle == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal;
                }
                else t.font = regular;
                // Inter es algo más ancha que Arial: evita que un título se corte
                if (t.horizontalOverflow == HorizontalWrapMode.Overflow && t.resizeTextForBestFit == false && t.fontSize >= 40)
                    t.fontSize = Mathf.RoundToInt(t.fontSize * 0.95f);
            }
        }
    }
}
