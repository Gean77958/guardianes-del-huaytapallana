using System.Collections;
using UnityEngine;

namespace Guardianes.Animacion
{
    /// <summary>
    /// Solo en el editor: guarda una foto de control en Logs/ para revisar personajes y fauna sin mover al jugador.
    /// En una build no hace nada.
    /// </summary>
    public static class FotoControl
    {
#if UNITY_EDITOR
        // registro de advertencias y errores de cada partida en Logs/Consola.txt (solo editor, para revisar las zonas)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Consola()
        {
            string ruta = System.IO.Path.Combine(Application.dataPath, "../Logs/Consola.txt");
            try { System.IO.File.WriteAllText(ruta, ""); } catch { }
            Application.logMessageReceived -= Anotar; Application.logMessageReceived += Anotar;
        }
        static void Anotar(string msg, string pila, LogType t)
        {
            if (t == LogType.Log) return;
            try
            {
                string esc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "../Logs/Consola.txt"),
                    t + " [" + esc + "] " + msg + (t == LogType.Exception || t == LogType.Error ? "\n   " + pila.Split('\n')[0] : "") + "\n");
            } catch { }
        }
#endif

        /// Encender a mano para sacar fotos de control al entrar en una zona.
        public static bool Activo = false;

        public static IEnumerator Tomar(Vector3 desde, Vector3 hacia, string nombre, float fov = 30f)
        {
#if UNITY_EDITOR
            if (!Activo) yield break;
            yield return new WaitForEndOfFrame();
            var cgo = new GameObject("CamFotoControl"); var cam = cgo.AddComponent<Camera>();
            var rt = new RenderTexture(640, 400, 24); cam.targetTexture = rt; cam.fieldOfView = fov; cam.nearClipPlane = 0.03f;
            cgo.transform.position = desde; cgo.transform.LookAt(hacia);
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(640, 400, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 640, 400), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../Logs/Foto_" + nombre + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null; Object.Destroy(rt); Object.Destroy(tex); Object.Destroy(cgo);
#else
            yield break;
#endif
        }
    }
}
