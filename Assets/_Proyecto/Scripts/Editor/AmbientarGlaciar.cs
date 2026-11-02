using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Guardianes.Ambiente;
using Guardianes.Recorrido;
using P = Guardianes.EditorTools.AmbientarPuna;
using L = Guardianes.EditorTools.AmbientarLaderas;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Zona 3 – Glaciar: la lengua de hielo del Huaytapallana. Terreno de nieve y hielo con afloramientos de roca,
    /// laguna Lasuntay al pie de un frente de hielo que se desprende, grietas transversales marcadas con banderines
    /// rojos (hay que pasar por el hueco que deja el sendero), banderines naranjas que guían, cartel de área cerrada,
    /// mirador final sobre una cresta de roca, nieve cayendo y la cumbre al fondo. Repetible (semilla fija).
    /// </summary>
    public static class AmbientarGlaciar
    {
        internal const string RAIZ = "=== GLACIAR (generado) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/Glaciar";
        const float TAM = 1000f, ALTO = 360f;
        const int RES = 513, SPLAT = 512;

        internal static readonly Vector2 LAGO = new Vector2(-250f, -90f);
        internal const float LAGO_R = 78f;
        internal static readonly Vector2 MIRADOR = new Vector2(70f, 400f);
        internal static readonly Vector2[] SENDERO =
        {
            new Vector2(40, -460), new Vector2(60, -360), new Vector2(20, -260), new Vector2(70, -160), new Vector2(30, -60),
            new Vector2(80, 40), new Vector2(40, 140), new Vector2(90, 240), new Vector2(60, 330), new Vector2(70, 392)
        };
        // z de cada fila de grietas (cruzan el valle de este a oeste)
        internal static readonly float[] FILAS = { -210f, -110f, -10f, 90f, 190f, 285f };
        static float h0Lago, nivelAgua;

        [MenuItem("Guardianes/Ambientación/★ Armar Glaciar – Zona 3 (escena actual)", priority = 5)]
        public static void ArmarMenu()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (!escena.name.StartsWith("Zona3") && !escena.name.StartsWith("Jhovani"))
            {
                if (!EditorUtility.DisplayDialog("Ambientar Glaciar", "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para Zona3_Glaciar. ¿Continuar igual?", "Sí", "Cancelar")) return;
            }
            Armar();
        }

        public static void Armar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            try
            {
                EditorUtility.DisplayProgressBar("Glaciar", "Preparando…", 0.05f);
                ArmarRecorridoPuna.Carpeta(DIR + "/Mallas");
                var viejo = GameObject.Find(RAIZ); if (viejo != null) Object.DestroyImmediate(viejo);
                var raiz = new GameObject(RAIZ);

                var mRoca = Mat("Roca_Oscura", new Color(0.27f, 0.26f, 0.27f), 0.2f);
                var mRocaN = Mat("Roca_Nevada", new Color(0.83f, 0.86f, 0.9f), 0.3f);
                var mHielo = Mat("Hielo_Glaciar", new Color(0.80f, 0.90f, 0.97f), 0.75f);
                var mHieloAzul = Mat("Hielo_Azul", new Color(0.50f, 0.72f, 0.90f), 0.85f);
                var mGrieta = Mat("Grieta_Fondo", new Color(0.06f, 0.16f, 0.32f), 0.6f);
                var mAgua = Mat("Laguna_Lasuntay", new Color(0.26f, 0.52f, 0.60f), 0.93f);
                var mNieve = Mat("Nevado_Nieve", new Color(0.95f, 0.97f, 1.0f), 0.35f);
                var mPalo = Mat("Banderin_Palo", new Color(0.3f, 0.3f, 0.32f), 0.2f);
                var mRojo = Mat("Banderin_Rojo", new Color(0.85f, 0.12f, 0.1f), 0.2f);
                var mNaranja = Mat("Banderin_Naranja", new Color(1f, 0.55f, 0.1f), 0.2f);
                var mMadera = Mat("Cartel_Madera", new Color(0.45f, 0.32f, 0.20f), 0.1f);
                var mPiedra = Mat("Mirador_Piedra", new Color(0.46f, 0.44f, 0.42f), 0.15f);
                var mLejos = Mat("Valle_Nevado", new Color(0.78f, 0.82f, 0.88f), 0.1f);

                EditorUtility.DisplayProgressBar("Glaciar", "Terreno de hielo y roca…", 0.2f);
                var t = CrearTerreno(raiz.transform);

                // laguna Lasuntay
                var agua = new GameObject("Laguna_Lasuntay"); agua.transform.SetParent(raiz.transform);
                agua.transform.position = new Vector3(LAGO.x, nivelAgua, LAGO.y);
                agua.AddComponent<MeshFilter>().sharedMesh = Guardar(P.Disco(LAGO_R * 1.18f, 72), "Malla_Laguna");
                var mrA = agua.AddComponent<MeshRenderer>(); mrA.sharedMaterial = mAgua; mrA.shadowCastingMode = ShadowCastingMode.Off;
                var lejos = new GameObject("Valle_Lejano"); lejos.transform.SetParent(raiz.transform);
                lejos.transform.position = new Vector3(0, 30f, 0);
                lejos.AddComponent<MeshFilter>().sharedMesh = Guardar(P.Disco(4000f, 48), "Malla_Valle");
                var mrL = lejos.AddComponent<MeshRenderer>(); mrL.sharedMaterial = mLejos; mrL.shadowCastingMode = ShadowCastingMode.Off;

                var r = new System.Random(23);
                var mallasRoca = new Mesh[6]; for (int i = 0; i < 6; i++) mallasRoca[i] = Guardar(P.MallaRoca(r), "Malla_Roca_" + i);
                var mallasHielo = new Mesh[4]; for (int i = 0; i < 4; i++) mallasHielo[i] = Guardar(Bloque(r), "Malla_Hielo_" + i);

                // rocas (nunataks y morrena junto a la laguna)
                EditorUtility.DisplayProgressBar("Glaciar", "Rocas…", 0.4f);
                var gR = Grupo(raiz.transform, "Rocas");
                int puestas = 0;
                for (int k = 0; k < 6000 && puestas < 380; k++)
                {
                    var p = new Vector2(P.Rf(r, -440, 440), P.Rf(r, -460, 450));
                    if (DistLago(p) < LAGO_R * 1.1f || L.DistPoli(p, SENDERO) < 5f) continue;
                    float pend = Pendiente(t, p);
                    float cercaLago = Mathf.InverseLerp(LAGO_R * 2.2f, LAGO_R * 1.1f, DistLago(p));
                    float prob = 0.05f + Mathf.InverseLerp(14f, 30f, pend) * 0.7f + cercaLago * 0.6f + Nunatak(p) * 0.8f;
                    if (r.NextDouble() > prob) continue;
                    float s = Mathf.Pow((float)r.NextDouble(), 2f) * 3.4f + 0.4f;
                    var go = Pieza(gR, "Roca", mallasRoca[r.Next(6)], r.NextDouble() < 0.35 ? mRocaN : mRoca);
                    go.transform.position = Suelo(t, p) - Vector3.up * 0.2f * s;
                    go.transform.rotation = Quaternion.Euler(P.Rf(r, -10, 10), P.Rf(r, 0, 360), P.Rf(r, -10, 10));
                    go.transform.localScale = Vector3.one * s;
                    if (s > 1.3f) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                    puestas++;
                }

                // frente de hielo sobre la laguna + desprendimientos
                EditorUtility.DisplayProgressBar("Glaciar", "Frente de hielo y laguna…", 0.5f);
                var gF = Grupo(raiz.transform, "Frente_Lasuntay");
                for (float a = 25f; a <= 155f; a += 5f)
                {
                    var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                    var p = LAGO + d * LAGO_R * P.Rf(r, 1.02f, 1.12f);
                    float s = P.Rf(r, 4f, 9f);
                    var go = Pieza(gF, "Serac", mallasHielo[r.Next(4)], r.NextDouble() < 0.4 ? mHieloAzul : mHielo);
                    go.transform.position = new Vector3(p.x, Mathf.Max(nivelAgua, t.SampleHeight(new Vector3(p.x, 0, p.y))) - s * 0.2f, p.y);
                    go.transform.rotation = Quaternion.Euler(P.Rf(r, -10, 10), P.Rf(r, 0, 360), P.Rf(r, -10, 10));
                    go.transform.localScale = new Vector3(s, s * P.Rf(r, 1.1f, 1.8f), s);
                }
                var des = new GameObject("Desprendimientos"); des.transform.SetParent(raiz.transform);
                des.transform.position = new Vector3(LAGO.x, nivelAgua + 16f, LAGO.y + LAGO_R * 1.05f);
                des.transform.rotation = Quaternion.identity;
                var dp = des.AddComponent<Desprendimiento>(); dp.malla = mallasHielo[0]; dp.material = mHielo; dp.ancho = LAGO_R * 1.2f; dp.empuje = new Vector3(0f, 1f, -7f);
                var tem = Grupo(raiz.transform, "Tempanos");
                for (int i = 0; i < 12; i++)
                {
                    var p = LAGO + Random2(r) * LAGO_R * 0.8f; float s = P.Rf(r, 0.8f, 2.6f);
                    var go = Pieza(tem, "Tempano", mallasHielo[r.Next(4)], i % 3 == 0 ? mHieloAzul : mHielo);
                    go.transform.position = new Vector3(p.x, nivelAgua - s * 0.15f, p.y);
                    go.transform.rotation = Quaternion.Euler(0, P.Rf(r, 0, 360), 0); go.transform.localScale = new Vector3(s * 1.4f, s * 0.5f, s);
                }

                // grietas: en cada fila, una a cada lado del sendero; el hueco del sendero es el paso seguro
                EditorUtility.DisplayProgressBar("Glaciar", "Grietas y banderines…", 0.6f);
                var gG = Grupo(raiz.transform, "Grietas");
                var mallaG = Guardar(Grieta(), "Malla_Grieta");
                int nG = 0;
                foreach (float z in FILAS)
                {
                    float xs = XSendero(z);
                    float paso = 7f + (float)r.NextDouble() * 3f;
                    float[] centros = { xs - paso - 22f, xs + paso + 22f, xs - paso - 75f, xs + paso + 75f };
                    for (int i = 0; i < centros.Length; i++)
                    {
                        if (i >= 2 && r.NextDouble() < 0.4) continue;
                        float largo = i < 2 ? 22f : P.Rf(r, 16f, 26f);
                        var c = new Vector2(centros[i], z + P.Rf(r, -6f, 6f));
                        if (DistLago(c) < LAGO_R * 1.6f) continue;
                        var g = new GameObject("Grieta_" + (++nG)); g.transform.SetParent(gG);
                        g.transform.position = Suelo(t, c) + Vector3.up * 0.03f;
                        g.transform.rotation = Quaternion.Euler(0, 90f + P.Rf(r, -12f, 12f), 0);   // eje largo = local Z → este-oeste
                        var vis = Pieza(g.transform, "Fondo", mallaG, mGrieta);
                        vis.transform.localScale = new Vector3(3f, 1f, largo * 2f);
                        var gr = g.AddComponent<Grieta>(); gr.medioTamano = new Vector3(1.4f, 4f, largo);
                        for (int lado = -1; lado <= 1; lado += 2)
                            Banderin(g.transform, t, g.transform.TransformPoint(new Vector3(0, 0, lado * (largo + 1.2f))), mPalo, mRojo);
                    }
                }
                // banderines naranjas que marcan el sendero
                var gB = Grupo(raiz.transform, "Banderines_Sendero");
                float tot = L.Largo(SENDERO);
                for (float s = 15f; s < tot - 10f; s += 24f)
                {
                    var c = L.EnPoli(SENDERO, s, out var dir);
                    var p = c + new Vector2(dir.y, -dir.x) * ((int)(s / 24f) % 2 == 0 ? 2.8f : -2.8f);
                    Banderin(gB, t, Suelo(t, p), mPalo, mNaranja);
                }

                // cartel de área cerrada
                var ini = SENDERO[0]; var d0 = (SENDERO[1] - SENDERO[0]).normalized;
                Cartel(raiz.transform, t, "Cartel_Cerrado", "ÁREA CERRADA DESDE 2025\nSOLO INVESTIGACIÓN", ini + d0 * 14f + new Vector2(d0.y, -d0.x) * 4.5f, d0, mMadera);

                // mirador final
                EditorUtility.DisplayProgressBar("Glaciar", "Mirador…", 0.75f);
                var mir = new GameObject("Mirador_Final"); mir.transform.SetParent(raiz.transform);
                mir.transform.position = Suelo(t, MIRADOR);
                var plat = ArmarRecorridoPuna.Pieza(mir.transform, PrimitiveType.Cylinder, "Plataforma", new Vector3(0, -0.7f, 0), new Vector3(10f, 1.1f, 10f), mPiedra, true);
                for (int i = 0; i < 5; i++)
                {
                    var pi = Pieza(mir.transform, "Apacheta", mallasRoca[i % 6], mPiedra);
                    pi.transform.localPosition = new Vector3(3.2f, 0.35f + i * 0.28f, 2.6f);
                    pi.transform.localScale = new Vector3(0.9f - i * 0.13f, 0.4f, 0.9f - i * 0.13f);
                    pi.transform.localRotation = Quaternion.Euler(0, i * 47f, 0);
                }
                mir.AddComponent<FinalJuego>();

                // macizo con la cumbre del Huaytapallana (5 557 m) al fondo
                EditorUtility.DisplayProgressBar("Glaciar", "Cumbre del Huaytapallana…", 0.85f);
                var gC = Grupo(raiz.transform, "Cumbre_Huaytapallana");
                Vector4[] picos = { new Vector4(60, 1050, 900, 650), new Vector4(-650, 950, 700, 560), new Vector4(700, 980, 760, 600),
                                    new Vector4(-1200, 600, 600, 600), new Vector4(1200, 650, 640, 620), new Vector4(-1100, -500, 420, 520), new Vector4(1150, -450, 450, 520) };
                for (int i = 0; i < picos.Length; i++)
                {
                    var pk = picos[i];
                    var go = new GameObject(i == 0 ? "Nevado_Huaytapallana" : "Pico_" + i); go.transform.SetParent(gC);
                    go.transform.position = new Vector3(pk.x, 80f, pk.y);
                    go.AddComponent<MeshFilter>().sharedMesh = Guardar(P.MallaNevado(r, pk.z, pk.w), "Malla_Nevado_" + i);
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { mRoca, mNieve }; mr.shadowCastingMode = ShadowCastingMode.Off;
                }

                // inicio, cielo, luz, cámara, nieve y viento
                EditorUtility.DisplayProgressBar("Glaciar", "Cielo, nieve y cámara…", 0.92f);
                var inicio = new GameObject("Inicio_Jugador"); inicio.transform.SetParent(raiz.transform);
                inicio.transform.position = Suelo(t, SENDERO[0]) + Vector3.up * 0.1f;
                inicio.transform.rotation = Quaternion.LookRotation(new Vector3(d0.x, 0, d0.y));
                Cielo(); Luz();
                var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
                if (cam == null)
                {
                    var gc = new GameObject("Main Camera"); try { gc.tag = "MainCamera"; } catch { }
                    cam = gc.AddComponent<Camera>(); gc.AddComponent<AudioListener>();
                }
                cam.transform.position = inicio.transform.position + Vector3.up * 1.7f;
                cam.transform.LookAt(new Vector3(60, 400, 1050));
                cam.farClipPlane = 6000f; cam.nearClipPlane = 0.1f;
                if (cam.GetComponent<CamaraLibre>() == null) cam.gameObject.AddComponent<CamaraLibre>();
                var nieve = new GameObject("Nieve_Cayendo"); nieve.transform.SetParent(raiz.transform);
                nieve.AddComponent<NieveCayendo>().material = MatParticula();
                var viento = new GameObject("Viento_Glaciar"); viento.transform.SetParent(raiz.transform);
                viento.AddComponent<AudioSource>(); var vp = viento.AddComponent<VientoPuna>(); vp.volumen = 0.55f; vp.semilla = 17;

                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                AssetDatabase.SaveAssets();
                Debug.Log("[Glaciar] Listo: hielo, " + puestas + " rocas, laguna Lasuntay con desprendimientos, " + nG + " grietas, banderines, mirador y cumbre.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Guardianes/Ambientación/📷 Capturas del Glaciar", priority = 6)]
        public static void Capturas()
        {
            var t = Terrain.activeTerrain; if (t == null) return;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/Capturas"));
            Directory.CreateDirectory(dir);
            Vector3 S(Vector2 p, float a) => new Vector3(p.x, t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y + a, p.y);
            P.Foto(dir, "G01_inicio", S(SENDERO[0] + new Vector2(-4, -10), 3.2f), S(new Vector2(60, 300), 40f));
            P.Foto(dir, "G02_aerea", new Vector3(320, 420, -620), S(new Vector2(0, 0), 0f));
            P.Foto(dir, "G03_laguna", S(LAGO + new Vector2(90, -110), 14f), S(LAGO + new Vector2(0, 50), 5f));
            P.Foto(dir, "G04_grietas", S(new Vector2(XSendero(-150f), -150f), 4f), S(new Vector2(XSendero(-110f), -100f), 0f));
            P.Foto(dir, "G05_mirador", S(MIRADOR + new Vector2(0, -25), 6f), S(MIRADOR, 1f));
            Debug.Log("[Glaciar] Capturas en " + dir);
        }

        // ------------------------------------------------------------------ terreno
        internal static float XSendero(float z)
        {
            for (int i = 0; i < SENDERO.Length - 1; i++)
                if (z >= SENDERO[i].y && z <= SENDERO[i + 1].y)
                    return Mathf.Lerp(SENDERO[i].x, SENDERO[i + 1].x, Mathf.InverseLerp(SENDERO[i].y, SENDERO[i + 1].y, z));
            return SENDERO[SENDERO.Length - 1].x;
        }

        static float DistLago(Vector2 p) => Vector2.Distance(p, LAGO);
        static float DistLago(float x, float z)
        {
            var d = new Vector2(x, z) - LAGO; float ang = Mathf.Atan2(d.y, d.x);
            float irr = 1f + 0.16f * (Mathf.PerlinNoise(Mathf.Cos(ang) * 1.3f + 4f, Mathf.Sin(ang) * 1.3f + 9f) - 0.5f);
            return d.magnitude / irr;
        }

        static float Nunatak(Vector2 p)
        {
            Vector2[] c = { new Vector2(-150, 120), new Vector2(230, -40), new Vector2(260, 280), new Vector2(-110, 330), new Vector2(190, -330) };
            float m = 0; foreach (var q in c) m = Mathf.Max(m, Mathf.Exp(-(p - q).sqrMagnitude / (2f * 38f * 38f))); return m;
        }

        static float AlturaNatural(float x, float z)
        {
            float h = 50f + (z + 500f) / 1000f * 150f;
            h += P.Fbm(x * 0.006f + 11f, z * 0.006f + 3f, 4) * 8f;
            h += P.Fbm(x * 0.04f + 2f, z * 0.04f + 7f, 2) * 0.8f;
            h += Mathf.Pow(Mathf.Abs(x - 30f) / 500f, 2f) * 70f;
            h += Nunatak(new Vector2(x, z)) * 26f;
            h += Mathf.Exp(-(new Vector2(x, z) - MIRADOR).sqrMagnitude / (2f * 45f * 45f)) * 16f;   // cresta del mirador
            float bx = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            h += Mathf.SmoothStep(0, 1, Mathf.InverseLerp(400f, 500f, bx)) * (40f + P.Fbm(x * 0.01f, z * 0.01f, 3) * 20f);
            return h;
        }

        static float Altura(float x, float z)
        {
            float h = AlturaNatural(x, z);
            float d = DistLago(x, z);
            float b = h0Lago - 25f;   // la laguna está en una cubeta más baja
            if (d < LAGO_R) h = b - 1.6f - 8f * (1f - d / LAGO_R);
            else if (d < LAGO_R * 1.25f) h = Mathf.Lerp(b - 1.6f, b + 3f, (d - LAGO_R) / (LAGO_R * 0.25f));
            else h = Mathf.Lerp(b + 3f, h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LAGO_R * 1.25f, LAGO_R * 2.4f, d)));
            h -= 0.25f * (1f - Mathf.SmoothStep(0, 1, L.DistPoli(new Vector2(x, z), SENDERO) / 3f));
            return h;
        }

        static Terrain CrearTerreno(Transform padre)
        {
            h0Lago = AlturaNatural(LAGO.x, LAGO.y);
            nivelAgua = h0Lago - 25f - 0.9f;
            string ruta = DIR + "/Terreno_Glaciar.asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(ruta);
            bool nuevo = td == null; if (nuevo) td = new TerrainData();
            td.heightmapResolution = RES; td.size = new Vector3(TAM, ALTO, TAM);
            if (nuevo) AssetDatabase.CreateAsset(td, ruta);
            var hs = new float[RES, RES];
            for (int zi = 0; zi < RES; zi++)
                for (int xi = 0; xi < RES; xi++)
                {
                    float x = xi / (float)(RES - 1) * TAM - TAM / 2, z = zi / (float)(RES - 1) * TAM - TAM / 2;
                    hs[zi, xi] = Mathf.Clamp01(Altura(x, z) / ALTO);
                }
            td.SetHeights(0, 0, hs);
            td.terrainLayers = new[] {
                Capa("Glaciar_Nieve", new Color(0.88f, 0.91f, 0.95f), new Color(0.98f, 0.99f, 1f)),
                Capa("Glaciar_Hielo", new Color(0.62f, 0.78f, 0.90f), new Color(0.80f, 0.90f, 0.97f)),
                Capa("Glaciar_Roca",  new Color(0.22f, 0.21f, 0.22f), new Color(0.40f, 0.39f, 0.39f)),
                Capa("Glaciar_Morrena", new Color(0.42f, 0.38f, 0.33f), new Color(0.58f, 0.54f, 0.48f)) };
            td.alphamapResolution = SPLAT;
            var am = new float[SPLAT, SPLAT, 4];
            for (int zi = 0; zi < SPLAT; zi++)
                for (int xi = 0; xi < SPLAT; xi++)
                {
                    float u = xi / (float)(SPLAT - 1), v = zi / (float)(SPLAT - 1);
                    float x = u * TAM - TAM / 2, z = v * TAM - TAM / 2;
                    float pend = td.GetSteepness(u, v);
                    float roca = Mathf.Max(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(20f, 32f, pend)), Mathf.Clamp01(Nunatak(new Vector2(x, z)) * 1.6f - 0.4f));
                    float dl = DistLago(x, z);
                    float morr = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LAGO_R * 1.0f, LAGO_R * 1.9f, dl));
                    float hielo = Mathf.Clamp01((Mathf.PerlinNoise(x * 0.012f + 5, z * 0.012f + 1) - 0.45f) * 2.2f) * (1f - Mathf.InverseLerp(250f, 380f, Mathf.Abs(x)));
                    float w2 = roca, w3 = morr * (1 - roca), w1 = hielo * (1 - roca) * (1 - morr), w0 = (1 - hielo) * (1 - roca) * (1 - morr);
                    float sum = w0 + w1 + w2 + w3 + 1e-5f;
                    am[zi, xi, 0] = w0 / sum; am[zi, xi, 1] = w1 / sum; am[zi, xi, 2] = w2 / sum; am[zi, xi, 3] = w3 / sum;
                }
            td.SetAlphamaps(0, 0, am);
            EditorUtility.SetDirty(td);
            var go = Terrain.CreateTerrainGameObject(td); go.name = "Terreno_Glaciar"; go.transform.SetParent(padre);
            go.transform.position = new Vector3(-TAM / 2, 0, -TAM / 2);
            var t = go.GetComponent<Terrain>();
            var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (sh != null) t.materialTemplate = Reutilizar(new Material(sh) { name = "Terreno_Glaciar_Mat" }, DIR + "/Terreno_Glaciar_Mat.mat");
            t.drawInstanced = true; t.heightmapPixelError = 4; t.basemapDistance = 400;
            return t;
        }

        static TerrainLayer Capa(string nombre, Color a, Color b)
        {
            int n = 256; var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
            var rr = new System.Random(nombre.GetHashCode()); var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    float k = P.Tile(u, v, 6f) * 0.55f + P.Tile(u, v, 24f) * 0.45f;
                    px[y * n + x] = Color.Lerp(a, b, k) * (0.93f + (float)rr.NextDouble() * 0.12f);
                }
            tex.SetPixels(px); tex.Apply();
            string ruta = DIR + "/" + nombre + ".png";
            File.WriteAllBytes(Path.GetFullPath(ruta), tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta); imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
            var capa = new TerrainLayer { diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta), tileSize = new Vector2(6, 6), smoothness = 0.2f };
            return Reutilizar(capa, DIR + "/" + nombre + ".terrainlayer");
        }

        // ------------------------------------------------------------------ piezas
        static void Banderin(Transform padre, Terrain t, Vector3 p, Material palo, Material tela)
        {
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            var b = new GameObject("Banderin"); b.transform.SetParent(padre); b.transform.position = p;
            ArmarRecorridoPuna.Pieza(b.transform, PrimitiveType.Cylinder, "Palo", new Vector3(0, 0.9f, 0), new Vector3(0.05f, 0.9f, 0.05f), palo);
            var f = ArmarRecorridoPuna.Pieza(b.transform, PrimitiveType.Cube, "Tela", new Vector3(0.22f, 1.6f, 0), new Vector3(0.42f, 0.28f, 0.02f), tela);
        }

        static void Cartel(Transform padre, Terrain t, string nombre, string texto, Vector2 p, Vector2 mirarHacia, Material madera)
        {
            var c = new GameObject(nombre); c.transform.SetParent(padre);
            c.transform.position = Suelo(t, p);
            c.transform.rotation = Quaternion.LookRotation(new Vector3(-mirarHacia.x, 0, -mirarHacia.y));
            ArmarRecorridoPuna.Pieza(c.transform, PrimitiveType.Cylinder, "Poste_I", new Vector3(-1.1f, 0.9f, 0), new Vector3(0.12f, 0.9f, 0.12f), madera, true);
            ArmarRecorridoPuna.Pieza(c.transform, PrimitiveType.Cylinder, "Poste_D", new Vector3(1.1f, 0.9f, 0), new Vector3(0.12f, 0.9f, 0.12f), madera, true);
            ArmarRecorridoPuna.Pieza(c.transform, PrimitiveType.Cube, "Tabla", new Vector3(0, 1.8f, 0), new Vector3(2.8f, 1f, 0.08f), madera, true);
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (int lado in new[] { -1, 1 })
            {
                var tx = new GameObject("Texto"); tx.transform.SetParent(c.transform, false);
                tx.transform.localPosition = new Vector3(0, 1.8f, 0.05f * lado);
                tx.transform.localRotation = lado < 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                var tm = tx.AddComponent<TextMesh>(); tm.text = texto; tm.font = fuente; tm.fontSize = 64; tm.characterSize = 0.04f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(1f, 0.92f, 0.75f);
                if (fuente != null) tx.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
            }
        }

        static Mesh Grieta()
        {
            // caja baja y oscura con bordes de hielo levantados: se ve como una abertura en la nieve
            var v = new List<Vector3>(); var tri = new List<int>();
            float w = 0.5f, l = 0.5f;
            Vector3[] q = { new Vector3(-w, 0.02f, -l), new Vector3(w, 0.02f, -l), new Vector3(w, 0.02f, l), new Vector3(-w, 0.02f, l) };
            v.AddRange(q); tri.AddRange(new[] { 0, 2, 1, 0, 3, 2 });
            var m = new Mesh { name = "Grieta" }; m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static Mesh Bloque(System.Random r)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            P.Icosaedro(v, t, new Vector3(0, 0.4f, 0), new Vector3(0.55f, 0.7f, 0.5f), r, 0.3f);
            var m = P.Plana(v, new[] { t }); m.name = "Hielo"; return m;
        }

        static Vector2 Random2(System.Random r) { float a = (float)r.NextDouble() * Mathf.PI * 2f; float d = Mathf.Sqrt((float)r.NextDouble()); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; }

        static Material MatParticula()
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = new Material(sh) { name = "Copo_Nieve" };
            m.SetColor("_BaseColor", Color.white);
            var tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            return Reutilizar(m, DIR + "/Copo_Nieve.mat");
        }

        static void Cielo()
        {
            var sh = Shader.Find("Skybox/Procedural");
            if (sh != null)
            {
                var sky = new Material(sh) { name = "Cielo_Glaciar" };
                sky.SetFloat("_SunSize", 0.03f); sky.SetFloat("_AtmosphereThickness", 0.7f);
                sky.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.78f)); sky.SetColor("_GroundColor", new Color(0.8f, 0.82f, 0.86f));
                sky.SetFloat("_Exposure", 1.2f);
                RenderSettings.skybox = Reutilizar(sky, DIR + "/Cielo_Glaciar.mat");
            }
            RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.0011f;
            RenderSettings.fogColor = new Color(0.80f, 0.85f, 0.92f);
            DynamicGI.UpdateEnvironment();
        }

        static void Luz()
        {
            Light sol = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sol = l; break; }
            if (sol == null) { sol = new GameObject("Sol").AddComponent<Light>(); sol.type = LightType.Directional; }
            sol.transform.rotation = Quaternion.Euler(35f, 30f, 0f); sol.color = new Color(0.95f, 0.97f, 1f); sol.intensity = 1.15f; sol.shadows = LightShadows.Soft;
            RenderSettings.sun = sol;
        }

        // ------------------------------------------------------------------ utilidades
        internal static Vector3 Suelo(Terrain t, Vector2 p) { var w = new Vector3(p.x, 0, p.y); return new Vector3(p.x, t.SampleHeight(w) + t.transform.position.y, p.y); }
        static float Pendiente(Terrain t, Vector2 p) { var tp = t.transform.position; var s = t.terrainData.size; return t.terrainData.GetSteepness((p.x - tp.x) / s.x, (p.y - tp.z) / s.z); }
        static Transform Grupo(Transform padre, string n) { var g = new GameObject(n); g.transform.SetParent(padre); return g.transform; }
        static GameObject Pieza(Transform padre, string n, Mesh malla, Material mat)
        {
            var go = new GameObject(n); go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla; go.AddComponent<MeshRenderer>().sharedMaterial = mat; return go;
        }
        static Material Mat(string n, Color c, float liso)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", liso); m.SetFloat("_Metallic", 0f);
            return Reutilizar(m, DIR + "/" + n + ".mat");
        }
        static Mesh Guardar(Mesh m, string n) { m.name = n; return Reutilizar(m, DIR + "/Mallas/" + n + ".asset"); }
        static T Reutilizar<T>(T nuevo, string ruta) where T : Object
        {
            var ex = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (ex == null) { AssetDatabase.DeleteAsset(ruta); AssetDatabase.CreateAsset(nuevo, ruta); return nuevo; }
            string n = ex.name; EditorUtility.CopySerialized(nuevo, ex); ex.name = n; EditorUtility.SetDirty(ex); Object.DestroyImmediate(nuevo); return ex;
        }
    }
}
