using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using P = Guardianes.EditorTools.CrearPruebaArteHolotna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Terreno estilizado solo para Carlos_ArtTest.
    /// Terreno_Puna.asset lo comparten Zona1_Puna y los sandboxes, así que aquí se trabaja sobre una
    /// COPIA exclusiva (mismas alturas y colisiones) con 6 capas nuevas:
    ///   paja de puna · puna verde oliva · tierra ocre · sendero · roca (Holotna Ground02) · suelo húmedo (Holotna Ground03).
    /// Repetible: reutiliza la copia y sus recursos (mismos GUID). Otro menú vuelve al terreno original para comparar.
    /// </summary>
    public static class CrearTerrenoPrueba
    {
        const string DIR = "Assets/_Proyecto/Ambientacion/PruebaArte/Terreno";
        const string ORIGINAL = "Assets/_Proyecto/Ambientacion/Puna/Terreno_Puna.asset";
        const string ORIGINAL_MAT = "Assets/_Proyecto/Ambientacion/Puna/Terreno_Puna_Mat.mat";
        const string COPIA = DIR + "/Terreno_ArtTest.asset";
        const string HOLOTNA_MISC = "Assets/Holotna/Mountain/Misc/";
        const int SPLAT = 1024; // ~1 m por texel: borde del sendero más nítido

        [MenuItem("Guardianes/Arte/★ Mejorar terreno de la prueba (copia exclusiva)", priority = 3)]
        public static void Mejorar()
        {
            var escena = AbrirPrueba();
            if (!escena.IsValid()) return;
            var t = P.BuscarTerreno();
            if (t == null || t.terrainData == null) { Aviso("La escena no tiene terreno."); return; }

            Carpeta(DIR);
            string actual = AssetDatabase.GetAssetPath(t.terrainData);
            if (actual != COPIA)
            {
                if (actual != ORIGINAL)
                {
                    Aviso("El terreno usa '" + actual + "', no Terreno_Puna. No se modificó nada.");
                    return;
                }
                if (AssetDatabase.LoadAssetAtPath<TerrainData>(COPIA) == null && !AssetDatabase.CopyAsset(ORIGINAL, COPIA))
                {
                    Aviso("No se pudo copiar Terreno_Puna."); return;
                }
            }
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(COPIA);
            if (td == null) { Aviso("No se encontró la copia del terreno."); return; }
            Asignar(t, td, MaterialTerreno());

            // ---------- capas
            var capas = new[]
            {
                Capa("Puna_Paja", TexPaja(), 6f, Vector4.one, 0.02f),
                Capa("Puna_Verde", TexVerde(), 6f, Vector4.one, 0.02f),
                Capa("Tierra_Ocre", TexOcre(), 7f, Vector4.one, 0.03f),
                Capa("Sendero", TexSendero(), 3f, Vector4.one, 0.05f),
                CapaHolotna("Roca", "Ground02.png", 8f, new Vector4(1.15f, 1.0f, 0.82f, 1f), 0.08f),
                CapaHolotna("Suelo_Humedo", "Ground03.png", 5f, new Vector4(0.98f, 1.06f, 0.92f, 1f), 0.25f),
            };
            if (System.Array.IndexOf(capas, null) >= 0) { Aviso("Falta alguna textura de Holotna (Ground02/Ground03)."); return; }
            td.terrainLayers = capas;
            td.alphamapResolution = SPLAT;

            Pintar(t, td, escena);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Debug.Log("[Terreno prueba] Terreno exclusivo de Carlos_ArtTest pintado con 6 capas (" + SPLAT + "²).");
            Aviso("Terreno de la prueba actualizado (copia exclusiva, 6 capas).\n\nPara comparar: Guardianes → Arte → Terreno de la prueba: volver al original.");
        }

        [MenuItem("Guardianes/Arte/Terreno de la prueba: volver al original", priority = 4)]
        public static void VolverOriginal()
        {
            var escena = AbrirPrueba();
            if (!escena.IsValid()) return;
            var t = P.BuscarTerreno();
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(ORIGINAL);
            if (t == null || td == null) { Aviso("No se encontró el terreno original."); return; }
            Asignar(t, td, AssetDatabase.LoadAssetAtPath<Material>(ORIGINAL_MAT));
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Aviso("Carlos_ArtTest vuelve a usar Terreno_Puna original. La copia se conserva: el menú ★ la vuelve a aplicar.");
        }

        static Scene AbrirPrueba()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(P.PRUEBA) == null)
            {
                Aviso("No existe Carlos_ArtTest."); return default;
            }
            var escena = SceneManager.GetActiveScene();
            if (escena.path == P.PRUEBA) return escena;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return default;
            return EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
        }

        static void Asignar(Terrain t, TerrainData td, Material mat)
        {
            Undo.RecordObject(t, "Terreno prueba");
            t.terrainData = td;
            var col = t.GetComponent<TerrainCollider>();
            if (col != null) { Undo.RecordObject(col, "Terreno prueba"); col.terrainData = td; }
            if (mat != null) t.materialTemplate = mat;
            t.basemapDistance = 600f;
            EditorUtility.SetDirty(t);
        }

        // ------------------------------------------------------------------ pintura
        static void Pintar(Terrain t, TerrainData td, Scene escena)
        {
            int R = td.alphamapResolution, L = td.alphamapLayers;
            var am = new float[R, R, L];
            Vector3 o = t.transform.position, s = td.size;

            // puntos de apoyo: rocas Holotna (suelo rocoso y ocre alrededor) y queñuales (suelo más verde)
            var rocas = new List<Vector2>();
            var holotna = P.BuscarRaiz(escena, P.RAIZ);
            if (holotna != null)
                foreach (Transform g in holotna.transform.GetComponentsInChildren<Transform>(true))
                    if (g.parent != null && (g.parent.name.StartsWith("Rocas_") || g.parent.name.StartsWith("Piedras_")))
                        rocas.Add(new Vector2(g.position.x, g.position.z));
            var quenuales = new List<Vector2>();
            var flora = P.BuscarRaiz(escena, "=== FLORA ANDINA (prueba) ===");
            if (flora != null)
                foreach (var mr in flora.GetComponentsInChildren<MeshRenderer>(true))
                    if (mr.name.StartsWith("Quenual_")) quenuales.Add(new Vector2(mr.transform.position.x, mr.transform.position.z));

            for (int zi = 0; zi < R; zi++)
            {
                if (zi % 64 == 0) EditorUtility.DisplayProgressBar("Terreno de la prueba", "Pintando capas…", zi / (float)R);
                for (int xi = 0; xi < R; xi++)
                {
                    float u = xi / (float)(R - 1), v = zi / (float)(R - 1);
                    float x = o.x + u * s.x, z = o.z + v * s.z;
                    var p = new Vector2(x, z);
                    float pend = td.GetSteepness(u, v);

                    // sendero: marrón, bordes con algo de ruido pero siempre continuo
                    float ds = P.DistSendero(p) + (Mathf.PerlinNoise(x * 0.25f + 3f, z * 0.25f + 8f) - 0.5f) * 0.7f;
                    float camino = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.3f, 2.4f, ds));

                    // roca: pendiente fuerte cortada por ruido + base de las rocas Holotna
                    float rotura = Mathf.PerlinNoise(x * 0.05f + 40f, z * 0.05f + 11f);
                    float roca = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(23f, 33f, pend + (rotura - 0.5f) * 8f));
                    float cerca = Cercania(p, rocas, 1.6f);
                    roca = Mathf.Max(roca, cerca * 0.85f);

                    // zona húmeda: orilla irregular de la laguna y pocos charcos de bofedal en zonas planas
                    float dl = Vector2.Distance(p, P.LAGO) / (1f + 0.2f * (Mathf.PerlinNoise(x * 0.03f, z * 0.03f) - 0.5f));
                    float humedo = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(P.LAGO_R * 0.95f, P.LAGO_R * 1.7f, dl));
                    float charco = Mathf.Clamp01((Mathf.PerlinNoise(x * 0.018f + 7f, z * 0.018f + 9f) - 0.74f) * 5f) * (1f - Mathf.InverseLerp(4f, 10f, pend));
                    humedo = Mathf.Max(humedo, charco * 0.75f);

                    // ocre: pocas manchas grandes, transición entre pasto y roca, anillo alrededor de rocas y borde del sendero
                    float manchas = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.66f, 0.8f, Mathf.PerlinNoise(x * 0.011f + 21f, z * 0.011f + 2f)));
                    float talud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 23f, pend)) * (0.55f + 0.45f * rotura);
                    float bordeCamino = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.2f, 3.8f, ds))) * 0.45f;
                    float ocre = Mathf.Max(Mathf.Max(manchas * 0.8f, talud), Mathf.Max(Cercania(p, rocas, 3.5f) * 0.6f, bordeCamino));

                    // verde oliva: variación amplia de la puna (no manchitas), más cerca del agua y bajo los queñuales
                    float macro = Fbm(x * 0.005f + 13f, z * 0.005f + 5f);
                    float verde = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.68f, macro)) * 0.75f;
                    verde = Mathf.Max(verde, (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(P.LAGO_R * 1.4f, P.LAGO_R * 2.6f, dl))) * 0.6f);
                    verde = Mathf.Max(verde, Cercania(p, quenuales, 4f) * 0.7f);

                    // prioridad: sendero > roca > húmedo > ocre > verde > paja
                    float resto = 1f - camino;
                    float wRoca = resto * roca; resto *= 1f - roca;
                    float wHum = resto * humedo; resto *= 1f - humedo;
                    float wOcre = resto * ocre; resto *= 1f - ocre;
                    float wVerde = resto * verde; resto *= 1f - verde;
                    am[zi, xi, 0] = resto;
                    am[zi, xi, 1] = wVerde;
                    am[zi, xi, 2] = wOcre;
                    am[zi, xi, 3] = camino;
                    am[zi, xi, 4] = wRoca;
                    am[zi, xi, 5] = wHum;
                }
            }
            EditorUtility.ClearProgressBar();
            td.SetAlphamaps(0, 0, am);
        }

        /// 1 sobre el punto, 0 a la distancia indicada (suave).
        static float Cercania(Vector2 p, List<Vector2> l, float radio)
        {
            float m = 0f, r2 = radio * radio;
            foreach (var q in l)
            {
                float d2 = (q - p).sqrMagnitude;
                if (d2 < r2) m = Mathf.Max(m, 1f - Mathf.Sqrt(d2) / radio);
            }
            return Mathf.SmoothStep(0f, 1f, m);
        }

        static float Fbm(float x, float z)
        {
            float a = 0f, amp = 0.5f, f = 1f;
            for (int i = 0; i < 4; i++) { a += Mathf.PerlinNoise(x * f, z * f) * amp; f *= 2.03f; amp *= 0.5f; }
            return a / 0.9375f;
        }

        // ------------------------------------------------------------------ texturas pintadas (repetibles sin costura)
        const int TX = 512;

        static float N(float u, float v, float fx, float fy, float off)
        {
            float n(float a, float b) => Mathf.PerlinNoise(off + a * fx, off * 1.37f + b * fy);
            float r = Mathf.Lerp(Mathf.Lerp(n(u, v), n(u - 1f, v), u), Mathf.Lerp(n(u, v - 1f), n(u - 1f, v - 1f), u), v);
            return Mathf.Clamp01((r - 0.5f) * 1.6f + 0.5f); // el mezclado periódico baja el contraste
        }

        static float Pintado(float k) => Mathf.Lerp(k, Mathf.Floor(k * 6f) / 6f, 0.45f); // trazos escalonados, estilo a mano

        delegate Color Pixel(float u, float v);

        static Texture2D Generar(Pixel f)
        {
            var t = new Texture2D(TX, TX, TextureFormat.RGB24, true);
            var px = new Color[TX * TX];
            for (int y = 0; y < TX; y++)
                for (int x = 0; x < TX; x++) px[y * TX + x] = f(x / (float)TX, y / (float)TX);
            t.SetPixels(px); t.Apply();
            return t;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        // paja de puna: trazos alargados dorado-pajizo con briznas oscuras y algún toque gris verdoso
        static Texture2D TexPaja() => Generar((u, v) =>
        {
            float w = N(u, v, 3f, 3f, 1f) - 0.5f;
            float trazo = N(u + w * 0.12f, v, 5f, 22f, 4f);
            float grande = N(u, v, 2f, 2f, 9f);
            var c = Color.Lerp(C(0.55f, 0.47f, 0.29f), C(0.78f, 0.68f, 0.44f), Pintado(trazo * 0.65f + grande * 0.35f));
            float gris = N(u, v, 7f, 7f, 17f);
            if (gris > 0.72f) c = Color.Lerp(c, C(0.55f, 0.56f, 0.40f), 0.45f);
            return c;
        });

        // puna verde oliva apagado con briznas pajizas
        static Texture2D TexVerde() => Generar((u, v) =>
        {
            float w = N(u, v, 3f, 3f, 31f) - 0.5f;
            float trazo = N(u + w * 0.1f, v, 6f, 18f, 33f);
            float grande = N(u, v, 2f, 2f, 39f);
            var c = Color.Lerp(C(0.33f, 0.37f, 0.21f), C(0.50f, 0.52f, 0.30f), Pintado(trazo * 0.6f + grande * 0.4f));
            if (N(u, v, 9f, 9f, 47f) > 0.74f) c = Color.Lerp(c, C(0.70f, 0.62f, 0.40f), 0.5f);
            return c;
        });

        // tierra ocre: tonos cálidos con vetas y granos
        static Texture2D TexOcre() => Generar((u, v) =>
        {
            float a = N(u, v, 3f, 3f, 51f), b = N(u, v, 10f, 10f, 57f);
            var c = Color.Lerp(C(0.50f, 0.35f, 0.20f), C(0.74f, 0.54f, 0.31f), Pintado(a * 0.6f + b * 0.4f));
            float g = N(u, v, 40f, 40f, 63f);
            if (g > 0.78f) c *= 0.82f; else if (g < 0.2f) c = Color.Lerp(c, C(0.80f, 0.66f, 0.46f), 0.4f);
            c.a = 1f; return c;
        });

        // sendero: tierra marrón compactada con piedrecitas
        static Texture2D TexSendero() => Generar((u, v) =>
        {
            float a = N(u, v, 4f, 4f, 71f), b = N(u, v, 14f, 6f, 77f);
            var c = Color.Lerp(C(0.36f, 0.26f, 0.17f), C(0.50f, 0.38f, 0.25f), Pintado(a * 0.55f + b * 0.45f));
            float g = N(u, v, 48f, 48f, 83f);
            if (g > 0.8f) c = Color.Lerp(c, C(0.66f, 0.59f, 0.50f), 0.7f);      // piedrecita clara
            else if (g < 0.16f) c = Color.Lerp(c, C(0.24f, 0.18f, 0.13f), 0.6f); // grano oscuro
            c.a = 1f; return c;
        });

        // ------------------------------------------------------------------ recursos
        static TerrainLayer Capa(string nombre, Texture2D tex, float tam, Vector4 tinte, float liso)
        {
            string ruta = DIR + "/" + nombre + ".png";
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.sRGBTexture = true; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true;
            imp.alphaSource = TextureImporterAlphaSource.None;
            imp.SaveAndReimport();
            return GuardarCapa(nombre, AssetDatabase.LoadAssetAtPath<Texture2D>(ruta), tam, tinte, liso);
        }

        static TerrainLayer CapaHolotna(string nombre, string archivo, float tam, Vector4 tinte, float liso)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(HOLOTNA_MISC + archivo);
            return tex == null ? null : GuardarCapa(nombre, tex, tam, tinte, liso); // no se modifica el asset de Holotna
        }

        static TerrainLayer GuardarCapa(string nombre, Texture2D tex, float tam, Vector4 tinte, float liso)
        {
            string ruta = DIR + "/" + nombre + ".terrainlayer";
            var capa = AssetDatabase.LoadAssetAtPath<TerrainLayer>(ruta);
            if (capa == null) { capa = new TerrainLayer(); AssetDatabase.CreateAsset(capa, ruta); }
            capa.diffuseTexture = tex;
            capa.tileSize = new Vector2(tam, tam);
            capa.diffuseRemapMin = Vector4.zero;
            capa.diffuseRemapMax = tinte;
            capa.metallic = 0f;
            capa.smoothness = liso;
            EditorUtility.SetDirty(capa);
            return capa;
        }

        static Material MaterialTerreno()
        {
            string ruta = DIR + "/Terreno_ArtTest_Mat.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (sh == null) return null;
            m = new Material(sh) { name = "Terreno_ArtTest_Mat" };
            AssetDatabase.CreateAsset(m, ruta);
            return m;
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        static void Aviso(string msg) => EditorUtility.DisplayDialog("Terreno de la prueba", msg, "OK");
    }
}
