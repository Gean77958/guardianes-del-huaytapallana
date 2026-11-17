using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Propuestas de acopio (Apacheta y Laguna) armadas solo con modelos de Kenney (CC0) ya importados en
    /// Assets/_Proyecto/Terceros/. No genera geometría: coloca instancias de los FBX con la paleta Acopio_*.
    /// Los prefabs NO incluyen contenedores ni EstacionAcopio: son el decorado que rodea a los cuatro
    /// contenedores existentes (huecos marcados en x = −2,55 · −0,85 · 0,85 · 2,55). El origen del prefab es
    /// el centro de la cara superior de la plataforma; +Z es el frente (mira al sendero), como en Acopio_*.
    /// Las capturas se hacen sobre Carlos_ArtTest SIN guardar la escena (se vuelve a abrir desde disco al final).
    /// </summary>
    public static class PrepararAcopiosKenney
    {
        const string NAT = "Assets/_Proyecto/Terceros/Kenney_NatureKit/Modelos/";
        const string SUR = "Assets/_Proyecto/Terceros/Kenney_SurvivalKit/Modelos/";
        const string MAT = "Assets/_Proyecto/Ambientacion/PruebaArte/Acopios/Materiales/";
        const string DIR_PREF = "Assets/_Proyecto/Prefabs/Acopios";
        const string P_APACHETA = DIR_PREF + "/Acopio_Apacheta_Kenney.prefab";
        const string P_LAGUNA = DIR_PREF + "/Acopio_Laguna_Kenney.prefab";
        const float ESCALA_SURVIVAL = 4f;   // el Survival Kit viene en una rejilla de 0,5 m: ×4 deja el poste en ~1,8 m

        // ================================================================== menús
        [MenuItem("Guardianes/Pruebas/Kenney: preparar prefabs de acopios", priority = 70)]
        static void MenuPreparar() { ConfigurarImportacion(); ArmarPrefabs(); EditorUtility.DisplayDialog("Kenney", "Prefabs listos en " + DIR_PREF, "OK"); }

        [MenuItem("Guardianes/Pruebas/Kenney: capturas de las propuestas (no guarda la escena)", priority = 71)]
        static void MenuCapturas() => Debug.Log("[Kenney] " + Capturar(Path.GetFullPath("Library/Capturas/AcopiosKenney")));

        [MenuItem("Guardianes/Pruebas/Kenney: integrar decorado en Carlos_ArtTest", priority = 72)]
        static void MenuIntegrar()
        {
            if (!EditorUtility.DisplayDialog("Kenney", "Sustituye el decorado de los acopios de Carlos_ArtTest por los prefabs Kenney y guarda la escena. Haz un respaldo antes.", "Integrar", "Cancelar")) return;
            Debug.Log("[Kenney] " + Integrar());
        }

        // ================================================================== integración en Carlos_ArtTest
        /// Piezas del decorado actual (ArmarAcopiosPrueba) que se sustituyen. Los contenedores no se tocan.
        static readonly string[] DECORADO_ANTIGUO = { "Plataforma", "Pirca", "Poste", "Letrero", "Texto", "Bandera_Cerrado", "Bandera_Abierto", "Cinta_Cerrado" };
        public const string DECORADO = "Decorado_Kenney";

        /// En cada Acopio_*: quita las piezas antiguas, pone el prefab Kenney (sin desempaquetar) a la altura de la base
        /// de los contenedores y reconecta EstacionAcopio a sus banderas y cinta. Respeta el estado abierto/cerrado.
        public static string Integrar()
        {
            var esc = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying) return "Sal de Play.";
            if (esc.path != CrearPruebaArteHolotna.PRUEBA) return "La escena activa no es Carlos_ArtTest.";
            var raiz = CrearPruebaArteHolotna.BuscarRaiz(esc, "=== ACOPIOS (prueba) ===");
            if (raiz == null) return "No hay acopios armados.";
            var log = new List<string>();
            foreach (Transform est in raiz.transform)
            {
                string ruta = est.name.Contains("Apacheta") ? P_APACHETA : est.name.Contains("Laguna") ? P_LAGUNA : null;
                var ea = est.GetComponent<Mecanicas.EstacionAcopio>();
                if (ruta == null || ea == null) continue;
                if (est.Find(DECORADO) != null) { log.Add(est.name + ": ya integrado"); continue; }

                // base de los contenedores = cara superior de la plataforma (origen del prefab)
                var conts = est.GetComponentsInChildren<Mecanicas.Contenedor>(true);
                if (conts.Length != 4) { log.Add(est.name + ": esperaba 4 contenedores y hay " + conts.Length + "; no se toca"); continue; }
                float yBase = 0f; foreach (var c in conts) yBase += c.transform.localPosition.y; yBase /= conts.Length;
                bool abierta = ea.soloAbierto != null && ea.soloAbierto.Length > 0 && ea.soloAbierto[0] != null && ea.soloAbierto[0].activeSelf;

                int quitadas = 0;
                foreach (var n in DECORADO_ANTIGUO)
                {
                    var p = est.Find(n);
                    if (p == null || p.GetComponentInChildren<Mecanicas.Contenedor>(true) != null) continue;
                    Undo.DestroyObjectImmediate(p.gameObject); quitadas++;
                }

                var dec = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ruta), est);
                Undo.RegisterCreatedObjectUndo(dec, "Integrar decorado Kenney");
                dec.name = DECORADO;
                dec.transform.localPosition = new Vector3(0f, yBase, 0f);
                dec.transform.localRotation = Quaternion.identity;
                dec.transform.localScale = Vector3.one;

                var bC = dec.transform.Find("Bandera_Cerrado").gameObject;
                var bA = dec.transform.Find("Bandera_Abierto").gameObject;
                var ci = dec.transform.Find("Cinta_Cerrado").gameObject;
                Undo.RecordObject(ea, "Reconectar EstacionAcopio");
                ea.soloCerrado = new[] { bC, ci };
                ea.soloAbierto = new[] { bA };
                EditorUtility.SetDirty(ea);
                // mismo estado visible que tenía (en edición todos empiezan cerrados; EstacionAcopio lo aplica en Awake)
                bC.SetActive(!abierta); ci.SetActive(!abierta); bA.SetActive(abierta);
                log.Add(est.name + ": " + quitadas + " piezas antiguas quitadas, " + DECORADO + " a y=" + yBase.ToString("0.00") + (abierta ? " (abierto)" : " (cerrado)"));
            }
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            return string.Join(" | ", log);
        }

        // ================================================================== importación
        public static string ConfigurarImportacion()
        {
            var piedra = M("Acopio_Piedra"); var piedraOsc = M("Acopio_PiedraOscura");
            var madera = M("Acopio_Madera"); var maderaOsc = M("Acopio_Letrero");
            // material original del FBX → material de nuestra paleta
            var nature = new Dictionary<string, Material> {
                { "stone", piedra }, { "stoneDark", piedraOsc }, { "_defaultMat", piedraOsc },
                { "wood", madera }, { "dirt", madera }, { "dirtDark", maderaOsc } };
            var survival = new Dictionary<string, Material> {     // un solo material «colormap» por archivo
                { "signpost-single", madera }, { "fence", madera }, { "floor", madera }, { "resource-stone-large", piedra } };

            var log = new List<string>();
            // solo los modelos de los acopios (otras mejoras, como la ambientación de la Puna, configuran los suyos)
            var propios = new HashSet<string> { "platform_stone", "stone_largeA", "stone_smallTopA", "stone_smallFlatA", "stone_smallFlatB", "stone_tallA", "fence_simpleLow",
                                                "signpost-single", "resource-stone-large", "floor", "fence" };
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Proyecto/Terceros" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (!propios.Contains(Path.GetFileNameWithoutExtension(p))) continue;
                var imp = (ModelImporter)AssetImporter.GetAtPath(p);
                bool esSur = p.StartsWith(SUR);
                imp.globalScale = esSur ? ESCALA_SURVIVAL : 1f;
                imp.addCollider = false; imp.isReadable = false;
                imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
                imp.importCameras = false; imp.importLights = false; imp.importBlendShapes = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                string nombre = Path.GetFileNameWithoutExtension(p);
                if (esSur) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "colormap"), survival[nombre]);
                else foreach (var kv in nature) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                imp.SaveAndReimport();
                log.Add(nombre);
            }
            return "Importación configurada: " + string.Join(", ", log);
        }

        static Material M(string n)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MAT + n + ".mat");
            if (m == null) throw new System.Exception("Falta el material " + n + " (arma antes los acopios de prueba).");
            return m;
        }

        // ================================================================== prefabs
        public static string ArmarPrefabs()
        {
            if (!AssetDatabase.IsValidFolder(DIR_PREF)) AssetDatabase.CreateFolder("Assets/_Proyecto/Prefabs", "Acopios");
            var esc = EditorSceneManager.NewPreviewScene();
            try
            {
                Guardar(Apacheta(esc), P_APACHETA);
                Guardar(Laguna(esc), P_LAGUNA);
            }
            finally { EditorSceneManager.ClosePreviewScene(esc); }
            AssetDatabase.SaveAssets();
            return "Prefabs: " + P_APACHETA + ", " + P_LAGUNA;
        }

        static void Guardar(GameObject raiz, string ruta)
        {
            PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            Object.DestroyImmediate(raiz);
        }

        static GameObject Raiz(Scene esc, string nombre)
        {
            var r = new GameObject(nombre);
            SceneManager.MoveGameObjectToScene(r, esc);
            // huecos de referencia para los cuatro contenedores (mismo orden y separación que hoy)
            var h = Hijo(r.transform, "Huecos_Contenedores");
            string[] cats = { "Plastico", "Vidrio", "Metal", "Organico" };
            for (int i = 0; i < 4; i++) Hijo(h, "Hueco_" + cats[i]).localPosition = new Vector3((i - 1.5f) * 1.7f, 0f, 0f);
            return r;
        }

        static Transform Hijo(Transform padre, string nombre)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(padre, false);
            return t;
        }

        /// Coloca una instancia del modelo con el centro de su volumen en (x, z) y su base en y (coordenadas del prefab).
        static GameObject Poner(Transform padre, string modelo, Vector3 baseCentro, float rotY, Vector3 escala, Material forzar = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelo);
            if (asset == null) throw new System.Exception("No existe " + modelo);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, padre);
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = escala;
            go.transform.localPosition = Vector3.zero;
            var b = Limites(go, padre);
            go.transform.localPosition = baseCentro - new Vector3(b.center.x, b.min.y, b.center.z);
            if (forzar != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = forzar; r.sharedMaterials = ms; }
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        /// Límites en el espacio local de «padre» (el prefab se arma en el origen, sin rotación).
        static Bounds Limites(GameObject go, Transform padre)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            b.center = padre.InverseTransformPoint(b.center);
            return b;
        }

        static float Tope(GameObject go, Transform padre) => Limites(go, padre).max.y;

        // ------------------------------------------------------------------ Apacheta: piedra, pirca y mojón
        static GameObject Apacheta(Scene esc)
        {
            var r = new System.Random(2026);
            float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var raiz = Raiz(esc, "Acopio_Apacheta_Kenney");
            var t = raiz.transform;

            // plataforma de lajas: 8 × 3 losas platform_stone, con giros para que no se note la repetición
            var pl = Hijo(t, "Plataforma");
            for (int i = 0; i < 8; i++)
                for (int k = 0; k < 3; k++)
                    Poner(pl, NAT + "platform_stone.fbx", new Vector3(-3.06f + i * 0.875f, -0.06f, -0.66f + k * 0.66f), (i + k) % 2 * 180f, new Vector3(1f, 1f, 0.95f));
            // zócalo: piedras grandes semienterradas en el borde, tapan el desnivel del terreno
            var zo = Hijo(t, "Zocalo");
            for (int i = 0; i < 8; i++)
                Poner(zo, NAT + "stone_largeA.fbx", new Vector3(-3.06f + i * 0.875f, -0.42f, 1.0f), 90f + Rf(-8f, 8f), new Vector3(0.95f, 1.6f, 0.75f));
            foreach (var s in new[] { -1f, 1f })
                for (int k = 0; k < 2; k++)
                    Poner(zo, NAT + "stone_largeA.fbx", new Vector3(s * 3.62f, -0.42f, -0.4f + k * 0.85f), Rf(-8f, 8f), new Vector3(0.75f, 1.6f, 0.95f));

            // pirca detrás de los contenedores: hilera de piedras grandes y otra de piedras con cara superior
            var pi = Hijo(t, "Pirca");
            for (int i = 0; i < 8; i++)
                Poner(pi, NAT + "stone_largeA.fbx", new Vector3(-3.3f + i * 0.94f, -0.12f, -1.35f + Rf(-0.05f, 0.05f)), 90f + Rf(-10f, 10f), new Vector3(1f, 1.8f, 0.6f));
            for (int i = 0; i < 7; i++)
                Poner(pi, NAT + "stone_smallTopA.fbx", new Vector3(-2.83f + i * 0.94f, 0.3f, -1.35f), Rf(0f, 360f), new Vector3(1.5f, 1.3f, 1.1f));
            for (int i = 0; i < 4; i++)
                Poner(pi, NAT + (i % 2 == 0 ? "stone_smallFlatA.fbx" : "stone_smallFlatB.fbx"), new Vector3(-2.4f + i * 1.6f, 0.58f, -1.35f), Rf(0f, 360f), new Vector3(1.2f, 1.8f, 1.2f));

            // mojón de la apacheta (extremo izquierdo): montón de piedra, núcleo alto y lajas apiladas
            var mo = Hijo(t, "Apacheta_Mojon");
            var baseM = Poner(mo, SUR + "resource-stone-large.fbx", new Vector3(-3.5f, -0.05f, -0.45f), 30f, new Vector3(0.7f, 0.9f, 0.7f));
            var nucleo = Poner(mo, NAT + "stone_tallA.fbx", new Vector3(-3.5f, Tope(baseM, t) - 0.12f, -0.45f), 15f, new Vector3(0.62f, 0.85f, 0.62f));
            float y = Tope(nucleo, t) - 0.03f;
            string[] lajas = { "stone_smallFlatA.fbx", "stone_smallFlatB.fbx", "stone_smallFlatA.fbx" };
            float[] tam = { 1.05f, 0.85f, 0.65f };
            for (int i = 0; i < lajas.Length; i++)
            {
                var l = Poner(mo, NAT + lajas[i], new Vector3(-3.5f + Rf(-0.03f, 0.03f), y, -0.45f + Rf(-0.03f, 0.03f)), Rf(0f, 360f), new Vector3(tam[i], 2.2f, tam[i]));
                y = Tope(l, t) - 0.01f;
            }
            Poner(mo, NAT + "stone_smallTopA.fbx", new Vector3(-3.5f, y, -0.45f), 40f, new Vector3(0.55f, 0.8f, 0.55f));

            Senal(t, "APACHETA");
            Cinta(t);
            return raiz;
        }

        // ------------------------------------------------------------------ Laguna: entablado sobre la orilla
        static GameObject Laguna(Scene esc)
        {
            var r = new System.Random(3030);
            float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var raiz = Raiz(esc, "Acopio_Laguna_Kenney");
            var t = raiz.transform;

            // entablado: 4 tarimas floor (1,8 × 2 m) un poco elevadas sobre apoyos de piedra
            var en = Hijo(t, "Entablado");
            for (int i = 0; i < 4; i++)
                Poner(en, SUR + "floor.fbx", new Vector3(-2.7f + i * 1.8f, -0.2f, 0f), 0f, new Vector3(0.9f, 1f, 1f));
            var ap = Hijo(t, "Apoyos");
            for (int i = 0; i < 5; i++)
                foreach (var z in new[] { -0.85f, 0.85f })
                    Poner(ap, NAT + "stone_smallTopA.fbx", new Vector3(-3.6f + i * 1.8f, -0.55f, z), Rf(0f, 360f), new Vector3(1.1f, 1.6f, 1.1f));

            // baranda baja detrás de los contenedores
            var ba = Hijo(t, "Baranda");
            for (int i = 0; i < 4; i++)
                Poner(ba, SUR + "fence.fbx", new Vector3(-2.7f + i * 1.8f, 0f, -0.92f), 0f, new Vector3(0.9f, 0.5f, 1f));

            // orilla: piedras grandes y lajas alrededor del entablado
            var or = Hijo(t, "Orilla");
            var piedras = new (float x, float z, float s)[] { (-3.2f, -1.55f, 1.3f), (-1.4f, -1.7f, 1.0f), (0.6f, -1.6f, 1.2f), (2.4f, -1.65f, 1.1f), (3.95f, -0.6f, 0.9f), (-3.95f, 0.5f, 0.9f) };
            foreach (var (x, z, s) in piedras)
                Poner(or, NAT + "stone_largeA.fbx", new Vector3(x, -0.12f, z), Rf(0f, 360f), new Vector3(s, s * 1.5f, s));
            var lajas = new (float x, float z)[] { (-3.7f, 1.35f), (-3.1f, 1.75f), (3.4f, 1.6f), (-0.6f, -2.2f), (1.7f, -2.15f) };
            for (int i = 0; i < lajas.Length; i++)
                Poner(or, NAT + (i % 2 == 0 ? "stone_smallFlatA.fbx" : "stone_smallFlatB.fbx"), new Vector3(lajas[i].x, -0.08f, lajas[i].z), Rf(0f, 360f), Vector3.one * 1.3f);

            Senal(t, "LAGUNA");
            Cinta(t);
            return raiz;
        }

        // ------------------------------------------------------------------ común: letrero, banderas y cinta
        /// Poste con letrero a la derecha. Las banderas cuelgan del mismo poste (dos placas finas: única pieza
        /// que no viene de Kenney, igual que hoy). Nombres iguales a los de Acopio_* para enlazar EstacionAcopio.
        static void Senal(Transform t, string id)
        {
            var se = Hijo(t, "Senal");
            var poste = Poner(se, SUR + "signpost-single.fbx", new Vector3(3.5f, -0.05f, -0.35f), 0f, new Vector3(1.75f, 1.3f, 1.3f));
            var b = Limites(poste, t);

            var texto = new GameObject("Texto");
            texto.transform.SetParent(t, false);
            texto.transform.localPosition = new Vector3(b.center.x, b.max.y - 0.3f, b.max.z + 0.01f);
            texto.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tm = texto.AddComponent<TextMesh>();
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.text = "ACOPIO\n" + id; tm.font = fuente; tm.fontSize = 64; tm.characterSize = 0.0165f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(0.96f, 0.91f, 0.78f);
            texto.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;

            float yB = b.max.y - 0.75f;
            Bandera(t, "Bandera_Cerrado", M("Acopio_Cerrado"), new Vector3(b.center.x - 0.36f, yB, -0.35f), true);
            Bandera(t, "Bandera_Abierto", M("Acopio_Abierto"), new Vector3(b.center.x - 0.36f, yB, -0.35f), false);
        }

        static void Bandera(Transform t, string nombre, Material m, Vector3 pos, bool activa)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = nombre;
            g.transform.SetParent(t, false);
            g.transform.localPosition = pos; g.transform.localScale = new Vector3(0.55f, 0.34f, 0.03f);
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            g.SetActive(activa);
        }

        /// Cerco bajo rojo delante mientras el acopio está cerrado (sin collider: nunca impide pasar).
        static void Cinta(Transform t)
        {
            var ci = Hijo(t, "Cinta_Cerrado");
            for (int i = 0; i < 7; i++)
                Poner(ci, NAT + "fence_simpleLow.fbx", new Vector3(-3.12f + i * 1.04f, -0.02f, 1.45f), 0f, new Vector3(1f, 2f, 1f), M("Acopio_Cerrado"));
        }

        // ================================================================== verificación en edición
        /// Revisa (sin cambiar nada) referencias, contenedores, colliders, materiales y que el decorado no pise el
        /// sendero ni los hitos ni tape la vista desde la cámara inicial hacia los hitos y el glaciar.
        public static string VerificarEdicion()
        {
            var esc = SceneManager.GetActiveScene();
            var raiz = CrearPruebaArteHolotna.BuscarRaiz(esc, "=== ACOPIOS (prueba) ===");
            if (raiz == null) return "No hay acopios.";
            var sb = new System.Text.StringBuilder();
            int fallos = 0;
            void Ok(bool c, string m) { sb.AppendLine((c ? "OK    " : "FALLO ") + m); if (!c) fallos++; }

            // líneas de vista: cámara inicial → Guardián, hitos y glaciar
            var vistas = new List<(string n, Vector3 a, Vector3 b)>();
            var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            var gj = Object.FindFirstObjectByType<Jugador.GuardianJugador>();
            var hitos = Object.FindObjectsByType<Recorrido.PuntoInfo>(FindObjectsSortMode.None);
            var glaciar = CrearPruebaArteHolotna.BuscarRaiz(esc, MejorarAguaGlaciarPrueba.RAIZ);
            Transform macizo = null;
            if (glaciar != null) foreach (var t in glaciar.GetComponentsInChildren<Transform>()) if (t.name.Contains("Glaciar")) { macizo = t; break; }
            if (cam != null)
            {
                if (gj != null) vistas.Add(("cámara→Guardián", cam.transform.position, gj.transform.position + Vector3.up));
                foreach (var h in hitos) vistas.Add(("cámara→" + h.name, cam.transform.position, h.transform.position + Vector3.up * 1.2f));
                if (macizo != null) vistas.Add(("cámara→glaciar", cam.transform.position, macizo.position));
            }
            if (gj != null && macizo != null) vistas.Add(("Guardián→glaciar", gj.transform.position + Vector3.up * 1.6f, macizo.position));

            foreach (Transform est in raiz.transform)
            {
                var ea = est.GetComponent<Mecanicas.EstacionAcopio>();
                if (ea == null) continue;
                sb.AppendLine("== " + est.name);
                var dec = est.Find(DECORADO);
                Ok(dec != null && PrefabUtility.IsPartOfPrefabInstance(dec.gameObject), "decorado Kenney presente y enlazado a su prefab");
                if (dec == null) continue;
                foreach (var n in DECORADO_ANTIGUO) Ok(est.Find(n) == null, "sin pieza antigua «" + n + "» suelta");
                Ok(ea.hito != null, "hito asignado: " + (ea.hito ? ea.hito.name : "—"));
                Ok(ea.soloCerrado.Length == 2 && ea.soloCerrado[0] != null && ea.soloCerrado[0].name == "Bandera_Cerrado" && ea.soloCerrado[1] != null && ea.soloCerrado[1].name == "Cinta_Cerrado"
                   && ea.soloCerrado[0].transform.IsChildOf(dec) && ea.soloCerrado[1].transform.IsChildOf(dec), "soloCerrado → Bandera_Cerrado + Cinta_Cerrado del decorado nuevo");
                Ok(ea.soloAbierto.Length == 1 && ea.soloAbierto[0] != null && ea.soloAbierto[0].name == "Bandera_Abierto" && ea.soloAbierto[0].transform.IsChildOf(dec), "soloAbierto → Bandera_Abierto del decorado nuevo");
                Ok(dec.Find("Texto") != null && dec.Find("Texto").GetComponent<TextMesh>().text.Contains(est.name.Contains("Apacheta") ? "APACHETA" : "LAGUNA"), "Texto con el nombre del acopio");

                var conts = est.GetComponentsInChildren<Mecanicas.Contenedor>(true);
                bool posOk = conts.Length == 4;
                foreach (var c in conts)
                {
                    float x = c.transform.localPosition.x;
                    posOk &= c.transform.parent == est && (Mathf.Abs(Mathf.Abs(x) - 0.85f) < 0.01f || Mathf.Abs(Mathf.Abs(x) - 2.55f) < 0.01f);
                    posOk &= c.GetComponentInChildren<Collider>() != null;
                }
                Ok(posOk, "4 contenedores en su sitio (x = ±0,85 / ±2,55), hijos directos y con collider");

                var rs = dec.GetComponentsInChildren<Renderer>(true);
                int cols = dec.GetComponentsInChildren<Collider>(true).Length, sinMat = 0, ajenos = 0;
                foreach (var r in rs) foreach (var m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null || m.shader.name.Contains("Error")) sinMat++;
                    else if (!m.name.StartsWith("Acopio_") && !(r is MeshRenderer && r.GetComponent<TextMesh>() != null)) ajenos++;
                }
                Ok(cols == 0, "decorado sin colliders (no bloquea al Guardián): " + cols);
                Ok(sinMat == 0, "materiales válidos (sin rosa): " + sinMat + " fallos");
                Ok(ajenos == 0, "todos los materiales son de la paleta Acopio_*: " + ajenos + " ajenos");

                // huella del decorado
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float altura = b.max.y - dec.position.y, dSend = float.MaxValue, dHito = float.MaxValue;
                foreach (var r in rs)
                {
                    var rb = r.bounds;
                    for (int i = 0; i <= 4; i++) for (int k = 0; k <= 4; k++)
                    {
                        var p = new Vector2(Mathf.Lerp(rb.min.x, rb.max.x, i / 4f), Mathf.Lerp(rb.min.z, rb.max.z, k / 4f));
                        dSend = Mathf.Min(dSend, CrearPruebaArteHolotna.DistSendero(p));
                        foreach (var h in hitos) dHito = Mathf.Min(dHito, Vector2.Distance(p, new Vector2(h.transform.position.x, h.transform.position.z)));
                    }
                }
                sb.AppendLine("      huella " + b.size.x.ToString("0.0") + " × " + b.size.z.ToString("0.0") + " m, altura " + altura.ToString("0.00") + " m sobre la base");
                Ok(dSend >= 3.5f, "no pisa el sendero (punto más cercano a " + dSend.ToString("0.0") + " m; mínimo 3,5)");
                Ok(dHito >= 9f, "fuera del radio de descubrimiento de los hitos (a " + dHito.ToString("0.0") + " m; radio 9)");
                foreach (var (n, a, d) in vistas)
                {
                    var dir = d - a; float L = dir.magnitude; bool tapa = false;
                    foreach (var r in rs) if (r.bounds.IntersectRay(new Ray(a, dir / L), out float dd) && dd < L - 1f) { tapa = true; break; }
                    Ok(!tapa, "no tapa la vista " + n);
                }
            }
            sb.Insert(0, (fallos == 0 ? "VERIFICACIÓN EN EDICIÓN: OK" : "VERIFICACIÓN EN EDICIÓN: " + fallos + " FALLOS") + (macizo == null ? " (sin referencia del glaciar)" : "") + "\n");
            return sb.ToString();
        }

        // ================================================================== capturas (sin guardar la escena)
        public static string Capturar(string dir)
        {
            var esc = SceneManager.GetActiveScene();
            if (esc.path != CrearPruebaArteHolotna.PRUEBA) return "Abre Carlos_ArtTest primero.";
            if (esc.isDirty) return "Carlos_ArtTest tiene cambios sin guardar: guárdalos o descártalos antes de capturar.";
            Directory.CreateDirectory(dir);
            var raiz = CrearPruebaArteHolotna.BuscarRaiz(esc, "=== ACOPIOS (prueba) ===");
            if (raiz == null) return "No hay acopios armados.";
            var hechas = new List<string>();
            try
            {
                foreach (Transform est in raiz.transform)
                {
                    string ruta = est.name.Contains("Apacheta") ? P_APACHETA : est.name.Contains("Laguna") ? P_LAGUNA : null;
                    if (ruta == null) continue;
                    var integ = est.Find(DECORADO);
                    if (integ != null)
                    {
                        // ya integrado: cerrado y abierto tal cual está en la escena
                        var ea = est.GetComponent<Mecanicas.EstacionAcopio>();
                        foreach (var g in ea.soloCerrado) g.SetActive(true);
                        foreach (var g in ea.soloAbierto) g.SetActive(false);
                        Fotos(dir, est, est.name + "_integrado_cerrado", hechas);
                        foreach (var g in ea.soloCerrado) g.SetActive(false);
                        foreach (var g in ea.soloAbierto) g.SetActive(true);
                        Fotos(dir, est, est.name + "_integrado_abierto", hechas);
                        continue;
                    }
                    var pl = est.Find("Plataforma");
                    float tope = pl != null ? pl.GetComponent<Renderer>().bounds.max.y : est.position.y;
                    Fotos(dir, est, est.name + "_1_actual", hechas);

                    // ocultar el decorado actual (no los contenedores) y poner la propuesta encima
                    var ocultos = new List<Renderer>();
                    foreach (var rd in est.GetComponentsInChildren<Renderer>())
                        if (rd.enabled && rd.GetComponentInParent<Mecanicas.Contenedor>() == null) { rd.enabled = false; ocultos.Add(rd); }
                    var prop = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ruta), esc);
                    prop.transform.SetPositionAndRotation(new Vector3(est.position.x, tope, est.position.z), est.rotation);
                    Fotos(dir, est, est.name + "_2_propuesta_cerrado", hechas);
                    prop.transform.Find("Bandera_Cerrado").gameObject.SetActive(false);
                    prop.transform.Find("Cinta_Cerrado").gameObject.SetActive(false);
                    prop.transform.Find("Bandera_Abierto").gameObject.SetActive(true);
                    Fotos(dir, est, est.name + "_3_propuesta_abierto", hechas);
                    Object.DestroyImmediate(prop);
                    foreach (var rd in ocultos) rd.enabled = true;
                }
            }
            finally
            {
                // descartar cualquier rastro: se vuelve a abrir la escena tal como está en disco
                EditorSceneManager.OpenScene(esc.path, OpenSceneMode.Single);
            }
            return hechas.Count + " capturas en " + dir;
        }

        static void Fotos(string dir, Transform est, string nombre, List<string> hechas)
        {
            var c = est.position; var f = est.forward; var d = est.right;
            Foto(dir, nombre + "_frente", c + f * 8.5f + Vector3.up * 2.3f + d * 1.5f, c + Vector3.up * 0.8f, 55f); hechas.Add(nombre + "_frente");
            Foto(dir, nombre + "_tresCuartos", c + f * 5.5f + Vector3.up * 2.0f - d * 6.5f, c + Vector3.up * 0.7f - d * 1.5f, 50f); hechas.Add(nombre + "_tresCuartos");
            Foto(dir, nombre + "_lejos", c + f * 28f + Vector3.up * 5f - d * 10f, c + Vector3.up * 1f, 50f); hechas.Add(nombre + "_lejos");
        }

        static void Foto(string dir, string nombre, Vector3 pos, Vector3 mirar, float fov)
        {
            var go = new GameObject("_camFoto") { hideFlags = HideFlags.HideAndDontSave };
            var cm = go.AddComponent<Camera>();
            cm.transform.position = pos; cm.transform.LookAt(mirar);
            cm.fieldOfView = fov; cm.nearClipPlane = 0.1f; cm.farClipPlane = 6000f; cm.clearFlags = CameraClearFlags.Skybox;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cm).renderPostProcessing = true;
            var rt = new RenderTexture(1600, 900, 24);
            cm.targetTexture = rt; cm.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = prev; cm.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }
    }
}
