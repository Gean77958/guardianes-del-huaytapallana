using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace Guardianes.Privado
{
    /// <summary>
    /// Medición en Play del ajuste final (iteración 06, copia privada); además guarda una captura de pantalla en Play por vista. Para cada vista mide con y sin los objetos nuevos (cojines, Marram, rocas),
    /// alternando el orden en tres rondas, y escribe Logs/Lookdev_Puna_01_AjusteFinal/rendimiento_play.txt. Luego sale de Play.
    /// </summary>
    public class MedicionAjusteFinal : MonoBehaviour
    {
        public Transform vistas;
        public GameObject objetos;
        public float calentamiento = 2f, duracion = 3f;
        public int rondas = 3;

        static readonly (string nombre, ProfilerCategory cat, string stat, double div)[] STATS =
        {
            ("batches", ProfilerCategory.Render, "Batches Count", 1), ("drawcalls", ProfilerCategory.Render, "Draw Calls Count", 1),
            ("setpass", ProfilerCategory.Render, "SetPass Calls Count", 1), ("tris", ProfilerCategory.Render, "Triangles Count", 1),
            ("sombras", ProfilerCategory.Render, "Shadow Casters Count", 1),
            ("main_ms", ProfilerCategory.Internal, "CPU Main Thread Frame Time", 1e6), ("render_ms", ProfilerCategory.Internal, "CPU Render Thread Frame Time", 1e6),
        };
        readonly List<string> avisos = new List<string>();
        void OnEnable() { Application.logMessageReceived += Reg; }
        void OnDisable() { Application.logMessageReceived -= Reg; }
        void Reg(string m, string s, LogType t) { if (t != LogType.Log) avisos.Add($"[{t}] {m}"); }

        IEnumerator Start()
        {
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.gameObject != gameObject) c.enabled = false;
            var cam = GetComponent<Camera>(); cam.enabled = true;
            Application.targetFrameRate = -1;
            var recs = STATS.Select(s => ProfilerRecorder.StartNew(s.cat, s.stat, 15)).ToArray();
            var sb = new StringBuilder($"Ajuste final orilla sureste (iteración 06) - medición en Play {System.DateTime.Now:yyyy-MM-dd HH:mm}\n");
            sb.AppendLine($"Pantalla {Screen.width}x{Screen.height}, calidad '{QualitySettings.names[QualitySettings.GetQualityLevel()]}', vSync {QualitySettings.vSyncCount}");
            sb.AppendLine($"GPU {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), CPU {SystemInfo.processorType}");
            sb.AppendLine($"Renderers nuevos (cojines, Marram con LOD, rocas con LOD): {objetos.GetComponentsInChildren<MeshRenderer>().Length}. Cada fila = media de {rondas} rondas de {duracion:F0} s tras {calentamiento:F0} s de calentamiento; el orden con/sin se alterna por ronda.");
            sb.AppendLine("vista | objetos nuevos | fps | ms frame | ms peor | main ms | render ms | gpu ms | batches | draw calls | setpass | triangulos | sombras");
            var acum = new Dictionary<(string, bool), List<double[]>>();
            var ft = new FrameTiming[1];

            for (int ronda = 0; ronda < rondas; ronda++)
                foreach (Transform v in vistas)
                {
                    cam.transform.SetPositionAndRotation(v.position, v.rotation);
                    var vc = v.GetComponent<Camera>(); if (vc) cam.fieldOfView = vc.fieldOfView;
                    for (int k = 0; k < 2; k++)
                    {
                        bool con = (k == 0) == (ronda % 2 == 0);
                        objetos.SetActive(con);
                        if (ronda == 0 && con)
                        {
                            yield return new WaitForSecondsRealtime(calentamiento);
                            yield return new WaitForEndOfFrame();
                            var cap = ScreenCapture.CaptureScreenshotAsTexture();
                            string dirc = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_AjusteFinal"));
                            Directory.CreateDirectory(dirc);
                            File.WriteAllBytes(Path.Combine(dirc, $"play_{v.name.Replace("Vista_", "")}.png"), cap.EncodeToPNG());
                            Destroy(cap);
                        }
                        yield return new WaitForSecondsRealtime(calentamiento);
                        float t = 0f, peor = 0f; int n = 0, ng = 0; double gpu = 0; var suma = new double[STATS.Length];
                        while (t < duracion)
                        {
                            yield return null;
                            float dt = Time.unscaledDeltaTime; t += dt; n++; peor = Mathf.Max(peor, dt);
                            for (int i = 0; i < STATS.Length; i++) suma[i] += recs[i].LastValue / STATS[i].div;
                            FrameTimingManager.CaptureFrameTimings();
                            if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { gpu += ft[0].gpuFrameTime; ng++; }
                        }
                        var fila = new double[] { n / t, 1000.0 * t / n, 1000.0 * peor, suma[5] / n, suma[6] / n, ng > 0 ? gpu / ng : double.NaN, suma[0] / n, suma[1] / n, suma[2] / n, suma[3] / n, suma[4] / n };
                        var key = (v.name.Replace("Vista_", ""), con);
                        if (!acum.ContainsKey(key)) acum[key] = new List<double[]>();
                        acum[key].Add(fila);
                    }
                }
            objetos.SetActive(true);
            foreach (Transform v in vistas)
                foreach (bool con in new[] { true, false })
                {
                    var l = acum[(v.name.Replace("Vista_", ""), con)];
                    double M(int i) => l.Average(x => x[i]);
                    string gpu = double.IsNaN(M(5)) ? "s/d" : M(5).ToString("F2");
                    sb.AppendLine($"{v.name.Replace("Vista_", "")} | {(con ? "si" : "no")} | {M(0):F1} | {M(1):F2} | {l.Max(x => x[2]):F2} | {M(3):F2} | {M(4):F2} | {gpu} | {M(6):F0} | {M(7):F0} | {M(8):F0} | {M(9):F0} | {M(10):F0}");
                }
            sb.AppendLine();
            sb.AppendLine($"Avisos y errores de consola durante la medición: {avisos.Count}");
            foreach (var a in avisos.Distinct().Take(20)) sb.AppendLine("  " + a);
            foreach (var r in recs) r.Dispose();
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_AjusteFinal"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "rendimiento_play.txt"), sb.ToString());
            Debug.Log("[AjusteFinal] MEDICION_TERMINADA");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
