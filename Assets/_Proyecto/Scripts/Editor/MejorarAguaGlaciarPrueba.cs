using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using P = Guardianes.EditorTools.CrearPruebaArteHolotna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Agua y glaciar mejorados, solo para Carlos_ArtTest, en su propia raíz "=== AGUA Y GLACIAR (prueba) ===".
    ///   · Laguna turquesa: malla nueva que sigue la orilla real del terreno, color según profundidad,
    ///     orilla transparente, ondas suaves (mapa de normales) y reflejos moderados.
    ///   · Orilla con rocas y piedras Holotna, banco de morrena discreto y cauces de deshielo que bajan
    ///     por la pendiente real del terreno hasta la laguna.
    ///   · Glaciar: copia de la malla del macizo v3 reclasificada (nieve continua, hielo azul pálido en las
    ///     lenguas, borde de hielo sucio y roca oscura), grietas estilizadas y morrenas frontales.
    /// La laguna y el macizo originales no se borran: solo se ocultan sus renderizadores (reversible).
    /// Recursos propios en PruebaArte/AguaGlaciar; no se modifican materiales ni mallas compartidas.
    /// </summary>
    public static class MejorarAguaGlaciarPrueba
    {
        internal const string RAIZ = "=== AGUA Y GLACIAR (prueba) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/PruebaArte/AguaGlaciar";
        const string PUNA = "=== PUNA (generado) ===";
        const string GLACIAR = "=== GLACIAR HUAYTAPALLANA (generado) ===";
        const string HOLOTNA = "Assets/Holotna/Mountain/Prefabs/";
        const string U = "Mejorar agua y glaciar";
        const int SEMILLA = 4711;

        // mismo ancho de los valles que CampoGlaciar.VW (allí es privado)
        static readonly float[] VW = { 110f, 120f, 150f, 130f, 160f, 140f, 130f, 150f, 120f, 110f };

        enum K { Pajonal, RocaParda, RocaOscura, Morrena, HieloSucio, HieloAzul, Nieve }
        const int NK = 7;

        // ================================================================== menús
        [MenuItem("Guardianes/Arte/★ Mejorar agua y glaciar de la prueba", priority = 5)]
        public static void Mejorar()
        {
            var escena = AbrirPrueba();
            if (!escena.IsValid()) return;
            var terreno = P.BuscarTerreno();
            if (terreno == null) { Aviso("La escena no tiene terreno."); return; }
            if (Shader.Find("Universal Render Pipeline/Lit") == null) { Aviso("No se encontró el shader URP/Lit."); return; }

            var puna = P.BuscarRaiz(escena, PUNA);
            var lagunaT = puna != null ? puna.transform.Find("Laguna") : null;
            var lagunaMR = lagunaT != null ? lagunaT.GetComponent<MeshRenderer>() : null;
            if (lagunaMR == null) { Aviso("No se encontró '" + PUNA + "/Laguna'. No se modificó nada."); return; }

            var glaciar = P.BuscarRaiz(escena, GLACIAR);
            var macizoT = glaciar != null ? glaciar.transform.Find("Macizo_Glaciar") : null;
            var macizoMF = macizoT != null ? macizoT.GetComponent<MeshFilter>() : null;
            var macizoMR = macizoT != null ? macizoT.GetComponent<MeshRenderer>() : null;

            var log = new List<string>();
            descartados = 0;
            try
            {
                Carpeta(DIR + "/Mallas"); Carpeta(DIR + "/Materiales"); Carpeta(DIR + "/Texturas");

                // raíz propia: se reutiliza y se vacía
                GameObject raiz = null;
                foreach (var go in escena.GetRootGameObjects())
                {
                    if (go.name != RAIZ) continue;
                    if (raiz == null) raiz = go; else Undo.DestroyObjectImmediate(go);
                }
                if (raiz == null) { raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, escena); Undo.RegisterCreatedObjectUndo(raiz, U); }
                for (int i = raiz.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);
                raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                raiz.transform.localScale = Vector3.one;
                if (!raiz.activeSelf) raiz.SetActive(true);

                var ctx = new Contexto
                {
                    escena = escena, terreno = terreno, raiz = raiz.transform, r = new System.Random(SEMILLA),
                    nivel = lagunaT.position.y, centro = new Vector2(lagunaT.position.x, lagunaT.position.z),
                };
                ctx.Proteger();

                // ---------- agua
                // la orilla real primero: los cauces la usan y la desembocadura de los cauces tiñe el agua
                EditorUtility.DisplayProgressBar("Agua y glaciar", "Cauces de deshielo…", 0.1f);
                CalcularOrilla(ctx);
                Cauces(ctx, log);
                EditorUtility.DisplayProgressBar("Agua y glaciar", "Laguna turquesa…", 0.25f);
                Laguna(ctx, log);
                OrillaHumeda(ctx, log);
                Orilla(ctx, log);

                // ---------- glaciar
                if (macizoMF != null && macizoMF.sharedMesh != null && macizoMF.sharedMesh.isReadable)
                {
                    EditorUtility.DisplayProgressBar("Agua y glaciar", "Glaciar…", 0.55f);
                    Glaciar(ctx, macizoT, macizoMF.sharedMesh, log);
                }
                else log.Add("Glaciar: no se encontró '" + GLACIAR + "/Macizo_Glaciar' legible; ejecuta antes Guardianes → Ambientación → ★ Generar glaciar Huaytapallana.");

                // ---------- ocultar (reversible) lo que queda debajo
                Undo.RecordObject(lagunaMR, U); lagunaMR.enabled = false; EditorUtility.SetDirty(lagunaMR);
                if (macizoMR != null && ctx.glaciarHecho) { Undo.RecordObject(macizoMR, U); macizoMR.enabled = false; EditorUtility.SetDirty(macizoMR); }
                // los cauces cian del generador compartido se sustituyen por los propios (solo se oculta su renderizador)
                var caucesMR = RendererDe(escena, GLACIAR, "Cauces_Deshielo");
                if (caucesMR != null && ctx.caucesGlaciar) { Undo.RecordObject(caucesMR, U); caucesMR.enabled = false; EditorUtility.SetDirty(caucesMR); }

                EditorUtility.DisplayProgressBar("Agua y glaciar", "Comprobando la vista de la cámara…", 0.9f);
                Comprobar(ctx, log);
                log.Add(descartados == 0 ? "Geometría: todos los vértices son válidos." : "Geometría: " + descartados + " triángulos descartados por coordenadas NaN, infinitas o extremas.");

                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = raiz;
            }
            finally { EditorUtility.ClearProgressBar(); }

            string resumen = string.Join("\n", log);
            Debug.Log("[Agua y glaciar] " + resumen.Replace("\n", " | "));
            Aviso("Agua y glaciar de la prueba actualizados.\n\n" + resumen +
                  "\n\nComparar: Guardianes → Arte → Agua y glaciar: volver a la versión anterior.\nCapturas: Guardianes → Arte → 📷 Capturas agua y glaciar.");
        }

        [MenuItem("Guardianes/Arte/Agua y glaciar: volver a la versión anterior", priority = 6)]
        public static void Volver()
        {
            var escena = AbrirPrueba();
            if (!escena.IsValid()) return;
            int n = 0;
            foreach (var go in escena.GetRootGameObjects()) if (go.name == RAIZ) { Undo.DestroyObjectImmediate(go); n++; }
            foreach (var mr in new[] { RendererDe(escena, PUNA, "Laguna"), RendererDe(escena, GLACIAR, "Macizo_Glaciar"), RendererDe(escena, GLACIAR, "Cauces_Deshielo") })
                if (mr != null && !mr.enabled) { Undo.RecordObject(mr, U); mr.enabled = true; EditorUtility.SetDirty(mr); }
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Aviso(n > 0 ? "Quitada la raíz '" + RAIZ + "'. La laguna, el macizo y los cauces anteriores vuelven a verse.\nLos recursos de PruebaArte/AguaGlaciar se conservan."
                        : "No había mejora de agua y glaciar. La laguna y el macizo anteriores están visibles.");
        }

        /// Capturas en Temp/Capturas/AguaGlaciar (fuera de Assets, no se versionan): Game View inicial, laguna y glaciar.
        [MenuItem("Guardianes/Arte/📷 Capturas agua y glaciar", priority = 7)]
        public static void Capturas()
        {
            var escena = AbrirPrueba();
            if (!escena.IsValid()) return;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/Capturas/AguaGlaciar"));
            Directory.CreateDirectory(dir);
            var cam = CamaraPrincipal();
            if (cam != null) Foto(dir, "01_game_view", cam.transform.position, cam.transform.position + cam.transform.forward, cam.fieldOfView);
            var t = BuscarHijo(escena, PUNA, "Laguna");
            if (t != null)
            {
                Vector3 c = t.position;
                Foto(dir, "02_laguna", c + new Vector3(95f, 28f, -85f), c, 55f);
                Foto(dir, "03_laguna_orilla", c + new Vector3(-20f, 9f, 95f), c + new Vector3(-10f, 0f, 30f), 55f);
            }
            if (cam != null) Foto(dir, "04_glaciar_zoom", cam.transform.position, new Vector3(-150f, 330f, 2050f), 22f);
            Debug.Log("[Agua y glaciar] Capturas guardadas en " + dir);
            EditorUtility.RevealInFinder(dir);
        }

        // ================================================================== contexto
        class Contexto
        {
            public Scene escena; public Terrain terreno; public Transform raiz; public System.Random r;
            public float nivel; public Vector2 centro;
            public float[] orilla;                     // radio de la orilla por ángulo
            public readonly List<Vector2> protegidos = new List<Vector2>();
            public readonly List<Vector2> hitos = new List<Vector2>();
            public readonly List<List<Vector2>> cauces = new List<List<Vector2>>();
            public bool glaciarHecho, caucesGlaciar;

            public float Alto(float x, float z) => terreno.SampleHeight(new Vector3(x, 0f, z)) + terreno.transform.position.y;
            public float Alto(Vector2 p) => Alto(p.x, p.y);

            public void Proteger()
            {
                foreach (var n in P.PROTEGIDOS)
                {
                    var go = P.BuscarRaiz(escena, n);
                    if (go == null) continue;
                    foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                    {
                        if (tr == go.transform || tr.name.StartsWith("Borde_")) continue;   // paredes invisibles de la laguna
                        var p = new Vector2(tr.position.x, tr.position.z);
                        protegidos.Add(p);
                        if (tr.parent != null && tr.parent.name == "Hitos_Informacion") hitos.Add(p);
                    }
                }
                var puna = P.BuscarRaiz(escena, PUNA);
                var ap = puna != null ? puna.transform.Find("Apachetas") : null;
                if (ap != null) foreach (Transform a in ap) protegidos.Add(new Vector2(a.position.x, a.position.z));
            }

            /// Lejos del sendero, de los hitos y de lo jugable.
            public bool Libre(Vector2 p, float sendero, float hito, float otros)
            {
                if (P.DistSendero(p) < sendero) return false;
                foreach (var h in hitos) if ((h - p).sqrMagnitude < hito * hito) return false;
                foreach (var q in protegidos) if ((q - p).sqrMagnitude < otros * otros) return false;
                return true;
            }

            public float Orilla(float ang)
            {
                int n = orilla.Length;
                float f = Mathf.Repeat(ang / (Mathf.PI * 2f), 1f) * n;
                int i = Mathf.FloorToInt(f) % n;
                return Mathf.Lerp(orilla[i], orilla[(i + 1) % n], f - Mathf.Floor(f));
            }

            public float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);
        }

        // ================================================================== laguna
        const int NA = 180, NR = 24, TEX = 512, TEXN = 1024;

        /// Orilla real: primer radio en que el terreno asoma sobre el agua (solo se lee el terreno).
        static void CalcularOrilla(Contexto c)
        {
            c.orilla = new float[NA];
            for (int a = 0; a < NA; a++)
            {
                float ang = a * Mathf.PI * 2f / NA;
                var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float rs = 110f;
                for (float r = 15f; r <= 110f; r += 0.25f)
                    if (c.Alto(c.centro + d * r) > c.nivel) { rs = r; break; }
                c.orilla[a] = rs;
            }
            var suave = new float[NA];
            for (int a = 0; a < NA; a++)
                suave[a] = (c.orilla[(a + NA - 1) % NA] + 2f * c.orilla[a] + c.orilla[(a + 1) % NA]) * 0.25f;
            c.orilla = suave;
        }

        static void Laguna(Contexto c, List<string> log)
        {
            // malla polar: llega 2,5 m bajo el terreno, así el corte con la ladera dibuja la orilla irregular
            float rMax = 0f; foreach (var o in c.orilla) rMax = Mathf.Max(rMax, o);
            float lado = 2f * (rMax + 4f);
            Vector2 o0 = c.centro - Vector2.one * lado * 0.5f;
            var v = new List<Vector3> { Vector3.zero };
            var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var t = new List<int>();
            for (int i = 1; i <= NR; i++)
                for (int a = 0; a < NA; a++)
                {
                    float ang = a * Mathf.PI * 2f / NA;
                    float r = (c.orilla[a] + 2.5f) * Mathf.Pow(i / (float)NR, 0.65f);
                    var p = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                    v.Add(p);
                    uv.Add(new Vector2((c.centro.x + p.x - o0.x) / lado, (c.centro.y + p.z - o0.y) / lado));
                }
            int Id(int i, int a) => i == 0 ? 0 : 1 + (i - 1) * NA + (a % NA);
            for (int a = 0; a < NA; a++) { t.Add(0); t.Add(Id(1, a + 1)); t.Add(Id(1, a)); }
            for (int i = 1; i < NR; i++)
                for (int a = 0; a < NA; a++)
                {
                    t.Add(Id(i, a)); t.Add(Id(i, a + 1)); t.Add(Id(i + 1, a));
                    t.Add(Id(i, a + 1)); t.Add(Id(i + 1, a + 1)); t.Add(Id(i + 1, a));
                }
            var malla = new Mesh { name = "Laguna_Turquesa", indexFormat = IndexFormat.UInt32 };
            malla.SetVertices(v); malla.SetUVs(0, uv); malla.SetTriangles(t, 0);
            var nn = new Vector3[v.Count]; for (int i = 0; i < nn.Length; i++) nn[i] = Vector3.up;
            malla.normals = nn;
            var tg = new Vector4[v.Count]; for (int i = 0; i < tg.Length; i++) tg[i] = new Vector4(1f, 0f, 0f, 1f);
            malla.tangents = tg;
            malla.RecalculateBounds();
            malla = Reutilizar(malla, DIR + "/Mallas/Laguna_Turquesa.asset");

            var color = TexturaAgua(c, o0, lado, out Texture2D oclusionAgua);
            var normal = NormalAgua(o0, lado);
            // suavidad moderada: con 0,82 el cielo se reflejaba casi entero a ángulo rasante y el agua se veía celeste
            // en las capturas el agua salía cian: a ángulo rasante el reflejo del cielo tapaba el color de la
            // textura. Suavidad 0,5 y una oclusión uniforme del 55 % reducen ese reflejo sin quitarlo.
            var mat = MatLit("Laguna_Turquesa", Color.white, 0.5f);
            Transparente(mat);
            mat.SetTexture("_BaseMap", color);
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 0.22f);
            mat.SetTexture("_OcclusionMap", oclusionAgua);   // 0,55 en lo hondo, 0,3 en lo somero: sin borde luminoso
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.EnableKeyword("_OCCLUSIONMAP");
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(mat);

            var go = new GameObject("Laguna_Turquesa");
            go.transform.SetParent(c.raiz, false);
            go.transform.position = new Vector3(c.centro.x, c.nivel + 0.02f, c.centro.y);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            go.isStatic = true;
            Undo.RegisterCreatedObjectUndo(go, U);

            float rMin = float.MaxValue; foreach (var q in c.orilla) rMin = Mathf.Min(rMin, q);
            log.Add("Laguna: orilla real entre " + rMin.ToString("0") + " y " + rMax.ToString("0") + " m del centro (disco anterior: 77 m), nivel " + c.nivel.ToString("0.00") + " m.");
        }

        // ================================================================== franja de tierra húmeda
        /// Anillo estrecho pegado al terreno que cruza la línea del agua: entra 0,5–3 m en el agua y sale 0,6–3,5 m
        /// a tierra, con anchos que cambian con el ángulo. Tapa la intersección elíptica agua/terreno y la sustituye
        /// por bordes irregulares. Se dibuja después del agua (cola 3001). No toca el terreno ni sus colisiones.
        static void OrillaHumeda(Contexto c, List<string> log)
        {
            const int NAH = 360;
            float[] filas = { 0f, 0.13f, 0.26f, 0.4f, 0.55f, 0.7f, 0.85f, 1f };   // la línea del agua cae siempre en k = 0,4
            int FILAS = filas.Length;
            float rMedio = 0f; foreach (var o in c.orilla) rMedio += o; rMedio /= c.orilla.Length;
            int repes = Mathf.Max(1, Mathf.RoundToInt(2f * Mathf.PI * rMedio / 18f));   // la textura se repite cada ~18 m
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float minIn = 99f, maxIn = 0f, minOut = 99f, maxOut = 0f;
            for (int a = 0; a <= NAH; a++)                                   // columna repetida en la costura de la UV
            {
                float ang = a * Mathf.PI * 2f / NAH;
                float co = Mathf.Cos(ang), si = Mathf.Sin(ang);
                float n1 = Ss(0.25f, 0.75f, Fbm(co * 1.6f + 5f, si * 1.6f + 9f, 3, 47f));   // periódico: muestreado en un círculo
                float n2 = Ss(0.25f, 0.75f, Fbm(co * 2.4f + 2f, si * 2.4f + 4f, 3, 53f));
                float wIn = 0.5f + 2.5f * n1, wOut = 0.6f + 2.9f * n2;
                wIn = Mathf.Max(0.3f, wIn + 0.6f * (Fbm(co * 7f + 3f, si * 7f + 8f, 2, 61f) - 0.5f));       // pequeñas calas y salientes
                wOut = Mathf.Max(0.4f, wOut + 0.7f * (Fbm(co * 9f + 6f, si * 9f + 2f, 2, 67f) - 0.5f));
                minIn = Mathf.Min(minIn, wIn); maxIn = Mathf.Max(maxIn, wIn); minOut = Mathf.Min(minOut, wOut); maxOut = Mathf.Max(maxOut, wOut);
                float rs = c.Orilla(ang);
                for (int f = 0; f < FILAS; f++)
                {
                    float k = filas[f];
                    float r = k < 0.4f ? rs - wIn * (1f - k / 0.4f) : rs + wOut * (k - 0.4f) / 0.6f;
                    var p = c.centro + new Vector2(co, si) * r;
                    float y = Mathf.Max(c.Alto(p) + 0.07f, c.nivel + 0.045f);
                    v.Add(new Vector3(p.x, y, p.y));
                    uv.Add(new Vector2(a / (float)NAH * repes, k));
                }
            }
            for (int a = 0; a < NAH; a++)
                for (int f = 0; f < FILAS - 1; f++)
                {
                    int i0 = a * FILAS + f, i1 = i0 + 1, j0 = i0 + FILAS, j1 = j0 + 1;
                    Cara(v, t, i0, j0, i1); Cara(v, t, i1, j0, j1);
                }
            var m = MallaValida("Orilla_Humeda", v, t, uv);
            if (m == null) { log.Add("Orilla húmeda: no se pudo construir."); return; }
            var mat = MatLit("Orilla_Humeda", Color.white, 0.08f);   // con 0,28 reflejaba el cielo a ángulo rasante: franja blanca
            Transparente(mat);
            mat.renderQueue = (int)RenderQueue.Transparent + 1;               // siempre sobre el agua
            mat.SetTexture("_BaseMap", TexturaOrilla());
            Oclusion(mat, 0.4f);
            EditorUtility.SetDirty(mat);
            Objeto(c.raiz, "Orilla_Humeda", Reutilizar(m, DIR + "/Mallas/Orilla_Humeda.asset"), new[] { mat }, true);
            log.Add("Orilla húmeda: entra " + minIn.ToString("0.0") + "–" + maxIn.ToString("0.0") + " m en el agua y sale " +
                    minOut.ToString("0.0") + "–" + maxOut.ToString("0.0") + " m a tierra.");
        }

        /// v = 0 dentro del agua → 1 en tierra. Barro oscuro con algas en el agua somera, tierra mojada en la orilla
        /// y tierra húmeda que se pierde en el pajonal; los dos bordes se desvanecen a distancias irregulares.
        /// Periódica en u (se repite alrededor de la laguna sin costura).
        static Texture2D TexturaOrilla()
        {
            const int W = 512, H = 64;
            var barro = new Color(0.14f, 0.14f, 0.11f);
            var algas = new Color(0.12f, 0.18f, 0.12f);
            var mojada = new Color(0.24f, 0.21f, 0.15f);
            var humeda = new Color(0.33f, 0.30f, 0.20f);
            var grava = new Color(0.42f, 0.41f, 0.38f);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, k = (y + 0.5f) / H, ang = u * Mathf.PI * 2f;
                    float co = Mathf.Cos(ang), si = Mathf.Sin(ang);
                    float nIn = Mathf.PerlinNoise(3f + co * 2.2f, 7f + si * 2.2f);
                    float nOut = Mathf.PerlinNoise(13f + co * 3.1f, 2f + si * 3.1f);
                    float det = Mathf.PerlinNoise(21f + co * 9f + k * 2f, 4f + si * 9f + k * 2f);
                    var col = Color.Lerp(barro, algas, Ss(0.4f, 0.7f, Mathf.PerlinNoise(31f + co * 5f, 9f + si * 5f)) * 0.6f);
                    col = Color.Lerp(col, mojada, Ss(0.32f, 0.5f, k + (det - 0.5f) * 0.12f));
                    col = Color.Lerp(col, humeda, Ss(0.6f, 0.9f, k + (det - 0.5f) * 0.15f));
                    float piedra = Mathf.PerlinNoise(41f + co * 26f + k * 6f, 17f + si * 26f + k * 6f);
                    if (piedra > 0.74f && k > 0.25f && k < 0.75f) col = Color.Lerp(col, grava, 0.55f);   // gravilla suelta
                    col *= 0.94f + 0.12f * det;
                    float entra = Ss(0.02f + 0.14f * nIn, 0.2f + 0.14f * nIn, k);   // opaco antes de k = 0,34                  // borde dentro del agua
                    float sale = 1f - Ss(0.62f + 0.2f * nOut, 0.9f + 0.1f * nOut, k);               // borde en tierra
                    float tramo = Ss(0.32f, 0.62f, Mathf.PerlinNoise(51f + co * 1.3f, 23f + si * 1.3f));   // rompe la continuidad
                    col.a = Mathf.Clamp01(entra * sale) * (0.82f + 0.12f * det) * Mathf.Lerp(0.55f, 1f, tramo);
                    px[y * W + x] = col;
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            return Guardar(tex, DIR + "/Texturas/Orilla_Humeda.png", false, TextureWrapMode.Repeat);
        }

        /// Oclusión uniforme (mapa gris lineal): atenúa el reflejo del cielo y la luz ambiente sin tocar la luz directa.
        static void Oclusion(Material m, float valor)
        {
            string ruta = DIR + "/Texturas/Oclusion_" + Mathf.RoundToInt(valor * 100f) + ".png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            if (tex == null)
            {
                var t = new Texture2D(8, 8, TextureFormat.RGB24, false);
                var px = new Color[64]; for (int i = 0; i < 64; i++) px[i] = new Color(valor, valor, valor, 1f);
                t.SetPixels(px); t.Apply();
                tex = Guardar(t, ruta, false, TextureWrapMode.Repeat, false);
            }
            m.SetTexture("_OcclusionMap", tex);
            m.SetFloat("_OcclusionStrength", 1f);
            m.EnableKeyword("_OCCLUSIONMAP");
        }

        /// Color según la profundidad real del terreno bajo el agua: turquesa andino apagado (verde y azul que se
        /// mezclan con manchas amplias deformadas), pozas algo más hondas, agua lechosa de harina glaciar donde
        /// desembocan los cauces y una orilla de transparencia irregular que deja ver el suelo húmedo.
        /// Sin bandas cuantizadas ni borde claro: ambos repetían el contorno de la cuenca y la hacían ver elíptica.
        static Texture2D TexturaAgua(Contexto c, Vector2 o0, float lado, out Texture2D oclusion)
        {
            var hondo = new Color(0.030f, 0.255f, 0.300f);
            var medio = new Color(0.055f, 0.370f, 0.375f);
            var bajo = new Color(0.120f, 0.430f, 0.375f);
            var azul = new Color(0.040f, 0.290f, 0.390f);
            var verde = new Color(0.085f, 0.390f, 0.320f);
            var lechoso = new Color(0.200f, 0.470f, 0.450f);
            var suelo = new Color(0.210f, 0.290f, 0.230f);

            var bocas = new List<Vector2>();
            foreach (var cau in c.cauces) bocas.Add(cau[cau.Count - 1]);

            var px = new Color[TEX * TEX];
            var oc = new Color[TEX * TEX];
            for (int y = 0; y < TEX; y++)
                for (int x = 0; x < TEX; x++)
                {
                    float wx = o0.x + (x + 0.5f) / TEX * lado, wz = o0.y + (y + 0.5f) / TEX * lado;
                    float d = c.nivel - c.Alto(wx, wz);

                    // coordenadas deformadas: las manchas no siguen el contorno de la cuenca
                    float qx = wx + 14f * (Fbm(wx * 0.02f, wz * 0.02f, 2, 3f) - 0.5f);
                    float qz = wz + 14f * (Fbm(wx * 0.02f, wz * 0.02f, 2, 9f) - 0.5f);

                    float k = Ss(0f, 3.4f, d);
                    var col = Color.Lerp(bajo, medio, Ss(0f, 0.45f, k));
                    col = Color.Lerp(col, hondo, Ss(0.3f, 1f, k));
                    col = Color.Lerp(col, Color.Lerp(verde, azul, Ss(0.32f, 0.68f, Fbm(qx * 0.018f, qz * 0.018f, 3, 31f))), 0.45f);
                    float poza = Ss(0.58f, 0.74f, Fbm(qx * 0.03f, qz * 0.03f, 2, 77f)) * Ss(0.8f, 2f, d);
                    col = Color.Lerp(col, hondo * 0.85f, poza * 0.55f);
                    float pluma = 0f;
                    foreach (var b in bocas)
                    {
                        float dd = Vector2.Distance(new Vector2(qx, qz), b);
                        pluma = Mathf.Max(pluma, Mathf.Exp(-dd * dd / (16f * 16f)));
                    }
                    col = Color.Lerp(col, lechoso, pluma * 0.5f);
                    col *= 1f + (Fbm(qx * 0.07f, qz * 0.07f, 2, 5f) - 0.5f) * 0.06f;

                    // orilla irregular: el umbral de transparencia se desplaza con ruido (calas y puntas de ± 3 m)
                    float e = d + (Fbm(wx * 0.035f, wz * 0.035f, 3, 13f) - 0.5f) * 0.75f
                                + (Fbm(wx * 0.15f, wz * 0.15f, 2, 41f) - 0.5f) * 0.25f;
                    // sin franja casi transparente: dejaba ver el fondo gris claro y repetía el contorno elíptico.
                    // El borde real lo tapa la franja de tierra húmeda (Orilla_Humeda), que se dibuja encima.
                    float visible = Mathf.Lerp(0.35f, 1f, Ss(0f, 0.6f, e));
                    col = Color.Lerp(col, suelo, (1f - Ss(0f, 0.8f, e)) * 0.45f);
                    col.a = visible * Mathf.Lerp(0.72f, 0.95f, Ss(0f, 1.6f, d));
                    px[y * TEX + x] = col;
                    float o = Mathf.Lerp(0.3f, 0.55f, Ss(0.1f, 1.2f, e));
                    oc[y * TEX + x] = new Color(o, o, o, 1f);
                }
            var to = new Texture2D(TEX, TEX, TextureFormat.RGB24, false);
            to.SetPixels(oc); to.Apply();
            oclusion = Guardar(to, DIR + "/Texturas/Laguna_Oclusion.png", false, TextureWrapMode.Clamp, false);
            var tex = new Texture2D(TEX, TEX, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            return Guardar(tex, DIR + "/Texturas/Laguna_Color.png", false, TextureWrapMode.Clamp);
        }

        /// Ondas suaves e isótropas: octavas giradas y deformadas, con zonas de calma y de brisa (sin franjas paralelas).
        static Texture2D NormalAgua(Vector2 o0, float lado)
        {
            var h = new float[TEXN, TEXN];
            for (int y = 0; y < TEXN; y++)
                for (int x = 0; x < TEXN; x++)
                {
                    float wx = o0.x + x / (float)TEXN * lado, wz = o0.y + y / (float)TEXN * lado;
                    float qx = wx + 3f * (Fbm(wx * 0.08f, wz * 0.08f, 2, 57f) - 0.5f);
                    float qz = wz + 3f * (Fbm(wx * 0.08f, wz * 0.08f, 2, 61f) - 0.5f);
                    float brisa = 0.35f + 0.65f * Ss(0.35f, 0.7f, Fbm(wx * 0.02f, wz * 0.02f, 2, 91f));
                    h[x, y] = brisa * (Fbm(qx * 0.45f, qz * 0.45f, 4, 11f) + 0.5f * Fbm(wx * 0.12f, wz * 0.12f, 2, 23f));
                }
            float paso = lado / TEXN, fuerza = 0.3f;
            var px = new Color[TEXN * TEXN];
            for (int y = 0; y < TEXN; y++)
                for (int x = 0; x < TEXN; x++)
                {
                    float dx = (h[Mathf.Min(x + 1, TEXN - 1), y] - h[Mathf.Max(x - 1, 0), y]) / (2f * paso);
                    float dz = (h[x, Mathf.Min(y + 1, TEXN - 1)] - h[x, Mathf.Max(y - 1, 0)]) / (2f * paso);
                    var n = new Vector3(-dx * fuerza, -dz * fuerza, 1f).normalized;
                    px[y * TEXN + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            var tex = new Texture2D(TEXN, TEXN, TextureFormat.RGB24, false);
            tex.SetPixels(px); tex.Apply();
            return Guardar(tex, DIR + "/Texturas/Laguna_Normal.png", true, TextureWrapMode.Clamp);
        }

        /// Ruido fractal 0–1 con cada octava girada: evita la cuadrícula alineada de Mathf.PerlinNoise.
        static float Fbm(float x, float z, int octavas, float semilla)
        {
            float s = 0f, a = 0.5f, norma = 0f;
            for (int i = 0; i < octavas; i++)
            {
                float ang = 0.62f + i * 1.13f, co = Mathf.Cos(ang), si = Mathf.Sin(ang);
                s += a * Mathf.PerlinNoise(co * x - si * z + semilla + i * 19.1f, si * x + co * z + semilla * 1.7f + i * 7.3f);
                norma += a; x *= 2.03f; z *= 2.03f; a *= 0.5f;
            }
            return s / norma;
        }

        /// Smoothstep clásico entre a y b (Mathf.SmoothStep interpola valores, no es esto).
        static float Ss(float a, float b, float x) => CampoGlaciar.S((x - a) / (b - a));

        // ================================================================== cauces de deshielo (siguen la pendiente real)
        static void Cauces(Contexto c, List<string> log)
        {
            var candidatos = new List<(List<Vector2> pts, float caida)>();
            for (float angG = 55f; angG <= 215f; angG += 8f)        // lado norte/oeste: hacia el glaciar, lejos del sendero
                for (int k = 0; k < 2; k++)
                {
                    float ang = (angG + c.Rf(-3f, 3f)) * Mathf.Deg2Rad;
                    var ini = c.centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (c.Orilla(ang) + 70f + 35f * k);
                    var pts = Trazar(c, ini, out float caida);
                    if (pts != null) candidatos.Add((pts, caida));
                }
            candidatos.Sort((a, b) => b.caida.CompareTo(a.caida));

            // antes: cinta celeste lisa (0,36/0,77/0,75, suavidad 0,85) de borde duro → "tira" geométrica.
            // ahora: textura con centro turquesa oscuro, bordes de suelo mojado que se desvanecen de forma irregular.
            // en la captura 03 seguía viéndose blanco: era el reflejo del cielo (suavidad 0,5) a ángulo rasante
            var mat = MatLit("Cauce_Deshielo", Color.white, 0.2f);
            Transparente(mat);
            mat.SetTexture("_BaseMap", TexturaCauce());
            Oclusion(mat, 0.5f);
            EditorUtility.SetDirty(mat);
            var grupo = Grupo(c.raiz, "Cauces_Deshielo_Laguna");
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            foreach (var cand in candidatos)
            {
                if (c.cauces.Count >= 2) break;
                bool lejos = true;
                foreach (var o in c.cauces)
                    if (Vector2.Distance(o[o.Count - 1], cand.pts[cand.pts.Count - 1]) < 40f || Vector2.Distance(o[0], cand.pts[0]) < 40f) lejos = false;
                if (!lejos) continue;
                var pts = Chaikin(Chaikin(Meandros(cand.pts, c.cauces.Count)));
                c.cauces.Add(pts);
                Cinta(c, pts, v, t, uv);
            }
            var m = MallaValida("Cauces_Laguna", v, t, uv);
            if (m != null) Objeto(grupo, "Cauces", Reutilizar(m, DIR + "/Mallas/Cauces_Laguna.asset"), new[] { mat }, true);
            log.Add("Cauces de deshielo hacia la laguna: " + c.cauces.Count + " (de " + candidatos.Count + " trazados posibles por la pendiente).");
        }

        /// Desciende por la pendiente del terreno hasta la orilla. Null si sube, se atasca o pasa por zona protegida.
        static List<Vector2> Trazar(Contexto c, Vector2 p, out float caida)
        {
            caida = 0f;
            if (!c.Libre(p, 14f, 25f, 8f)) return null;
            var pts = new List<Vector2> { p };
            float h0 = c.Alto(p), h = h0;
            Vector2 dir = (c.centro - p).normalized;
            for (int i = 0; i < 260; i++)
            {
                float gx = c.Alto(p.x + 1f, p.y) - c.Alto(p.x - 1f, p.y), gz = c.Alto(p.x, p.y + 1f) - c.Alto(p.x, p.y - 1f);
                var baja = new Vector2(-gx, -gz);
                var hacia = (c.centro - p).normalized;
                var d = baja.sqrMagnitude > 1e-6f ? baja.normalized + hacia * 0.15f : hacia;   // poco sesgo al centro: menos recto
                dir = (dir * 0.55f + d.normalized * 0.45f).normalized;
                p += dir * 2f;
                float hn = c.Alto(p);
                if (hn > h + 0.15f) return null;                       // subiría: no encaja con la topografía
                h = Mathf.Min(h, hn);
                if (!c.Libre(p, 12f, 22f, 6f)) return null;
                pts.Add(p);
                if (hn < c.nivel + 0.03f)
                {
                    // termina en la línea del agua: la franja de tierra húmeda cubre la desembocadura
                    caida = h0 - c.nivel;
                    return pts.Count >= 25 && caida > 0.8f ? pts : null;
                }
            }
            return null;
        }

        static List<Vector2> Chaikin(List<Vector2> a)
        {
            var b = new List<Vector2> { a[0] };
            for (int i = 0; i < a.Count - 1; i++) { b.Add(Vector2.Lerp(a[i], a[i + 1], 0.25f)); b.Add(Vector2.Lerp(a[i], a[i + 1], 0.75f)); }
            b.Add(a[a.Count - 1]);
            return b;
        }

        /// Meandros suaves (± 1,6 m) para que el trazado no se vea como una línea dibujada; los extremos no se mueven.
        static List<Vector2> Meandros(List<Vector2> a, int semilla)
        {
            var b = new List<Vector2>(a);
            for (int i = 3; i < a.Count - 3; i++)
            {
                var dir = (a[i + 1] - a[i - 1]).normalized;
                float amp = 1.6f * Ss(0f, 6f, i) * Ss(0f, 6f, a.Count - 1 - i);
                b[i] = a[i] + new Vector2(-dir.y, dir.x) * amp * (Fbm(i * 0.06f, semilla * 3.1f, 2, 17f) - 0.5f) * 2f;
            }
            return b;
        }

        /// Cinta de 5 vértices de ancho pegada al terreno: fina en el nacimiento, más ancha abajo y afilada en la
        /// desembocadura (no se apoya sobre la laguna). u: metros a lo largo / 6; v: 0–1 de un borde al otro.
        static void Cinta(Contexto c, List<Vector2> pts, List<Vector3> v, List<int> t, List<Vector2> uv)
        {
            int ini = v.Count;
            float largo = 0f;
            var cortes = new[] { 0.5f, 0.25f, 0f, -0.25f, -0.5f };
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) largo += Vector2.Distance(pts[i], pts[i - 1]);
                float f = i / (float)(pts.Count - 1);
                var dir = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                var lado = new Vector2(-dir.y, dir.x);
                float w = Mathf.Lerp(0.45f, 1.5f, Mathf.Pow(f, 1.3f)) * (0.8f + 0.4f * Fbm(pts[i].x * 0.08f, pts[i].y * 0.08f, 2, 29f));
                w *= Ss(0f, 0.06f, f) * (0.15f + 0.85f * Ss(1f, 0.93f, f));   // nace fino y se afila al entrar al agua
                foreach (float s in cortes)
                {
                    var q = pts[i] + lado * w * s;
                    float y = Mathf.Max(c.Alto(q) + 0.06f, c.nivel + 0.035f);
                    v.Add(new Vector3(q.x, y, q.y));
                    uv.Add(new Vector2(largo / 6f, s + 0.5f));
                }
            }
            int nc = cortes.Length;
            for (int i = 0; i < pts.Count - 1; i++)
                for (int j = 0; j < nc - 1; j++)
                {
                    int a = ini + i * nc + j, b = a + 1, d = a + nc, e = a + nc + 1;
                    Cara(v, t, a, d, b); Cara(v, t, b, d, e);
                }
        }

        /// Textura del cauce (u se repite a lo largo, cada 6 m): centro de agua turquesa apagada, borde de suelo
        /// mojado y bordes que se desvanecen a distinta distancia (sin línea recta). Periódica en u: sin costuras.
        static Texture2D TexturaCauce()
        {
            const int W = 256, H = 64;
            var px = new Color[W * H];
            var agua = new Color(0.07f, 0.33f, 0.34f);
            var mojado = new Color(0.20f, 0.26f, 0.21f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, vv = (y + 0.5f) / H;
                    float ang = u * Mathf.PI * 2f;
                    float ruido = Mathf.PerlinNoise(3f + Mathf.Cos(ang) * 1.6f, 7f + Mathf.Sin(ang) * 1.6f);
                    float ruido2 = Mathf.PerlinNoise(11f + Mathf.Cos(ang) * 4f, 5f + Mathf.Sin(ang) * 4f);
                    float dist = Mathf.Abs(vv - 0.5f) * 2f;                       // 0 centro, 1 borde
                    float hw = 0.62f + 0.25f * (ruido - 0.5f) + 0.12f * (ruido2 - 0.5f);
                    var col = Color.Lerp(agua, mojado, Ss(hw * 0.35f, hw, dist));
                    col *= 0.95f + 0.1f * ruido2;
                    col.a = (1f - Ss(hw * 0.75f, hw + 0.2f, dist)) * 0.85f;
                    px[y * W + x] = col;
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            return Guardar(tex, DIR + "/Texturas/Cauce_Color.png", false, TextureWrapMode.Repeat);
        }

        // ================================================================== orilla y morrena (Holotna)
        static void Orilla(Contexto c, List<string> log)
        {
            var roca1 = AssetDatabase.LoadAssetAtPath<GameObject>(HOLOTNA + "Rock01.prefab");
            var roca2 = AssetDatabase.LoadAssetAtPath<GameObject>(HOLOTNA + "Rock02.prefab");
            var piedras = AssetDatabase.LoadAssetAtPath<GameObject>(HOLOTNA + "Pebbles01.prefab");
            if (roca2 == null || piedras == null) { log.Add("Orilla: falta el paquete Holotna (Rock02/Pebbles01); se omiten rocas y morrena."); return; }

            var puestos = new List<Vector3>();
            bool Sitio(Vector2 p, float sep)
            {
                if (!c.Libre(p, 20f, 22f, 6f)) return false;
                foreach (var q in puestos) if ((new Vector2(q.x, q.y) - p).sqrMagnitude < (sep + q.z) * (sep + q.z)) return false;
                foreach (var cau in c.cauces) foreach (var q in cau) if ((q - p).sqrMagnitude < 9f) return false;
                return true;
            }
            int nRocas = 0, nPiedras = 0, nMorrena = 0;

            // grupos de orilla: en vez de repartir piedras por todo el anillo (que marcaba la elipse), se forman
            // pocas puntas pedregosas que entran en el agua y tramos limpios entre ellas
            var gO = Grupo(c.raiz, "Orilla_Rocas");
            var grupos = new List<float>();
            for (int i = 0; i < 120 && grupos.Count < 5; i++)
            {
                float ang = c.Rf(0f, Mathf.PI * 2f);
                bool lejos = true;
                foreach (var g in grupos) if (Mathf.Abs(Mathf.DeltaAngle(g * Mathf.Rad2Deg, ang * Mathf.Rad2Deg)) < 40f) lejos = false;
                var p = c.centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * c.Orilla(ang);
                if (lejos && Sitio(p, 0f)) grupos.Add(ang);
            }
            foreach (float g in grupos)
            {
                float rs = c.Orilla(g);
                // 1–2 rocas medio hundidas en el centro de la punta
                int nr = c.r.NextDouble() < 0.5 ? 1 : 2;
                for (int i = 0, hechas = 0; i < 30 && hechas < nr; i++)
                {
                    float ang = g + c.Rf(-2.5f, 2.5f) / rs;
                    var p = c.centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (c.Orilla(ang) + c.Rf(-1.8f, 1.2f));
                    if (!Sitio(p, 3f)) continue;
                    bool grande = nRocas < 2 && roca1 != null;
                    if (Poner(c, grande ? roca1 : roca2, gO, p, grande ? c.Rf(1.3f, 1.9f) : c.Rf(0.6f, 1.3f), false, 0.35f, 0.6f) == null) continue;
                    puestos.Add(new Vector3(p.x, p.y, 1.5f)); nRocas++; hechas++;
                }
                // piedras: más densas en la punta, se abren hacia tierra y se pierden en el agua
                for (int i = 0, hechas = 0; i < 40 && hechas < 4; i++)
                {
                    float ang = g + c.Rf(-7f, 7f) / rs;
                    var p = c.centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (c.Orilla(ang) + c.Rf(-2.2f, 3f));
                    if (!Sitio(p, 1.6f)) continue;
                    if (Poner(c, piedras, gO, p, c.Rf(0.8f, 1.4f), true, 0.15f, 1f) == null) continue;
                    puestos.Add(new Vector3(p.x, p.y, 0.8f)); nPiedras++; hechas++;
                }
            }
            // piedras pequeñas de morrena sobre la franja húmeda, en manchas (no repartidas por igual)
            int nChicas = 0;
            for (int i = 0; i < 400 && nChicas < 26; i++)
            {
                float ang = c.Rf(0f, Mathf.PI * 2f);
                if (Fbm(Mathf.Cos(ang) * 3f + 7f, Mathf.Sin(ang) * 3f + 1f, 2, 71f) < 0.52f) continue;
                var p = c.centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (c.Orilla(ang) + c.Rf(-0.8f, 3f));
                if (!Sitio(p, 1.1f)) continue;
                if (Poner(c, piedras, gO, p, c.Rf(0.45f, 0.85f), true, 0.2f, 1f) == null) continue;
                puestos.Add(new Vector3(p.x, p.y, 0.4f)); nChicas++; nPiedras++;
            }

            // un par de rocas sueltas fuera de los grupos
            for (int i = 0; i < 60 && nRocas < grupos.Count * 2 + 2; i++)
            {
                float ang = c.Rf(0f, Mathf.PI * 2f);
                var p = c.centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (c.Orilla(ang) + c.Rf(-1f, 1.5f));
                if (!Sitio(p, 9f)) continue;
                if (Poner(c, roca2, gO, p, c.Rf(0.6f, 1.1f), false, 0.32f, 0.6f) == null) continue;
                puestos.Add(new Vector3(p.x, p.y, 4.5f)); nRocas++;
            }

            // banco de morrena: arco bajo de grava al norte, que represa la laguna por el lado del glaciar
            var gM = Grupo(c.raiz, "Morrena_Laguna");
            for (int i = 0; i < 260 && nMorrena < 16; i++)
            {
                float ang = c.Rf(70f, 150f) * Mathf.Deg2Rad;
                var p = c.centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (c.Orilla(ang) + c.Rf(5f, 12f));
                if (!Sitio(p, 2.6f)) continue;
                bool roca = nMorrena % 5 == 4;
                if (Poner(c, roca ? roca2 : piedras, gM, p, roca ? c.Rf(0.5f, 0.9f) : c.Rf(1.0f, 1.8f), !roca, roca ? 0.25f : 0.1f, 1f) == null) continue;
                puestos.Add(new Vector3(p.x, p.y, 1.2f)); nMorrena++;
            }
            // grava suelta en los márgenes de los cauces
            foreach (var cau in c.cauces)
                for (int i = 6; i < cau.Count - 4; i += 14)
                {
                    var dir = (cau[i + 1] - cau[i - 1]).normalized;
                    var p = cau[i] + new Vector2(-dir.y, dir.x) * ((i / 14) % 2 == 0 ? 1.8f : -1.8f);
                    if (!c.Libre(p, 12f, 22f, 6f)) continue;
                    if (Poner(c, piedras, gM, p, c.Rf(0.6f, 1.0f), true, 0.1f, 1f) != null) nMorrena++;
                }
            log.Add("Orilla: " + nRocas + " rocas y " + nPiedras + " grupos de piedras Holotna; morrena discreta: " + nMorrena + " piezas.");
        }

        static GameObject Poner(Contexto c, GameObject prefab, Transform padre, Vector2 p, float alto, bool porAncho, float hundir, float alinear)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            if (go == null) return null;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var b = Limites(go);
            float medida = porAncho ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
            if (medida < 0.001f) { Object.DestroyImmediate(go); return null; }
            go.transform.localScale = Vector3.one * (alto / medida);
            var td = c.terreno.terrainData; var o = c.terreno.transform.position;
            Vector3 normal = td.GetInterpolatedNormal((p.x - o.x) / td.size.x, (p.y - o.z) / td.size.z);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, normal, alinear)) *
                                    Quaternion.Euler(c.Rf(-4f, 4f), c.Rf(0f, 360f), c.Rf(-4f, 4f));
            var suelo = new Vector3(p.x, c.Alto(p), p.y);
            go.transform.position = suelo;
            b = Limites(go);
            go.transform.position += Vector3.up * (suelo.y - b.min.y - hundir * b.size.y);
            go.isStatic = true;
            Undo.RegisterCreatedObjectUndo(go, U);
            return go;
        }

        // ================================================================== glaciar
        static void Glaciar(Contexto c, Transform macizo, Mesh src, List<string> log)
        {
            var w = macizo.localToWorldMatrix;
            var sv = src.vertices;
            var tris = new List<int>();
            for (int s = 0; s < src.subMeshCount; s++) tris.AddRange(src.GetTriangles(s));
            int nt = tris.Count / 3;

            // campos por vértice (mismos que usó el generador v3)
            var gV = new float[sv.Length]; var vaV = new float[sv.Length]; var uV = new float[sv.Length]; var wv = new Vector3[sv.Length];
            for (int i = 0; i < sv.Length; i++)
            {
                wv[i] = w.MultiplyPoint3x4(sv[i]);
                float a = CampoGlaciar.Altura(wv[i].x, wv[i].z, out float u, out float az, out _, out float valle, out float lomo);
                gV[i] = CampoGlaciar.Glaciar(a, u, valle, lomo, az, wv[i].x, wv[i].z);
                vaV[i] = valle; uV[i] = u;
            }
            var cls = new K[nt];
            var sup = new Superficie();
            for (int k = 0; k < nt; k++)
            {
                int ia = tris[3 * k], ib = tris[3 * k + 1], ic = tris[3 * k + 2];
                Vector3 a = wv[ia], b = wv[ib], cc = wv[ic];
                var n = Vector3.Cross(b - a, cc - a); if (n.y < 0f) n = -n;
                float pend = Vector3.Angle(n, Vector3.up);
                var cen = (a + b + cc) / 3f;
                cls[k] = Clasificar(cen.y, pend, (gV[ia] + gV[ib] + gV[ic]) / 3f, (vaV[ia] + vaV[ib] + vaV[ic]) / 3f, (uV[ia] + uV[ib] + uV[ic]) / 3f, cen.x, cen.z);
                sup.Agregar(a, b, cc);
            }

            // dos pasadas de mayoría entre vecinos: nieve y hielo continuos, sin triángulos sueltos
            var vec = Vecinos(tris, wv, nt);
            for (int pasada = 0; pasada < 2; pasada++)
            {
                var nuevo = (K[])cls.Clone();
                for (int k = 0; k < nt; k++)
                {
                    int a = vec[3 * k], b = vec[3 * k + 1], d = vec[3 * k + 2];
                    K? m = null;
                    if (a >= 0 && b >= 0 && cls[a] == cls[b]) m = cls[a];
                    else if (a >= 0 && d >= 0 && cls[a] == cls[d]) m = cls[a];
                    else if (b >= 0 && d >= 0 && cls[b] == cls[d]) m = cls[b];
                    // solo dentro de la misma familia: no borra las crestas finas de roca entre lenguas
                    if (m.HasValue && m.Value != cls[k] && EsHielo(m.Value) == EsHielo(cls[k])) nuevo[k] = m.Value;
                }
                cls = nuevo;
            }

            var listas = new List<Vector3>[NK];
            for (int k = 0; k < NK; k++) listas[k] = new List<Vector3>();
            var cuenta = new int[NK];
            for (int k = 0; k < nt; k++)
            {
                cuenta[(int)cls[k]]++;
                for (int j = 0; j < 3; j++) listas[(int)cls[k]].Add(sv[tris[3 * k + j]]);
            }
            var mats = new[]
            {
                MatLit("Glaciar_Pajonal", new Color(0.52f, 0.45f, 0.29f), 0.05f),
                MatLit("Glaciar_RocaParda", new Color(0.31f, 0.25f, 0.20f), 0.10f),
                MatLit("Glaciar_RocaOscura", new Color(0.17f, 0.17f, 0.20f), 0.12f),
                // menos blanco puro y menos cian (capturas): nieve gris azulada cálida, hielo azul grisáceo poco brillante
                MatLit("Glaciar_Morrena", new Color(0.47f, 0.45f, 0.41f), 0.05f),
                // con la luz de la escena 0,84 llegaba a blanco puro y el hielo se veía cian: algo más oscuros y menos saturados
                MatLit("Glaciar_HieloSucio", new Color(0.45f, 0.48f, 0.49f), 0.12f),
                MatLit("Glaciar_HieloAzul", new Color(0.50f, 0.58f, 0.63f), 0.22f),
                MatLit("Glaciar_Nieve", new Color(0.76f, 0.79f, 0.82f), 0.10f),
            };
            var go = Objeto(c.raiz, "Glaciar_Mejorado", Construir("Glaciar_Mejorado", listas), mats, false);
            go.transform.SetPositionAndRotation(macizo.position, macizo.rotation);
            go.transform.localScale = macizo.lossyScale;

            // grietas y morrenas frontales sobre la superficie real de la malla
            var grieta = MatLit("Glaciar_Grieta", new Color(0.20f, 0.26f, 0.32f), 0.05f);   // sombra azul oscura, mate: no se lee como línea luminosa
            var cresta = MatLit("Glaciar_MorrenaCresta", new Color(0.57f, 0.54f, 0.49f), 0.05f);
            int nGr = Grietas(c, sup, out Mesh mGr);
            if (mGr != null) Objeto(c.raiz, "Glaciar_Grietas", mGr, new[] { grieta }, false);
            int nMo = Morrenas(sup, out Mesh mMo);
            if (mMo != null) Objeto(c.raiz, "Glaciar_Morrenas", mMo, new[] { cresta }, false);
            var cauce = MatLit("Glaciar_Cauce", new Color(0.22f, 0.34f, 0.36f), 0.15f);
            int nCa = CaucesGlaciar(sup, out Mesh mCa);
            if (mCa != null) { Objeto(c.raiz, "Glaciar_Cauces", mCa, new[] { cauce }, false); c.caucesGlaciar = true; }

            c.glaciarHecho = true;
            float tm = Mathf.Max(1, nt);
            int Pc(params K[] ks) { int s = 0; foreach (var k in ks) s += cuenta[(int)k]; return Mathf.RoundToInt(100f * s / tm); }
            log.Add("Glaciar: nieve " + Pc(K.Nieve) + " %, hielo azul " + Pc(K.HieloAzul) + " %, hielo sucio/morrena " + Pc(K.HieloSucio, K.Morrena) +
                    " %, roca " + Pc(K.RocaOscura, K.RocaParda) + " %, pajonal " + Pc(K.Pajonal) + " %; " + nGr + " grietas, " + nMo + " morrenas frontales y " + nCa + " cauces glaciares.");
        }

        /// u: 0 en la cresta → 1 al pie. La franja de la cresta (u &lt; 0,12) conserva la silueta nevada; debajo, el hielo
        /// solo baja por los valles (lenguas) y entre ellos quedan crestas y paredes de roca.
        static K Clasificar(float h, float p, float g, float valle, float u, float x, float z)
        {
            float n = CampoGlaciar.Ruido(x * 0.004f + 7f, z * 0.004f + 3f);
            bool cresta = u < 0.12f;
            float costilla = Ss(0.32f, 0.16f, valle);                               // 1 entre valles, 0 en el eje de la lengua
            if (g > 0.5f)
            {
                if (p > (cresta ? 62f : 56f)) return K.RocaOscura;                  // paredes y aristas
                if (!cresta && costilla > 0.6f && h < CampoGlaciar.NIEVE + 120f + 70f * (n - 0.5f))
                    return n > 0.45f ? K.RocaOscura : K.RocaParda;                  // crestas de roca entre lenguas
                if (g < 0.6f) return K.HieloSucio;                                  // transición al borde
                if (h > CampoGlaciar.NIEVE + 95f + 50f * (n - 0.5f)) return K.Nieve; // zona de acumulación: nieve continua
                if (valle > 0.3f) return valle < 0.42f ? K.HieloSucio : K.HieloAzul; // lengua: centro azul, márgenes sucios
                return p > 36f ? K.HieloAzul : K.Nieve;
            }
            if (g > 0.3f) return valle > 0.15f || h > CampoGlaciar.NIEVE - 60f ? K.Morrena : K.RocaOscura;
            if (g > 0.1f || h > CampoGlaciar.NIEVE - 40f) return K.RocaOscura;     // halo de roca oscura junto al hielo
            float n2 = CampoGlaciar.Ruido(x * 0.005f + 1f, z * 0.005f + 8f);
            if (p > 40f || h > 260f) return n2 > 0.45f ? K.RocaOscura : K.RocaParda;
            return h > 110f ? K.RocaParda : K.Pajonal;
        }

        static bool EsHielo(K k) => k == K.Nieve || k == K.HieloAzul || k == K.HieloSucio;

        /// Para cada triángulo, los (hasta) 3 triángulos que comparten una arista; -1 si no hay.
        static int[] Vecinos(List<int> tris, Vector3[] wv, int nt)
        {
            var id = new Dictionary<Vector3, int>();
            int Vid(Vector3 p) { if (!id.TryGetValue(p, out int i)) { i = id.Count; id[p] = i; } return i; }
            var ids = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++) ids[i] = Vid(wv[tris[i]]);
            var aristas = new Dictionary<long, int>();
            var res = new int[nt * 3];
            for (int i = 0; i < res.Length; i++) res[i] = -1;
            for (int k = 0; k < nt; k++)
                for (int j = 0; j < 3; j++)
                {
                    int a = ids[3 * k + j], b = ids[3 * k + (j + 1) % 3];
                    long key = ((long)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
                    if (aristas.TryGetValue(key, out int otro))
                    {
                        res[3 * k + j] = otro;
                        for (int q = 0; q < 3; q++) if (res[3 * otro + q] < 0) { res[3 * otro + q] = k; break; }
                    }
                    else aristas[key] = k;
                }
            return res;
        }

        /// Centro de una lengua glaciar (hielo, eje del valle y por debajo de la franja de la cresta).
        static bool Lengua(float x, float z)
        {
            float a = CampoGlaciar.Altura(x, z, out float u, out float az, out _, out float va, out float lo);
            return va > 0.42f && u > 0.12f && CampoGlaciar.Glaciar(a, u, va, lo, az, x, z) > 0.62f;
        }

        static void NormalesDeSuperficie(Mesh m, Superficie sup)
        {
            var vs = m.vertices; var ns = new Vector3[vs.Length];
            for (int i = 0; i < vs.Length; i++) ns[i] = sup.Normal(vs[i].x, vs[i].z);
            m.normals = ns;
        }

        static bool Hielo(float x, float z, float umbral)
        {
            float a = CampoGlaciar.Altura(x, z, out float u, out float az, out _, out float va, out float lo);
            return CampoGlaciar.Glaciar(a, u, va, lo, az, x, z) > umbral;
        }

        /// Grietas transversales en arco en cada lengua y una rimaya bajo las dos cumbres principales.
        static int Grietas(Contexto c, Superficie sup, out Mesh malla)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            int n = 0;
            for (int k = 0; k < CampoGlaciar.VAZ.Length; k++)
            {
                if (CampoGlaciar.VH[k] < 85f) continue;
                float az = CampoGlaciar.VAZ[k];
                CampoGlaciar.Direccion(az, out float dx, out float dz);
                float R = CampoGlaciar.RadioCresta(az), L = CampoGlaciar.LargoFrente(az);
                Lengua(az, dx, dz, R, L, out float rTop, out float rFront, out _);
                if (rTop < 0f || rTop - rFront < 90f) continue;
                float hw = VW[k] * 0.5f;
                for (float s = rFront + 45f; s < rTop - 25f; s += c.Rf(40f, 58f))
                {
                    float izq = c.Rf(0.35f, 1f) * hw, der = c.Rf(0.35f, 1f) * hw;
                    var linea = new List<Vector3>();
                    for (float l = -izq; l <= der; l += 5f)
                    {
                        float sl = s + 18f * (l / hw) * (l / hw);           // arco: los márgenes apuntan aguas arriba
                        float x = CampoGlaciar.CX + dx * sl + dz * l, z = CampoGlaciar.CZ + dz * sl - dx * l;
                        float y = sup.Altura(x, z);
                        if (y == float.MinValue || !Lengua(x, z)) { n += Franja(linea, new Vector2(dx, dz), 2.2f, sup, v, t); linea.Clear(); continue; }
                        linea.Add(new Vector3(x, y, z));
                    }
                    n += Franja(linea, new Vector2(dx, dz), 2.2f, sup, v, t);
                }
            }
            // rimaya: grieta larga al pie de las cumbres (u ≈ 0,1)
            foreach (var rango in new[] { new Vector2(-31f, -14f), new Vector2(15f, 30f) })
            {
                var linea = new List<Vector3>();
                for (float az = rango.x; az <= rango.y; az += 0.4f)
                {
                    CampoGlaciar.Direccion(az, out float dx, out float dz);
                    float s = CampoGlaciar.RadioCresta(az) - 0.1f * CampoGlaciar.LargoFrente(az);
                    float x = CampoGlaciar.CX + dx * s, z = CampoGlaciar.CZ + dz * s;
                    float y = sup.Altura(x, z);
                    if (y == float.MinValue || !Hielo(x, z, 0.7f)) { n += Franja(linea, Radial(linea), 1.8f, sup, v, t); linea.Clear(); continue; }
                    linea.Add(new Vector3(x, y, z));
                }
                n += Franja(linea, Radial(linea), 1.8f, sup, v, t);
            }
            malla = null;
            var m = MallaValida("Glaciar_Grietas", v, t);
            if (m == null) return 0;
            NormalesDeSuperficie(m, sup);   // con la normal de la ladera no se iluminan más que el hielo: sin líneas luminosas
            malla = Reutilizar(m, DIR + "/Mallas/Glaciar_Grietas.asset");
            return n;
        }

        static Vector2 Radial(List<Vector3> linea)
        {
            if (linea.Count == 0) return Vector2.up;
            var p = linea[linea.Count / 2];
            return new Vector2(p.x - CampoGlaciar.CX, p.z - CampoGlaciar.CZ).normalized;
        }

        /// Franja en forma de lente (fina en los extremos) a lo largo de la línea, apoyada en la malla.
        static int Franja(List<Vector3> linea, Vector2 flujo, float ancho, Superficie sup, List<Vector3> v, List<int> t)
        {
            if (linea.Count < 4) return 0;
            int ini = v.Count;
            for (int i = 0; i < linea.Count; i++)
            {
                float f = i / (float)(linea.Count - 1);
                // en f = 1, Sin(PI) en float da ≈ -8,7e-8 y Pow(negativo, 0.7) = NaN: se recorta a 0
                float w = 0.5f + ancho * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(f * Mathf.PI)), 0.7f);
                foreach (float sg in new[] { 1f, -1f })
                {
                    float x = linea[i].x + flujo.x * w * sg, z = linea[i].z + flujo.y * w * sg;
                    float y = sup.Altura(x, z);
                    v.Add(new Vector3(x, (y == float.MinValue ? linea[i].y : y) + 1.0f, z));
                }
            }
            for (int i = 0; i < linea.Count - 1; i++)
            {
                int a = ini + 2 * i;
                Cara(v, t, a, a + 2, a + 1); Cara(v, t, a + 1, a + 2, a + 3);
            }
            return 1;
        }

        /// Tramo de hielo de la lengua en el eje del valle: rTop (arriba), rFront (último hielo), rFin (fin del glaciar).
        static void Lengua(float az, float dx, float dz, float R, float L, out float rTop, out float rFront, out float rFin)
        {
            rTop = -1f; rFront = -1f; rFin = -1f;
            for (float s = R - 0.08f * L; s > R - L; s -= 8f)
            {
                float x = CampoGlaciar.CX + dx * s, z = CampoGlaciar.CZ + dz * s;
                float a = CampoGlaciar.Altura(x, z, out float u, out float a2, out _, out float va, out float lo);
                float g = CampoGlaciar.Glaciar(a, u, va, lo, a2, x, z);
                if (g > 0.65f && va > 0.3f) { if (rTop < 0f) rTop = s; rFront = s; }
                else if (rTop > 0f && g < 0.45f) { rFin = s; break; }
            }
        }

        /// Cauces de deshielo estrechos (3–6 m) desde el frente de cada lengua hasta el pie, siguiendo la malla.
        /// Sustituyen a los del generador compartido (12–22 m, turquesa brillante), que se veían como tiras cian.
        static int CaucesGlaciar(Superficie sup, out Mesh malla)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            int n = 0;
            for (int k = 0; k < CampoGlaciar.VAZ.Length; k++)
            {
                if (CampoGlaciar.VH[k] < 85f) continue;
                float az = CampoGlaciar.VAZ[k];
                CampoGlaciar.Direccion(az, out float dx, out float dz);
                float R = CampoGlaciar.RadioCresta(az), L = CampoGlaciar.LargoFrente(az);
                Lengua(az, dx, dz, R, L, out float rTop, out _, out float rFin);
                float r1 = R - 0.97f * L;
                if (rTop < 0f || rFin < 0f || rFin - r1 < 60f) continue;
                var eje = new List<Vector3>();
                for (float s = rFin; s >= r1; s -= 10f)
                {
                    float f = (rFin - s) / (rFin - r1);
                    float m = 9f * Mathf.Sin(s * 0.025f + k * 1.7f) * CampoGlaciar.S(f / 0.15f);   // meandros
                    float x = CampoGlaciar.CX + dx * s + dz * m, z = CampoGlaciar.CZ + dz * s - dx * m;
                    float y = sup.Altura(x, z);
                    if (y == float.MinValue || y < 36f) break;   // bajo el altiplano lejano no se ve
                    eje.Add(new Vector3(x, y, z));
                }
                if (eje.Count < 6) continue;
                int ini = v.Count;
                for (int i = 0; i < eje.Count; i++)
                {
                    float f = i / (float)(eje.Count - 1);
                    float w = Mathf.Lerp(3f, 6f, f) * Mathf.Lerp(0.3f, 1f, CampoGlaciar.S(f / 0.08f)) * 0.5f;
                    foreach (float sg in new[] { 1f, -1f })
                    {
                        float x = eje[i].x + dz * w * sg, z = eje[i].z - dx * w * sg;
                        float y = sup.Altura(x, z);
                        v.Add(new Vector3(x, (y == float.MinValue ? eje[i].y : y) + 1.0f, z));
                    }
                }
                for (int i = 0; i < eje.Count - 1; i++)
                {
                    int a = ini + 2 * i;
                    Cara(v, t, a, a + 2, a + 1); Cara(v, t, a + 1, a + 2, a + 3);
                }
                n++;
            }
            malla = null;
            var mm = MallaValida("Glaciar_Cauces", v, t);
            if (mm == null) return 0;
            NormalesDeSuperficie(mm, sup);
            malla = Reutilizar(mm, DIR + "/Mallas/Glaciar_Cauces.asset");
            return n;
        }

        /// Crestas de morrena frontal en arco delante de cada lengua, abiertas en el centro por el cauce.
        static int Morrenas(Superficie sup, out Mesh malla)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            int n = 0;
            for (int k = 0; k < CampoGlaciar.VAZ.Length; k++)
            {
                if (CampoGlaciar.VH[k] < 85f) continue;
                float az = CampoGlaciar.VAZ[k];
                CampoGlaciar.Direccion(az, out float dx, out float dz);
                float R = CampoGlaciar.RadioCresta(az), L = CampoGlaciar.LargoFrente(az);
                Lengua(az, dx, dz, R, L, out float rTop, out _, out float rFin);
                if (rTop < 0f || rFin < 0f) continue;
                float hw = VW[k] * 0.75f, s0 = rFin - 20f;
                foreach (float lado in new[] { -1f, 1f })
                {
                    var cr = new List<Vector3>();
                    for (float l = 14f; l <= hw; l += 6f)
                    {
                        float ll = l * lado;
                        float sl = s0 + 45f * (l / hw) * (l / hw);
                        float x = CampoGlaciar.CX + dx * sl + dz * ll, z = CampoGlaciar.CZ + dz * sl - dx * ll;
                        if (sup.Altura(x, z) == float.MinValue) break;
                        cr.Add(new Vector3(x, 0f, z));
                    }
                    if (cr.Count < 4) continue;
                    int ini = v.Count;
                    for (int i = 0; i < cr.Count; i++)
                    {
                        float f = i / (float)(cr.Count - 1);
                        float alto = 7f * Mathf.Sin(Mathf.Lerp(0.15f, 1f, f) * Mathf.PI) + 0.5f;
                        foreach (float off in new[] { -12f, 0f, 12f })
                        {
                            float x = cr[i].x + dx * off, z = cr[i].z + dz * off;
                            float y = sup.Altura(x, z);
                            if (y == float.MinValue) y = sup.Altura(cr[i].x, cr[i].z);
                            v.Add(new Vector3(x, y + (off == 0f ? alto : 0.3f), z));
                        }
                    }
                    for (int i = 0; i < cr.Count - 1; i++)
                        for (int j = 0; j < 2; j++)
                        {
                            int a = ini + 3 * i + j;
                            Cara(v, t, a, a + 3, a + 1); Cara(v, t, a + 1, a + 3, a + 4);
                        }
                    n++;
                }
            }
            malla = null;
            if (t.Count == 0) return 0;
            // caras planas, como el resto del macizo
            var fv = new List<Vector3>(t.Count); var ft = new List<int>(t.Count);
            foreach (int i in t) { ft.Add(fv.Count); fv.Add(v[i]); }
            var m = MallaValida("Glaciar_Morrenas", fv, ft);
            if (m == null) return 0;
            malla = Reutilizar(m, DIR + "/Mallas/Glaciar_Morrenas.asset");
            return n;
        }

        // ================================================================== comprobación desde la cámara
        static void Comprobar(Contexto c, List<string> log)
        {
            var cam = CamaraPrincipal();
            if (cam == null) { log.Add("Vista: no hay cámara principal para comprobar."); return; }
            Vector3 o = cam.transform.position;

            var objetivos = new List<(string, Vector3)>();
            var rec = P.BuscarRaiz(c.escena, "=== RECORRIDO (generado) ===");
            if (rec != null)
            {
                var g = rec.transform.Find("Guardian");
                if (g != null) objetivos.Add(("Guardián", g.position + Vector3.up * 1f));
                var hitos = rec.transform.Find("Hitos_Informacion");
                if (hitos != null) foreach (Transform h in hitos) objetivos.Add((h.name, h.position + Vector3.up * 1.2f));
            }
            for (int i = 0; i < P.SENDERO.Length - 1; i++)
                for (float f = 0f; f < 1f; f += 0.1f)
                {
                    var p = Vector2.Lerp(P.SENDERO[i], P.SENDERO[i + 1], f);
                    objetivos.Add(("sendero", new Vector3(p.x, c.Alto(p) + 0.3f, p.y)));
                }

            var rends = c.raiz.GetComponentsInChildren<Renderer>(true);
            var tapados = new HashSet<string>();
            foreach (var (nombre, p) in objetivos)
            {
                var ray = new Ray(o, (p - o).normalized);
                float dist = Vector3.Distance(o, p);
                foreach (var r in rends)
                    if (LimitesValidos(r) && r.bounds.IntersectRay(ray, out float d) && d < dist - 0.5f && Cruza(r, ray, dist)) { tapados.Add(nombre + " ← " + r.name); break; }
            }
            log.Add(tapados.Count == 0
                ? "Vista inicial: ningún objeto nuevo se interpone entre la cámara y el Guardián, los hitos o el sendero (" + objetivos.Count + " comprobaciones)."
                : "Vista inicial: posibles tapados → " + string.Join(", ", tapados));

            string EnPantalla(Vector3 w) { var vp = cam.WorldToViewportPoint(w); return vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f ? "sí" : "no"; }
            log.Add("Desde la cámara inicial: laguna en pantalla: " + EnPantalla(new Vector3(c.centro.x, c.nivel, c.centro.y)) +
                    "; glaciar en pantalla: " + EnPantalla(new Vector3(-150f, 330f, 2050f)) + ".");
        }

        /// Comprueba la malla local antes de pedir Renderer.bounds (que con NaN registra "Invalid worldAABB").
        static bool LimitesValidos(Renderer r)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && (mf.sharedMesh == null || !Valido(mf.sharedMesh.bounds)))
            {
                Debug.LogWarning("[Agua y glaciar] '" + r.name + "' tiene una malla sin límites válidos; se omite en la comprobación.", r);
                return false;
            }
            return Valido(r.transform.position) && Valido(r.transform.lossyScale);
        }

        /// Para mallas propias (sin collider) se afina con los triángulos; los prefabs se quedan con la caja.
        static bool Cruza(Renderer r, Ray ray, float dist)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.sharedMesh.vertexCount > 200000) return true;
            if (PrefabUtility.IsPartOfPrefabInstance(r)) return true;
            var m = mf.sharedMesh; var v = m.vertices; var tri = m.triangles; var w = r.transform.localToWorldMatrix;
            for (int i = 0; i < tri.Length; i += 3)
                if (RayoTri(ray, w.MultiplyPoint3x4(v[tri[i]]), w.MultiplyPoint3x4(v[tri[i + 1]]), w.MultiplyPoint3x4(v[tri[i + 2]]), out float d) && d < dist - 0.5f)
                    return true;
            return false;
        }

        static bool RayoTri(Ray r, Vector3 a, Vector3 b, Vector3 c, out float d)
        {
            d = 0f;
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(r.direction, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-8f) return false;
            float inv = 1f / det; Vector3 s = r.origin - a;
            float u = Vector3.Dot(s, p) * inv; if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float v = Vector3.Dot(r.direction, q) * inv; if (v < 0f || u + v > 1f) return false;
            d = Vector3.Dot(e2, q) * inv;
            return d > 0f;
        }

        // ================================================================== utilidades
        class Superficie
        {
            const float CELDA = 100f;
            readonly List<Vector3> v = new List<Vector3>();
            readonly Dictionary<long, List<int>> cubos = new Dictionary<long, List<int>>();
            static long Kc(int i, int j) => ((long)i << 32) ^ (uint)j;
            static int Ce(float a) => Mathf.FloorToInt(a / CELDA);

            public void Agregar(Vector3 a, Vector3 b, Vector3 c)
            {
                int id = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                int i0 = Ce(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), i1 = Ce(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
                int j0 = Ce(Mathf.Min(a.z, Mathf.Min(b.z, c.z))), j1 = Ce(Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        if (!cubos.TryGetValue(Kc(i, j), out var l)) cubos[Kc(i, j)] = l = new List<int>();
                        l.Add(id);
                    }
            }

            /// Normal (hacia arriba) del triángulo de la malla sobre (x, z); arriba si no hay malla.
            public Vector3 Normal(float x, float z)
            {
                float h = float.MinValue; var n = Vector3.up;
                if (!cubos.TryGetValue(Kc(Ce(x), Ce(z)), out var l)) return n;
                foreach (int id in l)
                {
                    Vector3 a = v[id], b = v[id + 1], c = v[id + 2];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-6f) continue;
                    float w1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                    float w2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                    float w3 = 1f - w1 - w2;
                    if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
                    float y = w1 * a.y + w2 * b.y + w3 * c.y;
                    if (y <= h) continue;
                    var nn = Vector3.Cross(b - a, c - a);
                    if (nn.sqrMagnitude < 1e-8f) continue;
                    h = y; n = nn.y < 0f ? -nn.normalized : nn.normalized;
                }
                return n;
            }

            public float Altura(float x, float z)
            {
                float h = float.MinValue;
                if (!cubos.TryGetValue(Kc(Ce(x), Ce(z)), out var l)) return h;
                foreach (int id in l)
                {
                    Vector3 a = v[id], b = v[id + 1], c = v[id + 2];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-6f) continue;
                    float w1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                    float w2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                    float w3 = 1f - w1 - w2;
                    if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
                    h = Mathf.Max(h, w1 * a.y + w2 * b.y + w3 * c.y);
                }
                return h;
            }
        }

        static Mesh Construir(string nombre, List<Vector3>[] listas)
        {
            var v = new List<Vector3>();
            var m = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
            var subs = new List<int>[listas.Length];
            for (int k = 0; k < listas.Length; k++)
            {
                subs[k] = new List<int>(listas[k].Count);
                var l = listas[k];
                for (int i = 0; i + 2 < l.Count; i += 3)
                {
                    if (!Valido(l[i]) || !Valido(l[i + 1]) || !Valido(l[i + 2])) { descartados++; continue; }
                    for (int j = 0; j < 3; j++) { subs[k].Add(v.Count); v.Add(l[i + j]); }
                }
            }
            m.SetVertices(v);
            m.subMeshCount = listas.Length;
            for (int k = 0; k < listas.Length; k++) m.SetTriangles(subs[k], k);
            m.RecalculateNormals();   // vértices sin compartir → caras planas, como el macizo v3
            m.RecalculateBounds();
            return Reutilizar(m, DIR + "/Mallas/" + nombre + ".asset");
        }

        // ------------------------------------------------------------------ validación de geometría
        const float LIMITE = 20000f;   // el macizo llega a ±3000 m y la cordillera lejana a ±5200 m
        static int descartados;        // triángulos descartados en la última ejecución

        static bool Valido(Vector3 p) =>
            !float.IsNaN(p.x) && !float.IsNaN(p.y) && !float.IsNaN(p.z) &&
            !float.IsInfinity(p.x) && !float.IsInfinity(p.y) && !float.IsInfinity(p.z) &&
            Mathf.Abs(p.x) < LIMITE && Mathf.Abs(p.y) < LIMITE && Mathf.Abs(p.z) < LIMITE;

        static bool Valido(Bounds b) => Valido(b.center) && Valido(b.extents);

        /// Malla de una submalla sin triángulos con vértices NaN, infinitos o extremos; solo con los vértices usados,
        /// así los límites se calculan sobre geometría real. Null si no queda nada.
        static Mesh MallaValida(string nombre, List<Vector3> v, List<int> t, List<Vector2> uv = null)
        {
            var nv = new List<Vector3>(v.Count); var nt = new List<int>(t.Count); var nuv = new List<Vector2>(v.Count);
            bool UvOk(int i) => uv == null || (!float.IsNaN(uv[i].x) && !float.IsNaN(uv[i].y) && !float.IsInfinity(uv[i].x) && !float.IsInfinity(uv[i].y));
            var mapa = new Dictionary<int, int>();
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                if (!Valido(v[t[i]]) || !Valido(v[t[i + 1]]) || !Valido(v[t[i + 2]]) || !UvOk(t[i]) || !UvOk(t[i + 1]) || !UvOk(t[i + 2])) { descartados++; continue; }
                for (int j = 0; j < 3; j++)
                {
                    if (!mapa.TryGetValue(t[i + j], out int id)) { id = nv.Count; nv.Add(v[t[i + j]]); if (uv != null) nuv.Add(uv[t[i + j]]); mapa[t[i + j]] = id; }
                    nt.Add(id);
                }
            }
            if (nt.Count == 0) return null;
            var m = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(nv); if (uv != null) m.SetUVs(0, nuv); m.SetTriangles(nt, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static void Cara(List<Vector3> v, List<int> t, int a, int b, int c)
        {
            if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y < 0f) { int s = b; b = c; c = s; }
            t.Add(a); t.Add(b); t.Add(c);
        }

        static GameObject Objeto(Transform padre, string nombre, Mesh malla, Material[] mats, bool sombras)
        {
            if (malla == null || !Valido(malla.bounds))
                throw new System.InvalidOperationException("La malla de '" + nombre + "' tiene límites inválidos (NaN/Infinity o fuera de ±" + LIMITE + " m).");
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = sombras;
            if (!sombras) { mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; }
            go.isStatic = true;
            Undo.RegisterCreatedObjectUndo(go, U);
            return go;
        }

        static Transform Grupo(Transform padre, string nombre)
        {
            var g = new GameObject(nombre);
            g.transform.SetParent(padre, false);
            Undo.RegisterCreatedObjectUndo(g, U);
            return g.transform;
        }

        static Material MatLit(string nombre, Color c, float liso)
        {
            string ruta = DIR + "/Materiales/" + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre }; AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", liso);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Transparente(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
        }

        static Texture2D Guardar(Texture2D tex, string ruta, bool normal, TextureWrapMode modo, bool srgb = true)
        {
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !normal && srgb;
            imp.alphaSource = normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = !normal;
            imp.wrapMode = modo;
            imp.mipmapEnabled = true;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        static TA Reutilizar<TA>(TA nuevo, string ruta) where TA : Object
        {
            var existente = AssetDatabase.LoadAssetAtPath<TA>(ruta);
            if (existente == null) { AssetDatabase.CreateAsset(nuevo, ruta); return nuevo; }
            string nombre = existente.name;
            EditorUtility.CopySerialized(nuevo, existente);
            existente.name = nombre;
            EditorUtility.SetDirty(existente);
            Object.DestroyImmediate(nuevo);
            return existente;
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static Camera CamaraPrincipal()
        {
            var cam = Camera.main;
            if (cam == null) { var g = GameObject.Find("Main Camera"); if (g != null) cam = g.GetComponent<Camera>(); }
            return cam;
        }

        static Transform BuscarHijo(Scene escena, string raiz, string hijo)
        {
            var r = P.BuscarRaiz(escena, raiz);
            return r != null ? r.transform.Find(hijo) : null;
        }

        static MeshRenderer RendererDe(Scene escena, string raiz, string hijo)
        {
            var t = BuscarHijo(escena, raiz, hijo);
            return t != null ? t.GetComponent<MeshRenderer>() : null;
        }

        static void Foto(string dir, string nombre, Vector3 pos, Vector3 mirar, float fov)
        {
            var go = new GameObject("_camFoto") { hideFlags = HideFlags.HideAndDontSave };
            var c = go.AddComponent<Camera>();
            c.transform.position = pos; c.transform.LookAt(mirar);
            c.fieldOfView = fov; c.nearClipPlane = 0.1f; c.farClipPlane = 6000f; c.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(1600, 900, 24);
            c.targetTexture = rt; c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = prev; c.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }

        static Scene AbrirPrueba()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(P.PRUEBA) == null) { Aviso("No existe Carlos_ArtTest."); return default; }
            var escena = SceneManager.GetActiveScene();
            if (escena.path == P.PRUEBA) return escena;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return default;
            return EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        static void Aviso(string msg) => EditorUtility.DisplayDialog("Agua y glaciar de la prueba", msg, "OK");
    }
}
