using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Guardianes.Jugador;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;
using P = Guardianes.EditorTools.CrearPruebaArteHolotna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Prototipo SOLO para Carlos_ArtTest: dos estaciones de acopio intermedias (Apacheta = Hito 2, orilla este de la
    /// laguna = Hito 3) con los cuatro contenedores del inicio duplicados (misma malla, materiales y collider).
    /// Empiezan cerradas (cinta + bandera roja) y se abren al descubrir su hito (bandera verde), vía EstacionAcopio.
    /// Todo vive en su propia raíz "=== ACOPIOS (prueba) ==="; repetir el menú solo reconstruye esa raíz.
    /// Los contenedores originales del inicio no se tocan.
    /// </summary>
    public static class ArmarAcopiosPrueba
    {
        const string RAIZ = "=== ACOPIOS (prueba) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/PruebaArte/Acopios";
        const string U = "Armar acopios";
        static readonly (string hito, string nombre, string id)[] ESTACIONES =
        {
            ("Hito_2_Apacheta", "Acopio de la Apacheta", "Apacheta"),
            ("Hito_3_Laguna", "Acopio de la Laguna", "Laguna"),
        };
        const float SEP = 1.7f;              // separación entre contenedores (igual que en el inicio)
        const float ANCHO = 7.6f, FONDO = 3.2f;

        // ================================================================== menú y batch
        [MenuItem("Guardianes/Pruebas/Armar acopios en Carlos_ArtTest", priority = 60)]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Acopios] Sal de Play."); return; }
            if (SceneManager.GetActiveScene().path != P.PRUEBA)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
            }
            var log = new List<string>();
            bool ok = Armar(log);
            foreach (var l in log) Debug.Log("[Acopios] " + l);
            EditorUtility.DisplayDialog("Acopios", (ok ? "Listo.\n\n" : "No se armó.\n\n") + string.Join("\n", log), "OK");
        }

        /// Unity.exe -batchmode -projectPath . -executeMethod Guardianes.EditorTools.ArmarAcopiosPrueba.BatchArmarYVerificar
        public static void BatchArmarYVerificar()
        {
            try
            {
                EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
                var log = new List<string>();
                bool ok = Armar(log);
                foreach (var l in log) Debug.Log("[Acopios] " + l);
                if (!ok) { EditorApplication.Exit(2); return; }
                foreach (var l in CalcularRutas()) Debug.Log("[Acopios] RUTA " + l);
                SessionState.SetInt(K_VERIF, 1);
                EditorApplication.EnterPlaymode();
            }
            catch (System.Exception e) { Debug.LogError("[Acopios] " + e); EditorApplication.Exit(1); }
        }

        /// Solo verifica en Play los acopios ya armados (no los reconstruye ni guarda la escena).
        /// Unity.exe -batchmode -projectPath . -executeMethod Guardianes.EditorTools.ArmarAcopiosPrueba.BatchSoloVerificar
        public static void BatchSoloVerificar()
        {
            try
            {
                EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
                if (P.BuscarRaiz(SceneManager.GetActiveScene(), RAIZ) == null) { Debug.LogError("[Acopios] No hay acopios armados."); EditorApplication.Exit(2); return; }
                foreach (var l in CalcularRutas()) Debug.Log("[Acopios] RUTA " + l);
                SessionState.SetInt(K_VERIF, 1);
                EditorApplication.EnterPlaymode();
            }
            catch (System.Exception e) { Debug.LogError("[Acopios] " + e); EditorApplication.Exit(1); }
        }

        // ================================================================== armar
        static bool Armar(List<string> log)
        {
            var esc = SceneManager.GetActiveScene();
            if (esc.path != P.PRUEBA) { log.Add("La escena activa no es Carlos_ArtTest."); return false; }
            var terreno = P.BuscarTerreno();
            var mec = P.BuscarRaiz(esc, "=== MECANICAS (generado) ===");
            var rec = P.BuscarRaiz(esc, "=== RECORRIDO (generado) ===");
            var cont = mec != null ? mec.transform.Find("Contenedores") : null;
            var hitos = rec != null ? rec.transform.Find("Hitos_Informacion") : null;
            if (terreno == null || cont == null || hitos == null) { log.Add("Faltan terreno, MECANICAS/Contenedores o RECORRIDO/Hitos_Informacion."); return false; }

            var originales = new Dictionary<CategoriaResiduo, GameObject>();
            foreach (Transform t in cont) { var c = t.GetComponent<Contenedor>(); if (c != null) originales[c.categoria] = t.gameObject; }
            if (originales.Count != 4) { log.Add("No están los 4 contenedores originales (" + originales.Count + ")."); return false; }

            Carpeta(DIR + "/Materiales"); Carpeta(DIR + "/Mallas");
            var mPiedra = Mat("Acopio_Piedra", new Color(0.60f, 0.53f, 0.42f), 0.08f);
            var mPiedraOsc = Mat("Acopio_PiedraOscura", new Color(0.33f, 0.31f, 0.29f), 0.08f);
            var mMadera = Mat("Acopio_Madera", new Color(0.40f, 0.27f, 0.15f), 0.12f);
            var mLetrero = Mat("Acopio_Letrero", new Color(0.27f, 0.18f, 0.10f), 0.10f);
            var mCerrado = Mat("Acopio_Cerrado", new Color(0.80f, 0.16f, 0.12f), 0.2f);
            var mAbierto = Mat("Acopio_Abierto", new Color(0.22f, 0.62f, 0.26f), 0.2f);

            // raíz propia: se reutiliza y se vacía (los contenedores originales no se tocan)
            var raiz = P.BuscarRaiz(esc, RAIZ);
            if (raiz == null) { raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, esc); Undo.RegisterCreatedObjectUndo(raiz, U); }
            for (int i = raiz.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);
            raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Physics.SyncTransforms();

            var ctx = new Sitio(esc, terreno);
            int hechas = 0;
            foreach (var e in ESTACIONES)
            {
                var ht = hitos.Find(e.hito);
                var pi = ht != null ? ht.GetComponent<PuntoInfo>() : null;
                if (pi == null) { log.Add("No se encontró " + e.hito + "; se omite " + e.nombre + "."); continue; }
                if (!ctx.Ubicar(new Vector2(ht.position.x, ht.position.z), out Vector2 centro, out Vector2 frente, out string info))
                { log.Add(e.nombre + ": no hay un sitio libre cerca de " + e.hito + " (" + info + ")."); continue; }

                var est = Estacion(raiz.transform, e, pi, centro, frente, terreno, originales, mPiedra, mPiedraOsc, mMadera, mLetrero, mCerrado, mAbierto);
                ctx.Ocupar(centro);
                log.Add(e.nombre + " → " + est.transform.position.ToString("F1") + " · " + info);
                hechas++;
            }
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            AssetDatabase.SaveAssets();
            log.Add(hechas + " de " + ESTACIONES.Length + " estaciones armadas; contenedores del inicio intactos (" + originales.Count + ").");
            return hechas == ESTACIONES.Length;
        }

        static GameObject Estacion(Transform raiz, (string hito, string nombre, string id) e, PuntoInfo pi, Vector2 c, Vector2 f, Terrain t,
                                   Dictionary<CategoriaResiduo, GameObject> originales,
                                   Material mPiedra, Material mPiedraOsc, Material mMadera, Material mLetrero, Material mCerrado, Material mAbierto)
        {
            var go = new GameObject("Acopio_" + e.id);
            Undo.RegisterCreatedObjectUndo(go, U);
            go.transform.SetParent(raiz, false);
            var adelante = new Vector3(f.x, 0f, f.y);
            var der = Vector3.Cross(Vector3.up, adelante);
            float y0 = Alto(t, c);
            go.transform.SetPositionAndRotation(new Vector3(c.x, y0, c.y), Quaternion.LookRotation(adelante));

            // plataforma baja de piedra: su cara superior queda a ras del punto más alto del terreno bajo la estación
            float hMin = float.MaxValue, hMax = float.MinValue;
            foreach (var q in Huella(c, f)) { float h = Alto(t, q); hMin = Mathf.Min(hMin, h); hMax = Mathf.Max(hMax, h); }
            float tope = hMax + 0.03f, grosor = (hMax - hMin) + 0.18f;   // laja baja, casi a ras del suelo
            var basePl = Pieza(go.transform, PrimitiveType.Cube, "Plataforma", Vector3.zero, new Vector3(ANCHO - 0.6f, grosor, 1.9f), mPiedra);
            basePl.transform.position = new Vector3(c.x, tope - grosor * 0.5f, c.y);

            // los cuatro contenedores del inicio, en el mismo orden y separación
            var cats = new[] { CategoriaResiduo.Plastico, CategoriaResiduo.Vidrio, CategoriaResiduo.Metal, CategoriaResiduo.Organico };
            for (int i = 0; i < cats.Length; i++)
            {
                var orig = originales[cats[i]];
                var cg = (GameObject)Object.Instantiate(orig);
                Undo.RegisterCreatedObjectUndo(cg, U);
                cg.name = orig.name;
                cg.transform.SetParent(go.transform, false);
                cg.transform.localPosition = new Vector3((i - 1.5f) * SEP, tope - y0, 0f);
                cg.transform.localRotation = Quaternion.identity;
                cg.transform.localScale = orig.transform.localScale;
                cg.GetComponent<Contenedor>().activo = false;          // cerrado hasta descubrir el hito
            }

            // pirca (muro bajo de piedra seca) detrás, facetada como el macizo
            var malla = Pirca(e.id, c, f, t);
            if (malla != null)
            {
                var pirca = new GameObject("Pirca");
                pirca.transform.SetParent(go.transform, false);
                pirca.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                pirca.AddComponent<MeshFilter>().sharedMesh = malla;
                var mr = pirca.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { mPiedra, mPiedraOsc };
                pirca.isStatic = true;
            }

            // poste con letrero y banderas, a la derecha
            var poste = Pieza(go.transform, PrimitiveType.Cylinder, "Poste", new Vector3(ANCHO * 0.5f - 0.2f, tope - y0 + 1.1f, -0.2f), new Vector3(0.14f, 1.1f, 0.14f), mMadera);
            var letrero = Pieza(go.transform, PrimitiveType.Cube, "Letrero", new Vector3(ANCHO * 0.5f - 1.15f, tope - y0 + 1.75f, -0.1f), new Vector3(1.8f, 0.55f, 0.07f), mLetrero);
            var texto = new GameObject("Texto");
            texto.transform.SetParent(go.transform, false);
            texto.transform.localPosition = new Vector3(ANCHO * 0.5f - 1.15f, tope - y0 + 1.75f, -0.06f + 0.05f);
            texto.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            var tm = texto.AddComponent<TextMesh>();
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.text = "ACOPIO\n" + e.id.ToUpperInvariant(); tm.font = fuente; tm.fontSize = 64; tm.characterSize = 0.022f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(0.96f, 0.91f, 0.78f);   // claro sobre madera oscura: legible de lejos
            texto.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
            var bRoja = Pieza(go.transform, PrimitiveType.Cube, "Bandera_Cerrado", new Vector3(ANCHO * 0.5f - 0.2f + 0.32f, tope - y0 + 2.05f, -0.2f), new Vector3(0.55f, 0.34f, 0.03f), mCerrado);
            var bVerde = Pieza(go.transform, PrimitiveType.Cube, "Bandera_Abierto", new Vector3(ANCHO * 0.5f - 0.2f + 0.32f, tope - y0 + 2.05f, -0.2f), new Vector3(0.55f, 0.34f, 0.03f), mAbierto);
            bVerde.SetActive(false);

            // cinta delante mientras está cerrado (sin collider: nunca impide pasar)
            var cinta = new GameObject("Cinta_Cerrado");
            cinta.transform.SetParent(go.transform, false);
            float zc = 1.45f, yc = tope - y0;
            Pieza(cinta.transform, PrimitiveType.Cylinder, "Estaca_I", new Vector3(-ANCHO * 0.5f + 0.4f, yc + 0.45f, zc), new Vector3(0.07f, 0.45f, 0.07f), mMadera);
            Pieza(cinta.transform, PrimitiveType.Cylinder, "Estaca_D", new Vector3(ANCHO * 0.5f - 0.4f, yc + 0.45f, zc), new Vector3(0.07f, 0.45f, 0.07f), mMadera);
            var cuerda = Pieza(cinta.transform, PrimitiveType.Cylinder, "Cuerda", new Vector3(0f, yc + 0.8f, zc), new Vector3(0.035f, (ANCHO - 0.8f) * 0.5f, 0.035f), mCerrado);
            cuerda.transform.localRotation = Quaternion.Euler(0, 0, 90f);

            var est = go.AddComponent<EstacionAcopio>();
            est.nombre = e.nombre; est.hito = pi;
            est.soloCerrado = new[] { bRoja, cinta };
            est.soloAbierto = new[] { bVerde };
            go.isStatic = false;
            return go;
        }

        static GameObject Pieza(Transform padre, PrimitiveType tipo, string nombre, Vector3 pos, Vector3 escala, Material m)
        {
            var g = GameObject.CreatePrimitive(tipo);
            Undo.RegisterCreatedObjectUndo(g, U);
            g.name = nombre;
            Object.DestroyImmediate(g.GetComponent<Collider>());     // adornos sin collider: no bloquean al Guardián
            g.transform.SetParent(padre, false);
            g.transform.localPosition = pos; g.transform.localScale = escala;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        // ================================================================== ubicación
        static IEnumerable<Vector2> Huella(Vector2 c, Vector2 f)
        {
            var d = new Vector2(f.y, -f.x);   // derecha
            for (float x = -ANCHO * 0.5f; x <= ANCHO * 0.5f + 0.01f; x += ANCHO / 8f)
                for (float z = -FONDO * 0.5f; z <= FONDO * 0.5f + 0.01f; z += FONDO / 4f)
                    yield return c + d * x + f * z;
        }

        class Sitio
        {
            readonly Terrain t; readonly float nivel; readonly Vector2 lago; readonly float radioLago; readonly List<Vector2> bordes = new List<Vector2>();
            readonly List<Bounds> obstaculos = new List<Bounds>();
            readonly List<Vector2> residuos = new List<Vector2>(), hitos = new List<Vector2>(), ocupados = new List<Vector2>();
            readonly List<(Vector3 a, Vector3 b)> vistas = new List<(Vector3, Vector3)>();
            readonly HashSet<Collider> ignorar = new HashSet<Collider>();

            public Sitio(Scene esc, Terrain terreno)
            {
                t = terreno;
                var agua = P.BuscarRaiz(esc, MejorarAguaGlaciarPrueba.RAIZ);
                var lag = agua != null ? agua.transform.Find("Laguna_Turquesa") : null;
                nivel = lag != null ? lag.position.y : 35.6f;
                lago = lag != null ? XZ(lag.position) : P.LAGO;
                var rec = P.BuscarRaiz(esc, "=== RECORRIDO (generado) ===");
                var b = rec != null ? rec.transform.Find("Borde_Laguna") : null;
                if (b != null) foreach (Transform x in b) { bordes.Add(XZ(x.position)); foreach (var c in x.GetComponents<Collider>()) ignorar.Add(c); }
                foreach (var bq in bordes) radioLago = Mathf.Max(radioLago, Vector2.Distance(bq, lago));
                if (radioLago <= 0f) radioLago = P.LAGO_R;
                foreach (var tc in Object.FindObjectsByType<TerrainCollider>(FindObjectsSortMode.None)) ignorar.Add(tc);
                // todo lo que tiene renderer y no es enorme (rocas, flora, hitos, residuos, contenedores, fauna…)
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (r is ParticleSystemRenderer || r.GetComponentInParent<Terrain>() != null) continue;
                    var bb = r.bounds;
                    if (bb.size.x > 25f || bb.size.z > 25f) continue;      // terreno lejano, laguna, glaciar, cordillera…
                    obstaculos.Add(bb);
                }
                foreach (var r in Object.FindObjectsByType<Residuo>(FindObjectsSortMode.None)) residuos.Add(XZ(r.transform.position));
                foreach (var p in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) hitos.Add(XZ(p.transform.position));
                // líneas de vista desde la cámara inicial al Guardián y a los hitos: no se tapan
                var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
                var gj = Object.FindFirstObjectByType<GuardianJugador>();
                if (cam != null)
                {
                    if (gj != null) vistas.Add((cam.transform.position, gj.transform.position + Vector3.up));
                    foreach (var p in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) vistas.Add((cam.transform.position, p.transform.position + Vector3.up * 1.2f));
                }
            }

            public void Ocupar(Vector2 c) => ocupados.Add(c);

            public bool Ubicar(Vector2 h, out Vector2 mejorC, out Vector2 mejorF, out string info)
            {
                mejorC = mejorF = Vector2.zero; info = "";
                float mejor = float.MaxValue; int probados = 0;
                var motivos = new Dictionary<string, int>();
                void No(string m) { motivos.TryGetValue(m, out int n); motivos[m] = n + 1; }
                // a 12–26 m: fuera del radio de 9 m con que se descubre el hito (el acopio no lo «descubre» por estar al lado)
                for (float r = 12f; r <= 26f; r += 1.5f)
                    for (float a = 0f; a < 360f; a += 10f)
                    {
                        probados++;
                        var c = h + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r;
                        float ds = P.DistSendero(c);
                        // junto al sendero si el hito está junto a él; si el hito queda lejos (Hito 3, ~70 m), cerca del hito
                        float dsHito = P.DistSendero(h);
                        if (ds < 5.5f || ds > Mathf.Max(15f, dsHito + 6f)) { No("distancia al sendero"); continue; }
                        var q = Cercano(c);
                        var f = (q - c).normalized;                       // la cara de los contenedores mira al sendero
                        bool ok = true; float hMin = float.MaxValue, hMax = float.MinValue;
                        foreach (var p in Huella(c, f))
                        {
                            if (P.DistSendero(p) < 3.5f) { ok = false; No("pisa el sendero"); break; }
                            if ((p - h).sqrMagnitude < 10.5f * 10.5f) { ok = false; No("dentro del radio del hito"); break; }
                            float al = Alto(t, p);
                            // agua: solo dentro de la cuenca de la laguna (fuera de ella el terreno puede estar más bajo que el agua)
                            if ((p - lago).sqrMagnitude < (radioLago + 6f) * (radioLago + 6f) && al < nivel + 0.6f) { ok = false; No("agua"); break; }
                            foreach (var bq in bordes) if ((bq - p).sqrMagnitude < 25f) { ok = false; break; }
                            if (!ok) { No("orilla"); break; }
                            foreach (var rq in residuos) if ((rq - p).sqrMagnitude < 9f) { ok = false; break; }
                            if (!ok) { No("residuo"); break; }
                            foreach (var hq in hitos) if ((hq - p).sqrMagnitude < 16f) { ok = false; break; }
                            if (!ok) { No("otro hito"); break; }
                            foreach (var oq in ocupados) if ((oq - p).sqrMagnitude < 100f) { ok = false; break; }
                            if (!ok) { No("otra estación"); break; }
                            hMin = Mathf.Min(hMin, al); hMax = Mathf.Max(hMax, al);
                        }
                        if (!ok) continue;
                        if (hMax - hMin > 0.45f) { No("pendiente"); continue; }
                        // ningún elemento del escenario (con o sin collider) dentro de la huella + 0,6 m
                        var caja = new Bounds(new Vector3(c.x, hMax + 1.2f, c.y), Vector3.zero);
                        foreach (var p in Huella(c, f)) caja.Encapsulate(new Vector3(p.x, hMin - 0.2f, p.y));
                        caja.Encapsulate(new Vector3(c.x, hMax + 2.6f, c.y));
                        caja.Expand(new Vector3(1.2f, 0f, 1.2f));
                        bool choca = false;
                        foreach (var ob in obstaculos) if (ob.Intersects(caja)) { choca = true; break; }
                        if (choca) { No("elemento del escenario"); continue; }
                        var rot = Quaternion.LookRotation(new Vector3(f.x, 0f, f.y));
                        foreach (var col in Physics.OverlapBox(new Vector3(c.x, hMax + 1.3f, c.y), new Vector3(ANCHO * 0.5f + 0.6f, 1.2f, FONDO * 0.5f + 0.6f), rot, ~0, QueryTriggerInteraction.Collide))
                            if (!ignorar.Contains(col)) { choca = true; break; }
                        if (choca) { No("collider"); continue; }
                        foreach (var (va, vb) in vistas)
                        {
                            var dir = vb - va; float L = dir.magnitude;
                            if (caja.IntersectRay(new Ray(va, dir / L), out float dd) && dd < L - 1f) { choca = true; break; }
                        }
                        if (choca) { No("tapa la vista inicial"); continue; }
                        float puntaje = Mathf.Abs(ds - Mathf.Min(8f, dsHito)) * (dsHito > 20f ? 0.1f : 1f) + 0.25f * r + 3f * (hMax - hMin);
                        if (puntaje < mejor) { mejor = puntaje; mejorC = c; mejorF = f; info = "a " + r.ToString("0.0") + " m del hito, " + ds.ToString("0.0") + " m del sendero, desnivel " + (hMax - hMin).ToString("0.00") + " m"; }
                    }
                if (mejor < float.MaxValue) return true;
                var lista = new List<string>(); foreach (var kv in motivos) lista.Add(kv.Key + " " + kv.Value);
                info = probados + " sitios probados; descartes: " + string.Join(", ", lista);
                return false;
            }

            static Vector2 Cercano(Vector2 p)
            {
                Vector2 mejor = p; float dm = float.MaxValue;
                for (int i = 0; i < P.SENDERO.Length - 1; i++)
                {
                    Vector2 a = P.SENDERO[i], ab = P.SENDERO[i + 1] - a;
                    float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    var q = a + ab * k; float d = (q - p).sqrMagnitude;
                    if (d < dm) { dm = d; mejor = q; }
                }
                return mejor;
            }
        }

        // ================================================================== pirca facetada
        static Mesh Pirca(string id, Vector2 c, Vector2 f, Terrain t)
        {
            var r = new System.Random(id.GetHashCode());
            float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var der = new Vector2(f.y, -f.x);
            var v = new List<Vector3>(); var t0 = new List<int>(); var t1 = new List<int>();
            Icosfera(out var iv, out var it);
            for (float x = -ANCHO * 0.5f + 0.3f; x <= ANCHO * 0.5f - 0.3f; x += Rf(0.55f, 0.8f))
                for (int capa = 0; capa < 2; capa++)
                {
                    var p = c + der * (x + (capa == 1 ? 0.3f : 0f)) - f * (1.35f + Rf(-0.08f, 0.08f));
                    float h = Alto(t, p), alto = capa == 0 ? Rf(0.32f, 0.45f) : Rf(0.25f, 0.35f);
                    float baseY = h - 0.1f + (capa == 1 ? 0.33f : 0f);
                    var rot = Quaternion.Euler(Rf(-10f, 10f), Rf(0f, 360f), Rf(-10f, 10f));
                    var esc = new Vector3(Rf(0.32f, 0.45f), alto * 0.5f, Rf(0.28f, 0.38f));
                    var w = new Vector3[iv.Count]; var centro = Vector3.zero;
                    for (int i = 0; i < iv.Count; i++)
                    {
                        float k = 0.85f + 0.3f * Mathf.PerlinNoise(iv[i].x * 1.7f + x, iv[i].z * 1.7f + capa);
                        w[i] = new Vector3(p.x, baseY + alto * 0.5f, p.y) + rot * Vector3.Scale(iv[i] * k, esc);
                        centro += w[i];
                    }
                    centro /= w.Length;
                    var lista = r.NextDouble() < 0.3 ? t1 : t0;
                    for (int i = 0; i < it.Count; i += 3)
                    {
                        Vector3 a = w[it[i]], b = w[it[i + 1]], d = w[it[i + 2]];
                        if (Vector3.Dot(Vector3.Cross(b - a, d - a), (a + b + d) / 3f - centro) < 0f) { var s = b; b = d; d = s; }
                        int n = v.Count; v.Add(a); v.Add(b); v.Add(d); lista.Add(n); lista.Add(n + 1); lista.Add(n + 2);
                    }
                }
            var m = new Mesh { name = "Acopio_" + id + "_Pirca", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.subMeshCount = 2; m.SetTriangles(t0, 0); m.SetTriangles(t1, 1);
            m.RecalculateNormals(); m.RecalculateBounds();
            string ruta = DIR + "/Mallas/Acopio_" + id + "_Pirca.asset";
            var ex = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (ex == null) { AssetDatabase.CreateAsset(m, ruta); return m; }
            EditorUtility.CopySerialized(m, ex); ex.name = m.name; EditorUtility.SetDirty(ex); Object.DestroyImmediate(m);
            return ex;
        }

        static void Icosfera(out List<Vector3> v, out List<int> t)
        {
            float f = (1f + Mathf.Sqrt(5f)) * 0.5f;
            v = new List<Vector3> { new Vector3(-1, f, 0), new Vector3(1, f, 0), new Vector3(-1, -f, 0), new Vector3(1, -f, 0),
                new Vector3(0, -1, f), new Vector3(0, 1, f), new Vector3(0, -1, -f), new Vector3(0, 1, -f),
                new Vector3(f, 0, -1), new Vector3(f, 0, 1), new Vector3(-f, 0, -1), new Vector3(-f, 0, 1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            t = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        }

        // ================================================================== utilidades
        static float Alto(Terrain t, Vector2 p) => t.SampleHeight(new Vector3(p.x, 0f, p.y)) + t.transform.position.y;
        static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);

        static Material Mat(string n, Color c, float liso)
        {
            string ruta = DIR + "/Materiales/" + n + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n }; AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", liso); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        // ================================================================== capturas
        /// Unity.exe -batchmode -projectPath . -executeMethod Guardianes.EditorTools.ArmarAcopiosPrueba.BatchCapturas -salida <carpeta>
        public static void BatchCapturas()
        {
            int code = 0;
            try
            {
                var esc = EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
                var a = System.Environment.GetCommandLineArgs(); string dir = Path.GetFullPath("Library/Capturas/Acopios");
                for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-salida") dir = a[i + 1];
                Directory.CreateDirectory(dir);
                var raiz = P.BuscarRaiz(esc, RAIZ);
                if (raiz == null) throw new System.Exception("No hay acopios armados.");
                foreach (Transform est in raiz.transform)
                {
                    var c = est.position; var f = est.forward;
                    Foto(dir, est.name + "_frente", c + f * 9f + Vector3.up * 2.4f + est.right * 2f, c + Vector3.up * 0.9f, 55f);
                    Foto(dir, est.name + "_lejos", c + f * 28f + Vector3.up * 5f - est.right * 10f, c + Vector3.up * 1f, 50f);
                }
                Debug.Log("[Acopios] Capturas en " + dir);
            }
            catch (System.Exception e) { Debug.LogError("[Acopios] " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        static void Foto(string dir, string nombre, Vector3 pos, Vector3 mirar, float fov)
        {
            var go = new GameObject("_camFoto") { hideFlags = HideFlags.HideAndDontSave };
            var cm = go.AddComponent<Camera>();
            cm.transform.position = pos; cm.transform.LookAt(mirar);
            cm.fieldOfView = fov; cm.nearClipPlane = 0.1f; cm.farClipPlane = 6000f; cm.clearFlags = CameraClearFlags.Skybox;
            var datos = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cm);
            datos.renderPostProcessing = true;
            var rt = new RenderTexture(1600, 900, 24);
            cm.targetTexture = rt; cm.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = prev; cm.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }

        // ================================================================== recorrido: antes / después (cálculo)
        /// Cálculo sobre las posiciones reales de la escena (no es una medición en Play): mismo criterio en ambos casos
        /// (ir al residuo más cercano; con la mochila llena —o sin residuos— ir al contenedor activo más cercano).
        /// Antes: solo los contenedores del inicio. Después: inicio + las dos estaciones abiertas.
        static List<string> CalcularRutas()
        {
            var salida = new List<string>();
            var esc = SceneManager.GetActiveScene();
            var gj = Object.FindFirstObjectByType<GuardianJugador>();
            var ini = gj != null ? XZ(gj.transform.position) : Vector2.zero;
            var res = new List<Vector2>();
            foreach (var r in Object.FindObjectsByType<Residuo>(FindObjectsSortMode.None)) res.Add(XZ(r.transform.position));
            var inicio = new List<Vector2>(); var todos = new List<Vector2>();
            foreach (var c in Object.FindObjectsByType<Contenedor>(FindObjectsSortMode.None))
            {
                todos.Add(XZ(c.transform.position));
                if (c.GetComponentInParent<EstacionAcopio>() == null) inicio.Add(XZ(c.transform.position));
            }
            int cap = 3; var rr = Object.FindFirstObjectByType<RecolectorResiduos>(); if (rr != null) cap = rr.capacidad;
            float vC = gj != null ? gj.velCaminar : 3.2f;
            foreach (var (nombre, conts) in new[] { ("ANTES (solo inicio)", inicio), ("DESPUÉS (inicio + 2 acopios)", todos) })
            {
                float d = Simular(ini, res, conts, cap, out int viajes, out float maxTramo);
                salida.Add(nombre + ": " + res.Count + " residuos, " + viajes + " viajes a depositar, " + Mathf.RoundToInt(d) + " m (" +
                           (d / vC / 60f).ToString("0.0") + " min caminando a " + vC.ToString("0.0") + " m/s); tramo más largo hasta un contenedor " + Mathf.RoundToInt(maxTramo) + " m.");
            }
            return salida;
        }

        static float Simular(Vector2 ini, List<Vector2> residuos, List<Vector2> conts, int cap, out int viajes, out float maxTramo)
        {
            var quedan = new List<Vector2>(residuos);
            var p = ini; float total = 0f; int carga = 0; viajes = 0; maxTramo = 0f;
            while (quedan.Count > 0 || carga > 0)
            {
                if (carga < cap && quedan.Count > 0)
                {
                    int k = 0; float dm = float.MaxValue;
                    for (int i = 0; i < quedan.Count; i++) { float d = (quedan[i] - p).sqrMagnitude; if (d < dm) { dm = d; k = i; } }
                    total += Mathf.Sqrt(dm); p = quedan[k]; quedan.RemoveAt(k); carga++;
                }
                else
                {
                    float dm = float.MaxValue; Vector2 q = p;
                    foreach (var c in conts) { float d = (c - p).sqrMagnitude; if (d < dm) { dm = d; q = c; } }
                    float tramo = Mathf.Sqrt(dm); total += tramo; maxTramo = Mathf.Max(maxTramo, tramo); p = q; carga = 0; viajes++;
                }
            }
            return total;
        }

        // ================================================================== verificación EN PLAY
        const string K_VERIF = "Guardianes.Acopios.Verificando";
        static IEnumerator<float> rutina; static float esperar; static readonly List<string> fallos = new List<string>();

        [InitializeOnLoadMethod]
        static void Registrar() => EditorApplication.update += Paso;

        static void Paso()
        {
            int estado = SessionState.GetInt(K_VERIF, 0);
            if (estado == 0) return;
            if (!EditorApplication.isPlaying)
            {
                if (estado == 2 && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    int f = SessionState.GetInt(K_VERIF + ".fallos", 0);
                    SessionState.EraseInt(K_VERIF);
                    Debug.Log("[Acopios] VERIFICACIÓN EN PLAY: " + (f == 0 ? "OK" : f + " FALLOS"));
                    EditorApplication.Exit(f == 0 ? 0 : 4);
                }
                return;
            }
            if (estado != 1) return;
            if (rutina == null) { rutina = Prueba(); esperar = Time.realtimeSinceStartup + 2f; fallos.Clear(); }
            if (Time.realtimeSinceStartup < esperar) return;
            bool sigue;
            try { sigue = rutina.MoveNext(); }
            catch (System.Exception e) { Debug.LogError("[Acopios] " + e); fallos.Add("excepción"); sigue = false; }
            if (sigue) { esperar = Time.realtimeSinceStartup + rutina.Current; return; }
            SessionState.SetInt(K_VERIF + ".fallos", fallos.Count);
            SessionState.SetInt(K_VERIF, 2);
            rutina = null;
            EditorApplication.ExitPlaymode();
        }

        static void Ok(bool c, string m) { Debug.Log("[Acopios] " + (c ? "OK  " : "FALLO ") + m); if (!c) fallos.Add(m); }

        static void Mover(GuardianJugador gj, Vector3 pos)
        {
            var t = Terrain.activeTerrain;
            pos.y = Alto(t, XZ(pos)) + 0.15f;
            var cc = gj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            gj.transform.position = pos;
            if (cc != null) cc.enabled = true;
        }

        /// Delante del contenedor (0,9 m por su cara): el más cercano es él, no el vecino (a 1,7 m).
        static Vector3 Frente(Contenedor c) => c.transform.position + c.transform.forward * 0.9f;

        static Contenedor DeCategoria(EstacionAcopio e, CategoriaResiduo cat)
        {
            foreach (var c in Contenedor.Todos)
                if (c != null && c.categoria == cat && c.Estacion == e) return c;
            return null;
        }

        static IEnumerator<float> Prueba()
        {
            var gj = Object.FindFirstObjectByType<GuardianJugador>();
            var rec = RecolectorResiduos.Instancia; var ind = IndiceSalud.Instancia; var kpi = KPIsPartida.Instancia;
            Ok(SceneManager.GetActiveScene().path == P.PRUEBA, "la escena en Play es Carlos_ArtTest");
            Ok(gj != null && rec != null && ind != null && kpi != null && RecorridoHUD.Instancia != null, "Guardián, recolector, índice, KPIs y HUD activos");
            if (gj == null || rec == null || ind == null || kpi == null) yield break;
            EstacionAcopio apa = null, lag = null;
            foreach (var e in EstacionAcopio.Todas) { if (e.nombre.Contains("Apacheta")) apa = e; if (e.nombre.Contains("Laguna")) lag = e; }
            Ok(EstacionAcopio.Todas.Count == 2 && apa != null && lag != null, "hay 2 estaciones de acopio (Apacheta y Laguna)");
            if (apa == null || lag == null) yield break;
            int cerr = 0, ini = 0, iniAct = 0;
            foreach (var c in Contenedor.Todos) { if (c.Estacion != null) { if (!c.activo) cerr++; } else { ini++; if (c.activo) iniAct++; } }
            Ok(!apa.Activa && !lag.Activa && cerr == 8, "ambos acopios empiezan cerrados (8 contenedores cerrados)");
            Ok(ini == 4 && iniAct == 4, "los 4 contenedores del inicio siguen y están activos");
            Ok(!apa.hito.descubierto && !lag.hito.descubierto, "Hito 2 y Hito 3 sin descubrir al empezar");
            Ok(rec.capacidad == 3, "capacidad de mochila = 3");
            int limites = 0; foreach (var l in Object.FindObjectsByType<LimiteRecorrido>(FindObjectsSortMode.None)) if (l.enabled) limites++;
            Ok(limites == 0, "recorrido libre conservado (ningún LimiteRecorrido activo)");

            // residuos por tipo (los seis)
            var porTipo = new Dictionary<TipoResiduo, List<Residuo>>();
            foreach (var r in Residuo.Activos) { if (r.tipo == null) continue; if (!porTipo.ContainsKey(r.tipo)) porTipo[r.tipo] = new List<Residuo>(); porTipo[r.tipo].Add(r); }
            Ok(porTipo.Count == 6, "hay 6 tipos de residuo en la escena (" + porTipo.Count + ")");

            // ---- 1. un acopio cerrado no recibe residuos
            // primer residuo: lejos (≥ 12 m) de los dos hitos, para no descubrirlos antes de tiempo
            Residuo r0 = null;
            foreach (var r in Residuo.Activos)
                if (r.tipo != null && Vector3.Distance(r.transform.position, apa.hito.transform.position) > 12f &&
                    Vector3.Distance(r.transform.position, lag.hito.transform.position) > 12f) { r0 = r; break; }
            Ok(r0 != null, "hay un residuo lejos de los hitos 2 y 3 para empezar");
            if (r0 == null) yield break;
            var tipos = new List<TipoResiduo> { r0.tipo };
            foreach (var t in porTipo.Keys) if (t != r0.tipo) tipos.Add(t);
            Mover(gj, r0.transform.position + Vector3.right); yield return 0.3f;
            rec.Interactuar(); yield return 0.3f;
            Ok(rec.Carga.Count == 1, "recoge un residuo (" + tipos[0].nombre + ")");
            var cApa = DeCategoria(apa, tipos[0].categoria);
            Mover(gj, Frente(cApa)); yield return 0.4f;
            int dep0 = kpi.Depositados; float v0 = ind.Valor;
            string indCerrado = rec.Indicacion;
            rec.Interactuar(); yield return 0.3f;
            Ok(rec.Carga.Count == 1 && kpi.Depositados == dep0, "el acopio cerrado NO recibe el residuo (sigue en la mochila)");
            Ok(indCerrado.Contains("cerrado"), "el HUD lo explica: «" + indCerrado + "»");

            // ---- 2. descubrir Hito 2 abre su estación (y solo la suya)
            Mover(gj, apa.hito.transform.position + new Vector3(2f, 0f, 1f)); yield return 1.2f;
            Ok(apa.hito.descubierto, "Hito 2 descubierto");
            int act = 0; foreach (var c in Contenedor.Todos) if (c.Estacion == apa && c.activo) act++;
            Ok(apa.Activa && act == 4, "el Acopio de la Apacheta se abre (4 contenedores activos)");
            Ok(!lag.Activa, "el Acopio de la Laguna sigue cerrado");
            Ok(apa.soloAbierto[0].activeSelf && !apa.soloCerrado[0].activeSelf, "bandera verde visible y roja oculta en la Apacheta");
            Mover(gj, Frente(cApa)); yield return 0.4f;
            dep0 = kpi.Depositados; int bien0 = kpi.Bien; float vA = ind.Valor;
            rec.Interactuar(); yield return 0.2f;
            Ok(rec.Carga.Count == 0 && kpi.Bien == bien0 + 1 && Mathf.Approximately(ind.UltimoCambio, Esperado3(ind, vA)) && rec.puntosCorrecto == 3f,
               "depositado en la Apacheta abierta: bien clasificado, índice +" + ind.UltimoCambio.ToString("0.#"));

            // ---- 3. descubrir Hito 3 abre la estación de la laguna
            Mover(gj, lag.hito.transform.position + new Vector3(2f, 0f, 1f)); yield return 1.2f;
            Ok(lag.hito.descubierto && lag.Activa, "Hito 3 descubierto y Acopio de la Laguna abierto");

            // ---- 4. recoger y clasificar los seis tipos (dos tandas de 3) + indicador con la mochila llena
            var cola = new List<Residuo>();
            foreach (var t in tipos) { var l = porTipo[t]; var r = l[l.Count - 1]; if (r == r0 && l.Count > 1) r = l[0]; if (r != r0) cola.Add(r); else cola.Add(null); }
            // el tipo 0 ya se clasificó en el paso 2; se usa otro residuo de ese tipo si lo hay
            int clasif = 1;
            var tandas = new List<List<Residuo>> { new List<Residuo>(), new List<Residuo>() };
            int ti = 0; foreach (var r in cola) { if (r == null) continue; tandas[ti / 3 < 2 ? ti / 3 : 1].Add(r); ti++; }
            int tanda = 0;
            foreach (var lista in tandas)
            {
                tanda++;
                foreach (var r in lista)
                {
                    Mover(gj, r.transform.position + Vector3.right); yield return 0.25f;
                    int antes = rec.Carga.Count; rec.Interactuar(); yield return 0.2f;
                    Ok(rec.Carga.Count == antes + 1, "tanda " + tanda + ": recoge " + r.tipo.nombre);
                }
                if (rec.Carga.Count >= rec.capacidad)
                {
                    // dónde estamos ahora + tres puntos de control: el acopio sugerido debe ser el activo más cercano
                    var cand = new List<(string n, Vector3 p)>
                    {
                        ("junto al último residuo", gj.transform.position),
                        ("a 25 m de los contenedores del inicio", PosInicio() + new Vector3(18f, 0f, 18f)),
                        ("a 20 m de la Apacheta", apa.transform.position + new Vector3(-14f, 0f, 14f)),
                        ("a 20 m del acopio de la Laguna", lag.transform.position + new Vector3(14f, 0f, -14f)),
                    };
                    foreach (var (n, pos) in cand)
                    {
                        Mover(gj, pos); yield return 0.35f;
                        string esperado = Esperado(gj.transform.position, out float dEsp);
                        string txt = rec.Indicacion;
                        Ok(txt.StartsWith("Mochila llena") && txt.Contains(esperado) && txt.Contains(Mathf.RoundToInt(dEsp) + " m"),
                           "indicador " + n + ": «" + txt + "» (esperado " + esperado + " a " + Mathf.RoundToInt(dEsp) + " m)");
                    }
                    // dirección: con la cámara mirando al acopio la flecha es ↑; girando la cámara 90° a la derecha, ←
                    if (gj.camara != null)
                    {
                        var dest = DestinoActivo(gj.transform.position);
                        var dir = dest - gj.transform.position; dir.y = 0f;
                        float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
                        gj.camara.yaw = yaw; yield return 0.8f;
                        string a1 = rec.Indicacion;
                        gj.camara.yaw = yaw + 90f; yield return 0.8f;
                        string a2 = rec.Indicacion;
                        Ok(a1.EndsWith("↑") && a2.EndsWith("←"), "flecha relativa a la cámara: de frente «" + a1.Substring(a1.Length - 1) + "», girada 90° «" + a2.Substring(a2.Length - 1) + "»");
                    }
                }
                // depositar en el acopio activo más cercano, cada residuo en su contenedor
                var estacion = EstacionCercana(gj.transform.position);
                while (rec.Carga.Count > 0)
                {
                    var t = rec.Carga[rec.Seleccion];
                    var c = estacion != null ? DeCategoria(estacion, t.categoria) : null;
                    if (c == null) foreach (var x in Contenedor.Todos) if (x.Estacion == null && x.categoria == t.categoria) c = x;
                    Mover(gj, Frente(c)); yield return 0.3f;
                    int b0 = kpi.Bien, n0 = rec.Carga.Count; float vA2 = ind.Valor; rec.Interactuar(); yield return 0.2f;
                    bool ok = rec.Carga.Count == n0 - 1 && kpi.Bien == b0 + 1 && Mathf.Approximately(ind.UltimoCambio, Esperado3(ind, vA2));
                    Ok(ok, "clasifica " + t.nombre + " → " + Categorias.Nombre(t.categoria) + " en " + (c.Estacion != null ? c.Estacion.nombre : "el inicio") + " (índice " + ind.UltimoCambio.ToString("+0.#;-0.#") + ")");
                    if (ok) clasif++;
                }
            }
            Ok(clasif >= 6, "clasificados bien residuos de los 6 tipos (" + clasif + " depósitos correctos)");

            // ---- 5. la regla de error se mantiene: −2
            Residuo extra = null; foreach (var r in Residuo.Activos) { extra = r; break; }
            if (extra != null)
            {
                Mover(gj, extra.transform.position + Vector3.right); yield return 0.25f;
                rec.Interactuar(); yield return 0.2f;
                var t = rec.Carga.Count > 0 ? rec.Carga[rec.Seleccion] : null;
                var mal = t != null ? (t.categoria == CategoriaResiduo.Organico ? CategoriaResiduo.Vidrio : CategoriaResiduo.Organico) : CategoriaResiduo.Organico;
                var c = DeCategoria(EstacionCercana(gj.transform.position), mal);
                Mover(gj, Frente(c)); yield return 0.3f;
                int m0 = kpi.Mal; rec.Interactuar(); yield return 0.2f;
                Ok(kpi.Mal == m0 + 1 && Mathf.Approximately(ind.UltimoCambio, -2f), "contenedor equivocado: índice " + ind.UltimoCambio.ToString("+0.#;-0.#") + " (regla −2 intacta)");
            }

            // ---- 6. lo demás sigue funcionando
            limites = 0; foreach (var l in Object.FindObjectsByType<LimiteRecorrido>(FindObjectsSortMode.None)) if (l.enabled) limites++;
            Ok(RecorridoHUD.Instancia != null && IndiceSalud.Instancia != null && RecolectorResiduos.Instancia != null && limites == 0,
               "HUD, índice, recolector y recorrido libre siguen activos");
            Ok(rec.capacidad == 3, "capacidad sigue en 3");
            Debug.Log("[Acopios] KPIs de la prueba: recogidos " + kpi.Recogidos + ", bien " + kpi.Bien + ", mal " + kpi.Mal + ", acierto " + kpi.PorcentajeAcierto.ToString("0") +
                      " %, índice " + ind.Valor.ToString("0.0") + " (los KPIs no registran distancia; el tiempo de esta prueba usa teletransporte y no es comparable).");
        }

        /// +3 de una clasificación correcta, o su valor real si la escena usa la ganancia decreciente.
        static float Esperado3(IndiceSalud ind, float valorAntes) => ind.gananciaDecreciente ? IndiceSalud.GananciaReal(3f, valorAntes) : 3f;

        static Vector3 PosInicio()
        {
            var s = Vector3.zero; int n = 0;
            foreach (var c in Contenedor.Todos) if (c.Estacion == null) { s += c.transform.position; n++; }
            return n > 0 ? s / n : Vector3.zero;
        }

        static Vector3 DestinoActivo(Vector3 p)
        {
            Contenedor mejor = null; float dm = float.MaxValue;
            foreach (var c in Contenedor.Todos) if (c.activo) { float d = (c.transform.position - p).sqrMagnitude; if (d < dm) { dm = d; mejor = c; } }
            return mejor != null ? mejor.transform.position : p;
        }

        static string Esperado(Vector3 p, out float dist)
        {
            Contenedor mejor = null; float dm = float.MaxValue;
            foreach (var c in Contenedor.Todos) if (c.activo) { var d3 = c.transform.position - p; d3.y = 0f; float d = d3.sqrMagnitude; if (d < dm) { dm = d; mejor = c; } }
            dist = Mathf.Sqrt(dm);
            return mejor == null ? "" : mejor.Estacion != null ? mejor.Estacion.nombre : "Contenedores del inicio";
        }

        static EstacionAcopio EstacionCercana(Vector3 p)
        {
            Contenedor mejor = null; float dm = float.MaxValue;
            foreach (var c in Contenedor.Todos) if (c.activo) { float d = (c.transform.position - p).sqrMagnitude; if (d < dm) { dm = d; mejor = c; } }
            return mejor != null ? mejor.Estacion : null;
        }
    }
}
