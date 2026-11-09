using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Ambientación natural de la Puna SOLO en Carlos_ArtTest.
    /// · Terreno: usa una COPIA propia del TerrainData (Zona1_Puna sigue con Terreno_ArtTest.asset intacto).
    /// · Todo lo nuevo vive en la raíz «=== AMBIENTACIÓN PUNA (prueba) ===»; repetir el menú solo reconstruye esa raíz.
    /// · La flora es decorativa: ningún objeto empieza por «Quenua», «Ichu» ni «_ichu» (prefijos que usan
    ///   SectoresZona, GuiaEspecies y el viento), así que no cuenta para las misiones de especies.
    /// </summary>
    public static partial class AmbientarPunaPrueba
    {
        public const string DIR = "Assets/_Proyecto/Ambientacion/PruebaArte/Puna";
        const string TD_ORIGINAL = "Assets/_Proyecto/Ambientacion/PruebaArte/Terreno/Terreno_ArtTest.asset";
        public const string TD_COPIA = DIR + "/Terreno_ArtTest_Puna.asset";
        public const string RAIZ = "=== AMBIENTACIÓN PUNA (prueba) ===";

        static Scene EscenaPrueba()
        {
            var esc = SceneManager.GetActiveScene();
            if (esc.path != CrearPruebaArteHolotna.PRUEBA) throw new System.Exception("La escena activa no es Carlos_ArtTest.");
            if (EditorApplication.isPlaying) throw new System.Exception("Sal de Play.");
            return esc;
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        // ================================================================== 1. terreno independiente
        /// Copia el TerrainData (una sola vez) y hace que Terrain y TerrainCollider de Carlos_ArtTest usen la copia.
        public static string PrepararTerreno()
        {
            var esc = EscenaPrueba();
            Carpeta(DIR);
            var t = Terrain.activeTerrain;
            var tc = t.GetComponent<TerrainCollider>();
            string actual = AssetDatabase.GetAssetPath(t.terrainData);
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(TD_COPIA) == null)
            {
                if (actual != TD_ORIGINAL) return "El terreno de la escena no es el esperado (" + actual + "); no se copia nada.";
                if (!AssetDatabase.CopyAsset(TD_ORIGINAL, TD_COPIA)) return "No se pudo copiar el TerrainData.";
            }
            var copia = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_COPIA);
            Undo.RecordObject(t, "Terreno propio"); t.terrainData = copia;
            if (tc != null) { Undo.RecordObject(tc, "Terreno propio"); tc.terrainData = copia; }
            EditorUtility.SetDirty(t); if (tc != null) EditorUtility.SetDirty(tc);
            EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
            return "Terrain → " + AssetDatabase.GetAssetPath(t.terrainData) + " · TerrainCollider → " + (tc ? AssetDatabase.GetAssetPath(tc.terrainData) : "—") +
                   " · copia guid " + AssetDatabase.AssetPathToGUID(TD_COPIA) + " (original " + AssetDatabase.AssetPathToGUID(TD_ORIGINAL) + ")";
        }

        // ================================================================== 2. capas propias (sustituyen a Holotna)
        const string DIR_TER = DIR + "/Terreno";
        public const string CAPA_ROCA = DIR_TER + "/Roca_Puna.terrainlayer";
        public const string CAPA_HUMEDO = DIR_TER + "/Suelo_Humedo_Puna.terrainlayer";

        /// Crea dos TerrainLayers nuevos con texturas propias y los pone en la COPIA del terreno en lugar de
        /// «Roca» y «Suelo_Humedo» (que usan texturas de Holotna). Las capas originales no se tocan.
        public static string CrearCapas()
        {
            EscenaPrueba();
            var td = Terrain.activeTerrain.terrainData;
            if (AssetDatabase.GetAssetPath(td) != TD_COPIA) return "El terreno activo no es la copia; ejecuta antes PrepararTerreno.";
            Carpeta(DIR_TER);
            var capas = td.terrainLayers;
            var log = new List<string>();
            for (int i = 0; i < capas.Length; i++)
            {
                if (capas[i] == null) continue;
                string ruta = capas[i].name == "Roca" ? CAPA_ROCA : capas[i].name == "Suelo_Humedo" ? CAPA_HUMEDO : null;
                if (ruta == null) continue;
                string tex = ruta == CAPA_ROCA ? DIR_TER + "/Roca_Puna_Pintada.png" : DIR_TER + "/Suelo_Humedo_Pintado.png";
                var nueva = AssetDatabase.LoadAssetAtPath<TerrainLayer>(ruta);
                if (nueva == null) { nueva = new TerrainLayer(); AssetDatabase.CreateAsset(nueva, ruta); }
                nueva.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
                nueva.tileSize = capas[i].tileSize; nueva.tileOffset = capas[i].tileOffset;
                nueva.metallic = 0f; nueva.smoothness = ruta == CAPA_HUMEDO ? 0.18f : 0.05f;
                EditorUtility.SetDirty(nueva);
                log.Add(capas[i].name + " (" + AssetDatabase.GetAssetPath(capas[i].diffuseTexture) + ") → " + Path.GetFileName(ruta));
                capas[i] = nueva;
            }
            td.terrainLayers = capas;
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            return log.Count == 0 ? "Las capas ya eran propias." : string.Join(" · ", log);
        }

        // ================================================================== 3. rocas Kenney de la Puna (importación)
        public static readonly string[] ROCAS_KENNEY = { "rock_tallA", "rock_tallE", "rock_largeC", "rock_largeE", "stone_tallB" };

        /// Sin colliders en la importación (se añaden por pieza), escala 1 y materiales de la paleta:
        /// cuerpo → Laderas/Roca_Pulida, parte superior («grass») → Laderas/Roca_Liquen_Naranja.
        public static string ConfigurarRocasKenney()
        {
            var cuerpo = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Proyecto/Ambientacion/Laderas/Roca_Pulida.mat");
            var liquen = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Proyecto/Ambientacion/Laderas/Roca_Liquen_Naranja.mat");
            foreach (var n in ROCAS_KENNEY)
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath("Assets/_Proyecto/Terceros/Kenney_NatureKit/Modelos/" + n + ".fbx");
                imp.globalScale = 1f; imp.addCollider = false; imp.isReadable = false;
                imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
                imp.importCameras = false; imp.importLights = false; imp.importBlendShapes = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                foreach (var src in new[] { "dirt", "_defaultMat", "stone" }) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src), cuerpo);
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "grass"), liquen);
                imp.SaveAndReimport();
            }
            return "Rocas Kenney configuradas: " + string.Join(", ", ROCAS_KENNEY);
        }

        static float Alto(float x, float z) { var t = Terrain.activeTerrain; return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y; }

        // ================================================================== capturas con encuadre fijo (no guardan nada)
        /// Cámara de juego (CamaraTerceraPersona: distancia 5,5, altura 1,6, pitch 12) sobre un jugador en (x, z) mirando hacia yaw.
        static (Vector3 pos, Vector3 mirar) CamJuego(float x, float z, float yaw)
        {
            var pie = new Vector3(x, Alto(x, z), z);
            var foco = pie + Vector3.up * 1.6f;
            var pos = foco - Quaternion.Euler(12f, yaw, 0f) * Vector3.forward * 5.5f;
            return (pos, foco);
        }

        static (Vector3 pos, Vector3 mirar) Ojo(float x, float z, float alto, float mx, float mz, float mAlto)
            => (new Vector3(x, Alto(x, z) + alto, z), new Vector3(mx, Alto(mx, mz) + mAlto, mz));

        static float Yaw(float x, float z, float mx, float mz) => Mathf.Atan2(mx - x, mz - z) * Mathf.Rad2Deg;

        public static readonly string[] VISTAS =
        {
            "01_inicio", "02_R1_afloramiento", "03_Q3_hito5", "04_apacheta_pampa", "05_R2_formacion", "06_laguna",
            "07_bofedal", "08_orilla_morrena", "09_subida_V4", "10_mirador_juego", "11_mirador_nevado", "12_mirador_atras", "13_aerea",
        };

        static (Vector3 pos, Vector3 mirar) Vista(string n)
        {
            switch (n)
            {
                case "01_inicio": { var c = Camera.main.transform; return (c.position, c.position + c.forward * 50f); }
                case "02_R1_afloramiento": return Ojo(113f, -236f, 2.7f, 62f, -240f, 1.5f);
                case "03_Q3_hito5": return Ojo(172f, -196f, 2.7f, 204f, -224f, 1.5f);
                case "04_apacheta_pampa": return Ojo(82f, -128f, 2.7f, 55f, -30f, 1f);
                case "05_R2_formacion": return Ojo(59f, -50f, 2.7f, 5f, -56f, 2f);
                case "06_laguna": return Ojo(8f, 28f, 2.7f, -60f, 70f, 0f);
                case "07_bofedal": return Ojo(-14f, 98f, 2.7f, -48f, 126f, 0f);
                case "08_orilla_morrena": return Ojo(-118f, -6f, 3.0f, -158f, 82f, 0f);
                case "09_subida_V4": return Ojo(47f, 168f, 2.7f, 22f, 300f, 4f);
                case "10_mirador_juego": return CamJuego(9f, 321f, 0f);
                case "11_mirador_nevado": { var p = new Vector3(6f, Alto(6f, 300f) + 3f, 300f); return (p, new Vector3(0f, 380f, 1900f)); }
                case "12_mirador_atras": return Ojo(14f, 334f, 3.5f, -40f, 60f, 0f);
                default: return (new Vector3(260f, Alto(260f, -420f) + 140f, -420f), new Vector3(0f, Alto(0f, 0f), 0f));
            }
        }

        /// Captura todas las vistas en «dir» con el sufijo dado (p. ej. «antes» / «despues»).
        public static string Capturas(string dir, string sufijo)
        {
            Directory.CreateDirectory(dir);
            foreach (var n in VISTAS)
            {
                var (pos, mirar) = Vista(n);
                Foto(Path.Combine(dir, n + "_" + sufijo + ".png"), pos, mirar, n == "13_aerea" ? 55f : 60f);
            }
            return VISTAS.Length + " capturas «" + sufijo + "» en " + dir;
        }

        static void Foto(string archivo, Vector3 pos, Vector3 mirar, float fov)
        {
            var go = new GameObject("_camFoto") { hideFlags = HideFlags.HideAndDontSave };
            var cm = go.AddComponent<Camera>();
            cm.transform.position = pos; cm.transform.LookAt(mirar);
            cm.fieldOfView = fov; cm.nearClipPlane = 0.2f; cm.farClipPlane = 8000f; cm.clearFlags = CameraClearFlags.Skybox;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cm).renderPostProcessing = true;
            var rt = new RenderTexture(1600, 900, 24);
            cm.targetTexture = rt; cm.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            File.WriteAllBytes(archivo, tex.EncodeToPNG());
            RenderTexture.active = prev; cm.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }
    }
}
