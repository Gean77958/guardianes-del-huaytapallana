using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using P = Guardianes.EditorTools.CrearPruebaArteHolotna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Unifica el agua y el glaciar de Carlos_ArtTest sin regenerar nada.
    ///   · Paleta glaciar común: grietas, cauces del glaciar y agua comparten la misma familia turquesa-azul.
    ///   · Corrige la transparencia: la orilla húmeda vuelve a dibujarse sobre el agua y deja de brillar en blanco.
    ///   · Agua lechosa de harina glaciar (textura derivada) y sonda de reflexión: la laguna refleja el nevado real.
    ///   · Transición propia (low-poly, sin Holotna): bloques de morrena facetados en la orilla norte con los mismos
    ///     materiales del macizo. (Se probaron manchas de nieve residual: en la pampa plana parecían charcos; se descartaron.)
    /// Todo lo nuevo vive en "=== AGUA Y GLACIAR (prueba) ===/Transicion_Agua_Glaciar"; al repetir el menú solo se
    /// reconstruye ese grupo. Los materiales se editan en su sitio (mismo GUID). Si se vuelve a ejecutar
    /// "★ Mejorar agua y glaciar de la prueba", hay que repetir este menú (aquel restablece sus colores).
    /// </summary>
    public static class UnificarAguaGlaciarPrueba
    {
        const string RAIZ = MejorarAguaGlaciarPrueba.RAIZ;
        const string DIR = "Assets/_Proyecto/Ambientacion/PruebaArte/AguaGlaciar";
        const string GRUPO = "Transicion_Agua_Glaciar";
        const string U = "Unificar agua y glaciar";
        const int SEMILLA = 2207;
        const float ALFA_ORILLA = 0.55f;

        // ================================================================== paleta glaciar común
        // Una sola familia de color para hielo y agua: el agua es hielo fundido, así que comparten matiz (≈ 188–198°).
        static class Paleta
        {
            public static readonly Color Nieve = new Color(0.78f, 0.81f, 0.84f);      // zona de acumulación del macizo
            public static readonly Color HieloAzul = new Color(0.47f, 0.60f, 0.65f);  // lenguas: azul con un punto turquesa
            public static readonly Color HieloSucio = new Color(0.45f, 0.48f, 0.49f); // márgenes de las lenguas
            public static readonly Color Grieta = new Color(0.09f, 0.25f, 0.30f);     // = agua honda de la laguna
            public static readonly Color CauceGlaciar = new Color(0.15f, 0.38f, 0.40f); // = agua de deshielo de los cauces
            public static readonly Color AguaLechosa = new Color(0.33f, 0.51f, 0.54f);  // harina glaciar en suspensión
        }
        const float MEZCLA_LECHOSA = 0.5f;          // con 0,38 seguía leyéndose turquesa de piscina (capturas v2)
        const float LISO_LAGUNA = 0.62f;            // con la sonda, más suavidad deja ver el reflejo del nevado

        // ================================================================== menús
        [MenuItem("Guardianes/Arte/★ Unificar agua y glaciar de la prueba", priority = 8)]
        public static void Unificar()
        {
            var escena = AbrirPrueba(true);
            if (!escena.IsValid()) return;
            var log = new List<string>();
            bool ok = Aplicar(escena, log);
            string resumen = string.Join("\n", log);
            Debug.Log("[Unificar agua y glaciar] " + resumen.Replace("\n", " | "));
            EditorUtility.DisplayDialog("Unificar agua y glaciar", (ok ? "Listo.\n\n" : "No se aplicó.\n\n") + resumen, "OK");
        }

        [MenuItem("Guardianes/Arte/📷 Capturas unificación agua-glaciar", priority = 9)]
        public static void CapturasMenu()
        {
            var escena = AbrirPrueba(true);
            if (!escena.IsValid()) return;
            string dir = Capturas(escena, "manual");
            EditorUtility.RevealInFinder(dir);
        }

        // ================================================================== modo batch (Unity cerrado)
        /// unity run -- -executeMethod Guardianes.EditorTools.UnificarAguaGlaciarPrueba.BatchCapturas -etiqueta antes
        public static void BatchCapturas()
        {
            int code = 0;
            try
            {
                var escena = AbrirPrueba(false);
                if (!escena.IsValid()) throw new System.Exception("No se pudo abrir Carlos_ArtTest.");
                Debug.Log("[Unificar agua y glaciar] Capturas en " + Capturas(escena, Arg("-etiqueta", "batch")));
            }
            catch (System.Exception e) { Debug.LogError("[Unificar agua y glaciar] " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// unity run -- -executeMethod Guardianes.EditorTools.UnificarAguaGlaciarPrueba.BatchAplicar
        public static void BatchAplicar()
        {
            int code = 0;
            try
            {
                var escena = AbrirPrueba(false);
                if (!escena.IsValid()) throw new System.Exception("No se pudo abrir Carlos_ArtTest.");
                var log = new List<string>();
                if (!Aplicar(escena, log)) code = 2;
                foreach (var l in log) Debug.Log("[Unificar agua y glaciar] " + l);
                if (code == 0) Debug.Log("[Unificar agua y glaciar] Capturas en " + Capturas(escena, Arg("-etiqueta", "despues")));
            }
            catch (System.Exception e) { Debug.LogError("[Unificar agua y glaciar] " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        static string Arg(string nombre, string porDefecto)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == nombre) return a[i + 1];
            return porDefecto;
        }

        // ================================================================== aplicar
        class Ctx
        {
            public Terrain terreno; public Transform raiz, grupo; public System.Random r;
            public float nivel; public Vector2 centro; public float[] orilla;
            public Vector3 luz;                                   // dirección hacia la que apunta el sol
            public readonly List<Vector2> protegidos = new List<Vector2>();
            public readonly List<Vector2> hitos = new List<Vector2>();
            public readonly List<Vector3> ocupados = new List<Vector3>();   // x, z, radio (rocas existentes y lo nuevo)
            public readonly List<Vector2> cauces = new List<Vector2>();

            public float Alto(float x, float z) => terreno.SampleHeight(new Vector3(x, 0f, z)) + terreno.transform.position.y;
            public float Alto(Vector2 p) => Alto(p.x, p.y);
            public float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);

            public Vector3 Normal(Vector2 p)
            {
                var td = terreno.terrainData; var o = terreno.transform.position;
                return td.GetInterpolatedNormal((p.x - o.x) / td.size.x, (p.y - o.z) / td.size.z);
            }

            public float Orilla(float ang)
            {
                int n = orilla.Length;
                float f = Mathf.Repeat(ang / (Mathf.PI * 2f), 1f) * n;
                int i = Mathf.FloorToInt(f) % n;
                return Mathf.Lerp(orilla[i], orilla[(i + 1) % n], f - Mathf.Floor(f));
            }

            public bool Libre(Vector2 p, float radio)
            {
                if (P.DistSendero(p) < 20f + radio) return false;
                foreach (var h in hitos) if ((h - p).sqrMagnitude < (25f + radio) * (25f + radio)) return false;
                foreach (var q in protegidos) if ((q - p).sqrMagnitude < (8f + radio) * (8f + radio)) return false;
                foreach (var q in ocupados) { float d = q.z + radio; if ((new Vector2(q.x, q.y) - p).sqrMagnitude < d * d) return false; }
                foreach (var q in cauces) if ((q - p).sqrMagnitude < (3f + radio) * (3f + radio)) return false;
                return true;
            }
        }

        static bool Aplicar(Scene escena, List<string> log)
        {
            var raiz = P.BuscarRaiz(escena, RAIZ);
            if (raiz == null) { log.Add("Falta '" + RAIZ + "'. Ejecuta antes Guardianes → Arte → ★ Mejorar agua y glaciar de la prueba."); return false; }
            var laguna = raiz.transform.Find("Laguna_Turquesa");
            if (laguna == null) { log.Add("Falta '" + RAIZ + "/Laguna_Turquesa'. No se modificó nada."); return false; }
            var terreno = P.BuscarTerreno();
            if (terreno == null) { log.Add("La escena no tiene terreno. No se modificó nada."); return false; }
            foreach (var n in new[] { "Orilla_Humeda", "Glaciar_Mejorado", "Glaciar_Grietas", "Glaciar_Cauces", "Cauces_Deshielo_Laguna" })
                if (raiz.transform.Find(n) == null) log.Add("Aviso: no está '" + n + "' (se omite lo que dependa de él).");

            var c = new Ctx
            {
                terreno = terreno, raiz = raiz.transform, r = new System.Random(SEMILLA),
                nivel = laguna.position.y - 0.02f, centro = new Vector2(laguna.position.x, laguna.position.z),
            };
            var sol = RenderSettings.sun != null ? RenderSettings.sun : Object.FindFirstObjectByType<Light>();
            c.luz = sol != null ? sol.transform.forward : new Vector3(0.3f, -0.8f, 0.5f).normalized;
            CalcularOrilla(c);
            Proteger(escena, c);

            // grupo propio: se reutiliza y se vacía (solo este grupo)
            Transform grupo = null;
            for (int i = raiz.transform.childCount - 1; i >= 0; i--)
            {
                var ch = raiz.transform.GetChild(i);
                if (ch.name != GRUPO) continue;
                if (grupo == null) grupo = ch; else Undo.DestroyObjectImmediate(ch.gameObject);
            }
            if (grupo == null)
            {
                var g = new GameObject(GRUPO);
                Undo.RegisterCreatedObjectUndo(g, U);
                g.transform.SetParent(raiz.transform, false);
                grupo = g.transform;
            }
            for (int i = grupo.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(grupo.GetChild(i).gameObject);
            grupo.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            grupo.localScale = Vector3.one;
            c.grupo = grupo;

            Materiales(log);
            BloquesMorrena(c, log);
            Reflejo(c, laguna, log);
            Comprobar(escena, c, log);

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            return true;
        }

        // ================================================================== materiales (en su sitio)
        static void Materiales(List<string> log)
        {
            var cambios = new List<string>();
            void Pintar(string n, Color col, float liso)
            {
                var m = Mat(n); if (m == null) { cambios.Add(n + " (no existe)"); return; }
                Undo.RecordObject(m, U);
                m.SetColor("_BaseColor", col); m.SetColor("_Color", col);
                m.SetFloat("_Smoothness", liso);
                EditorUtility.SetDirty(m); cambios.Add(n);
            }
            Pintar("Glaciar_Nieve", Paleta.Nieve, 0.10f);
            Pintar("Glaciar_HieloAzul", Paleta.HieloAzul, 0.24f);
            Pintar("Glaciar_HieloSucio", Paleta.HieloSucio, 0.12f);
            Pintar("Glaciar_Grieta", Paleta.Grieta, 0.05f);
            Pintar("Glaciar_Cauce", Paleta.CauceGlaciar, 0.30f);

            // Transparentes. URP revalida los materiales: con "conservar especular" activo usa mezcla premultiplicada y
            // los bordes casi transparentes reflejan el cielo entero (franja blanca); y fija la cola en 3000 + _QueueOffset,
            // así que la orilla perdía su 3001 y competía con el agua por el orden de dibujo.
            Transparente(Mat("Orilla_Humeda"), false, 1, cambios);
            Transparente(Mat("Cauce_Deshielo"), false, 0, cambios);
            Transparente(Mat("Laguna_Turquesa"), true, 0, cambios);   // el agua sí conserva el reflejo

            // la franja húmeda se leía como un contorno negro continuo (capturas "antes"): más transparente, se funde
            // con el terreno y con el agua sin perder el borde irregular de la textura
            var orilla = Mat("Orilla_Humeda");
            if (orilla != null) { Undo.RecordObject(orilla, U); orilla.SetColor("_BaseColor", new Color(1f, 0.97f, 0.92f, ALFA_ORILLA)); EditorUtility.SetDirty(orilla); }
            log.Add("Materiales ajustados en su sitio (mismo GUID): " + string.Join(", ", cambios) + ".");
            AguaGlaciar(log);
        }

        /// El agua salía turquesa de piscina (muy saturada) frente al hielo gris azulado del macizo. Las lagunas
        /// glaciares son lechosas por la harina de roca: se deriva Laguna_Color_Glaciar.png de Laguna_Color.png
        /// (que no se toca) acercando cada píxel a ese turquesa lechoso. Siempre se parte del original: repetir el
        /// menú no acumula el efecto.
        static void AguaGlaciar(List<string> log)
        {
            var mat = Mat("Laguna_Turquesa");
            string origen = DIR + "/Texturas/Laguna_Color.png", destino = DIR + "/Texturas/Laguna_Color_Glaciar.png";
            if (mat == null || !File.Exists(origen)) { log.Add("Agua glaciar: falta Laguna_Turquesa o Laguna_Color.png; se omite."); return; }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(origen))) { Object.DestroyImmediate(tex); log.Add("Agua glaciar: no se pudo leer Laguna_Color.png."); return; }
            var px = tex.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                var lechoso = Color.Lerp(c, Paleta.AguaLechosa, MEZCLA_LECHOSA);
                lechoso.a = c.a;
                px[i] = lechoso;
            }
            tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(destino, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(destino, ImportAssetOptions.ForceSynchronousImport);
            // mismos ajustes de importación que la textura original
            var impO = (TextureImporter)AssetImporter.GetAtPath(origen);
            var imp = (TextureImporter)AssetImporter.GetAtPath(destino);
            if (impO != null && imp != null)
            {
                imp.textureType = impO.textureType; imp.sRGBTexture = impO.sRGBTexture;
                imp.alphaSource = impO.alphaSource; imp.alphaIsTransparency = impO.alphaIsTransparency;
                imp.wrapMode = impO.wrapMode; imp.mipmapEnabled = impO.mipmapEnabled; imp.maxTextureSize = impO.maxTextureSize;
                imp.SaveAndReimport();
            }
            Undo.RecordObject(mat, U);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(destino));
            mat.SetFloat("_Smoothness", LISO_LAGUNA);
            EditorUtility.SetDirty(mat);
            log.Add("Agua glaciar: Laguna_Turquesa usa Laguna_Color_Glaciar.png (turquesa lechoso, " + Mathf.RoundToInt(MEZCLA_LECHOSA * 100f) + " % hacia la harina glaciar); Laguna_Color.png queda intacta.");
        }

        static void Transparente(Material m, bool conservarEspecular, int offset, List<string> cambios)
        {
            if (m == null) return;
            Undo.RecordObject(m, U);
            m.SetFloat("_BlendModePreserveSpecular", conservarEspecular ? 1f : 0f);
            m.SetFloat("_QueueOffset", offset);
            if (conservarEspecular) { m.SetFloat("_SrcBlend", (float)BlendMode.One); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); }
            else { m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); }
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.renderQueue = (int)RenderQueue.Transparent + offset;
            EditorUtility.SetDirty(m);
            cambios.Add(m.name + " (cola " + m.renderQueue + (conservarEspecular ? ", reflejo conservado)" : ", sin brillo blanco en el borde)"));
        }

        static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(DIR + "/Materiales/" + n + ".mat");

        // ================================================================== bloques de morrena facetados
        /// Bloques erráticos low-poly con los materiales de morrena y roca oscura del macizo: el mismo lenguaje
        /// facetado del glaciar en la orilla norte, sin depender de Holotna. Junto a la morrena existente.
        static void BloquesMorrena(Ctx c, List<string> log)
        {
            var morrena = Mat("Glaciar_Morrena"); var oscura = Mat("Glaciar_RocaOscura");
            if (morrena == null || oscura == null) { log.Add("Bloques de morrena: faltan Glaciar_Morrena/Glaciar_RocaOscura; se omite."); return; }
            var v = new List<Vector3>(); var tM = new List<int>(); var tO = new List<int>();
            int hechos = 0;
            for (int i = 0; i < 600 && hechos < 12; i++)
            {
                float ang = c.Rf(50f, 170f) * Mathf.Deg2Rad;
                var p = c.centro + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (c.Orilla(ang) + c.Rf(2.5f, 45f));
                float alto = hechos < 3 ? c.Rf(1.4f, 2.2f) : c.Rf(0.5f, 1.2f);
                float radio = alto * 0.9f;
                if (c.Alto(p) < c.nivel + 0.15f || !c.Libre(p, radio + 1f)) continue;
                Bloque(c, p, alto, c.r.NextDouble() < 0.35 ? tO : tM, v);
                c.ocupados.Add(new Vector3(p.x, p.y, radio + 1f));
                hechos++;
            }
            if (hechos == 0) { log.Add("Bloques de morrena: sin sitios libres; se omite."); return; }
            var m = Construir("Transicion_Bloques_Morrena", v, new[] { tM, tO });
            Objeto(c.grupo, "Bloques_Morrena", m, new[] { morrena, oscura }, true, true);
            log.Add("Bloques de morrena: " + hechos + " bloques facetados (materiales Glaciar_Morrena y Glaciar_RocaOscura), sin Holotna.");
        }

        static void Bloque(Ctx c, Vector2 p, float alto, List<int> t, List<Vector3> v)
        {
            Icosfera(out var pv, out var pt);
            float sx = c.Rf(0.9f, 1.5f), sz = c.Rf(0.8f, 1.3f), sy = c.Rf(0.55f, 0.85f), sem = c.Rf(0f, 50f);
            var rot = Quaternion.Euler(c.Rf(-8f, 8f), c.Rf(0f, 360f), c.Rf(-8f, 8f));
            float h0 = c.Alto(p);
            var w = new Vector3[pv.Count];
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < pv.Count; i++)
            {
                var q = pv[i];
                float k = 0.78f + 0.4f * Mathf.PerlinNoise(sem + q.x * 1.7f + q.y, sem + q.z * 1.7f - q.y);
                q = new Vector3(q.x * sx, q.y * sy, q.z * sz) * k;
                w[i] = rot * q;
                minY = Mathf.Min(minY, w[i].y); maxY = Mathf.Max(maxY, w[i].y);
            }
            float esc = alto / Mathf.Max(0.01f, maxY - minY);
            float baseY = h0 - 0.28f * alto;                         // medio enterrado: asienta en el suelo
            for (int i = 0; i < w.Length; i++) w[i] = new Vector3(p.x + w[i].x * esc, baseY + (w[i].y - minY) * esc, p.y + w[i].z * esc);
            var centro = Vector3.zero; foreach (var q in w) centro += q; centro /= w.Length;
            for (int i = 0; i < pt.Count; i += 3)
            {
                Vector3 a = w[pt[i]], b = w[pt[i + 1]], d = w[pt[i + 2]];
                // cara hacia fuera (en Unity la normal de a-b-c es Cross(b - a, c - a))
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), (a + b + d) / 3f - centro) < 0f) { var s = b; b = d; d = s; }
                Var(v, t, a, b, d, false);
            }
        }

        /// Icosaedro subdividido una vez (42 vértices, 80 caras), radio 1.
        static void Icosfera(out List<Vector3> v, out List<int> t)
        {
            float f = (1f + Mathf.Sqrt(5f)) * 0.5f;
            v = new List<Vector3>
            {
                new Vector3(-1, f, 0), new Vector3(1, f, 0), new Vector3(-1, -f, 0), new Vector3(1, -f, 0),
                new Vector3(0, -1, f), new Vector3(0, 1, f), new Vector3(0, -1, -f), new Vector3(0, 1, -f),
                new Vector3(f, 0, -1), new Vector3(f, 0, 1), new Vector3(-f, 0, -1), new Vector3(-f, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var b = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var medio = new Dictionary<long, int>();
            var vv = v;
            int M(int a, int c2)
            {
                long k = ((long)Mathf.Min(a, c2) << 32) | (uint)Mathf.Max(a, c2);
                if (medio.TryGetValue(k, out int id)) return id;
                vv.Add(((vv[a] + vv[c2]) * 0.5f).normalized); medio[k] = vv.Count - 1; return vv.Count - 1;
            }
            t = new List<int>();
            for (int i = 0; i < b.Count; i += 3)
            {
                int a = b[i], c1 = b[i + 1], d = b[i + 2];
                int ab = M(a, c1), bc = M(c1, d), ca = M(d, a);
                t.AddRange(new[] { a, ab, ca, c1, bc, ab, d, ca, bc, ab, bc, ca });
            }
        }

        // ================================================================== reflejo del entorno en la laguna
        /// Sin sonda, la laguna solo refleja el cielo (y por eso se veía celeste a ángulo rasante). Una sonda horneada en
        /// el centro de la laguna captura el nevado, la cordillera y las laderas: el agua refleja el glaciar real.
        static void Reflejo(Ctx c, Transform laguna, List<string> log)
        {
            float rMax = 0f; foreach (var o in c.orilla) rMax = Mathf.Max(rMax, o);
            var go = new GameObject("Reflejo_Laguna");
            Undo.RegisterCreatedObjectUndo(go, U);
            go.transform.SetParent(c.grupo, false);
            go.transform.position = new Vector3(c.centro.x, c.nivel + 3f, c.centro.y);
            var rp = go.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.resolution = 256;
            rp.hdr = true;
            rp.size = new Vector3(2f * rMax + 30f, 40f, 2f * rMax + 30f);
            rp.center = Vector3.zero;
            rp.boxProjection = false;                 // el paisaje que se refleja está lejos
            rp.nearClipPlane = 0.5f;
            rp.farClipPlane = 6000f;                  // el macizo está a ~2 km
            rp.clearFlags = ReflectionProbeClearFlags.Skybox;
            rp.importance = 1;
            rp.intensity = 1f;
            rp.blendDistance = 6f;

            string ruta = DIR + "/Texturas/Reflejo_Laguna.exr";
            bool hecho = false;
            try { hecho = Lightmapping.BakeReflectionProbe(rp, ruta); }
            catch (System.Exception e) { Debug.LogWarning("[Unificar agua y glaciar] No se pudo hornear la sonda: " + e.Message); }
            var cubo = hecho ? AssetDatabase.LoadAssetAtPath<Texture>(ruta) : null;
            if (cubo != null)
            {
                // modo personalizado: el horneado de luces de la escena no la borra ni la cambia
                rp.mode = ReflectionProbeMode.Custom;
                rp.customBakedTexture = cubo;
                log.Add("Reflejo: sonda horneada en el centro de la laguna (256 px, alcance 6 km) → " + ruta + ".");
            }
            else log.Add("Reflejo: no se pudo hornear la sonda; queda en modo horneado (Window → Rendering → Lighting → Generate Lighting la completa).");

            var mr = laguna.GetComponent<MeshRenderer>();
            if (mr != null && mr.reflectionProbeUsage != ReflectionProbeUsage.BlendProbes)
            { Undo.RecordObject(mr, U); mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; EditorUtility.SetDirty(mr); }
        }

        // ================================================================== contexto
        static void CalcularOrilla(Ctx c)
        {
            const int NA = 180;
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
        }

        static void Proteger(Scene escena, Ctx c)
        {
            foreach (var n in P.PROTEGIDOS)
            {
                var go = P.BuscarRaiz(escena, n);
                if (go == null) continue;
                foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                {
                    if (tr == go.transform || tr.name.StartsWith("Borde_")) continue;
                    var p = new Vector2(tr.position.x, tr.position.z);
                    c.protegidos.Add(p);
                    if (tr.parent != null && tr.parent.name == "Hitos_Informacion") c.hitos.Add(p);
                }
            }
            // rocas y piedras que ya existen en la orilla y la morrena: no se pisan
            foreach (var g in new[] { "Orilla_Rocas", "Morrena_Laguna" })
            {
                var t = c.raiz.Find(g);
                if (t == null) continue;
                foreach (Transform h in t)
                {
                    var b = Limites(h.gameObject);
                    c.ocupados.Add(new Vector3(h.position.x, h.position.z, Mathf.Max(0.6f, Mathf.Max(b.extents.x, b.extents.z))));
                }
            }
            var puna = P.BuscarRaiz(escena, "=== PUNA (generado) ===");
            var ap = puna != null ? puna.transform.Find("Apachetas") : null;
            if (ap != null) foreach (Transform a in ap) c.ocupados.Add(new Vector3(a.position.x, a.position.z, 4f));
            // cauces de deshielo: no se tapan
            var cau = c.raiz.Find("Cauces_Deshielo_Laguna/Cauces");
            var mf = cau != null ? cau.GetComponent<MeshFilter>() : null;
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
            {
                var vs = mf.sharedMesh.vertices; var w = cau.localToWorldMatrix;
                for (int i = 0; i < vs.Length; i += 5) { var q = w.MultiplyPoint3x4(vs[i]); c.cauces.Add(new Vector2(q.x, q.z)); }
            }
        }

        // ================================================================== comprobación
        static void Comprobar(Scene escena, Ctx c, List<string> log)
        {
            var cam = Camara();
            if (cam == null) { log.Add("Vista: no hay cámara principal."); return; }
            var objetivos = new List<Vector3>();
            var rec = P.BuscarRaiz(escena, "=== RECORRIDO (generado) ===");
            if (rec != null)
            {
                var g = rec.transform.Find("Guardian");
                if (g != null) objetivos.Add(g.position + Vector3.up);
                var hitos = rec.transform.Find("Hitos_Informacion");
                if (hitos != null) foreach (Transform h in hitos) objetivos.Add(h.position + Vector3.up * 1.2f);
            }
            for (int i = 0; i < P.SENDERO.Length - 1; i++)
                for (float f = 0f; f < 1f; f += 0.1f)
                {
                    var p = Vector2.Lerp(P.SENDERO[i], P.SENDERO[i + 1], f);
                    objetivos.Add(new Vector3(p.x, c.Alto(p) + 0.3f, p.y));
                }
            int tapados = 0;
            var rs = c.grupo.GetComponentsInChildren<MeshRenderer>();
            foreach (var p in objetivos)
            {
                var o = cam.transform.position; var ray = new Ray(o, (p - o).normalized); float dist = Vector3.Distance(o, p);
                // la caja de una malla combinada es enorme: se confirma triángulo a triángulo
                foreach (var r in rs) if (r.bounds.IntersectRay(ray, out float d) && d < dist - 0.5f && CruzaMalla(r, ray, dist)) { tapados++; break; }
            }
            log.Add(tapados == 0 ? "Vista inicial: lo nuevo no tapa al Guardián, los hitos ni el sendero (" + objetivos.Count + " comprobaciones)."
                                 : "Vista inicial: " + tapados + " de " + objetivos.Count + " comprobaciones cruzan la caja de lo nuevo; revisar.");
        }

        static bool CruzaMalla(MeshRenderer r, Ray ray, float dist)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return true;
            var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var w = r.transform.localToWorldMatrix;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = w.MultiplyPoint3x4(v[t[i]]), e1 = w.MultiplyPoint3x4(v[t[i + 1]]) - a, e2 = w.MultiplyPoint3x4(v[t[i + 2]]) - a;
                var p = Vector3.Cross(ray.direction, e2); float det = Vector3.Dot(e1, p);
                if (Mathf.Abs(det) < 1e-8f) continue;
                float inv = 1f / det; var s = ray.origin - a;
                float u = Vector3.Dot(s, p) * inv; if (u < 0f || u > 1f) continue;
                var q = Vector3.Cross(s, e1);
                float vv = Vector3.Dot(ray.direction, q) * inv; if (vv < 0f || u + vv > 1f) continue;
                float d = Vector3.Dot(e2, q) * inv;
                if (d > 0f && d < dist - 0.5f) return true;
            }
            return false;
        }

        // ================================================================== capturas
        static string Capturas(Scene escena, string etiqueta)
        {
            // Library/ por defecto: Unity vacía Temp/ al cerrar y Library/ no se versiona. "-salida <carpeta>" la cambia.
            string baseDir = Arg("-salida", Path.Combine(Application.dataPath, "../Library/Capturas/UnificarAguaGlaciar"));
            string dir = Path.GetFullPath(Path.Combine(baseDir, etiqueta));
            Directory.CreateDirectory(dir);
            var cam = Camara();
            var raiz = P.BuscarRaiz(escena, RAIZ);
            var lag = raiz != null ? raiz.transform.Find("Laguna_Turquesa") : null;
            Vector3 L = lag != null ? lag.position : new Vector3(P.LAGO.x, 35.6f, P.LAGO.y);
            var glaciar = new Vector3(-150f, 330f, 2050f);
            if (cam != null) Foto(dir, "01_camara_inicial", cam.transform.position, cam.transform.position + cam.transform.forward, cam.fieldOfView);
            Foto(dir, "02_laguna_hacia_glaciar", L + new Vector3(15f, 6f, -95f), new Vector3(-140f, 140f, 1400f), 55f);
            Foto(dir, "03_orilla_norte", L + new Vector3(55f, 9f, 10f), L + new Vector3(-15f, 2f, 85f), 55f);
            Foto(dir, "04_laguna_cerca", L + new Vector3(60f, 4f, -50f), L + new Vector3(-10f, 0f, 20f), 50f);
            Foto(dir, "05_aerea", L + new Vector3(10f, 120f, -170f), L + new Vector3(0f, 0f, 50f), 50f);
            if (cam != null) Foto(dir, "06_glaciar_zoom", cam.transform.position, glaciar, 22f);
            // de cerca, lo nuevo de la transición (si existe): se mira desde el lado de la laguna
            var gr = raiz != null ? raiz.transform.Find(GRUPO) : null;
            int k = 7;
            foreach (var n in new[] { "Bloques_Morrena" })
            {
                var t = gr != null ? gr.Find(n) : null;
                var r = t != null ? t.GetComponent<MeshRenderer>() : null;
                if (r == null) continue;
                var c = r.bounds.center;
                var desde = new Vector3(L.x, 0f, L.z) - new Vector3(c.x, 0f, c.z);
                desde = desde.normalized * 28f;
                Foto(dir, "0" + (k++) + "_cerca_" + n, c + desde + Vector3.up * 5f, c, 50f);
            }
            return dir;
        }

        static void Foto(string dir, string nombre, Vector3 pos, Vector3 mirar, float fov)
        {
            var go = new GameObject("_camFoto") { hideFlags = HideFlags.HideAndDontSave };
            var cm = go.AddComponent<Camera>();
            cm.transform.position = pos; cm.transform.LookAt(mirar);
            cm.fieldOfView = fov; cm.nearClipPlane = 0.1f; cm.farClipPlane = 6000f; cm.clearFlags = CameraClearFlags.Skybox;
            var datos = cm.GetUniversalAdditionalCameraData();
            datos.renderPostProcessing = true;
            datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(1600, 900, 24);
            cm.targetTexture = rt; cm.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = prev; cm.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }

        // ================================================================== utilidades
        /// Triángulo con vértices propios (caras planas, como el macizo); si arriba = true, la cara mira hacia arriba.
        static void Var(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, bool arriba = true)
        {
            if (arriba && Vector3.Cross(b - a, c - a).y < 0f) { var s = b; b = c; c = s; }
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        static Mesh Construir(string nombre, List<Vector3> v, List<int>[] subs)
        {
            var m = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v);
            m.subMeshCount = subs.Length;
            for (int k = 0; k < subs.Length; k++) m.SetTriangles(subs[k], k);
            m.RecalculateNormals(); m.RecalculateBounds();
            string ruta = DIR + "/Mallas/" + nombre + ".asset";
            var existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (existente == null) { AssetDatabase.CreateAsset(m, ruta); return m; }
            EditorUtility.CopySerialized(m, existente);      // conserva el GUID de la malla
            existente.name = nombre;
            EditorUtility.SetDirty(existente);
            Object.DestroyImmediate(m);
            return existente;
        }

        static GameObject Objeto(Transform padre, string nombre, Mesh malla, Material[] mats, bool recibeSombras, bool proyectaSombras)
        {
            var go = new GameObject(nombre);
            Undo.RegisterCreatedObjectUndo(go, U);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.receiveShadows = recibeSombras;
            mr.shadowCastingMode = proyectaSombras ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.isStatic = true;
            return go;
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static Camera Camara()
        {
            var cam = Camera.main;
            if (cam == null) { var g = GameObject.Find("Main Camera"); if (g != null) cam = g.GetComponent<Camera>(); }
            return cam;
        }

        static Scene AbrirPrueba(bool preguntar)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(P.PRUEBA) == null) { Debug.LogError("No existe " + P.PRUEBA); return default; }
            var escena = SceneManager.GetActiveScene();
            if (escena.path == P.PRUEBA) return escena;
            if (preguntar && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return default;
            return EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
        }
    }
}
