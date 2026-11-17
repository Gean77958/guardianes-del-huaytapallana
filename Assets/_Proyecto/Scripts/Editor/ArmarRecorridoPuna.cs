using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Ambiente;
using Guardianes.Jugador;
using Guardianes.Recorrido;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Convierte la Puna ambientada en un nivel jugable: Guardián en tercera persona,
    /// 7 hitos con datos verificados a lo largo del sendero, HUD, borde de la laguna y límites.
    /// Se puede volver a ejecutar: borra "=== RECORRIDO (generado) ===" y lo arma igual.
    /// Requiere haber ejecutado antes "★ Armar Puna".
    /// </summary>
    public static class ArmarRecorridoPuna
    {
        const string RAIZ = "=== RECORRIDO (generado) ===";
        const string PUNA = "=== PUNA (generado) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/Recorrido";
        static readonly Vector2[] SENDERO =
        {
            new Vector2(140, -300), new Vector2(95, -200), new Vector2(70, -90), new Vector2(40, 0),
            new Vector2(55, 90), new Vector2(20, 200), new Vector2(0, 330)
        };

        struct Dato { public string titulo, cifra, texto, fuente; public Color color; }

        static readonly Dato[] DATOS =
        {
            new Dato { titulo = "El apu de los huancas", cifra = "APU",
                texto = "Para el pueblo huanca el Huaytapallana es un apu protector. Su nombre une huayta (flor) y pallana (recolectora).",
                fuente = "RPP (2013), \"Huaytapallana, el apu huanca\"", color = new Color(0.95f, 0.75f, 0.20f) },
            new Dato { titulo = "Apacheta", cifra = "OFRENDA",
                texto = "Montículo de piedras que levantan los caminantes andinos: cada uno deja una piedra al pasar, como ofrenda al apu.",
                fuente = "Tradición andina", color = new Color(0.80f, 0.62f, 0.45f) },
            new Dato { titulo = "Laguna de origen glaciar", cifra = "AGUA",
                texto = "Al pie del nevado están lagunas como Lasuntay y Chuspicocha. De ellas nace el río Shullcas, que lleva agua a Huancayo.",
                fuente = "RPP (2013)", color = new Color(0.35f, 0.75f, 1.00f) },
            new Dato { titulo = "Bofedal", cifra = "ESPONJA",
                texto = "Humedal de altura que funciona como esponja: guarda el agua (también la del deshielo) y la suelta en los meses secos.",
                fuente = "Actualidad Ambiental – SPDA (08/07/2020)", color = new Color(0.45f, 0.85f, 0.45f) },
            new Dato { titulo = "Queñual, sembrador de agua", cifra = "0,07 %",
                texto = "Los queñuales retienen y filtran el agua de lluvia. Por la tala y el sobrepastoreo hoy cubren solo el 0,07 % del Perú.",
                fuente = "SERFOR, en Actualidad Ambiental – SPDA (09/07/2025)", color = new Color(0.85f, 0.45f, 0.30f) },
            new Dato { titulo = "Más calor en el valle", cifra = "+1,8 °C",
                texto = "La temperatura mínima anual en Huancayo subió de 3,4 °C a 5,2 °C entre 1986 y 2016.",
                fuente = "Tecnología y Ciencias del Agua 11(2), 2020", color = new Color(1.00f, 0.50f, 0.25f) },
            new Dato { titulo = "Mirador del Huaytapallana", cifra = "−59 %",
                texto = "Entre 1976 y 2006 el glaciar pasó de 35,6 km² a 14,5 km². En 2025 el área se cerró por riesgo de avalanchas sobre la laguna Lasuntay.",
                fuente = "Zubieta y Lagos (2010); Gestión (2025)", color = new Color(0.85f, 0.95f, 1.00f) },
        };

        [MenuItem("Guardianes/Recorrido/★ Armar recorrido jugable (escena actual)", priority = 10)]
        public static void Armar()
        {
            var puna = GameObject.Find(PUNA);
            var t = Object.FindFirstObjectByType<Terrain>();
            if (puna == null || t == null)
            {
                EditorUtility.DisplayDialog("Recorrido", "Primero arma la Puna: Guardianes → Ambientación → ★ Armar Puna.", "OK");
                return;
            }
            var viejo = GameObject.Find(RAIZ);
            if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);
            Carpeta(DIR);

            // ---------- Guardián y cámara
            var inicio = puna.transform.Find("Inicio_Jugador");
            var g = CrearGuardian(raiz.transform,
                inicio != null ? inicio.position : Suelo(t, SENDERO[0]),
                inicio != null ? inicio.rotation : Quaternion.identity);
            var mPoste = Mat("Hito_Poste", new Color(0.45f, 0.32f, 0.20f), false);
            var mVisto = Mat("Hito_Visto", new Color(0.55f, 0.55f, 0.55f), false);

            // ---------- borde de la laguna (no meterse al agua)
            var lag = puna.transform.Find("Laguna");
            Vector2 lago = lag != null ? new Vector2(lag.position.x, lag.position.z) : new Vector2(-90, 60);
            float aguaY = lag != null ? lag.position.y : 0f;
            var gB = new GameObject("Borde_Laguna").transform; gB.SetParent(raiz.transform);
            float radioMedio = 0f; const int N = 48;
            for (int i = 0; i < N; i++)
            {
                float an = i / (float)N * Mathf.PI * 2f;
                var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
                float r = 5f;
                for (; r < 140f; r += 0.5f)
                {
                    var q = lago + d * r;
                    if (t.SampleHeight(new Vector3(q.x, 0, q.y)) + t.transform.position.y > aguaY + 0.05f) break;
                }
                radioMedio += r / N;
                var p = lago + d * (r - 0.5f);
                var b = new GameObject("Borde_" + i);
                b.transform.SetParent(gB);
                b.transform.position = new Vector3(p.x, aguaY + 1f, p.y);
                b.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y));
                b.AddComponent<BoxCollider>().size = new Vector3(2f * Mathf.PI * r / N * 1.25f, 4f, 1f);
            }

            // ---------- hitos del recorrido
            var gP = new GameObject("Hitos_Informacion").transform; gP.SetParent(raiz.transform);
            Vector2 cercaLago = PuntoMasCercano(lago);
            Vector2 dirLago = (cercaLago - lago).normalized;
            Vector2[] pos =
            {
                Al(SENDERO[0], SENDERO[1], 0.14f, 4f),
                Cerca(puna.transform.Find("Apachetas"), Al(SENDERO[1], SENDERO[2], 0.5f, 0f)),
                lago + dirLago * (radioMedio + 6f),
                lago + Rotar(dirLago, 55f) * (radioMedio + 8f),
                Cerca(puna.transform.Find("Quenuales"), Al(SENDERO[3], SENDERO[4], 0.5f, 0f)),
                Al(SENDERO[4], SENDERO[5], 0.5f, 6f),
                Al(SENDERO[5], SENDERO[6], 0.92f, 7f),
            };
            for (int i = 0; i < DATOS.Length; i++)
            {
                var dt = DATOS[i];
                CrearHito(gP, t, pos[i], i, "Hito_", dt.titulo, dt.cifra, dt.texto, dt.fuente, dt.color, mPoste, mVisto);
            }

            // ---------- HUD
            var hud = new GameObject("HUD_Recorrido"); hud.transform.SetParent(raiz.transform);
            hud.AddComponent<RecorridoHUD>();

            var escena = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = g;
            Debug.Log("[Recorrido] Listo: Guardián + " + DATOS.Length + " hitos + HUD. Pulsa Play para jugar.");
        }

        /// <summary>Crea el Guardián (primitivas) con su cámara en tercera persona. Lo usan todas las zonas.</summary>
        internal static GameObject CrearGuardian(Transform raiz, Vector3 pos, Quaternion rot)
        {
            Carpeta(DIR);
            var mPoncho = Mat("Guardian_Poncho", new Color(0.70f, 0.12f, 0.12f), false);
            var mFranja = Mat("Guardian_Franja", new Color(0.95f, 0.78f, 0.20f), false);
            var mPiel = Mat("Guardian_Piel", new Color(0.62f, 0.42f, 0.30f), false);
            var mPantalon = Mat("Guardian_Pantalon", new Color(0.13f, 0.13f, 0.18f), false);
            var mMochila = Mat("Guardian_Mochila", new Color(0.36f, 0.24f, 0.14f), false);
            var mNegro = Mat("Guardian_Ojos", new Color(0.05f, 0.05f, 0.05f), false);
            // ---------- Guardián
            var g = new GameObject("Guardian");
            g.transform.SetParent(raiz);
            try { g.tag = "Player"; } catch { }
            g.transform.SetPositionAndRotation(pos, rot);
            var cc = g.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.92f, 0); cc.slopeLimit = 50f; cc.stepOffset = 0.4f;
            var cuerpo = new GameObject("Cuerpo").transform; cuerpo.SetParent(g.transform, false);
            Pieza(cuerpo, PrimitiveType.Capsule, "Piernas", new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.45f, 0.32f), mPantalon);
            Pieza(cuerpo, PrimitiveType.Capsule, "Torso", new Vector3(0, 1.08f, 0), new Vector3(0.48f, 0.36f, 0.36f), mPoncho);
            Pieza(cuerpo, PrimitiveType.Cylinder, "Poncho", new Vector3(0, 1.05f, 0), new Vector3(0.78f, 0.30f, 0.58f), mPoncho);
            Pieza(cuerpo, PrimitiveType.Cylinder, "Franja", new Vector3(0, 0.92f, 0), new Vector3(0.80f, 0.04f, 0.60f), mFranja);
            Pieza(cuerpo, PrimitiveType.Sphere, "Cabeza", new Vector3(0, 1.58f, 0), Vector3.one * 0.32f, mPiel);
            Pieza(cuerpo, PrimitiveType.Sphere, "Ojo_I", new Vector3(-0.06f, 1.61f, 0.14f), Vector3.one * 0.05f, mNegro);
            Pieza(cuerpo, PrimitiveType.Sphere, "Ojo_D", new Vector3(0.06f, 1.61f, 0.14f), Vector3.one * 0.05f, mNegro);
            Pieza(cuerpo, PrimitiveType.Cylinder, "Chullo", new Vector3(0, 1.73f, 0), new Vector3(0.31f, 0.09f, 0.31f), mPoncho);
            Pieza(cuerpo, PrimitiveType.Cylinder, "Chullo_Franja", new Vector3(0, 1.67f, 0), new Vector3(0.325f, 0.025f, 0.325f), mFranja);
            Pieza(cuerpo, PrimitiveType.Sphere, "Pompon", new Vector3(0, 1.86f, 0), Vector3.one * 0.11f, mFranja);
            Pieza(cuerpo, PrimitiveType.Cube, "Mochila", new Vector3(0, 1.15f, -0.27f), new Vector3(0.36f, 0.44f, 0.18f), mMochila);
            var jug = g.AddComponent<GuardianJugador>();
            jug.cuerpo = cuerpo;

            // ---------- cámara
            var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                var libre = cam.GetComponent<CamaraLibre>(); if (libre != null) libre.enabled = false;
                var c3 = cam.GetComponent<CamaraTerceraPersona>(); if (c3 == null) c3 = cam.gameObject.AddComponent<CamaraTerceraPersona>();
                c3.objetivo = g.transform; c3.yaw = g.transform.eulerAngles.y; c3.pitch = 12f;
                cam.transform.position = g.transform.position - g.transform.forward * 5.5f + Vector3.up * 2.8f;
                cam.transform.LookAt(g.transform.position + Vector3.up * 1.6f);
                jug.camara = c3;
            }
            return g;
        }

        /// <summary>Hito con poste y gema flotante; al acercarse muestra la tarjeta del dato.</summary>
        internal static PuntoInfo CrearHito(Transform padre, Terrain t, Vector2 p, int i, string prefijoMat,
            string titulo, string cifra, string texto, string fuente, Color color, Material mPoste, Material mVisto)
        {
            var h = new GameObject("Hito_" + (i + 1) + "_" + titulo.Split(' ')[0].TrimEnd(','));
            h.transform.SetParent(padre);
            h.transform.position = Suelo(t, p);
            var pi = h.AddComponent<PuntoInfo>();
            pi.titulo = titulo; pi.cifra = cifra; pi.texto = texto; pi.fuente = fuente; pi.color = color;
            pi.materialVisto = mVisto;
            Pieza(h.transform, PrimitiveType.Cylinder, "Poste", new Vector3(0, 1.2f, 0), new Vector3(0.1f, 1.2f, 0.1f), mPoste, true);
            Pieza(h.transform, PrimitiveType.Sphere, "Base", new Vector3(0, 0.1f, 0), new Vector3(0.9f, 0.4f, 0.9f), mPoste);
            var mk = new GameObject("Marcador").transform; mk.SetParent(h.transform, false); mk.localPosition = new Vector3(0, 3.1f, 0);
            var gema = Pieza(mk, PrimitiveType.Cube, "Gema", Vector3.zero, Vector3.one * 0.6f, Mat(prefijoMat + (i + 1), color, true));
            gema.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            pi.marcador = mk;
            return pi;
        }

        // ------------------------------------------------------------------ ayudas
        internal static Vector2 Al(Vector2 a, Vector2 b, float f, float lado)
        {
            var p = Vector2.Lerp(a, b, f);
            var d = (b - a).normalized;
            return p + new Vector2(d.y, -d.x) * lado;
        }

        internal static Vector2 Rotar(Vector2 v, float grados)
        {
            float r = grados * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        static Vector2 PuntoMasCercano(Vector2 p)
        {
            Vector2 mejor = SENDERO[0]; float dm = float.MaxValue;
            for (int i = 0; i < SENDERO.Length - 1; i++)
                for (int k = 0; k <= 20; k++)
                {
                    var q = Vector2.Lerp(SENDERO[i], SENDERO[i + 1], k / 20f);
                    float d = (q - p).sqrMagnitude; if (d < dm) { dm = d; mejor = q; }
                }
            return mejor;
        }

        // objeto del grupo más cercano al sendero; el hito va entre él y el sendero
        static Vector2 Cerca(Transform grupo, Vector2 respaldo)
        {
            if (grupo == null || grupo.childCount == 0) return respaldo;
            Transform mejor = null; float dm = float.MaxValue;
            foreach (Transform c in grupo)
            {
                var p = new Vector2(c.position.x, c.position.z);
                float d = (PuntoMasCercano(p) - p).magnitude;
                if (d > 4f && d < dm) { dm = d; mejor = c; }
            }
            if (mejor == null) return respaldo;
            var o = new Vector2(mejor.position.x, mejor.position.z);
            var s = PuntoMasCercano(o);
            return Vector2.Lerp(o, s, Mathf.Clamp01(3f / Mathf.Max(dm, 0.01f)));
        }

        internal static Vector3 Suelo(Terrain t, Vector2 p)
        {
            var w = new Vector3(p.x, 0, p.y);
            return new Vector3(p.x, t.SampleHeight(w) + t.transform.position.y, p.y);
        }

        internal static GameObject Pieza(Transform padre, PrimitiveType tipo, string nombre, Vector3 pos, Vector3 esc, Material m, bool colision = false)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localScale = esc;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        internal static Material Mat(string nombre, Color c, bool brilla)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(sh) { name = nombre };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.15f);
            if (brilla)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.6f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            string ruta = DIR + "/" + nombre + ".mat";
            var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (existente != null) { existente.CopyPropertiesFromMaterial(m); existente.shaderKeywords = m.shaderKeywords; EditorUtility.SetDirty(existente); return existente; }
            AssetDatabase.CreateAsset(m, ruta);
            return m;
        }

        internal static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }
    }
}
