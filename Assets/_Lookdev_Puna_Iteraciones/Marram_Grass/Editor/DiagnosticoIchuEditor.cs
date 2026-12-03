using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Guardianes.Privado
{
    /// <summary>
    /// Lanza el diagnóstico (Profiler en Play + volcado del Frame Debugger) sobre la copia privada de la escena.
    /// El componente de medición se crea en Play y no se guarda. El Frame Debugger se lee por reflexión (API interna
    /// del editor); si la API no responde, se deja constancia en el archivo y no se toca nada más.
    /// </summary>
    [InitializeOnLoad]
    public static class DiagnosticoIchuEditor
    {
        const string ESCENA = "Assets/_Lookdev_Puna_Iteraciones/Marram_Grass/Escenas/Jhovani_Sandbox_PunaLookdev_01_Ichu.unity";
        const string FLAG = "Ichu_Diagnostico_Pendiente", FLAG_FD = "Ichu_Solo_FD", FLAG_AB = "Ichu_AB";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Lookdev_Puna_01_Ichu"));

        static DiagnosticoIchuEditor()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(FLAG, false))
                {
                    SessionState.SetBool(FLAG, false);
                    DiagnosticoIchu.ListoParaFrameDebugger = false;
                    var d = new GameObject("Diagnostico_Ichu (temporal)").AddComponent<DiagnosticoIchu>();
                    if (SessionState.GetBool(FLAG_FD, false)) { d.rondas = 0; SessionState.SetBool(FLAG_FD, false); }
                    archivoFD = "frame_debugger_ichu.txt";
                    if (SessionState.GetBool(FLAG_AB, false)) { d.modoAB = true; SessionState.SetBool(FLAG_AB, false); archivoFD = "AB/frame_debugger_B_instanciado.txt"; }
                    EditorApplication.update += Vigilar;
                }
            };
        }

        [MenuItem("Guardianes/Arte/Microprototipo Ichu (privado)/5. Diagnóstico: Profiler + Frame Debugger (Play)", priority = 4)]
        static void Lanzar()
        {
            if (EditorSceneManager.GetActiveScene().path != ESCENA)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            }
            SessionState.SetBool(FLAG, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Guardianes/Arte/Microprototipo Ichu (privado)/6. Solo Frame Debugger (Play)", priority = 5)]
        static void SoloFD() { SessionState.SetBool(FLAG_FD, true); Lanzar(); }

        [MenuItem("Guardianes/Arte/Microprototipo Ichu (privado)/7. Prueba A-B instancing (Play)", priority = 6)]
        static void PruebaAB() { SessionState.SetBool(FLAG_AB, true); Lanzar(); }

        // ------------------------------------------------------------- Frame Debugger
        static string archivoFD = "frame_debugger_ichu.txt"; static int paso = -1, espera, total, evento; static double t0; static Type util; static StringBuilder sb; static object[] eventos;

        static void Vigilar()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Vigilar; paso = -1; return; }
            if (!DiagnosticoIchu.ListoParaFrameDebugger) return;
            try { Paso(); }
            catch (Exception e) { Fin("Excepción: " + e); }
        }

        static void Paso()
        {
            if (paso == -1)
            {
                sb = new StringBuilder("Volcado del Frame Debugger (escenario S1: solo área C, cámara a 1,65 m)\n");
                util = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new Type[0]; } })
                       .FirstOrDefault(t => t.Name == "FrameDebuggerUtility");
                if (util == null) { Fin("No encontré FrameDebuggerUtility"); return; }
                sb.AppendLine("Tipo: " + util.FullName);
                foreach (var m in util.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(m => !m.IsSpecialName))
                    sb.AppendLine("  metodo " + m.Name + "(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ")");
                foreach (var p in util.GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    sb.AppendLine("  propiedad " + p.Name + " : " + p.PropertyType.Name);
                EditorApplication.ExecuteMenuItem("Window/Analysis/Frame Debugger");
                sb.AppendLine("Frame Debugger activado desde su ventana (botón Enable) durante Play.");
                paso = 0; espera = 0; t0 = EditorApplication.timeSinceStartup; return;
            }
            if (paso == 0)
            {
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                espera++;
                total = Convert.ToInt32(Prop("count"));
                if (total == 0 && EditorApplication.timeSinceStartup - t0 < 150) return;
                sb.AppendLine("Ticks de espera hasta tener eventos: " + espera);
                sb.AppendLine("Eventos en el frame: " + total);
                var ge = util.GetMethod("GetFrameEvents", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                eventos = ge != null ? ((Array)ge.Invoke(null, null)).Cast<object>().ToArray() : null;
                evento = 0; paso = 1; espera = 0; return;
            }
            if (paso == 1)
            {
                if (evento >= total) { Fin(null); return; }
                if (espera == 0) { SetProp("limit", evento + 1); espera = 1; return; }
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                if (++espera < 6) return;
                sb.Append(evento).Append(" | ");
                var nm = util.GetMethod("GetFrameEventInfoName", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (nm != null) sb.Append(nm.Invoke(null, new object[] { evento })).Append(" | ");
                if (eventos != null && evento < eventos.Length) sb.Append(Campos(eventos[evento], 0)).Append(" | ");
                var gd = util.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "GetFrameEventData" && m.GetParameters().Length == 2);
                if (gd != null)
                {
                    var pt = gd.GetParameters()[1].ParameterType; var tt = pt.IsByRef ? pt.GetElementType() : pt;
                    var args = new object[] { evento, Activator.CreateInstance(tt) };
                    gd.Invoke(null, args);
                    sb.Append(Campos(args[1], 0));
                }
                sb.AppendLine();
                evento++; espera = 0;
            }
        }

        static object Prop(string n) => util.GetProperty(n, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
        static void SetProp(string n, int v) => util.GetProperty(n, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(null, v);

        static string Campos(object o, int prof)
        {
            if (o == null) return "null";
            var s = new StringBuilder();
            foreach (var f in o.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var v = f.GetValue(o); var t = f.FieldType;
                if (v == null) continue;
                if (t.IsPrimitive || t.IsEnum || t == typeof(string))
                {
                    string sv = v.ToString();
                    if (f.Name.EndsWith("InstanceID") && v is int id && id != 0) { var obj = EditorUtility.InstanceIDToObject(id); sv += obj ? "(" + obj.name + ")" : ""; }
                    if (sv.Length > 0 && sv != "0" && sv != "False") s.Append(f.Name).Append('=').Append(sv.Replace("|", "/").Replace("\n", " ")).Append("; ");
                }
                else if (v is UnityEngine.Object uo) s.Append(f.Name).Append('=').Append(uo ? uo.name : "null").Append("; ");
            }
            return s.ToString();
        }

        static void Fin(string error)
        {
            if (error != null) sb?.AppendLine("ERROR: " + error);
            try
            {
                var en = util?.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "SetEnabled");
                if (en != null) en.Invoke(null, en.GetParameters().Length == 2 ? new object[] { false, UnityEditorInternal.ProfilerDriver.connectedProfiler } : new object[] { false });
            }
            catch { }
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Path.Combine(Dir, archivoFD), sb?.ToString() ?? error);
            Debug.Log("[Ichu] FRAME_DEBUGGER_TERMINADO");
            EditorApplication.update -= Vigilar; paso = -1; DiagnosticoIchu.ListoParaFrameDebugger = false;
            EditorApplication.isPlaying = false;
        }
    }
}
