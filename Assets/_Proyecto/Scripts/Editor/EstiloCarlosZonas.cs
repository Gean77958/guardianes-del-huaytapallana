using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Estilo visual de Carlos (Carlos_ArtTest) en Zona2_Laderas y Zona3_Glaciar, para que las 3 zonas se vean como un mismo juego:
    ///  · Cielo cobalto, luz ambiente de tres colores, sol de alta montaña y volumen de post-procesado de su pulido.
    ///  · Laderas: el pasto y la grava usan sus texturas pintadas (paja de puna y tierra ocre).
    ///  · Glaciar: texturas nuevas en el mismo estilo — nieve con ondulaciones de viento y destellos, hielo azul con grietas.
    /// La niebla de cada zona se conserva (solo toma el color del horizonte). Repetible.
    /// </summary>
    public static class EstiloCarlosZonas
    {
        const string PRUEBA = "Assets/_Proyecto/Escenas/Pruebas/Carlos_ArtTest.unity";
        const string PULIDO = "=== PULIDO (generado) ===";
        const string MARCA = " [arte Carlos]";
        const string ARTE = "Assets/_Proyecto/Ambientacion/PruebaArte/Terreno/";
        const string GLACIAR = "Assets/_Proyecto/Ambientacion/Glaciar/";

        // Menú retirado: las zonas 2 y 3 tienen diseño propio (Diseno3DZonas). Se conserva por referencia.
        public static void Aplicar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var log = new List<string>();

            // ---------- lo que se toma de la prueba
            var prueba = EditorSceneManager.OpenScene(PRUEBA, OpenSceneMode.Single);
            var pulido = Raiz(prueba, PULIDO);
            Material cielo = RenderSettings.skybox;
            var amb = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
            Color niebla = RenderSettings.fogColor;
            Light solP = Sol(prueba);
            Quaternion rotSol = solP != null ? solP.transform.rotation : Quaternion.Euler(50, 18, 0);
            Color colSol = solP != null ? solP.color : Color.white; float intSol = solP != null ? solP.intensity : 2f;
            string pulidoTmp = null;
            if (pulido != null)
            {
                pulidoTmp = "Assets/_Proyecto/Ambientacion/Pulido/_tmp_pulido.prefab";
                PrefabUtility.SaveAsPrefabAsset(pulido, pulidoTmp);
            }

            foreach (var ruta in new[] { "Assets/_Proyecto/Escenas/Zona2_Laderas.unity", "Assets/_Proyecto/Escenas/Zona3_Glaciar.unity" })
            {
                var esc = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
                foreach (var go in esc.GetRootGameObjects()) if (go.name.EndsWith(MARCA)) Object.DestroyImmediate(go);
                if (pulidoTmp != null)
                {
                    var pre = AssetDatabase.LoadAssetAtPath<GameObject>(pulidoTmp);
                    var copia = Object.Instantiate(pre); copia.name = PULIDO + MARCA;
                    foreach (var l in copia.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
                    SceneManager.MoveGameObjectToScene(copia, esc);
                }
                RenderSettings.skybox = cielo;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = amb.Item1; RenderSettings.ambientEquatorColor = amb.Item2; RenderSettings.ambientGroundColor = amb.Item3;
                bool glaciar = ruta.Contains("Glaciar");
                RenderSettings.fogColor = glaciar ? Color.Lerp(niebla, Color.white, 0.25f) : niebla;
                var sol = Sol(esc);
                if (sol != null)
                {
                    sol.transform.rotation = rotSol;   // sol alto de mediodía: menos laderas en sombra
                    sol.color = colSol; sol.intensity = glaciar ? intSol * 0.85f : intSol;   // la nieve refleja mucho
                    sol.shadows = LightShadows.Soft; sol.shadowStrength = 0.9f;
                    RenderSettings.sun = sol;
                }
                DynamicGI.UpdateEnvironment();
                EditorSceneManager.MarkSceneDirty(esc);
                EditorSceneManager.SaveScene(esc);
                log.Add(esc.name + ": cielo, luz y post-procesado de Carlos");
            }
            if (pulidoTmp != null) AssetDatabase.DeleteAsset(pulidoTmp);

            // ---------- texturas de terreno
            int n = 0;
            n += Textura("Assets/_Proyecto/Ambientacion/Laderas/Laderas_Pasto.terrainlayer", AssetDatabase.LoadAssetAtPath<Texture2D>(ARTE + "Puna_Verde.png"), 6f);
            var roca = Guardar(TexRoca(), "Assets/_Proyecto/Ambientacion/Laderas/Roca_Pintada.png");
            n += Textura("Assets/_Proyecto/Ambientacion/Laderas/Laderas_Roca.terrainlayer", roca, 8f);
            n += Textura(GLACIAR + "Glaciar_Roca.terrainlayer", roca, 8f);
            n += Textura("Assets/_Proyecto/Ambientacion/Laderas/Laderas_Grava.terrainlayer", AssetDatabase.LoadAssetAtPath<Texture2D>(ARTE + "Tierra_Ocre.png"), 7f);
            n += Textura(GLACIAR + "Glaciar_Nieve.terrainlayer", Guardar(TexNieve(), GLACIAR + "Glaciar_Nieve_Viento.png"), 22f);
            n += Textura(GLACIAR + "Glaciar_Hielo.terrainlayer", Guardar(TexHielo(), GLACIAR + "Glaciar_Hielo_Grietas.png"), 16f);
            log.Add(n + " capas de terreno con texturas nuevas");
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene("Assets/_Proyecto/Escenas/Zona2_Laderas.unity", OpenSceneMode.Single);
            string msg = string.Join("\n", log);
            Debug.Log("[Estilo Carlos] " + msg.Replace("\n", " | "));
            EditorUtility.DisplayDialog("Estilo de Carlos", msg, "OK");
        }

        static int Textura(string rutaCapa, Texture2D tex, float tam)
        {
            var capa = AssetDatabase.LoadAssetAtPath<TerrainLayer>(rutaCapa);
            if (capa == null || tex == null) return 0;
            capa.diffuseTexture = tex; capa.tileSize = new Vector2(tam, tam);
            EditorUtility.SetDirty(capa);
            return 1;
        }

        // ------------------------------------------------------------------ texturas del glaciar (estilo pintado)
        const int N = 512;

        static float Tile(float u, float v, float f, float s)
        {
            float a = Mathf.PerlinNoise(u * f + s, v * f + s), b = Mathf.PerlinNoise((u - 1) * f + s, v * f + s);
            float c = Mathf.PerlinNoise(u * f + s, (v - 1) * f + s), d = Mathf.PerlinNoise((u - 1) * f + s, (v - 1) * f + s);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        // Nieve: ondulaciones de viento (sastrugi) suaves, sombras azuladas en los huecos y algún destello.
        static Texture2D TexNieve()
        {
            var t = new Texture2D(N, N, TextureFormat.RGB24, false);
            var r = new System.Random(55);
            var claro = new Color(0.90f, 0.93f, 0.97f); var hueco = new Color(0.66f, 0.75f, 0.89f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float dist = Tile(u, v, 3f, 11f) * 1.6f;
                    float onda = Mathf.Sin((v * 9f + dist) * Mathf.PI * 2f) * 0.5f + 0.5f;   // 9 ondas por baldosa
                    float k = Mathf.Lerp(onda, Tile(u, v, 12f, 3f), 0.35f);
                    var c = Color.Lerp(hueco, claro, Mathf.SmoothStep(0.15f, 0.85f, k));
                    if (r.NextDouble() < 0.0025) c = Color.white * 1.08f;
                    t.SetPixel(x, y, c);
                }
            t.Apply(); return t;
        }

        // Hielo glaciar: azul pálido con vetas y grietas finas más oscuras.
        static Texture2D TexHielo()
        {
            var t = new Texture2D(N, N, TextureFormat.RGB24, false);
            var a = new Color(0.62f, 0.78f, 0.92f); var b = new Color(0.84f, 0.92f, 0.98f); var grieta = new Color(0.30f, 0.45f, 0.62f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float baseK = Tile(u, v, 4f, 7f) * 0.6f + Tile(u, v, 16f, 2f) * 0.4f;
                    var c = Color.Lerp(a, b, baseK);
                    float w = Tile(u, v, 6f, 19f) * 2.2f;
                    float linea = Mathf.Abs(Mathf.Sin((u * 5f + w) * Mathf.PI * 2f));      // grietas transversales
                    if (linea < 0.035f) c = Color.Lerp(grieta, c, linea / 0.035f);
                    t.SetPixel(x, y, c);
                }
            t.Apply(); return t;
        }

        // Roca andina pintada: gris cálido con vetas y manchas de liquen claro (más luminosa que la original,
        // que con el contraste del post-procesado quedaba casi negra).
        static Texture2D TexRoca()
        {
            var t = new Texture2D(N, N, TextureFormat.RGB24, false);
            var osc = new Color(0.40f, 0.38f, 0.36f); var cla = new Color(0.60f, 0.57f, 0.52f); var liquen = new Color(0.70f, 0.68f, 0.50f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float k = Tile(u, v, 5f, 31f) * 0.55f + Tile(u, v, 20f, 13f) * 0.45f;
                    float veta = Mathf.Abs(Mathf.Sin((v * 7f + Tile(u, v, 3f, 5f) * 2f) * Mathf.PI * 2f));
                    var c = Color.Lerp(osc, cla, Mathf.SmoothStep(0.2f, 0.8f, k));
                    if (veta < 0.06f) c *= 0.82f;
                    float l = Tile(u, v, 9f, 47f);
                    if (l > 0.66f) c = Color.Lerp(c, liquen, Mathf.InverseLerp(0.66f, 0.8f, l) * 0.6f);
                    t.SetPixel(x, y, c);
                }
            t.Apply(); return t;
        }

        static Texture2D Guardar(Texture2D tex, string ruta)
        {
            File.WriteAllBytes(Path.GetFullPath(ruta), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        static GameObject Raiz(Scene s, string nombre)
        {
            foreach (var go in s.GetRootGameObjects()) if (go.name == nombre) return go;
            return null;
        }

        static Light Sol(Scene s)
        {
            foreach (var go in s.GetRootGameObjects())
                foreach (var l in go.GetComponentsInChildren<Light>(true))
                    if (l.type == LightType.Directional && !go.name.EndsWith(MARCA)) return l;
            return null;
        }
    }
}
