using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Guardianes.Privado
{
    /// <summary>
    /// Medición en Play del microprototipo de ichu (copia privada de la escena de lookdev).
    /// Recorre las vistas de evaluación, mide FPS y estadísticas de render y lo escribe en
    /// Logs/Lookdev_Puna_01_Ichu/rendimiento_play.txt. Luego sale de Play. No toca nada más.
    /// </summary>
    public class MedicionIchu : MonoBehaviour
    {
        public Transform vistas;          // grupo de cámaras de evaluación (solo se usan sus posiciones)
        public GameObject sectorIchu;     // raíz de las matas, para medir con y sin ellas
        public float calentamiento = 1.5f, duracion = 3f;

        readonly List<string> avisos = new List<string>();
        Camera cam;

        void OnEnable() { Application.logMessageReceived += Registrar; }
        void OnDisable() { Application.logMessageReceived -= Registrar; }
        void Registrar(string msg, string pila, LogType tipo)
        {
            if (tipo != LogType.Log) avisos.Add($"[{tipo}] {msg}");
        }

        IEnumerator Start()
        {
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.gameObject != gameObject) c.enabled = false;
            cam = GetComponent<Camera>();
            cam.enabled = true;
            var sb = new StringBuilder();
            sb.AppendLine($"Microprototipo ichu (Marram Grass MID) - medición en Play {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"Pantalla {Screen.width}x{Screen.height}, calidad '{QualitySettings.names[QualitySettings.GetQualityLevel()]}', vSync {QualitySettings.vSyncCount}");
            sb.AppendLine($"GPU {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), CPU {SystemInfo.processorType}");
            sb.AppendLine("vista | ichu | fps medio | ms medio | ms peor | batches | draw calls | setpass | triangulos | vertices | sombras");
            Application.targetFrameRate = -1;

            for (int pasada = 0; pasada < 2; pasada++)
            {
                bool con = pasada == 0;
                if (sectorIchu) sectorIchu.SetActive(con);
                foreach (Transform v in vistas)
                {
                    cam.transform.SetPositionAndRotation(v.position, v.rotation);
                    var vc = v.GetComponent<Camera>(); if (vc) cam.fieldOfView = vc.fieldOfView;
                    yield return new WaitForSecondsRealtime(calentamiento);
                    float t = 0f, peor = 0f; int n = 0;
                    double batches = 0, draws = 0, setpass = 0, tris = 0, verts = 0, sombras = 0;
                    while (t < duracion)
                    {
                        yield return null;
                        float dt = Time.unscaledDeltaTime; t += dt; n++; peor = Mathf.Max(peor, dt);
#if UNITY_EDITOR
                        batches += UnityEditor.UnityStats.batches; draws += UnityEditor.UnityStats.drawCalls;
                        setpass += UnityEditor.UnityStats.setPassCalls; tris += UnityEditor.UnityStats.triangles;
                        verts += UnityEditor.UnityStats.vertices; sombras += UnityEditor.UnityStats.shadowCasters;
#endif
                    }
                    sb.AppendLine($"{v.name.Replace("Vista_", "")} | {(con ? "si" : "no")} | {n / t:F1} | {1000f * t / n:F2} | {1000f * peor:F2} | {batches / n:F0} | {draws / n:F0} | {setpass / n:F0} | {tris / n:F0} | {verts / n:F0} | {sombras / n:F0}");
                }
                if (!con) break;
            }
            if (sectorIchu) sectorIchu.SetActive(true);
            sb.AppendLine();
            sb.AppendLine($"Avisos y errores de consola durante la medición: {avisos.Count}");
            foreach (var a in avisos) sb.AppendLine("  " + a);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Ichu"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "rendimiento_play.txt"), sb.ToString());
            Debug.Log("[Ichu] MEDICION_TERMINADA " + dir);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
