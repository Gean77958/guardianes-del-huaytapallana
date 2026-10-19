using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Guardianes.Jugador;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Pulido de iluminación de la Puna (≈4 400 m s. n. m.): sol fuerte y frío, sombras nítidas,
    /// cielo azul profundo, niebla ligera en el horizonte y post-procesado URP.
    /// Repetible: borra y rearma "=== PULIDO (generado) ===" y reutiliza los assets de
    /// Assets/_Proyecto/Ambientacion/Pulido sin cambiar sus GUID. Solo luz en tiempo real.
    /// Ejecutar DESPUÉS de "★ Armar Puna", porque ese menú vuelve a fijar su propio sol, cielo y niebla.
    /// Detalle de cada ajuste en Assets/_Proyecto/Ambientacion/PULIDO.md.
    /// </summary>
    public static class AplicarIluminacion
    {
        const string RAIZ = "=== PULIDO (generado) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/Pulido";
        const string ESCENA_ESPERADA = "Carlos_Sandbox";

        [MenuItem("Guardianes/Pulido/★ Aplicar iluminación", priority = 1)]
        public static void Aplicar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA_ESPERADA &&
                !EditorUtility.DisplayDialog("Aplicar iluminación",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " +
                    ESCENA_ESPERADA + ". ¿Continuar igual?", "Sí", "Cancelar"))
                return;

            Carpeta(DIR);
            var viejo = GameObject.Find(RAIZ);
            if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);

            var sol = Sol(raiz.transform);
            Cielo();
            SoloTiempoReal();
            Volumen(raiz.transform);
            var cam = CamaraGuardian();

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Debug.Log("[Pulido] Iluminación aplicada: sol '" + sol.name + "', volumen global, " +
                      (cam != null ? "post-procesado activado en '" + cam.name + "'." : "no se encontró cámara."));
        }

        // ------------------------------------------------------------------ sol
        static Light Sol(Transform raiz)
        {
            Light sol = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sol = l; break; }
            if (sol == null)
            {
                sol = new GameObject("Sol").AddComponent<Light>();
                sol.type = LightType.Directional;
                sol.transform.SetParent(raiz);
            }

            sol.transform.rotation = Quaternion.Euler(50f, 18f, 0f); // sol alto de mediodía andino, misma cara del nevado
            sol.color = new Color(0.98f, 0.99f, 1.00f);              // blanco casi puro de alta montaña
            sol.intensity = 2.1f;                                     // fuerte sin quemar el suelo (≈ −0.5 EV respecto a 3.0)
            sol.shadows = LightShadows.Soft;
            sol.shadowStrength = 0.95f;                               // sombras profundas
            sol.lightmapBakeType = LightmapBakeType.Realtime;         // nada horneado
            var datos = sol.GetUniversalAdditionalLightData();
            datos.softShadowQuality = SoftShadowQuality.Low;          // filtro pequeño = borde nítido sin dientes
            EditorUtility.SetDirty(sol);
            EditorUtility.SetDirty(datos);
            RenderSettings.sun = sol;
            return sol;
        }

        // ------------------------------------------------------------------ cielo, ambiente y niebla
        static void Cielo()
        {
            var sh = Shader.Find("Skybox/Procedural");
            if (sh != null)
            {
                var sky = new Material(sh) { name = "Cielo_Pulido" };
                sky.SetFloat("_SunSize", 0.03f);
                sky.SetFloat("_SunSizeConvergence", 6f);
                sky.SetFloat("_AtmosphereThickness", 0.85f);              // cenit cobalto luminoso, horizonte más claro
                sky.SetColor("_SkyTint", new Color(0.32f, 0.48f, 0.82f));
                sky.SetColor("_GroundColor", new Color(0.55f, 0.50f, 0.40f));
                sky.SetFloat("_Exposure", 1.55f);
                RenderSettings.skybox = Reutilizar(sky, DIR + "/Cielo_Pulido.mat");
            }
            // Ambiente de tres colores: cielo azul en las sombras, horizonte gris azulado, suelo terroso.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.62f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.68f, 0.76f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.30f, 0.26f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1.0f;

            // Perspectiva atmosférica: nada junto al jugador, la cordillera lejana velada.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 180f;
            RenderSettings.fogEndDistance = 4200f;
            RenderSettings.fogColor = new Color(0.71f, 0.79f, 0.89f);  // = horizonte del cielo
            DynamicGI.UpdateEnvironment();
        }

        // ------------------------------------------------------------------ sin horneado
        static void SoloTiempoReal()
        {
            string ruta = DIR + "/Iluminacion_TiempoReal.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(ruta);
            if (ls == null)
            {
                ls = new LightingSettings { name = "Iluminacion_TiempoReal" };
                AssetDatabase.CreateAsset(ls, ruta);
            }
            ls.bakedGI = false;
            ls.realtimeGI = false;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;
        }

        // ------------------------------------------------------------------ post-procesado
        static void Volumen(Transform raiz)
        {
            string ruta = DIR + "/Perfil_Puna.asset";
            var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ruta);
            if (perfil == null)
            {
                perfil = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(perfil, ruta);
            }

            var tono = Efecto<Tonemapping>(perfil);
            tono.mode.Override(TonemappingMode.ACES);

            var bloom = Efecto<Bloom>(perfil);
            bloom.threshold.Override(1.3f);   // solo lo que pasa de blanco: nieve al sol
            bloom.intensity.Override(0.25f);
            bloom.scatter.Override(0.55f);
            bloom.tint.Override(new Color(0.92f, 0.96f, 1.00f));

            var balance = Efecto<WhiteBalance>(perfil);
            balance.temperature.Override(-8f);  // ligeramente frío

            var color = Efecto<ColorAdjustments>(perfil);
            color.contrast.Override(20f);   // escena menos lavada
            color.saturation.Override(5f);
            color.colorFilter.Override(new Color(0.96f, 0.98f, 1.00f));

            // Suelo de puna: amarillos menos saturados y girados hacia ocre-oliva; el azul del cielo, algo más vivo.
            // Hue vs Sat: saturación × (valor × 2), 0.5 = sin cambio. Hue vs Hue: tono + (valor − 0.5).
            var curvas = Efecto<ColorCurves>(perfil);
            curvas.hueVsSat.Override(Curva(
                new Keyframe(0.05f, 0.5f), new Keyframe(0.11f, 0.42f), new Keyframe(0.16f, 0.45f),
                new Keyframe(0.24f, 0.5f), new Keyframe(0.55f, 0.5f), new Keyframe(0.62f, 0.56f),
                new Keyframe(0.70f, 0.5f)));
            curvas.hueVsHue.Override(Curva(
                new Keyframe(0.03f, 0.5f), new Keyframe(0.11f, 0.535f), new Keyframe(0.17f, 0.53f),
                new Keyframe(0.25f, 0.5f)));

            var vineta = Efecto<Vignette>(perfil);
            vineta.color.Override(Color.black);
            vineta.intensity.Override(0.18f);
            vineta.smoothness.Override(0.45f);

            EditorUtility.SetDirty(perfil);

            var go = new GameObject("Volumen_Global");
            go.transform.SetParent(raiz);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 10f;
            v.weight = 1f;
            v.sharedProfile = perfil;
        }

        // Reutiliza el efecto si el perfil ya lo tiene (sub-asset, sin cambiar GUID); si no, lo agrega.
        static T Efecto<T>(VolumeProfile perfil) where T : VolumeComponent
        {
            if (!perfil.TryGet(out T c))
            {
                c = perfil.Add<T>();
                c.name = typeof(T).Name;
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, perfil);
            }
            c.active = true;
            foreach (var p in c.parameters) p.overrideState = false; // solo quedan activos los ajustes de este menú
            EditorUtility.SetDirty(c);
            return c;
        }

        // Curva de tono (0–1, cíclica) con 0.5 como valor neutro, igual que las de URP por defecto.
        static TextureCurve Curva(params Keyframe[] claves) =>
            new TextureCurve(claves, 0.5f, true, new Vector2(0f, 1f));

        static Camera CamaraGuardian()
        {
            var tercera = Object.FindFirstObjectByType<CamaraTerceraPersona>();
            var cam = tercera != null ? tercera.GetComponent<Camera>() : null;
            if (cam == null) cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (cam == null) return null;
            var datos = cam.GetUniversalAdditionalCameraData();
            datos.renderPostProcessing = true;
            EditorUtility.SetDirty(datos);
            return cam;
        }

        // ------------------------------------------------------------------ utilidades
        // Si el asset ya existe se sobrescribe con el recién generado (mismo GUID); si no, se crea.
        static T Reutilizar<T>(T nuevo, string ruta) where T : Object
        {
            var existente = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (existente == null)
            {
                AssetDatabase.CreateAsset(nuevo, ruta);
                return nuevo;
            }
            string nombre = existente.name;
            EditorUtility.CopySerialized(nuevo, existente);
            existente.name = nombre;
            EditorUtility.SetDirty(existente);
            Object.DestroyImmediate(nuevo);
            return existente;
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }
    }
}
