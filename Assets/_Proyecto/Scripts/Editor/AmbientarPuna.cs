using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Guardianes.Ambiente;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Arma la ambientación de la Zona 1 – Puna (≈4 400 m s. n. m.) al pie del nevado
    /// Huaytapallana: terreno ondulado, ichu, laguna con bofedal, rocas con líquenes,
    /// queñuales, apachetas, sendero hacia el nevado, cordillera con glaciar al fondo,
    /// cielo de altura, niebla y viento. Se puede rearmar las veces que quieras.
    /// </summary>
    public static class AmbientarPuna
    {
        const string RAIZ = "=== PUNA (generado) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/Puna";
        const float TAM = 1000f, ALTO = 220f;
        const int RES = 513, SPLAT = 512;
        static readonly Vector2 LAGO = new Vector2(-90f, 60f);
        const float LAGO_R = 55f;
        static readonly Vector2[] SENDERO =
        {
            new Vector2(140, -300), new Vector2(95, -200), new Vector2(70, -90), new Vector2(40, 0),
            new Vector2(55, 90), new Vector2(20, 200), new Vector2(0, 330)
        };
        static float h0Lago, nivelAgua;

        // ------------------------------------------------------------------ menú
        [MenuItem("Guardianes/Ambientación/★ Armar Puna (escena actual)", priority = 1)]
        public static void Armar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (!escena.name.StartsWith("Jhovani") && !escena.name.StartsWith("Zona1"))
            {
                if (!EditorUtility.DisplayDialog("Ambientar Puna",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para Jhovani_Sandbox o Zona1_Puna. ¿Continuar igual?",
                    "Sí", "Cancelar")) return;
            }
            try
            {
                EditorUtility.DisplayProgressBar("Puna", "Preparando carpetas…", 0.05f);
                Carpeta(DIR);
                var viejo = GameObject.Find(RAIZ);
                if (viejo != null) Object.DestroyImmediate(viejo);
                var raiz = new GameObject(RAIZ);

                // ---------- materiales
                EditorUtility.DisplayProgressBar("Puna", "Materiales…", 0.1f);
                var mIchu = new[] {
                    Mat("Ichu_Dorado", new Color(0.78f, 0.66f, 0.38f), 0.15f),
                    Mat("Ichu_Paja",   new Color(0.70f, 0.60f, 0.40f), 0.15f),
                    Mat("Ichu_Verdoso",new Color(0.62f, 0.60f, 0.36f), 0.15f) };
                var mRoca = Mat("Roca_Andesita", new Color(0.40f, 0.39f, 0.38f), 0.2f);
                var mLiquen = Mat("Roca_Liquen", new Color(0.52f, 0.52f, 0.38f), 0.15f);
                var mTronco = Mat("Quenua_Corteza", new Color(0.50f, 0.25f, 0.16f), 0.1f);
                var mHoja = Mat("Quenua_Hojas", new Color(0.24f, 0.33f, 0.20f), 0.1f);
                var mNieve = Mat("Nevado_Nieve", new Color(0.95f, 0.97f, 1.0f), 0.35f);
                var mRocaN = Mat("Nevado_Roca", new Color(0.30f, 0.28f, 0.28f), 0.15f);
                var mAgua = Mat("Laguna_Agua", new Color(0.09f, 0.27f, 0.36f), 0.93f);
                var mLejos = Mat("Altiplano_Lejano", new Color(0.55f, 0.48f, 0.32f), 0.05f);
                var mPiedraA = Mat("Apacheta_Piedra", new Color(0.47f, 0.45f, 0.42f), 0.15f);

                // ---------- terreno
                EditorUtility.DisplayProgressBar("Puna", "Terreno…", 0.2f);
                var terreno = CrearTerreno(raiz.transform);

                // ---------- laguna
                EditorUtility.DisplayProgressBar("Puna", "Laguna…", 0.45f);
                var agua = new GameObject("Laguna");
                agua.transform.SetParent(raiz.transform);
                agua.transform.position = new Vector3(LAGO.x, nivelAgua, LAGO.y);
                agua.AddComponent<MeshFilter>().sharedMesh = Guardar(Disco(LAGO_R * 1.4f, 64), "Malla_Laguna");
                var mrA = agua.AddComponent<MeshRenderer>(); mrA.sharedMaterial = mAgua; mrA.shadowCastingMode = ShadowCastingMode.Off;

                // ---------- altiplano lejano (tapa el vacío fuera del terreno)
                var lejos = new GameObject("Altiplano_Lejano");
                lejos.transform.SetParent(raiz.transform);
                lejos.transform.position = new Vector3(0, 38f, 0);
                lejos.AddComponent<MeshFilter>().sharedMesh = Guardar(Disco(4000f, 48), "Malla_Altiplano");
                var mrL = lejos.AddComponent<MeshRenderer>(); mrL.sharedMaterial = mLejos; mrL.shadowCastingMode = ShadowCastingMode.Off;

                // ---------- ichu
                EditorUtility.DisplayProgressBar("Puna", "Ichu…", 0.55f);
                var ichu = new GameObject("Ichu (se genera al cargar)");
                ichu.transform.SetParent(raiz.transform);
                var ic = ichu.AddComponent<IchuPuna>();
                ic.terreno = terreno; ic.lagoCentro = LAGO; ic.lagoRadio = LAGO_R; ic.sendero = SENDERO; ic.tonos = mIchu;
                ic.Generar();

                var r = new System.Random(7);

                // ---------- rocas
                EditorUtility.DisplayProgressBar("Puna", "Rocas…", 0.65f);
                var gRocas = Grupo(raiz.transform, "Rocas");
                var mallasRoca = new Mesh[6];
                for (int i = 0; i < 6; i++) mallasRoca[i] = Guardar(MallaRoca(r), "Malla_Roca_" + i);
                int puestas = 0;
                for (int tries = 0; tries < 2000 && puestas < 180; tries++)
                {
                    var p = new Vector2(Rf(r, -330, 330), Rf(r, -330, 330));
                    if (Vector2.Distance(p, LAGO) < LAGO_R * 1.2f || DistSendero(p) < 4f) continue;
                    float pend = Pendiente(terreno, p);
                    if (pend < 12f && r.NextDouble() < 0.55) continue; // más rocas en las laderas
                    float s = Mathf.Pow((float)r.NextDouble(), 2.2f) * 3.2f + 0.35f;
                    var go = Pieza(gRocas, "Roca", mallasRoca[r.Next(6)], r.NextDouble() < 0.35 ? mLiquen : mRoca);
                    go.transform.position = Suelo(terreno, p) - Vector3.up * 0.18f * s;
                    go.transform.rotation = Quaternion.Euler(Rf(r, -8, 8), Rf(r, 0, 360), Rf(r, -8, 8));
                    go.transform.localScale = Vector3.one * s;
                    if (s > 1.2f) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                    puestas++;
                }

                // ---------- queñuales (Polylepis)
                EditorUtility.DisplayProgressBar("Puna", "Queñuales…", 0.72f);
                var gQ = Grupo(raiz.transform, "Quenuales");
                var mallasQ = new Mesh[5];
                for (int i = 0; i < 5; i++) mallasQ[i] = Guardar(MallaQuenua(r), "Malla_Quenua_" + i);
                Vector2[] bosques = { new Vector2(230, 140), new Vector2(-240, -120), new Vector2(-190, 255), new Vector2(250, -170) };
                foreach (var c in bosques)
                {
                    for (int i = 0; i < 11; i++)
                    {
                        var p = c + new Vector2(Rf(r, -38, 38), Rf(r, -38, 38));
                        if (Vector2.Distance(p, LAGO) < LAGO_R * 1.3f || DistSendero(p) < 5f) continue;
                        var go = new GameObject("Quenua");
                        go.transform.SetParent(gQ);
                        go.AddComponent<MeshFilter>().sharedMesh = mallasQ[r.Next(5)];
                        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { mTronco, mHoja };
                        go.transform.position = Suelo(terreno, p) - Vector3.up * 0.1f;
                        go.transform.rotation = Quaternion.Euler(0, Rf(r, 0, 360), 0);
                        go.transform.localScale = Vector3.one * Rf(r, 0.8f, 1.35f);
                        var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.3f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
                    }
                }

                // ---------- apachetas (montículos de piedra de los caminantes andinos)
                var gA = Grupo(raiz.transform, "Apachetas");
                int[] tramos = { 1, 3, 5 };
                foreach (int t in tramos)
                {
                    var a = SENDERO[t]; var b = SENDERO[t + 1];
                    var lado = new Vector2(-(b - a).y, (b - a).x).normalized * 3.2f;
                    var p = a + lado;
                    var apa = new GameObject("Apacheta"); apa.transform.SetParent(gA);
                    apa.transform.position = Suelo(terreno, p);
                    float y = 0f; float esc = 0.75f;
                    int piedras = 5 + r.Next(3);
                    for (int i = 0; i < piedras; i++)
                    {
                        var pi = Pieza(apa.transform, "Piedra", mallasRoca[r.Next(6)], mPiedraA);
                        pi.transform.localPosition = new Vector3(Rf(r, -0.05f, 0.05f), y + 0.12f * esc, Rf(r, -0.05f, 0.05f));
                        pi.transform.localRotation = Quaternion.Euler(Rf(r, -6, 6), Rf(r, 0, 360), Rf(r, -6, 6));
                        pi.transform.localScale = new Vector3(esc, esc * 0.42f, esc);
                        y += esc * 0.33f; esc *= 0.82f;
                    }
                    apa.AddComponent<CapsuleCollider>().height = 2f;
                }

                // ---------- cordillera del Huaytapallana
                EditorUtility.DisplayProgressBar("Puna", "Cordillera del Huaytapallana…", 0.8f);
                var gC = Grupo(raiz.transform, "Cordillera_Huaytapallana");
                Vector4[] picos = {
                    new Vector4(0, 1750, 820, 700), new Vector4(-520, 1600, 640, 560), new Vector4(480, 1680, 700, 600),
                    new Vector4(-1050, 1850, 560, 600), new Vector4(1000, 1900, 600, 650), new Vector4(-1500, 1500, 420, 520),
                    new Vector4(1500, 1550, 450, 520), new Vector4(250, 2300, 700, 700), new Vector4(-300, 2250, 650, 650) };
                for (int i = 0; i < picos.Length; i++)
                {
                    var pk = picos[i];
                    var go = new GameObject(i == 0 ? "Nevado_Huaytapallana" : "Pico_" + i);
                    go.transform.SetParent(gC);
                    go.transform.position = new Vector3(pk.x, 0, pk.y);
                    go.AddComponent<MeshFilter>().sharedMesh = Guardar(MallaNevado(r, pk.z, pk.w), "Malla_Nevado_" + i);
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { mRocaN, mNieve };
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }

                // ---------- inicio del jugador, cielo, luz, cámara, viento
                EditorUtility.DisplayProgressBar("Puna", "Cielo, luz y cámara…", 0.9f);
                var inicio = new GameObject("Inicio_Jugador"); inicio.transform.SetParent(raiz.transform);
                inicio.transform.position = Suelo(terreno, SENDERO[0]) + Vector3.up * 0.1f;
                var mira = new Vector3(0, 300, 1750) - inicio.transform.position; mira.y = 0;
                inicio.transform.rotation = Quaternion.LookRotation(mira);

                Cielo();
                Luz();
                var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
                if (cam != null)
                {
                    cam.transform.position = inicio.transform.position + Vector3.up * 1.7f;
                    cam.transform.LookAt(new Vector3(0, 260, 1750));
                    cam.farClipPlane = 6000f; cam.nearClipPlane = 0.1f;
                    if (cam.GetComponent<CamaraLibre>() == null) cam.gameObject.AddComponent<CamaraLibre>();
                }
                var viento = new GameObject("Viento_Puna"); viento.transform.SetParent(raiz.transform);
                viento.AddComponent<AudioSource>(); viento.AddComponent<VientoPuna>();

                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                AssetDatabase.SaveAssets();
                Debug.Log("[Puna] Ambientación lista: terreno 1 km², " + puestas + " rocas, laguna, queñuales, apachetas y cordillera.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Guardianes/Ambientación/📷 Capturas de la Puna", priority = 2)]
        public static void Capturas()
        {
            var t = Terrain.activeTerrain;
            if (t == null) { Debug.LogWarning("[Puna] No hay terreno en la escena."); return; }
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/Capturas"));
            Directory.CreateDirectory(dir);
            Vector3 S(Vector2 p, float alto) => new Vector3(p.x, t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y + alto, p.y);
            Foto(dir, "01_inicio", S(SENDERO[0], 1.7f), new Vector3(0, 260, 1750));
            Foto(dir, "02_laguna", S(LAGO + new Vector2(80, -90), 4f), new Vector3(-250, 160, 1700));
            Foto(dir, "03_aerea", new Vector3(320, 230, -470), new Vector3(0, 30, 120));
            Foto(dir, "04_ichu", S(new Vector2(75, -120), 1.0f), S(new Vector2(20, -40), 0.5f));
            Foto(dir, "05_quenual", S(new Vector2(200, 95), 2.5f), S(new Vector2(235, 145), 2f));
            Debug.Log("[Puna] Capturas guardadas en " + dir);
        }

        internal static void Foto(string dir, string nombre, Vector3 pos, Vector3 mirar)
        {
            var go = new GameObject("_camFoto"); go.hideFlags = HideFlags.HideAndDontSave;
            var c = go.AddComponent<Camera>();
            c.transform.position = pos; c.transform.LookAt(mirar);
            c.fieldOfView = 60; c.nearClipPlane = 0.1f; c.farClipPlane = 6000f; c.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(1280, 720, 24);
            c.targetTexture = rt; c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = prev; c.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ terreno
        internal static float Fbm(float x, float z, int o)
        {
            float s = 0, a = 1, f = 1, n = 0;
            for (int i = 0; i < o; i++) { s += a * (Mathf.PerlinNoise(x * f + 100 + i * 17, z * f + 50 + i * 31) * 2 - 1); n += a; a *= 0.5f; f *= 2; }
            return s / n;
        }

        static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
        static float DistSendero(Vector2 p)
        {
            float m = 1e9f;
            for (int i = 0; i < SENDERO.Length - 1; i++) m = Mathf.Min(m, DistSeg(p, SENDERO[i], SENDERO[i + 1]));
            return m + (Mathf.PerlinNoise(p.x * 0.05f, p.y * 0.05f) - 0.5f) * 1.6f;
        }

        static float AlturaNatural(float x, float z)
        {
            float h = 22f + Fbm(x * 0.004f, z * 0.004f, 4) * 14f + Mathf.PerlinNoise(x * 0.0012f + 50, z * 0.0012f + 20) * 18f;
            h += Mathf.Clamp01((z + 100f) / 600f) * 22f;                         // sube hacia el nevado
            float bx = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float borde = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(330f, 500f, bx));
            h += borde * (60f + Fbm(x * 0.01f, z * 0.01f, 3) * 35f);              // cerros que cierran el valle
            return h;
        }

        static float DistLago(float x, float z)
        {
            var d = new Vector2(x, z) - LAGO;
            float ang = Mathf.Atan2(d.y, d.x);
            float irr = 1f + 0.22f * (Mathf.PerlinNoise(Mathf.Cos(ang) * 1.3f + 3f, Mathf.Sin(ang) * 1.3f + 5f) - 0.5f);
            return d.magnitude / irr;
        }

        static float Altura(float x, float z)
        {
            float h = AlturaNatural(x, z);
            float d = DistLago(x, z);
            if (d < LAGO_R) h = h0Lago - 1.6f - 4.5f * (1f - d / LAGO_R);
            else if (d < LAGO_R * 1.25f) h = Mathf.Lerp(h0Lago - 1.6f, h0Lago + 0.3f, (d - LAGO_R) / (LAGO_R * 0.25f));
            else h = Mathf.Lerp(h0Lago + 0.3f, h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LAGO_R * 1.25f, LAGO_R * 2.8f, d)));
            float ds = DistSendero(new Vector2(x, z));
            h -= 0.35f * (1f - Mathf.SmoothStep(0, 1, ds / 3.5f));
            return h;
        }

        static Terrain CrearTerreno(Transform padre)
        {
            h0Lago = AlturaNatural(LAGO.x, LAGO.y);
            nivelAgua = h0Lago - 0.9f;

            // Si el terreno ya existe se reutiliza (no se borra) para mantener su GUID
            // y no desconectar las escenas que lo referencian.
            string ruta = DIR + "/Terreno_Puna.asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(ruta);
            bool nuevo = td == null;
            if (nuevo) td = new TerrainData();
            td.heightmapResolution = RES;
            td.size = new Vector3(TAM, ALTO, TAM);
            if (nuevo) AssetDatabase.CreateAsset(td, ruta);
            var hs = new float[RES, RES];
            for (int zi = 0; zi < RES; zi++)
                for (int xi = 0; xi < RES; xi++)
                {
                    float x = xi / (float)(RES - 1) * TAM - TAM / 2;
                    float z = zi / (float)(RES - 1) * TAM - TAM / 2;
                    hs[zi, xi] = Mathf.Clamp01(Altura(x, z) / ALTO);
                }
            td.SetHeights(0, 0, hs);

            // capas de textura generadas por código
            var capas = new[] {
                Capa("Puna_Ichu",    new Color(0.66f, 0.56f, 0.34f), new Color(0.80f, 0.70f, 0.45f), true),
                Capa("Puna_Bofedal", new Color(0.24f, 0.36f, 0.16f), new Color(0.36f, 0.46f, 0.22f), false),
                Capa("Puna_Tierra",  new Color(0.38f, 0.30f, 0.22f), new Color(0.50f, 0.40f, 0.30f), false),
                Capa("Puna_Roca",    new Color(0.36f, 0.35f, 0.34f), new Color(0.52f, 0.50f, 0.47f), false) };
            td.terrainLayers = capas;
            td.alphamapResolution = SPLAT;
            var am = new float[SPLAT, SPLAT, 4];
            for (int zi = 0; zi < SPLAT; zi++)
                for (int xi = 0; xi < SPLAT; xi++)
                {
                    float u = xi / (float)(SPLAT - 1), v = zi / (float)(SPLAT - 1);
                    float x = u * TAM - TAM / 2, z = v * TAM - TAM / 2;
                    float pend = td.GetSteepness(u, v);
                    float roca = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(20f, 34f, pend));
                    float dl = DistLago(x, z);
                    float bof = (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LAGO_R * 0.95f, LAGO_R * 2.3f, dl)));
                    bof = Mathf.Max(bof, Mathf.Clamp01((Mathf.PerlinNoise(x * 0.02f + 7, z * 0.02f + 9) - 0.72f) * 4f) * 0.8f);
                    float ds = DistSendero(new Vector2(x, z));
                    float tierra = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.5f, 3.6f, ds));
                    tierra = Mathf.Max(tierra, Mathf.Clamp01((Mathf.PerlinNoise(x * 0.03f + 21, z * 0.03f + 2) - 0.75f) * 3f));
                    float ichu = 1f;
                    float w0 = ichu * (1 - roca) * (1 - bof) * (1 - tierra);
                    float w1 = bof * (1 - roca) * (1 - tierra);
                    float w2 = tierra * (1 - roca);
                    float w3 = roca;
                    float sum = w0 + w1 + w2 + w3 + 1e-5f;
                    am[zi, xi, 0] = w0 / sum; am[zi, xi, 1] = w1 / sum; am[zi, xi, 2] = w2 / sum; am[zi, xi, 3] = w3 / sum;
                }
            td.SetAlphamaps(0, 0, am);

            EditorUtility.SetDirty(td);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terreno_Puna";
            go.transform.SetParent(padre);
            go.transform.position = new Vector3(-TAM / 2, 0, -TAM / 2);
            var t = go.GetComponent<Terrain>();
            var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (sh != null)
            {
                var m = new Material(sh) { name = "Terreno_Puna_Mat" };
                t.materialTemplate = GuardarMat(m, "Terreno_Puna_Mat");
            }
            t.drawInstanced = true;
            t.heightmapPixelError = 4;
            t.basemapDistance = 400;
            return t;
        }

        static TerrainLayer Capa(string nombre, Color a, Color b, bool vetas)
        {
            int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
            var rr = new System.Random(nombre.GetHashCode());
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    float k = Tile(u, v, 6f) * 0.65f + Tile(u, v, 18f) * 0.35f;
                    if (vetas) k = k * 0.5f + Tile(u * 1f, v * 1f, 40f) * 0.5f;
                    float g = 0.9f + (float)rr.NextDouble() * 0.2f;
                    px[y * n + x] = Color.Lerp(a, b, k) * g;
                }
            tex.SetPixels(px); tex.Apply();
            string ruta = DIR + "/" + nombre + ".png";
            File.WriteAllBytes(Path.GetFullPath(ruta), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
            var cargada = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            var capa = new TerrainLayer { diffuseTexture = cargada, tileSize = new Vector2(7, 7), smoothness = 0.05f };
            string rc = DIR + "/" + nombre + ".terrainlayer";
            return Reutilizar(capa, rc);
        }

        internal static float Tile(float u, float v, float s)
        {
            float N(float x, float y) => Mathf.PerlinNoise(x * s + 13.1f, y * s + 7.7f);
            return N(u, v) * (1 - u) * (1 - v) + N(u - 1, v) * u * (1 - v) + N(u, v - 1) * (1 - u) * v + N(u - 1, v - 1) * u * v;
        }

        // ------------------------------------------------------------------ cielo y luz
        static void Cielo()
        {
            var sh = Shader.Find("Skybox/Procedural");
            if (sh != null)
            {
                var sky = new Material(sh) { name = "Cielo_Puna" };
                sky.SetFloat("_SunSize", 0.035f);
                sky.SetFloat("_AtmosphereThickness", 0.6f);
                sky.SetColor("_SkyTint", new Color(0.38f, 0.52f, 0.78f));
                sky.SetColor("_GroundColor", new Color(0.55f, 0.50f, 0.40f));
                sky.SetFloat("_Exposure", 1.25f);
                RenderSettings.skybox = GuardarMat(sky, "Cielo_Puna");
            }
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.00042f;
            RenderSettings.fogColor = new Color(0.70f, 0.79f, 0.90f);
            DynamicGI.UpdateEnvironment();
        }

        static void Luz()
        {
            Light sol = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sol = l; break; }
            if (sol == null) { sol = new GameObject("Sol").AddComponent<Light>(); sol.type = LightType.Directional; }
            sol.transform.rotation = Quaternion.Euler(42f, 18f, 0f);   // ilumina la cara sur del nevado
            sol.color = new Color(1f, 0.97f, 0.92f);
            sol.intensity = 1.35f;
            sol.shadows = LightShadows.Soft;
            RenderSettings.sun = sol;
        }

        // ------------------------------------------------------------------ mallas
        internal static Mesh Plana(List<Vector3> pos, List<int>[] sub)
        {
            var v = new List<Vector3>(); var subs = new List<int>[sub.Length];
            for (int s = 0; s < sub.Length; s++)
            {
                subs[s] = new List<int>();
                for (int i = 0; i < sub[s].Count; i++) { subs[s].Add(v.Count); v.Add(pos[sub[s][i]]); }
            }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.subMeshCount = sub.Length;
            for (int s = 0; s < sub.Length; s++) m.SetTriangles(subs[s], s);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        internal static void Icosaedro(List<Vector3> v, List<int> t, Vector3 c, Vector3 esc, System.Random r, float ruido)
        {
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] b = { new Vector3(-1,g,0),new Vector3(1,g,0),new Vector3(-1,-g,0),new Vector3(1,-g,0),new Vector3(0,-1,g),new Vector3(0,1,g),
                            new Vector3(0,-1,-g),new Vector3(0,1,-g),new Vector3(g,0,-1),new Vector3(g,0,1),new Vector3(-g,0,-1),new Vector3(-g,0,1) };
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                        3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            int i0 = v.Count;
            foreach (var p in b)
            {
                var q = p.normalized * (1f - ruido + 2f * ruido * (float)r.NextDouble());
                v.Add(c + Vector3.Scale(q, esc));
            }
            foreach (var i in f) t.Add(i0 + i);
        }

        internal static Mesh MallaRoca(System.Random r)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Icosaedro(v, t, new Vector3(0, 0.25f, 0), new Vector3(Rf(r, 0.9f, 1.3f), Rf(r, 0.5f, 0.75f), Rf(r, 0.8f, 1.1f)) * 0.5f, r, 0.25f);
            var m = Plana(v, new[] { t }); m.name = "Roca"; return m;
        }

        internal static void Prisma(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, float ra, float rb)
        {
            var eje = (b - a).normalized;
            var u = Vector3.Cross(eje, Mathf.Abs(eje.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var w = Vector3.Cross(eje, u);
            int lados = 6, i0 = v.Count;
            for (int i = 0; i < lados; i++)
            {
                float an = i / (float)lados * Mathf.PI * 2;
                var d = u * Mathf.Cos(an) + w * Mathf.Sin(an);
                v.Add(a + d * ra); v.Add(b + d * rb);
            }
            for (int i = 0; i < lados; i++)
            {
                int j = (i + 1) % lados;
                int a0 = i0 + i * 2, b0 = a0 + 1, a1 = i0 + j * 2, b1 = a1 + 1;
                t.Add(a0); t.Add(a1); t.Add(b0);
                t.Add(a1); t.Add(b1); t.Add(b0);
            }
        }

        static Mesh MallaQuenua(System.Random r)
        {
            var v = new List<Vector3>(); var tt = new List<int>(); var th = new List<int>();
            Vector3 p0 = Vector3.zero;
            Vector3 p1 = new Vector3(Rf(r, -0.4f, 0.4f), 1.3f, Rf(r, -0.4f, 0.4f));
            Vector3 p2 = p1 + new Vector3(Rf(r, -0.6f, 0.6f), 1.1f, Rf(r, -0.6f, 0.6f));
            Prisma(v, tt, p0, p1, 0.28f, 0.2f);
            Prisma(v, tt, p1, p2, 0.2f, 0.12f);
            var copas = new List<Vector3> { p2 + Vector3.up * 0.5f };
            int ramas = 2 + r.Next(2);
            for (int i = 0; i < ramas; i++)
            {
                float an = (float)(r.NextDouble() * Mathf.PI * 2);
                var fin = p1 + new Vector3(Mathf.Cos(an) * 1.3f, Rf(r, 0.7f, 1.3f), Mathf.Sin(an) * 1.3f);
                Prisma(v, tt, p1, fin, 0.12f, 0.07f);
                copas.Add(fin + Vector3.up * 0.3f);
            }
            foreach (var c in copas)
                Icosaedro(v, th, c, new Vector3(Rf(r, 0.9f, 1.3f), Rf(r, 0.6f, 0.85f), Rf(r, 0.9f, 1.3f)), r, 0.22f);
            var m = Plana(v, new[] { tt, th }); m.name = "Quenua"; return m;
        }

        internal static Mesh MallaNevado(System.Random r, float H, float R)
        {
            int an = 36, rings = 12;
            float sem = (float)r.NextDouble() * 100f;
            var v = new List<Vector3>(); var roca = new List<int>(); var nieve = new List<int>();
            Vector3 P(int ring, int s)
            {
                s = ((s % an) + an) % an;
                if (ring == 0) return new Vector3(0, H, 0);
                float t = ring / (float)rings, ang = s / (float)an * Mathf.PI * 2;
                float ruido = Mathf.PerlinNoise(sem + Mathf.Cos(ang) * 1.6f, sem + Mathf.Sin(ang) * 1.6f + t * 2.2f);
                float rad = R * t * (0.7f + 0.6f * ruido);
                float h = ring == rings ? -60f : H * Mathf.Pow(1 - t, 1.3f) * (0.82f + 0.36f * Mathf.PerlinNoise(sem + ang * 2.3f, t * 3.1f));
                return new Vector3(Mathf.Cos(ang) * rad, h, Mathf.Sin(ang) * rad);
            }
            int Idx(Vector3 p) { v.Add(p); return v.Count - 1; }
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                var cen = (a + b + c) / 3f;
                float ang = Mathf.Atan2(cen.z, cen.x);
                float linea = H * (0.50f + 0.14f * (Mathf.PerlinNoise(sem * 2f + Mathf.Cos(ang) * 2f, Mathf.Sin(ang) * 2f) - 0.5f) * 2f);
                var lista = cen.y > linea ? nieve : roca;
                lista.Add(Idx(a)); lista.Add(Idx(b)); lista.Add(Idx(c));
            }
            for (int s = 0; s < an; s++) Tri(P(0, 0), P(1, s + 1), P(1, s));
            for (int ring = 1; ring < rings; ring++)
                for (int s = 0; s < an; s++)
                {
                    var a = P(ring, s); var b = P(ring, s + 1); var c = P(ring + 1, s); var d = P(ring + 1, s + 1);
                    Tri(a, b, c); Tri(b, d, c);
                }
            var m = new Mesh { indexFormat = IndexFormat.UInt32, name = "Nevado" };
            m.SetVertices(v); m.subMeshCount = 2; m.SetTriangles(roca, 0); m.SetTriangles(nieve, 1);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        internal static Mesh Disco(float radio, int seg)
        {
            var v = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2; v.Add(new Vector3(Mathf.Cos(a) * radio, 0, Mathf.Sin(a) * radio)); }
            for (int i = 1; i <= seg; i++) { t.Add(0); t.Add(i + 1); t.Add(i); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ utilidades
        internal static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static Vector3 Suelo(Terrain t, Vector2 p)
        {
            var w = new Vector3(p.x, 0, p.y);
            return new Vector3(p.x, t.SampleHeight(w) + t.transform.position.y, p.y);
        }

        static float Pendiente(Terrain t, Vector2 p)
        {
            var tp = t.transform.position; var s = t.terrainData.size;
            return t.terrainData.GetSteepness((p.x - tp.x) / s.x, (p.y - tp.z) / s.z);
        }

        static Transform Grupo(Transform padre, string nombre)
        {
            var g = new GameObject(nombre); g.transform.SetParent(padre); return g.transform;
        }

        static GameObject Pieza(Transform padre, string nombre, Mesh malla, Material mat)
        {
            var go = new GameObject(nombre); go.transform.SetParent(padre);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static Material Mat(string nombre, Color c, float liso)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(sh) { name = nombre };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", liso);
            m.SetFloat("_Metallic", 0f);
            return GuardarMat(m, nombre);
        }

        static Material GuardarMat(Material m, string nombre)
        {
            string ruta = DIR + "/" + nombre + ".mat";
            return Reutilizar(m, ruta);
        }

        static Mesh Guardar(Mesh m, string nombre)
        {
            string ruta = DIR + "/Mallas/" + nombre + ".asset";
            Carpeta(DIR + "/Mallas");
            m.name = nombre;
            return Reutilizar(m, ruta);
        }

        // Si el asset ya existe se sobrescribe con los datos del recién generado
        // (mismo GUID, las escenas y prefabs no se desconectan); si no, se crea.
        static T Reutilizar<T>(T nuevo, string ruta) where T : Object
        {
            var existente = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (existente == null)
            {
                AssetDatabase.DeleteAsset(ruta);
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
            var partes = ruta.Split('/');
            string actual = partes[0];
            for (int i = 1; i < partes.Length; i++)
            {
                string sig = actual + "/" + partes[i];
                if (!AssetDatabase.IsValidFolder(sig)) AssetDatabase.CreateFolder(actual, partes[i]);
                actual = sig;
            }
        }
    }
}
