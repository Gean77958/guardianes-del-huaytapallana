using System.IO;
using UnityEditor;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Prepara los assets descargados de Poly Haven (CC0) y el relieve real del Huaytapallana:
    /// importación correcta (mapas normales, cielos HDR como cubemap, relieve sin compresión),
    /// texturas realistas en las capas del terreno de las tres zonas, materiales de cielo y de rocas.
    /// </summary>
    public static class ArmarRealismo
    {
        const string Base = "Assets/_Proyecto/Terceros/PolyHaven";

        [MenuItem("Guardianes/Arte/Aplicar realismo (Poly Haven + relieve real)")]
        public static void Aplicar()
        {
            Importadores();
            Capas();
            Cielos();
            MaterialesRocas();
            Hielos();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Realismo] Texturas, cielos y rocas de Poly Haven aplicados; relieve real listo en Resources.");
        }

        // ------------------------------------------------------------------ importación
        static void Importadores()
        {
            foreach (var guid in AssetDatabase.FindAssets("", new[] { Base }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;
                bool cambio = false;
                string n = Path.GetFileName(p).ToLowerInvariant();
                if (n.Contains("_nor_gl") && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; cambio = true; }
                if (n.EndsWith(".hdr") && ti.textureShape != TextureImporterShape.TextureCube)
                {
                    ti.textureShape = TextureImporterShape.TextureCube; ti.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
                    ti.maxTextureSize = 2048; cambio = true;
                }
                if (n.Contains("dem"))
                {
                    ti.isReadable = true; ti.sRGBTexture = false; ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None;
                    ti.textureCompression = TextureImporterCompression.Uncompressed; ti.filterMode = FilterMode.Point; ti.maxTextureSize = 2048;
                    ti.wrapMode = TextureWrapMode.Clamp; cambio = true;
                }
                if (n.Contains("_diff_")) { if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; cambio = true; } }
                if (cambio) ti.SaveAndReimport();
            }
        }

        static Texture2D T(string nombre) => AssetDatabase.LoadAssetAtPath<Texture2D>(Base + "/Texturas/ph_" + nombre + "_2k.jpg");

        // ------------------------------------------------------------------ capas del terreno
        static void Capas()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:TerrainLayer", new[] { "Assets/_Proyecto/Ambientacion" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var capa = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
                if (capa == null) continue;
                string n = capa.name.ToLowerInvariant();
                string tex; float tile; Vector4 tinte = Vector4.one;
                if (n.Contains("sendero")) { tex = "rocky_trail"; tile = 4f; }
                else if (n.Contains("nieve")) { tex = "snow_02"; tile = 7f; }
                else if (n.Contains("hielo")) { tex = "snow_02"; tile = 9f; tinte = new Vector4(0.82f, 0.93f, 1.05f, 1f); }
                else if (n.Contains("roca")) { tex = "gray_rocks"; tile = 22f; }   // roca andina gris, piedras grandes (a 10 m parecía empedrado)
                else if (n.Contains("bofedal") || n.Contains("humedo")) { tex = "mossy_rock"; tile = 6f; tinte = new Vector4(0.85f, 1f, 0.8f, 1f); }
                else if (n.Contains("ichu") || n.Contains("pajonal") || n.Contains("paja")) { tex = "withered_grass"; tile = 6f; }
                else if (n.Contains("pasto") || n.Contains("verde")) { tex = "sparse_grass"; tile = 6f; }
                else if (n.Contains("tierra") || n.Contains("grava") || n.Contains("morrena") || n.Contains("detritos") || n.Contains("ocre")) { tex = "rocky_terrain_02"; tile = 8f; }
                else continue;
                var dif = T(tex + "_diff"); var nor = T(tex + "_nor_gl");
                if (dif == null) { Debug.LogWarning("[Realismo] Falta la textura " + tex); continue; }
                Undo.RecordObject(capa, "Realismo");
                capa.diffuseTexture = dif; capa.normalMapTexture = nor; capa.normalScale = 1f;
                capa.tileSize = new Vector2(tile, tile); capa.diffuseRemapMax = tinte; capa.smoothness = 0.05f; capa.metallic = 0f;
                EditorUtility.SetDirty(capa);
            }
        }

        // ------------------------------------------------------------------ cielos HDR
        static void Cielos()
        {
            Directory.CreateDirectory(Base + "/Resources");
            Cielo("ph_kloofendal_48d_partly_cloudy_puresky_2k", "Cielo_Despejado", 1.05f);
            Cielo("ph_kloofendal_overcast_puresky_2k", "Cielo_Nublado", 1.15f);
        }
        static void Cielo(string hdr, string nombre, float exposicion)
        {
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Base + "/Cielos/" + hdr + ".hdr");
            if (cube == null) { Debug.LogWarning("[Realismo] No se pudo cargar el cielo " + hdr); return; }
            string ruta = Base + "/Resources/" + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Skybox/Cubemap")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetTexture("_Tex", cube); m.SetFloat("_Exposure", exposicion); m.SetFloat("_Rotation", 0f);
            EditorUtility.SetDirty(m);
        }

        // ------------------------------------------------------------------ hielo del glaciar con relieve
        static void Hielos()
        {
            var nor = T("snow_02_nor_gl"); var dif = T("snow_02_diff");
            foreach (var guid in AssetDatabase.FindAssets("t:Material Hielo_", new[] { "Assets/_Proyecto/Ambientacion" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || !m.HasProperty("_BumpMap")) continue;
                Undo.RecordObject(m, "Realismo hielo");
                if (dif != null) { m.SetTexture("_BaseMap", dif); m.SetTextureScale("_BaseMap", new Vector2(0.35f, 0.35f)); }
                if (nor != null) { m.SetTexture("_BumpMap", nor); m.SetFloat("_BumpScale", 0.8f); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Smoothness", m.name.Contains("Azul") ? 0.82f : 0.7f);
                EditorUtility.SetDirty(m);
            }
        }

        // ------------------------------------------------------------------ materiales de las rocas
        static void MaterialesRocas()
        {
            string dir = Base + "/Resources/PH_Materiales";
            Directory.CreateDirectory(dir);
            foreach (var carpeta in Directory.GetDirectories(Base + "/Resources/PH_Modelos"))
            {
                string id = Path.GetFileName(carpeta);
                var dif = AssetDatabase.LoadAssetAtPath<Texture2D>(carpeta + "/textures/" + id + "_diff_1k.jpg");
                var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(carpeta + "/textures/" + id + "_nor_gl_1k.exr");
                if (dif == null) continue;
                string ruta = dir + "/PH_" + id + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
                m.SetTexture("_BaseMap", dif);
                if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
                m.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(m);
            }
        }
    }
}
