using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Guardianes.Ambiente;
using P = Guardianes.EditorTools.AmbientarPuna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Arma la ambientación de la Zona 2 – Laderas: el terreno que el glaciar dejó al retroceder.
    /// Valle en U con morrenas laterales, laguna glaciar represada por un dique de morrena, cauce del
    /// aluvión de 1990, escarpa de la falla del Huaytapallana, canchales, líneas que marcan dónde llegaba
    /// el hielo en 1976 y 2006 (separadas 548 m, a escala) y el frente del glaciar al fondo.
    /// Se puede rearmar las veces que quieras (semilla fija).
    /// </summary>
    public static class AmbientarLaderas
    {
        internal const string RAIZ = "=== LADERAS (generado) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/Laderas";
        const float TAM = 1000f, ALTO = 320f;
        const int RES = 513, SPLAT = 512;

        internal static readonly Vector2 LAGO = new Vector2(-20f, 225f);
        internal const float LAGO_R = 72f;
        internal const float FRENTE_Z = 392f;          // frente actual del hielo (ilustrativo)
        internal const float RETROCESO = 548f;         // 1976 → 2006, frente sobre la laguna Lasuntay (INGEMMET)

        internal static readonly Vector2[] SENDERO =
        {
            new Vector2(60, -450), new Vector2(70, -330), new Vector2(40, -200), new Vector2(55, -80),
            new Vector2(95, 40), new Vector2(110, 150), new Vector2(85, 250), new Vector2(60, 330), new Vector2(30, 392)
        };
        internal static readonly Vector2[] CAUCE =
        {
            new Vector2(-48, 132), new Vector2(-75, 60), new Vector2(-95, -60), new Vector2(-140, -200),
            new Vector2(-170, -330), new Vector2(-190, -520)
        };
        static readonly Vector2[] MORRENA_O = { new Vector2(-150, -130), new Vector2(-142, 40), new Vector2(-128, 180), new Vector2(-122, 340) };
        static readonly Vector2[] MORRENA_E = { new Vector2(172, -150), new Vector2(166, 30), new Vector2(152, 180), new Vector2(138, 340) };

        static float h0Lago, nivelAgua;

        // ------------------------------------------------------------------ menú
        [MenuItem("Guardianes/Ambientación/★ Armar Laderas – Zona 2 (escena actual)", priority = 3)]
        public static void ArmarMenu()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (!escena.name.StartsWith("Zona2") && !escena.name.StartsWith("Jhovani"))
            {
                if (!EditorUtility.DisplayDialog("Ambientar Laderas",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para Zona2_Laderas o Jhovani_Sandbox. ¿Continuar igual?",
                    "Sí", "Cancelar")) return;
            }
            Armar();
        }

        public static void Armar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            try
            {
                EditorUtility.DisplayProgressBar("Laderas", "Preparando…", 0.05f);
                ArmarRecorridoPuna.Carpeta(DIR + "/Mallas");
                var viejo = GameObject.Find(RAIZ);
                if (viejo != null) Object.DestroyImmediate(viejo);
                var raiz = new GameObject(RAIZ);

                // ---------- materiales
                var mRoca = Mat("Roca_Morrena", new Color(0.42f, 0.40f, 0.38f), 0.2f);
                var mRocaClara = Mat("Roca_Pulida", new Color(0.55f, 0.53f, 0.50f), 0.3f);
                var mLiquen = Mat("Roca_Liquen_Naranja", new Color(0.58f, 0.46f, 0.30f), 0.15f);
                var mHielo = Mat("Hielo_Glaciar", new Color(0.80f, 0.90f, 0.97f), 0.75f);
                var mHieloAzul = Mat("Hielo_Azul", new Color(0.55f, 0.75f, 0.90f), 0.85f);
                var mAgua = Mat("Laguna_Glaciar", new Color(0.30f, 0.55f, 0.58f), 0.93f);  // agua turquesa por la "harina de roca"
                var mNieve = Mat("Nevado_Nieve", new Color(0.95f, 0.97f, 1.0f), 0.35f);
                var mRocaN = Mat("Nevado_Roca", new Color(0.30f, 0.28f, 0.28f), 0.15f);
                var mLejos = Mat("Valle_Lejano", new Color(0.50f, 0.45f, 0.33f), 0.05f);
                var mCojin = Mat("Planta_Cojin", new Color(0.26f, 0.38f, 0.18f), 0.1f);
                var mMadera = Mat("Cartel_Madera", new Color(0.45f, 0.32f, 0.20f), 0.1f);
                var mPintura1976 = Mat("Linea_1976", new Color(0.25f, 0.45f, 0.85f), 0.2f);
                var mPintura2006 = Mat("Linea_2006", new Color(0.55f, 0.80f, 1.00f), 0.2f);
                var mIchu = new[] {
                    Mat("Ichu_Seco", new Color(0.72f, 0.62f, 0.40f), 0.15f),
                    Mat("Ichu_Gris", new Color(0.64f, 0.58f, 0.44f), 0.15f),
                    Mat("Ichu_Verde", new Color(0.56f, 0.56f, 0.36f), 0.15f) };

                // ---------- terreno
                EditorUtility.DisplayProgressBar("Laderas", "Terreno (valle glaciar, morrenas, falla, cauce)…", 0.2f);
                var t = CrearTerreno(raiz.transform);

                // ---------- laguna glaciar
                EditorUtility.DisplayProgressBar("Laderas", "Laguna glaciar…", 0.4f);
                var agua = new GameObject("Laguna_Glaciar");
                agua.transform.SetParent(raiz.transform);
                agua.transform.position = new Vector3(LAGO.x, nivelAgua, LAGO.y);
                agua.AddComponent<MeshFilter>().sharedMesh = Guardar(P.Disco(LAGO_R * 1.16f, 72), "Malla_Laguna");
                var mrA = agua.AddComponent<MeshRenderer>(); mrA.sharedMaterial = mAgua; mrA.shadowCastingMode = ShadowCastingMode.Off;

                var lejos = new GameObject("Valle_Lejano");
                lejos.transform.SetParent(raiz.transform);
                lejos.transform.position = new Vector3(0, 18f, 0);
                lejos.AddComponent<MeshFilter>().sharedMesh = Guardar(P.Disco(4000f, 48), "Malla_Valle");
                var mrL = lejos.AddComponent<MeshRenderer>(); mrL.sharedMaterial = mLejos; mrL.shadowCastingMode = ShadowCastingMode.Off;

                var r = new System.Random(11);
                var mallasRoca = new Mesh[6];
                for (int i = 0; i < 6; i++) mallasRoca[i] = Guardar(P.MallaRoca(r), "Malla_Roca_" + i);

                // ---------- ichu (solo en la parte baja: más arriba ya no crece)
                EditorUtility.DisplayProgressBar("Laderas", "Ichu en la parte baja…", 0.5f);
                var ichu = new GameObject("Ichu (se genera al cargar)");
                ichu.transform.SetParent(raiz.transform);
                var ic = ichu.AddComponent<IchuPuna>();
                ic.terreno = t; ic.lagoCentro = LAGO; ic.lagoRadio = LAGO_R; ic.sendero = SENDERO; ic.tonos = mIchu;
                ic.matas = 2600; ic.area = 900f; ic.zMax = -180f; ic.semilla = 21; ic.pendienteMax = 26f;
                ic.Generar();

                // ---------- canchales y rocas de morrena
                EditorUtility.DisplayProgressBar("Laderas", "Rocas y canchales…", 0.58f);
                var gRocas = Grupo(raiz.transform, "Rocas_Canchal");
                int puestas = 0;
                for (int tries = 0; tries < 9000 && puestas < 900; tries++)
                {
                    var p = new Vector2(P.Rf(r, -420, 420), P.Rf(r, -440, FRENTE_Z - 10));
                    if (DistLago(p.x, p.y) < LAGO_R * 1.12f || DistPoli(p, SENDERO) < 4f) continue;
                    float pend = Pendiente(t, p);
                    float morr = Mathf.Max(Cresta(p, MORRENA_O, 30f), Cresta(p, MORRENA_E, 30f));
                    float prob = 0.25f + Mathf.InverseLerp(10f, 30f, pend) * 0.5f + morr * 0.4f + Mathf.InverseLerp(-200f, 300f, p.y) * 0.2f;
                    if (r.NextDouble() > prob) continue;
                    float s = Mathf.Pow((float)r.NextDouble(), 2.2f) * (3.2f + morr * 3f) + 0.35f;
                    var mat = r.NextDouble() < 0.2 ? mLiquen : (r.NextDouble() < 0.3 ? mRocaClara : mRoca);
                    var go = Pieza(gRocas, "Roca", mallasRoca[r.Next(6)], mat);
                    go.transform.position = Suelo(t, p) - Vector3.up * 0.18f * s;
                    go.transform.rotation = Quaternion.Euler(P.Rf(r, -10, 10), P.Rf(r, 0, 360), P.Rf(r, -10, 10));
                    go.transform.localScale = Vector3.one * s;
                    if (s > 1.2f) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                    puestas++;
                }

                // ---------- bloques que arrastró el aluvión a lo largo del cauce
                var gBloq = Grupo(raiz.transform, "Bloques_Aluvion");
                for (int i = 0; i < 34; i++)
                {
                    float f = (float)r.NextDouble();
                    var c = EnPoli(CAUCE, f * Largo(CAUCE), out var dir);
                    var lado = new Vector2(dir.y, -dir.x) * P.Rf(r, -16f, 16f);
                    var p = c + lado;
                    float s = P.Rf(r, 2.2f, 5.5f);
                    var go = Pieza(gBloq, "Bloque", mallasRoca[r.Next(6)], r.NextDouble() < 0.5 ? mRoca : mRocaClara);
                    go.transform.position = Suelo(t, p) - Vector3.up * 0.25f * s;
                    go.transform.rotation = Quaternion.Euler(P.Rf(r, -15, 15), P.Rf(r, 0, 360), P.Rf(r, -15, 15));
                    go.transform.localScale = new Vector3(s, s * P.Rf(r, 0.7f, 1.1f), s * P.Rf(r, 0.8f, 1.2f));
                    go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                }

                // ---------- plantas en cojín (crecen pegadas al suelo por el frío y el viento)
                var gCoj = Grupo(raiz.transform, "Plantas_Cojin");
                var mallaCojin = Guardar(Cojin(r), "Malla_Cojin");
                for (int i = 0, n = 0; i < 1500 && n < 170; i++)
                {
                    var p = new Vector2(P.Rf(r, -300, 300), P.Rf(r, -380, 160));
                    if (DistLago(p.x, p.y) < LAGO_R * 1.3f || DistPoli(p, SENDERO) < 3f || DistPoli(p, CAUCE) < 12f) continue;
                    if (Pendiente(t, p) > 22f) continue;
                    if (Mathf.PerlinNoise(p.x * 0.03f + 4, p.y * 0.03f + 8) < 0.5f) continue;
                    var go = Pieza(gCoj, "Cojin", mallaCojin, mCojin);
                    go.transform.position = Suelo(t, p) - Vector3.up * 0.05f;
                    go.transform.rotation = Quaternion.Euler(0, P.Rf(r, 0, 360), 0);
                    float s = P.Rf(r, 0.5f, 1.4f);
                    go.transform.localScale = new Vector3(s, s * 0.5f, s * P.Rf(r, 0.8f, 1.2f));
                    n++;
                }

                // ---------- frente del glaciar: seracs y témpanos en la laguna
                EditorUtility.DisplayProgressBar("Laderas", "Frente del glaciar…", 0.68f);
                var gHielo = Grupo(raiz.transform, "Glaciar_Frente");
                var mallasHielo = new Mesh[4];
                for (int i = 0; i < 4; i++) mallasHielo[i] = Guardar(Bloque(r), "Malla_Hielo_" + i);
                for (int fila = 0; fila < 3; fila++)
                for (float x = -240f; x <= 230f; x += P.Rf(r, 5f, 12f))
                {
                    if (fila > 0 && r.NextDouble() < 0.35) continue;
                    float z = FrenteZ(x) + fila * P.Rf(r, 9f, 16f) + P.Rf(r, -3f, 5f);
                    var p = new Vector2(x + P.Rf(r, -2f, 2f), z);
                    if (DistPoli(p, SENDERO) < 10f) continue;   // deja libre la entrada al glaciar
                    float s = P.Rf(r, 2.5f, 7f) * (1f + fila * 0.35f);
                    var go = Pieza(gHielo, "Serac", mallasHielo[r.Next(4)], r.NextDouble() < 0.35 ? mHieloAzul : mHielo);
                    go.transform.position = Suelo(t, p) - Vector3.up * s * 0.25f;
                    go.transform.rotation = Quaternion.Euler(P.Rf(r, -12, 12), P.Rf(r, 0, 360), P.Rf(r, -12, 12));
                    go.transform.localScale = new Vector3(s * P.Rf(r, 0.8f, 1.3f), s * P.Rf(r, 0.9f, 1.6f), s);
                    go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                }
                var gTemp = Grupo(raiz.transform, "Tempanos_Laguna");
                for (int i = 0; i < 9; i++)
                {
                    float an = P.Rf(r, 40f, 140f) * Mathf.Deg2Rad;
                    var p = LAGO + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * LAGO_R * P.Rf(r, 0.45f, 0.85f);
                    float s = P.Rf(r, 0.8f, 2.4f);
                    var go = Pieza(gTemp, "Tempano", mallasHielo[r.Next(4)], i % 3 == 0 ? mHieloAzul : mHielo);
                    go.transform.position = new Vector3(p.x, nivelAgua - s * 0.15f, p.y);
                    go.transform.rotation = Quaternion.Euler(0, P.Rf(r, 0, 360), 0);
                    go.transform.localScale = new Vector3(s * 1.4f, s * 0.5f, s);
                }

                // ---------- líneas del hielo: dónde llegaba el frente en 1976 y 2006 (a escala: 548 m)
                EditorUtility.DisplayProgressBar("Laderas", "Líneas del hielo 1976 y 2006…", 0.76f);
                var gLin = Grupo(raiz.transform, "Lineas_del_Hielo");
                float largo = Largo(SENDERO);
                float s2006 = largo - 110f, s1976 = s2006 - RETROCESO;
                var c76 = EnPoli(SENDERO, s1976, out var d76);
                var c06 = EnPoli(SENDERO, s2006, out var d06);
                LineaHielo(gLin, t, "Linea_1976", "AQUÍ LLEGABA EL HIELO\n1976", c76, d76, mallasRoca, mPintura1976, mMadera, r);
                LineaHielo(gLin, t, "Linea_2006", "AQUÍ LLEGABA EL HIELO\n2006", c06, d06, mallasRoca, mPintura2006, mMadera, r);
                var fin = SENDERO[SENDERO.Length - 1]; var dirFin = (fin - SENDERO[SENDERO.Length - 2]).normalized;
                Cartel(gLin, t, "Cartel_Hoy", "FRENTE DEL GLACIAR\nHOY", fin + new Vector2(dirFin.y, -dirFin.x) * 4f - dirFin * 6f, dirFin, mMadera);

                // ---------- piedras guía a lo largo del sendero
                var gGuia = Grupo(raiz.transform, "Sendero_Piedras_Guia");
                for (float s = 20f; s < largo - 10f; s += 32f)
                {
                    var c = EnPoli(SENDERO, s, out var dir);
                    var p = c + new Vector2(dir.y, -dir.x) * (((int)(s / 32f)) % 2 == 0 ? 2.6f : -2.6f);
                    var mont = new GameObject("Guia"); mont.transform.SetParent(gGuia);
                    mont.transform.position = Suelo(t, p);
                    float y = 0f, e = 0.5f;
                    for (int k = 0; k < 3; k++)
                    {
                        var pi = Pieza(mont.transform, "Piedra", mallasRoca[r.Next(6)], mRocaClara);
                        pi.transform.localPosition = new Vector3(0, y + 0.1f * e, 0);
                        pi.transform.localRotation = Quaternion.Euler(0, P.Rf(r, 0, 360), 0);
                        pi.transform.localScale = new Vector3(e, e * 0.45f, e);
                        y += e * 0.32f; e *= 0.78f;
                    }
                }

                // ---------- macizo del Huaytapallana al fondo
                EditorUtility.DisplayProgressBar("Laderas", "Macizo del Huaytapallana…", 0.85f);
                var gC = Grupo(raiz.transform, "Macizo_Huaytapallana");
                Vector4[] picos = {
                    new Vector4(0, 1150, 820, 760), new Vector4(-620, 1020, 640, 600), new Vector4(620, 1080, 700, 620),
                    new Vector4(-1250, 1250, 600, 640), new Vector4(1250, 1300, 650, 650), new Vector4(-1150, 150, 380, 520),
                    new Vector4(1150, 100, 420, 520), new Vector4(250, 1800, 900, 800) };
                for (int i = 0; i < picos.Length; i++)
                {
                    var pk = picos[i];
                    var go = new GameObject(i == 0 ? "Nevado_Huaytapallana" : "Pico_" + i);
                    go.transform.SetParent(gC);
                    go.transform.position = new Vector3(pk.x, 40f, pk.y);
                    go.AddComponent<MeshFilter>().sharedMesh = Guardar(P.MallaNevado(r, pk.z, pk.w), "Malla_Nevado_" + i);
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { mRocaN, mNieve };
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }

                // ---------- inicio, cielo, luz, cámara, viento
                EditorUtility.DisplayProgressBar("Laderas", "Cielo, luz y cámara…", 0.92f);
                var inicio = new GameObject("Inicio_Jugador"); inicio.transform.SetParent(raiz.transform);
                inicio.transform.position = Suelo(t, SENDERO[0]) + Vector3.up * 0.1f;
                var mira = new Vector3(SENDERO[1].x - SENDERO[0].x, 0, SENDERO[1].y - SENDERO[0].y);
                inicio.transform.rotation = Quaternion.LookRotation(mira);

                Cielo(); Luz();
                var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
                if (cam == null)
                {
                    var gc = new GameObject("Main Camera"); try { gc.tag = "MainCamera"; } catch { }
                    cam = gc.AddComponent<Camera>(); gc.AddComponent<AudioListener>();
                }
                cam.transform.position = inicio.transform.position + Vector3.up * 1.7f;
                cam.transform.LookAt(new Vector3(0, 200, 1100));
                cam.farClipPlane = 6000f; cam.nearClipPlane = 0.1f;
                if (cam.GetComponent<CamaraLibre>() == null) cam.gameObject.AddComponent<CamaraLibre>();
                var viento = new GameObject("Viento_Laderas"); viento.transform.SetParent(raiz.transform);
                viento.AddComponent<AudioSource>(); var vp = viento.AddComponent<VientoPuna>(); vp.volumen = 0.45f; vp.semilla = 9;

                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                AssetDatabase.SaveAssets();
                Debug.Log("[Laderas] Ambientación lista: valle glaciar, " + puestas + " rocas, laguna, dique, cauce del aluvión, falla, líneas del hielo y frente del glaciar.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Guardianes/Ambientación/📷 Capturas de Laderas", priority = 4)]
        public static void Capturas()
        {
            var t = Terrain.activeTerrain;
            if (t == null) { Debug.LogWarning("[Laderas] No hay terreno en la escena."); return; }
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/Capturas"));
            Directory.CreateDirectory(dir);
            Vector3 S(Vector2 p, float alto) => new Vector3(p.x, t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y + alto, p.y);
            P.Foto(dir, "L01_inicio", S(SENDERO[0] + new Vector2(-4f, -10f), 3.2f), S(new Vector2(40, 300), 30f));
            P.Foto(dir, "L02_aerea", new Vector3(260, 330, -560), S(new Vector2(0, 120), 0f));
            P.Foto(dir, "L03_laguna", S(new Vector2(60, 120), 22f), S(LAGO + new Vector2(0, 40), 0f));
            P.Foto(dir, "L04_cauce", S(new Vector2(-40, -120), 6f), S(new Vector2(-120, -260), 0f));
            P.Foto(dir, "L05_frente", S(new Vector2(60, 330), 2f), S(new Vector2(0, FRENTE_Z + 20), 10f));
            P.Foto(dir, "L06_mapa", new Vector3(10f, 1050f, -1f), new Vector3(10f, 0f, 0f));   // vista cenital para el GDD
            Debug.Log("[Laderas] Capturas guardadas en " + dir);
        }

        // ------------------------------------------------------------------ geometría del nivel
        internal static float FrenteZ(float x) => FRENTE_Z + 18f * (Mathf.PerlinNoise(x * 0.012f + 5f, 1.7f) - 0.5f) * 2f + Mathf.Abs(x) * 0.12f;

        static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * k);
        }

        internal static float DistPoli(Vector2 p, Vector2[] poli)
        {
            float m = 1e9f;
            for (int i = 0; i < poli.Length - 1; i++) m = Mathf.Min(m, DistSeg(p, poli[i], poli[i + 1]));
            return m;
        }

        internal static float Largo(Vector2[] poli)
        {
            float l = 0; for (int i = 0; i < poli.Length - 1; i++) l += Vector2.Distance(poli[i], poli[i + 1]); return l;
        }

        /// <summary>Punto a 's' metros desde el inicio de la polilínea (y su dirección).</summary>
        internal static Vector2 EnPoli(Vector2[] poli, float s, out Vector2 dir)
        {
            for (int i = 0; i < poli.Length - 1; i++)
            {
                float l = Vector2.Distance(poli[i], poli[i + 1]);
                dir = (poli[i + 1] - poli[i]).normalized;
                if (s <= l || i == poli.Length - 2) return poli[i] + dir * Mathf.Clamp(s, 0, l);
                s -= l;
            }
            dir = Vector2.up; return poli[0];
        }

        static float Cresta(Vector2 p, Vector2[] linea, float ancho)
        {
            float d = DistPoli(p, linea);
            return Mathf.Exp(-(d * d) / (ancho * ancho * 0.5f));
        }

        static float DistLago(float x, float z)
        {
            var d = new Vector2(x, z) - LAGO;
            float ang = Mathf.Atan2(d.y, d.x);
            float irr = 1f + 0.18f * (Mathf.PerlinNoise(Mathf.Cos(ang) * 1.3f + 8f, Mathf.Sin(ang) * 1.3f + 2f) - 0.5f);
            return d.magnitude / irr;
        }

        static float LadoFalla(float x, float z) => z - (-55f + x * 0.08f + (Mathf.PerlinNoise(x * 0.01f, 4f) - 0.5f) * 14f);

        static float AlturaNatural(float x, float z)
        {
            float h = 28f + (z + 500f) / 1000f * 120f;                                     // sube hacia el glaciar
            h += P.Fbm(x * 0.005f + 30f, z * 0.005f, 4) * 10f;
            h += P.Fbm(x * 0.03f + 7f, z * 0.03f + 3f, 3) * 1.6f;                          // lomitas y ondulaciones
            float ax = Mathf.Abs(x - 10f) / 500f;
            h += Mathf.Pow(ax, 2f) * 75f;                                                    // valle en U
            var p = new Vector2(x, z);
            h += Cresta(p, MORRENA_O, 20f) * 18f * Mathf.InverseLerp(-140f, -60f, z);       // morrena lateral oeste
            h += Cresta(p, MORRENA_E, 20f) * 18f * Mathf.InverseLerp(-160f, -80f, z);       // morrena lateral este
            float lengua = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FrenteZ(x) - 30f, 520f, z));
            h += lengua * 55f * (0.6f + 0.4f * Mathf.Exp(-x * x / (260f * 260f)));            // lengua del glaciar
            h += 3.5f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-6f, 6f, LadoFalla(x, z)));   // escarpa de la falla
            float bx = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            h += Mathf.SmoothStep(0, 1, Mathf.InverseLerp(400f, 500f, bx)) * (28f + P.Fbm(x * 0.01f, z * 0.01f, 3) * 18f);
            return h;
        }

        static float Altura(float x, float z)
        {
            float h = AlturaNatural(x, z);
            float d = DistLago(x, z);
            // cubeta de la laguna y dique de morrena (más alto en el lado del valle, que es más bajo)
            if (d < LAGO_R) h = h0Lago - 1.6f - 9f * (1f - d / LAGO_R);
            else if (d < LAGO_R * 1.25f) h = Mathf.Lerp(h0Lago - 1.6f, h0Lago + 2.5f, (d - LAGO_R) / (LAGO_R * 0.25f));
            else h = Mathf.Lerp(h0Lago + 2.5f, h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LAGO_R * 1.25f, LAGO_R * 2.2f, d)));
            float sur = Mathf.Clamp01((LAGO.y - z) / (LAGO_R * 0.6f));
            h += sur * 5f * Mathf.Exp(-Mathf.Pow((d - LAGO_R * 1.28f) / (LAGO_R * 0.18f), 2f));   // cresta del dique
            // cauce del aluvión: empieza fuera del dique
            float dc = DistPoli(new Vector2(x, z), CAUCE) + (Mathf.PerlinNoise(x * 0.04f, z * 0.04f) - 0.5f) * 3f;
            float empieza = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LAGO_R * 1.3f, LAGO_R * 1.6f, d));
            h -= 5.5f * (1f - Mathf.SmoothStep(0, 1, dc / 13f)) * empieza;
            // sendero
            h -= 0.3f * (1f - Mathf.SmoothStep(0, 1, DistPoli(new Vector2(x, z), SENDERO) / 3.2f));
            return h;
        }

        static Terrain CrearTerreno(Transform padre)
        {
            h0Lago = AlturaNatural(LAGO.x, LAGO.y);
            nivelAgua = h0Lago - 0.9f;

            string ruta = DIR + "/Terreno_Laderas.asset";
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

            var capas = new[] {
                Capa("Laderas_Grava",  new Color(0.40f, 0.35f, 0.29f), new Color(0.60f, 0.54f, 0.45f)),
                Capa("Laderas_Pasto",  new Color(0.58f, 0.50f, 0.28f), new Color(0.74f, 0.64f, 0.38f)),
                Capa("Laderas_Roca",   new Color(0.26f, 0.25f, 0.26f), new Color(0.44f, 0.42f, 0.41f)),
                Capa("Laderas_Hielo",  new Color(0.80f, 0.88f, 0.95f), new Color(0.96f, 0.98f, 1.00f)) };
            td.terrainLayers = capas;
            td.alphamapResolution = SPLAT;
            var am = new float[SPLAT, SPLAT, 4];
            for (int zi = 0; zi < SPLAT; zi++)
                for (int xi = 0; xi < SPLAT; xi++)
                {
                    float u = xi / (float)(SPLAT - 1), v = zi / (float)(SPLAT - 1);
                    float x = u * TAM - TAM / 2, z = v * TAM - TAM / 2;
                    float pend = td.GetSteepness(u, v);
                    float ruidoH = (Mathf.PerlinNoise(x * 0.05f, z * 0.05f) - 0.5f) * 10f;
                    float hielo = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FrenteZ(x) - 4f, FrenteZ(x) + 10f, z + ruidoH));
                    hielo *= 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(250f, 330f, Mathf.Abs(x)));   // solo la lengua
                    float alt = td.GetInterpolatedHeight(u, v) + (Mathf.PerlinNoise(x * 0.02f, z * 0.02f) - 0.5f) * 20f;
                    hielo = Mathf.Max(hielo, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(235f, 255f, alt)));   // solo las crestas más altas
                    float roca = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14f, 26f, pend));
                    roca = Mathf.Max(roca, Mathf.Clamp01((Mathf.PerlinNoise(x * 0.025f + 40, z * 0.025f + 9) - 0.68f) * 3f) * Mathf.InverseLerp(-250f, 200f, z));
                    float pasto = (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-200f, 80f, z))) * Mathf.Clamp01(Mathf.PerlinNoise(x * 0.018f + 3, z * 0.018f + 6) * 1.8f - 0.25f);
                    if (DistPoli(new Vector2(x, z), SENDERO) < 3f) pasto = 0f;
                    float w3 = hielo;
                    float w2 = roca * (1 - hielo);
                    float w1 = pasto * (1 - roca) * (1 - hielo);
                    float w0 = (1 - pasto) * (1 - roca) * (1 - hielo);
                    float sum = w0 + w1 + w2 + w3 + 1e-5f;
                    am[zi, xi, 0] = w0 / sum; am[zi, xi, 1] = w1 / sum; am[zi, xi, 2] = w2 / sum; am[zi, xi, 3] = w3 / sum;
                }
            td.SetAlphamaps(0, 0, am);
            EditorUtility.SetDirty(td);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terreno_Laderas";
            go.transform.SetParent(padre);
            go.transform.position = new Vector3(-TAM / 2, 0, -TAM / 2);
            var t = go.GetComponent<Terrain>();
            var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (sh != null) t.materialTemplate = Reutilizar(new Material(sh) { name = "Terreno_Laderas_Mat" }, DIR + "/Terreno_Laderas_Mat.mat");
            t.drawInstanced = true;
            t.heightmapPixelError = 4;
            t.basemapDistance = 400;
            return t;
        }

        static TerrainLayer Capa(string nombre, Color a, Color b)
        {
            int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
            var rr = new System.Random(nombre.GetHashCode());
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    float k = P.Tile(u, v, 6f) * 0.55f + P.Tile(u, v, 24f) * 0.45f;
                    float g = 0.88f + (float)rr.NextDouble() * 0.24f;
                    px[y * n + x] = Color.Lerp(a, b, k) * g;
                }
            tex.SetPixels(px); tex.Apply();
            string ruta = DIR + "/" + nombre + ".png";
            File.WriteAllBytes(Path.GetFullPath(ruta), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
            var capa = new TerrainLayer { diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta), tileSize = new Vector2(6, 6), smoothness = 0.05f };
            return Reutilizar(capa, DIR + "/" + nombre + ".terrainlayer");
        }

        // ------------------------------------------------------------------ piezas del nivel
        static void LineaHielo(Transform padre, Terrain t, string nombre, string texto, Vector2 centro, Vector2 dirSendero,
            Mesh[] mallas, Material pintura, Material madera, System.Random r)
        {
            var g = new GameObject(nombre).transform; g.SetParent(padre);
            // la línea cruza el valle de oeste a este, siguiendo el terreno
            for (float x = -175f; x <= 185f; x += 5.5f)
            {
                var p = new Vector2(x, centro.y + (Mathf.PerlinNoise(x * 0.03f, centro.y) - 0.5f) * 6f);
                if (DistLago(p.x, p.y) < LAGO_R * 1.1f) continue;
                if (DistPoli(p, SENDERO) < 2.5f) continue;
                var go = Pieza(g, "Piedra_Pintada", mallas[r.Next(mallas.Length)], pintura);
                go.transform.position = Suelo(t, p) - Vector3.up * 0.05f;
                go.transform.rotation = Quaternion.Euler(0, P.Rf(r, 0, 360), 0);
                go.transform.localScale = Vector3.one * P.Rf(r, 0.55f, 0.85f);
            }
            Cartel(g, t, "Cartel", texto, centro + new Vector2(dirSendero.y, -dirSendero.x) * 3.5f, dirSendero, madera);
        }

        static void Cartel(Transform padre, Terrain t, string nombre, string texto, Vector2 p, Vector2 mirarHacia, Material madera)
        {
            var c = new GameObject(nombre); c.transform.SetParent(padre);
            c.transform.position = Suelo(t, p);
            c.transform.rotation = Quaternion.LookRotation(new Vector3(-mirarHacia.x, 0, -mirarHacia.y)); // el texto mira al que sube
            ArmarRecorridoPuna.Pieza(c.transform, PrimitiveType.Cylinder, "Poste_I", new Vector3(-0.9f, 0.9f, 0), new Vector3(0.12f, 0.9f, 0.12f), madera, true);
            ArmarRecorridoPuna.Pieza(c.transform, PrimitiveType.Cylinder, "Poste_D", new Vector3(0.9f, 0.9f, 0), new Vector3(0.12f, 0.9f, 0.12f), madera, true);
            ArmarRecorridoPuna.Pieza(c.transform, PrimitiveType.Cube, "Tabla", new Vector3(0, 1.75f, 0), new Vector3(2.3f, 0.95f, 0.08f), madera, true);
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (int lado in new[] { -1, 1 })
            {
                var tx = new GameObject("Texto"); tx.transform.SetParent(c.transform, false);
                tx.transform.localPosition = new Vector3(0, 1.75f, 0.05f * lado);
                // el +Z del cartel apunta al que sube; un TextMesh se lee desde su -Z, por eso el de adelante gira 180°
                tx.transform.localRotation = lado < 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                var tm = tx.AddComponent<TextMesh>();
                tm.text = texto; tm.font = fuente; tm.fontSize = 64; tm.characterSize = 0.045f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(1f, 0.95f, 0.8f);
                var mr = tx.GetComponent<MeshRenderer>(); if (fuente != null) mr.sharedMaterial = fuente.material;
            }
        }

        static Mesh Cojin(System.Random r)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            P.Icosaedro(v, t, Vector3.zero, new Vector3(0.5f, 0.5f, 0.5f), r, 0.12f);
            var m = P.Plana(v, new[] { t }); m.name = "Cojin"; return m;
        }

        static Mesh Bloque(System.Random r)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            P.Icosaedro(v, t, new Vector3(0, 0.4f, 0), new Vector3(0.55f, 0.7f, 0.5f), r, 0.3f);
            var m = P.Plana(v, new[] { t }); m.name = "Hielo"; return m;
        }

        // ------------------------------------------------------------------ cielo y luz
        static void Cielo()
        {
            var sh = Shader.Find("Skybox/Procedural");
            if (sh != null)
            {
                var sky = new Material(sh) { name = "Cielo_Laderas" };
                sky.SetFloat("_SunSize", 0.035f);
                sky.SetFloat("_AtmosphereThickness", 0.55f);
                sky.SetColor("_SkyTint", new Color(0.34f, 0.50f, 0.80f));
                sky.SetColor("_GroundColor", new Color(0.50f, 0.48f, 0.42f));
                sky.SetFloat("_Exposure", 1.3f);
                RenderSettings.skybox = Reutilizar(sky, DIR + "/Cielo_Laderas.mat");
            }
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.00048f;
            RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.92f);
            DynamicGI.UpdateEnvironment();
        }

        static void Luz()
        {
            Light sol = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sol = l; break; }
            if (sol == null) { sol = new GameObject("Sol").AddComponent<Light>(); sol.type = LightType.Directional; }
            sol.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
            sol.color = new Color(1f, 0.97f, 0.93f);
            sol.intensity = 1.4f;
            sol.shadows = LightShadows.Soft;
            RenderSettings.sun = sol;
        }

        // ------------------------------------------------------------------ utilidades
        internal static Vector3 Suelo(Terrain t, Vector2 p)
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
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", liso);
            m.SetFloat("_Metallic", 0f);
            return Reutilizar(m, DIR + "/" + nombre + ".mat");
        }

        static Mesh Guardar(Mesh m, string nombre)
        {
            m.name = nombre;
            return Reutilizar(m, DIR + "/Mallas/" + nombre + ".asset");
        }

        // Si el asset ya existe se sobrescribe (mismo GUID: las escenas no se desconectan); si no, se crea.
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
    }
}
