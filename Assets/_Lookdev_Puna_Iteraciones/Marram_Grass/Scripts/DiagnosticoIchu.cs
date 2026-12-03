using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace Guardianes.Privado
{
    /// <summary>
    /// Diagnóstico de rendimiento del microprototipo de ichu. Se crea en tiempo de ejecución (no se guarda en la escena)
    /// desde el menú del editor. Todos los cambios que hace (activar áreas, sombras, umbrales de LOD) son de Play y se
    /// pierden al salir. No toca URP, Graphics Settings ni Quality Settings.
    /// </summary>
    public class DiagnosticoIchu : MonoBehaviour
    {
        public static bool ListoParaFrameDebugger;   // el editor lo vigila para volcar el Frame Debugger
        public static string Estado = "";
        public float calentamiento = 3f, duracion = 6f; public int rondas = 3; public bool modoAB;

        Camera cam; GameObject sector, areaA, areaB, areaC, muestra;
        readonly List<(Renderer r, ShadowCastingMode m, int lod)> rends = new List<(Renderer, ShadowCastingMode, int)>();
        readonly List<(LODGroup g, LOD[] lods)> grupos = new List<(LODGroup, LOD[])>();
        readonly List<string> avisos = new List<string>();

        static readonly (string nombre, ProfilerCategory cat, string stat)[] STATS =
        {
            ("Batches", ProfilerCategory.Render, "Batches Count"), ("DrawCalls", ProfilerCategory.Render, "Draw Calls Count"),
            ("SetPass", ProfilerCategory.Render, "SetPass Calls Count"), ("Triangulos", ProfilerCategory.Render, "Triangles Count"),
            ("Vertices", ProfilerCategory.Render, "Vertices Count"), ("ShadowCasters", ProfilerCategory.Render, "Shadow Casters Count"),
            ("MainThread_ms", ProfilerCategory.Internal, "CPU Main Thread Frame Time"), ("RenderThread_ms", ProfilerCategory.Internal, "CPU Render Thread Frame Time"),
            ("GPU_ms_recorder", ProfilerCategory.Render, "GPU Frame Time"),
            ("MemTotal_MB", ProfilerCategory.Memory, "Total Used Memory"), ("MemGfx_MB", ProfilerCategory.Memory, "Gfx Used Memory"),
        };

        void OnEnable() { Application.logMessageReceived += Log; }
        void OnDisable() { Application.logMessageReceived -= Log; }
        void Log(string m, string s, LogType t) { if (t != LogType.Log) avisos.Add($"[{t}] {m}"); }

        IEnumerator Start()
        {
            var raiz = GameObject.Find("=== MICROPROTOTIPO ICHU (Marram Grass, provisional) ===");
            sector = raiz.transform.Find("Sector_10x10").gameObject;
            areaA = sector.transform.Find("Area_A_Baja").gameObject; areaB = sector.transform.Find("Area_B_Media").gameObject; areaC = sector.transform.Find("Area_C_Alta").gameObject;
            muestra = raiz.transform.Find("Muestra_Individual_vs_Agrupada").gameObject;
            var med = raiz.transform.Find("Medicion_Play"); if (med) med.gameObject.SetActive(false);
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            var vista = raiz.transform.Find("Camaras_Ichu/Vista_C_Alta_2_Jugador");
            cam = new GameObject("Cam_Diagnostico").AddComponent<Camera>(); cam.tag = "MainCamera";
            cam.transform.SetPositionAndRotation(vista.position, vista.rotation);
            var vc = vista.GetComponent<Camera>(); cam.fieldOfView = vc.fieldOfView; cam.nearClipPlane = 0.05f; cam.farClipPlane = 12000f;
            var ua = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ua.renderPostProcessing = true;
            foreach (var g in areaC.GetComponentsInChildren<LODGroup>())
            {
                var lods = g.GetLODs(); grupos.Add((g, lods));
                for (int l = 0; l < lods.Length; l++) foreach (var r in lods[l].renderers) rends.Add((r, r.shadowCastingMode, l));
            }
            Application.targetFrameRate = -1;
            if (rondas == 0) { Config(true, 0); yield return new WaitForSecondsRealtime(3f); ListoParaFrameDebugger = true; yield break; }
            if (modoAB) { yield return PruebaAB(vista.parent); yield break; }

            var escenarios = new (string id, string desc, System.Action aplicar)[]
            {
                ("S0", "sin vegetación (sector y muestra apagados)", () => Config(false, 0)),
                ("S1", "densidad C tal como está (126+ instancias, sombras LOD0-LOD1)", () => Config(true, 0)),
                ("S2", "C sin sombras de las matas", () => Config(true, 1)),
                ("S3", "C con sombra solo en LOD0", () => Config(true, 2)),
                ("S4", "C con LOD el doble de agresivo (umbrales x2)", () => Config(true, 3)),
            };
            var sb = new StringBuilder();
            sb.AppendLine($"Diagnóstico de rendimiento, microprototipo ichu - {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"Equipo: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {SystemInfo.processorType}, RAM {SystemInfo.systemMemorySize} MB. Los resultados valen solo para este equipo.");
            sb.AppendLine($"Game view {Screen.width}x{Screen.height}, calidad '{QualitySettings.names[QualitySettings.GetQualityLevel()]}', vSync {QualitySettings.vSyncCount}, Editor en Play (no build).");
            sb.AppendLine($"Cámara fija: Vista_C_Alta_2_Jugador (1,65 m, FOV {cam.fieldOfView}). Solo el área C activa en los escenarios con vegetación. Calentamiento {calentamiento}s, medición {duracion}s, {rondas} rondas en orden rotado.");
            sb.AppendLine($"Instancias en área C: {grupos.Count} LODGroups, {rends.Count} renderers (LOD0-LOD2).");
            var recs = STATS.Select(s => ProfilerRecorder.StartNew(s.cat, s.stat, 15)).ToArray();
            bool ftm = true;
            var res = new Dictionary<string, List<Dictionary<string, double>>>();
            for (int ronda = 0; ronda < rondas; ronda++)
            {
                for (int k = 0; k < escenarios.Length; k++)
                {
                    var e = escenarios[(k + ronda) % escenarios.Length];
                    Estado = $"ronda {ronda + 1} {e.id}"; e.aplicar();
                    yield return new WaitForSecondsRealtime(calentamiento);
                    var acc = new Dictionary<string, double>(); int n = 0; float t = 0f; double gpu = 0; int ngpu = 0; var dts = new List<float>();
                    var ft = new FrameTiming[1];
                    while (t < duracion)
                    {
                        yield return null; float dt = Time.unscaledDeltaTime; t += dt; n++; dts.Add(dt);
                        for (int i = 0; i < recs.Length; i++) if (recs[i].Valid) { acc.TryGetValue(STATS[i].nombre, out var v); acc[STATS[i].nombre] = v + recs[i].LastValue; }
                        if (ftm) { FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { gpu += ft[0].gpuFrameTime; ngpu++; } }
                    }
                    var fila = new Dictionary<string, double>();
                    foreach (var kv in acc) fila[kv.Key] = kv.Value / n;
                    if (fila.ContainsKey("MainThread_ms")) fila["MainThread_ms"] /= 1e6; if (fila.ContainsKey("RenderThread_ms")) fila["RenderThread_ms"] /= 1e6;
                    if (fila.ContainsKey("GPU_ms_recorder")) fila["GPU_ms_recorder"] /= 1e6;
                    if (fila.ContainsKey("MemTotal_MB")) fila["MemTotal_MB"] /= 1048576.0; if (fila.ContainsKey("MemGfx_MB")) fila["MemGfx_MB"] /= 1048576.0;
                    fila["FPS"] = n / t; fila["Frame_ms"] = 1000.0 * t / n; dts.Sort(); fila["Frame_p95_ms"] = 1000.0 * dts[(int)(dts.Count * 0.95f)];
                    if (ngpu > 0) fila["GPU_ms_FTM"] = gpu / ngpu;
                    if (!res.ContainsKey(e.id)) res[e.id] = new List<Dictionary<string, double>>();
                    res[e.id].Add(fila);
                }
            }
            sb.AppendLine("Recorders no disponibles: " + string.Join(", ", STATS.Where((s, i) => !recs[i].Valid).Select(s => s.stat)));
            foreach (var r in recs) r.Dispose();
            var cols = res.Values.SelectMany(l => l).SelectMany(d => d.Keys).Distinct().ToList();
            sb.AppendLine(); sb.AppendLine("MEDIANA de las " + rondas + " rondas (y rango min-max)");
            foreach (var e in escenarios)
            {
                sb.AppendLine($"{e.id} - {e.desc}");
                foreach (var c in cols)
                {
                    var vals = res[e.id].Where(d => d.ContainsKey(c)).Select(d => d[c]).OrderBy(x => x).ToList(); if (vals.Count == 0) continue;
                    sb.AppendLine($"   {c,-16} {vals[vals.Count / 2],12:F2}   [{vals.First():F2} - {vals.Last():F2}]");
                }
            }
            sb.AppendLine(); sb.AppendLine($"Avisos/errores de consola: {avisos.Count}"); foreach (var a in avisos.Distinct()) sb.AppendLine("  " + a);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Ichu")); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "profiler_ichu.txt"), sb.ToString());
            // deja la escena en S1 para el volcado del Frame Debugger
            Config(true, 0); Estado = "frame debugger";
            yield return new WaitForSecondsRealtime(2f);
            ListoParaFrameDebugger = true;
            Debug.Log("[Ichu] PROFILER_TERMINADO " + dir);
        }

        InstanciadoIchu inst;
        void Modo(string m)
        {
            // m: "S0" sin vegetación, "A0" original tal cual, "A" original con sombra solo LOD0, "B" instanciado (sombra solo LOD0)
            if (inst == null) { inst = gameObject.AddComponent<InstanciadoIchu>(); inst.raizArea = areaC.transform; }
            inst.Activar(false);
            Config(m != "S0", m == "A0" ? 0 : 2);
            if (m == "B") inst.Activar(true);
        }

        IEnumerator Captura(string archivo)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(archivo, tex.EncodeToPNG()); Destroy(tex);
        }

        IEnumerator PruebaAB(Transform vistas)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Prueba A/B GPU instancing (RenderMeshInstanced) - {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"Equipo: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {SystemInfo.processorType}. Solo vale para este equipo.");
            sb.AppendLine($"Game view {Screen.width}x{Screen.height}, calidad '{QualitySettings.names[QualitySettings.GetQualityLevel()]}', lodBias {QualitySettings.lodBias}, vSync {QualitySettings.vSyncCount}, Editor en Play.");
            // calentamiento de B: en el Editor los shaders se compilan de forma asíncrona y la primera vez pueden no dibujarse
            Modo("B"); yield return new WaitForSecondsRealtime(4f); Modo("A"); yield return new WaitForSecondsRealtime(2f);
            sb.AppendLine($"Área C: {inst.Instancias} instancias (LODGroups), {inst.Celdas} celdas de {inst.tamCelda} m. Misma cámara Vista_C_Alta_2_Jugador, mismos umbrales de LOD.");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Ichu/AB")); Directory.CreateDirectory(dir);
            // capturas A y B desde las mismas vistas
            var vistasCap = new[] { "Vista_C_Alta_1_Cercana", "Vista_C_Alta_2_Jugador", "Vista_C_Alta_3_Media", "Vista_C_Alta_4_Panoramica" };
            foreach (var vn in vistasCap)
            {
                var v = vistas.Find(vn); cam.transform.SetPositionAndRotation(v.position, v.rotation); cam.fieldOfView = v.GetComponent<Camera>().fieldOfView;
                foreach (var m in new[] { "A", "B" }) { Modo(m); yield return new WaitForSecondsRealtime(1.0f); yield return Captura(Path.Combine(dir, $"{vn.Replace("Vista_", "")}_{m}.png")); }
            }
            var vj = vistas.Find("Vista_C_Alta_2_Jugador"); cam.transform.SetPositionAndRotation(vj.position, vj.rotation); cam.fieldOfView = vj.GetComponent<Camera>().fieldOfView;
            // medición
            var recs = STATS.Select(s => ProfilerRecorder.StartNew(s.cat, s.stat, 15)).ToArray();
            var modos = new[] { "S0", "A0", "A", "B" };
            var res = new Dictionary<string, List<Dictionary<string, double>>>();
            for (int ronda = 0; ronda < 3; ronda++)
                for (int k = 0; k < modos.Length; k++)
                {
                    var m = modos[(k + ronda) % modos.Length]; Modo(m); Estado = $"AB ronda {ronda + 1} {m}";
                    yield return new WaitForSecondsRealtime(calentamiento);
                    var acc = new Dictionary<string, double>(); int n = 0; float t = 0f; double gpu = 0, ll = 0, ni = 0; int ngpu = 0; var ft = new FrameTiming[1];
                    while (t < duracion)
                    {
                        yield return null; float dt = Time.unscaledDeltaTime; t += dt; n++;
                        for (int i = 0; i < recs.Length; i++) if (recs[i].Valid) { acc.TryGetValue(STATS[i].nombre, out var v); acc[STATS[i].nombre] = v + recs[i].LastValue; }
                        FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { gpu += ft[0].gpuFrameTime; ngpu++; }
                        if (m == "B") { ll += inst.ultimasLlamadas; ni += inst.ultimasInstancias; }
                    }
                    var f = acc.ToDictionary(kv => kv.Key, kv => kv.Value / n);
                    foreach (var key in new[] { "MainThread_ms", "RenderThread_ms", "GPU_ms_recorder" }) if (f.ContainsKey(key)) f[key] /= 1e6;
                    foreach (var key in new[] { "MemTotal_MB", "MemGfx_MB" }) if (f.ContainsKey(key)) f[key] /= 1048576.0;
                    f["FPS"] = n / t; if (ngpu > 0) f["GPU_ms_FTM"] = gpu / ngpu;
                    if (m == "B") { f["Llamadas_RenderMeshInstanced"] = ll / n; f["Instancias_dibujadas"] = ni / n; }
                    if (!res.ContainsKey(m)) res[m] = new List<Dictionary<string, double>>(); res[m].Add(f);
                }
            foreach (var r in recs) r.Dispose();
            string desc(string m) => m == "S0" ? "sin vegetación" : m == "A0" ? "original tal cual (sombras LOD0-LOD1)" : m == "A" ? "original, sombra solo LOD0 (misma config que B)" : "instanciado RenderMeshInstanced, sombra solo LOD0";
            sb.AppendLine(); sb.AppendLine("MEDIANA de 3 rondas [min - max]");
            var cols = res.Values.SelectMany(l => l).SelectMany(d => d.Keys).Distinct().ToList();
            foreach (var m in modos)
            {
                sb.AppendLine($"{m} - {desc(m)}");
                foreach (var c in cols)
                {
                    var vals = res[m].Where(d => d.ContainsKey(c)).Select(d => d[c]).OrderBy(x => x).ToList(); if (vals.Count == 0) continue;
                    sb.AppendLine($"   {c,-28} {vals[1],12:F2}   [{vals[0]:F2} - {vals[2]:F2}]");
                }
            }
            sb.AppendLine(); sb.AppendLine($"Avisos/errores de consola: {avisos.Count}"); foreach (var a in avisos.Distinct()) sb.AppendLine("  " + a);
            File.WriteAllText(Path.Combine(dir, "ab_resultados.txt"), sb.ToString());
            Modo("B"); Estado = "frame debugger B"; yield return new WaitForSecondsRealtime(2f);
            ListoParaFrameDebugger = true;
            Debug.Log("[Ichu] AB_TERMINADO " + dir);
        }

        void Config(bool veg, int modo)
        {
            sector.SetActive(veg); areaA.SetActive(false); areaB.SetActive(false); areaC.SetActive(veg); muestra.SetActive(false);
            foreach (var (r, m, l) in rends)
                r.shadowCastingMode = modo == 1 ? ShadowCastingMode.Off : modo == 2 ? (l == 0 ? m : ShadowCastingMode.Off) : m;
            foreach (var (g, lods) in grupos)
            {
                if (modo == 3) g.SetLODs(lods.Select(x => new LOD(Mathf.Min(0.95f, x.screenRelativeTransitionHeight * 2f), x.renderers)).ToArray());
                else g.SetLODs(lods);
            }
        }
    }
}
