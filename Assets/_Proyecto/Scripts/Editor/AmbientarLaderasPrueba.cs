using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Ambiente;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Ambientación del valle glaciar de Laderas SOLO en Carlos_Laderas_ArtTest (copia de Zona2_Laderas).
    /// · Terreno: copia propia del TerrainData (PruebaArte/Laderas/Terreno_Laderas_ArtTest.asset). Cada ejecución
    ///   restaura alturas y pintura desde Terreno_Laderas.asset (que solo se lee) y vuelve a tallar y pintar la copia.
    /// · Todo lo nuevo vive en la raíz «=== AMBIENTACIÓN LADERAS (prueba) ===»; repetir solo reconstruye esa raíz.
    /// · Rocas: solo modelos Kenney Nature Kit ya importados (sin tocar los FBX), materiales Bloque_Roca / Bloque_Liquen.
    /// · Flora decorativa «Decor_*»: no cuenta para SectoresZona ni GuiaEspecies.
    /// · Lo antiguo que se sustituye (Rocas_Canchal, Desague_Laguna, Lecho_Desague) se DESACTIVA, no se borra.
    /// No modifica scripts, mecánicas, hitos, residuos, fauna ni HUD.
    /// </summary>
    public static partial class AmbientarLaderasPrueba
    {
        public const string ESCENA = "Assets/_Proyecto/Escenas/Pruebas/Carlos_Laderas_ArtTest.unity";
        public const string DIR = "Assets/_Proyecto/Ambientacion/PruebaArte/Laderas";
        public const string TD_ORIGINAL = "Assets/_Proyecto/Ambientacion/Laderas/Terreno_Laderas.asset";
        public const string TD_COPIA = DIR + "/Terreno_Laderas_ArtTest.asset";
        public const string RAIZ = "=== AMBIENTACIÓN LADERAS (prueba) ===";
        const string RAIZ_LADERAS = "=== LADERAS (generado) ===";
        const string RAIZ_DISENO = "=== DISEÑO LADERAS (generado) ===";

        // Trazado de la Zona 2 (mismos valores que AmbientarLaderas; aquí solo se leen)
        static readonly Vector2[] SENDERO = { new Vector2(60, -450), new Vector2(70, -330), new Vector2(40, -200), new Vector2(55, -80), new Vector2(95, 40), new Vector2(110, 150), new Vector2(85, 250), new Vector2(60, 330), new Vector2(30, 392) };
        static readonly Vector2[] CAUCE = { new Vector2(-48, 132), new Vector2(-75, 60), new Vector2(-95, -60), new Vector2(-140, -200), new Vector2(-170, -330), new Vector2(-190, -520) };
        static readonly Vector2[] MORRENA_O = { new Vector2(-150, -130), new Vector2(-142, 40), new Vector2(-128, 180), new Vector2(-122, 340) };
        static readonly Vector2[] MORRENA_E = { new Vector2(172, -150), new Vector2(166, 30), new Vector2(152, 180), new Vector2(138, 340) };
        static readonly Vector2 LAGO = new Vector2(-20f, 225f);
        const float LAGO_R = 72f, FRENTE_Z = 392f;

        // ------------------------------------------------------------------ menú
        [MenuItem("Guardianes/Pruebas/Laderas: ★ Ambientar Carlos_Laderas_ArtTest", priority = 60)]
        static void MenuAmbientar() => Debug.Log("[Laderas prueba] " + Ambientar());

        [MenuItem("Guardianes/Pruebas/Laderas: verificar ambientación", priority = 61)]
        static void MenuVerificar() => Debug.Log("[Laderas prueba] " + Verificar());

        // ------------------------------------------------------------------ utilidades
        static Terrain T => Terrain.activeTerrain;

        static Scene EscenaPrueba()
        {
            var e = SceneManager.GetActiveScene();
            if (e.path != ESCENA) throw new System.Exception("La escena activa no es Carlos_Laderas_ArtTest (" + e.path + ").");
            if (EditorApplication.isPlaying) throw new System.Exception("Sal de Play.");
            return e;
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        static GameObject BuscarRaiz(Scene e, string n) => e.GetRootGameObjects().FirstOrDefault(g => g.name == n);

        static float Alto(float x, float z) => T.SampleHeight(new Vector3(x, 0f, z)) + T.transform.position.y;
        static float Alto(Vector2 p) => Alto(p.x, p.y);
        static Vector3 Normal(Vector2 p)
        {
            var o = T.transform.position; var s = T.terrainData.size;
            return T.terrainData.GetInterpolatedNormal((p.x - o.x) / s.x, (p.y - o.z) / s.z);
        }
        static float Pendiente(Vector2 p) => Vector3.Angle(Vector3.up, Normal(p));
        static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);
        static float S01(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        static float DistSeg(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            var ab = b - a; t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }
        static float DistPoli(Vector2 p, IList<Vector2> poli)
        {
            float m = float.MaxValue;
            for (int i = 0; i + 1 < poli.Count; i++) m = Mathf.Min(m, DistSeg(p, poli[i], poli[i + 1], out _));
            return m;
        }
        static Vector2 MasCercano(Vector2 p, IList<Vector2> poli)
        {
            float m = float.MaxValue; Vector2 r = poli[0];
            for (int i = 0; i + 1 < poli.Count; i++)
            {
                float d = DistSeg(p, poli[i], poli[i + 1], out float t);
                if (d < m) { m = d; r = Vector2.Lerp(poli[i], poli[i + 1], t); }
            }
            return r;
        }
        static List<Vector2> Remuestrear(IList<Vector2> poli, float paso)
        {
            var res = new List<Vector2> { poli[0] };
            float resto = 0f;
            for (int i = 0; i + 1 < poli.Count; i++)
            {
                var a = poli[i]; var b = poli[i + 1]; float L = Vector2.Distance(a, b); float s = paso - resto;
                while (s <= L) { res.Add(Vector2.Lerp(a, b, s / L)); s += paso; }
                resto = L - (s - paso);
            }
            return res;
        }
        static float Ruido(Vector2 p, float f, float sem) => Mathf.PerlinNoise(p.x * f + sem, p.y * f + sem * 1.7f);
        static float Fbm(Vector2 p, float f, float sem) => 0.55f * Ruido(p, f, sem) + 0.3f * Ruido(p, f * 2.3f, sem + 11f) + 0.15f * Ruido(p, f * 5.1f, sem + 23f);

        // ------------------------------------------------------------------ contexto: lo que no se puede tapar
        class Ctx
        {
            public System.Random r = new System.Random(2602);
            public readonly List<Vector2> hitos = new List<Vector2>(), residuos = new List<Vector2>();
            public readonly List<Vector3> vizcachas = new List<Vector3>();
            public readonly List<Bounds> existentes = new List<Bounds>();
            public readonly List<(Vector3 a, Vector3 b)> vistas = new List<(Vector3, Vector3)>();
            public readonly Dictionary<(int, int), List<(Vector2 p, float r)>> ocupado = new Dictionary<(int, int), List<(Vector2, float)>>();
            // arroyo
            public List<Vector2> rio = new List<Vector2>();        // eje del agua (cada 1 m), de la laguna hacia abajo
            public List<float> rioNivel = new List<float>();       // altura de la superficie del agua
            public List<float> rioAncho = new List<float>();       // 0 = tramo seco (agua intermitente)
            public readonly List<(Vector2 c, float r, float nivel)> pozas = new List<(Vector2, float, float)>();
            public readonly List<(Vector2 c, float r)> bofedales = new List<(Vector2, float)>();
            public readonly List<Vector2> pasos = new List<Vector2>();
            public float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);
            public int Ri(int n) => r.Next(n);
            public bool P(double prob) => r.NextDouble() < prob;

            static (int, int) Celda(Vector2 p) => (Mathf.FloorToInt(p.x / 8f), Mathf.FloorToInt(p.y / 8f));
            public void Ocupar(Vector2 p, float rad)
            {
                var k = Celda(p); if (!ocupado.TryGetValue(k, out var l)) ocupado[k] = l = new List<(Vector2, float)>();
                l.Add((p, rad));
            }
            public bool Choca(Vector2 p, float rad, float holgura = 0f)
            {
                var k = Celda(p);
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                    if (ocupado.TryGetValue((k.Item1 + i, k.Item2 + j), out var l))
                        foreach (var (q, rq) in l) if ((q - p).sqrMagnitude < (rq + rad + holgura) * (rq + rad + holgura)) return true;
                return false;
            }
            public float DistRio(Vector2 p) => DistRio(p, out _);
            public float DistRio(Vector2 p, out int idx)
            {
                float m = float.MaxValue; idx = 0;
                for (int i = 0; i < rio.Count; i++) { float d = (rio[i] - p).sqrMagnitude; if (d < m) { m = d; idx = i; } }
                return Mathf.Sqrt(m);
            }
        }

        static Ctx Contexto(Scene esc)
        {
            var c = new Ctx();
            foreach (var h in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) c.hitos.Add(XZ(h.transform.position));
            foreach (var r in Object.FindObjectsByType<Residuo>(FindObjectsSortMode.None)) c.residuos.Add(XZ(r.transform.position));
            foreach (var v in Object.FindObjectsByType<Vizcacha>(FindObjectsSortMode.None)) c.vizcachas.Add(v.transform.position);
            foreach (var root in esc.GetRootGameObjects())
            {
                if (root.name == RAIZ || !root.activeInHierarchy) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r.GetComponentInParent<Terrain>() != null) continue;
                    if (r.GetComponentInParent<IchuPuna>() != null) continue;          // ichu generado: no es obstáculo
                    var b = r.bounds; if (b.size.x > 25f || b.size.z > 25f) continue;  // laguna, valle, macizo, cintas
                    c.existentes.Add(b);
                }
            }
            CalcularVistas(c);
            return c;
        }


        /// Líneas de visión que no se pueden tapar (se recalculan después de tallar el cauce).
        static void CalcularVistas(Ctx c)
        {
            c.vistas.Clear();
            var glaciar = new[] { new Vector3(-150f, 175f, 432f), new Vector3(0f, 175f, 432f), new Vector3(150f, 175f, 432f), new Vector3(0f, 700f, 1150f) };
            var ojos = new List<Vector3>();
            foreach (var hp in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) ojos.Add(hp.transform.position + Vector3.up * 1.7f);
            foreach (var (pos, _) in Vistas()) ojos.Add(pos);
            for (int i = 0; i < SENDERO.Length - 1; i++)
                for (float k = 0f; k < 1f; k += 0.25f) { var p = Vector2.Lerp(SENDERO[i], SENDERO[i + 1], k); ojos.Add(new Vector3(p.x, Alto(p) + 1.7f, p.y)); }
            foreach (var o in ojos) foreach (var g in glaciar) c.vistas.Add((o, g));
            foreach (var hp in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None))
            {
                var s = MasCercano(XZ(hp.transform.position), SENDERO);
                c.vistas.Add((new Vector3(s.x, Alto(s) + 1.7f, s.y), hp.transform.position + Vector3.up * 1.2f));
            }
            foreach (var v in c.vizcachas)
            {
                var s = MasCercano(XZ(v), SENDERO);
                c.vistas.Add((new Vector3(s.x, Alto(s) + 1.7f, s.y), v + Vector3.up * 0.3f));
            }
        }

        /// ¿Se puede poner algo de radio «rad» y altura «alto» en p?
        static bool Libre(Ctx c, Vector2 p, float rad, float alto, float distSendero = 4f, bool permitirRio = false)
        {
            if (Mathf.Abs(p.x) > 485f || p.y < -485f || p.y > FRENTE_Z - 8f) return false;
            if (DistPoli(p, SENDERO) < distSendero + rad) return false;
            float dh = alto > 1.2f ? 14f : 6f;
            foreach (var h in c.hitos) if (Vector2.Distance(h, p) < dh + rad) return false;
            foreach (var q in c.residuos) if (Vector2.Distance(q, p) < 3f + rad) return false;
            if (Vector2.Distance(p, LAGO) < LAGO_R * 1.12f + rad) return false;
            if (c.rio.Count > 0)
            {
                float dr = c.DistRio(p, out int ir);
                float media = c.rioAncho.Count > ir ? c.rioAncho[ir] * 0.5f : 1.5f;
                if (dr < (permitirRio ? media + 0.35f : 2.6f + media * 0.5f) + rad) return false;
            }
            foreach (var (pc, pr, _) in c.pozas) if (Vector2.Distance(pc, p) < pr + 1f + rad) return false;
            foreach (var b in c.existentes)
                if (p.x > b.min.x - rad && p.x < b.max.x + rad && p.y > b.min.z - rad && p.y < b.max.z + rad) return false;
            // espacio de las vizcachas: hasta 9,5 m solo piedras bajas (≤ 0,35 m); nada a menos de 1,3 m
            foreach (var v in c.vizcachas)
            {
                float d = Vector2.Distance(XZ(v), p);
                if (d < 1.3f + rad) return false;
                if (alto > 0.35f && d < 9.5f + rad) return false;
            }
            float altoEf = Mathf.Max(alto, rad * 1.2f);      // una losa ancha inclinada en la ladera abulta más que su grosor
            if (altoEf > 0.5f)
            {
                var caja = new Bounds(new Vector3(p.x, Alto(p) + altoEf * 0.5f, p.y), new Vector3(Mathf.Max(rad * 3f, altoEf * 2f), altoEf * 1.4f, Mathf.Max(rad * 3f, altoEf * 2f)));
                foreach (var (a, b) in c.vistas)
                {
                    var d = b - a; float L = d.magnitude;
                    if (caja.IntersectRay(new Ray(a, d / L), out float t) && t < L - 0.3f) return false;
                }
            }
            return true;
        }

        // ------------------------------------------------------------------ orquestación
        public static string Ambientar()
        {
            var esc = EscenaPrueba();
            var sb = new StringBuilder();
            var t0 = System.DateTime.Now;
            try
            {
                EditorUtility.DisplayProgressBar("Laderas prueba", "Terreno…", 0.05f);
                sb.AppendLine(PrepararTerreno());
                var vieja = BuscarRaiz(esc, RAIZ); if (vieja != null) Object.DestroyImmediate(vieja);
                sb.AppendLine(DesactivarAntiguos(esc));
                var raiz = new GameObject(RAIZ).transform;
                var c = Contexto(esc);
                EditorUtility.DisplayProgressBar("Laderas prueba", "Arroyo de deshielo…", 0.2f);
                sb.AppendLine(Arroyo(c, raiz));
                CalcularVistas(c);
                EditorUtility.DisplayProgressBar("Laderas prueba", "Morrenas, canchales y roquedales…", 0.45f);
                sb.AppendLine(Rocas(c, raiz));
                EditorUtility.DisplayProgressBar("Laderas prueba", "Vegetación…", 0.7f);
                sb.AppendLine(Flora(c, raiz));
                EditorUtility.DisplayProgressBar("Laderas prueba", "Suelo…", 0.85f);
                sb.AppendLine(Suelo(c));
                foreach (var tr in raiz.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = !tr.GetComponent<AguaAnimada>();
                EditorSceneManager.MarkSceneDirty(esc);
                EditorSceneManager.SaveScene(esc);
                AssetDatabase.SaveAssets();
            }
            finally { EditorUtility.ClearProgressBar(); }
            sb.AppendLine("Tiempo: " + (System.DateTime.Now - t0).TotalSeconds.ToString("0.0") + " s");
            return sb.ToString();
        }

        /// La escena usa la copia; se restauran alturas y pintura desde el original (solo lectura) y se ponen las capas propias.
        static string PrepararTerreno()
        {
            var t = T; var tc = t.GetComponent<TerrainCollider>();
            var copia = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_COPIA);
            var orig = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_ORIGINAL);
            if (copia == null || orig == null) throw new System.Exception("Falta la copia o el original del terreno.");
            if (t.terrainData != copia || tc.terrainData != copia) throw new System.Exception("El terreno de la escena no es la copia; no se toca nada.");
            int res = orig.heightmapResolution;
            copia.SetHeights(0, 0, orig.GetHeights(0, 0, res, res));
            CrearCapas(copia);
            EditorUtility.SetDirty(copia);
            return "Terreno: " + TD_COPIA + " (alturas restauradas desde el original, que no se modifica)";
        }

        static string DesactivarAntiguos(Scene esc)
        {
            var log = new List<string>();
            var lad = BuscarRaiz(esc, RAIZ_LADERAS);
            var dis = BuscarRaiz(esc, RAIZ_DISENO);
            void Off(Transform padre, string n)
            {
                var tr = padre != null ? padre.Find(n) : null;
                if (tr == null) { log.Add(n + " (no está)"); return; }
                if (tr.gameObject.activeSelf) { tr.gameObject.SetActive(false); log.Add(n); }
            }
            Off(lad ? lad.transform : null, "Rocas_Canchal");
            var arr = dis ? dis.transform.Find("Arroyos_Deshielo") : null;
            Off(arr, "Desague_Laguna"); Off(arr, "Lecho_Desague");
            return "Desactivado (no borrado): " + (log.Count == 0 ? "ya estaba" : string.Join(", ", log));
        }

        // ------------------------------------------------------------------ capturas a la altura del Guardián (no guardan nada)
        public static (Vector3 pos, Vector3 mira)[] Vistas()
        {
            (Vector3, Vector3) V(float x, float z, float lx, float lz, float eye = 1.7f, float lookY = 0f)
                => (new Vector3(x, Alto(x, z) + eye, z), new Vector3(lx, Alto(lx, lz) + 1.5f + lookY, lz));
            return new[]
            {
                V(60, -446, 60, -300), V(46, -255, 50, -120), V(70, -50, -100, -80), V(-95, -60, -150, -230),
                V(40, 130, -20, 230), V(110, 150, 160, 250), V(70, 330, 60, -300, 1.7f, -25f), V(60, 300, 30, 400),
            };
        }
        public static readonly string[] NOMBRES_VISTAS =
        {
            "01_inicio_norte", "02_linea1976", "03_falla_cauce_oeste", "04_cauce_seco_bajada",
            "05_dique_laguna", "06_ladera_este_morrena", "07_vista_valle_desde_arriba", "08_frente_glaciar",
        };

        public static string Capturas(string dir, string sufijo, int desde = 0, int hasta = 8)
        {
            Directory.CreateDirectory(dir);
            var v = Vistas();
            for (int i = desde; i < hasta; i++) Foto(Path.Combine(dir, NOMBRES_VISTAS[i] + "_" + sufijo + ".png"), v[i].pos, v[i].mira);
            return (hasta - desde) + " capturas «" + sufijo + "»";
        }

        static void Foto(string archivo, Vector3 pos, Vector3 mira)
        {
            var go = new GameObject("_camFoto") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cm = go.AddComponent<Camera>();
                cm.transform.position = pos; cm.transform.LookAt(mira);
                cm.fieldOfView = 60f; cm.nearClipPlane = 0.1f; cm.farClipPlane = 6000f;
                var main = Camera.main; if (main != null) { cm.clearFlags = main.clearFlags; cm.backgroundColor = main.backgroundColor; }
                UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cm).renderPostProcessing = true;
                var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 2 };
                cm.targetTexture = rt; cm.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(archivo, tex.EncodeToPNG());
                RenderTexture.active = prev; cm.targetTexture = null;
                Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
