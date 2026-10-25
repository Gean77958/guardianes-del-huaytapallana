using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Ambiente;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Primera mecánica central: residuos, clasificación, índice de salud, efecto en la laguna/bofedal y KPIs.
    /// Repetible: borra y rearma "=== MECANICAS (generado) ===". No toca lo generado por otros menús:
    /// encuentra la Puna, la laguna, el sendero, los hitos y el Guardián por nombre o tipo.
    /// Reutiliza los assets si ya existen (mismo GUID) y nunca borra un "dato educativo" ya escrito.
    /// Requiere haber ejecutado antes "★ Armar Puna" y "★ Armar recorrido jugable".
    /// Detalle en Assets/_Proyecto/Mecanicas/MECANICAS.md.
    /// </summary>
    public static class ArmarMecanicas
    {
        const string RAIZ = "=== MECANICAS (generado) ===";
        const string PUNA = "=== PUNA (generado) ===";
        const string RECORRIDO = "=== RECORRIDO (generado) ===";
        const string DIR = "Assets/_Proyecto/Mecanicas";
        const string DIR_DATOS = "Assets/_Proyecto/Datos/Residuos";
        const string ESCENA = "Carlos_Sandbox";
        const int SEMILLA = 900058;
        const int EN_SENDERO = 6, EN_HITOS = 4, EN_LAGUNA = 5;   // 15 residuos
        const int CHAMPAS = 160;

        // Respaldo por si la escena no tiene IchuPuna (mismos valores que AmbientarPuna).
        static readonly Vector2[] SENDERO_RESPALDO =
        {
            new Vector2(140, -300), new Vector2(95, -200), new Vector2(70, -90), new Vector2(40, 0),
            new Vector2(55, 90), new Vector2(20, 200), new Vector2(0, 330)
        };

        struct Def { public string archivo, nombre; public CategoriaResiduo categoria; }

        static readonly Def[] TIPOS =
        {
            new Def { archivo = "BotellaPET",    nombre = "Botella PET",       categoria = CategoriaResiduo.Plastico },
            new Def { archivo = "Bolsa",         nombre = "Bolsa plástica",    categoria = CategoriaResiduo.Plastico },
            new Def { archivo = "BotellaVidrio", nombre = "Botella de vidrio", categoria = CategoriaResiduo.Vidrio },
            new Def { archivo = "Lata",          nombre = "Lata",              categoria = CategoriaResiduo.Metal },
            new Def { archivo = "RestosComida",  nombre = "Restos de comida",  categoria = CategoriaResiduo.Organico },
            new Def { archivo = "Cascaras",      nombre = "Cáscaras",          categoria = CategoriaResiduo.Organico },
        };

        class Geo
        {
            public Terrain t;
            public Vector2[] sendero;
            public Vector2 lago;
            public float lagoR, aguaY;
            public float[] orilla;   // radio de la orilla seca según el ángulo
        }

        // ------------------------------------------------------------------ menú
        [MenuItem("Guardianes/Mecánicas/★ Armar residuos e índice de salud", priority = 1)]
        public static void Armar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA &&
                !EditorUtility.DisplayDialog("Mecánicas",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿Continuar igual?",
                    "Sí", "Cancelar"))
                return;

            var puna = GameObject.Find(PUNA);
            var recorrido = GameObject.Find(RECORRIDO);
            var terreno = Terrain.activeTerrain != null ? Terrain.activeTerrain : Object.FindFirstObjectByType<Terrain>();
            if (puna == null || recorrido == null || terreno == null)
            {
                EditorUtility.DisplayDialog("Mecánicas",
                    "Primero arma la Puna y el recorrido:\nGuardianes → Ambientación → ★ Armar Puna\nGuardianes → Recorrido → ★ Armar recorrido jugable", "OK");
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("Mecánicas", "Assets…", 0.1f);
                Carpeta(DIR + "/Materiales"); Carpeta(DIR + "/Prefabs"); Carpeta(DIR + "/Mallas"); Carpeta(DIR_DATOS);
                var tipos = CrearTipos();

                var viejo = GameObject.Find(RAIZ);
                if (viejo != null) Object.DestroyImmediate(viejo);
                var raiz = new GameObject(RAIZ);

                EditorUtility.DisplayProgressBar("Mecánicas", "Sistemas…", 0.3f);
                Sistema<IndiceSalud>(raiz, "Sistema_IndiceSalud");
                Sistema<KPIsPartida>(raiz, "Sistema_KPIs");
                Sistema<RecolectorResiduos>(raiz, "Sistema_Recolector");
                Sistema<HUDMecanicas>(raiz, "HUD_Mecanicas");

                var geo = Leer(puna, terreno);

                EditorUtility.DisplayProgressBar("Mecánicas", "Contenedores…", 0.45f);
                var contenedores = Contenedores(raiz, geo, puna);

                EditorUtility.DisplayProgressBar("Mecánicas", "Residuos…", 0.6f);
                int cercaLaguna = Residuos(raiz, geo, tipos, contenedores);

                EditorUtility.DisplayProgressBar("Mecánicas", "Bofedal…", 0.8f);
                int champas = Bofedal(raiz, geo);
                Sistema<EfectoBofedal>(raiz, "Efecto_Bofedal");

                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = raiz;
                Debug.Log("[Mecánicas] Listo: " + (EN_SENDERO + EN_HITOS + EN_LAGUNA) + " residuos (" + cercaLaguna +
                          " junto a la laguna), 4 contenedores, " + champas + " champas de bofedal, índice de salud, HUD y KPIs (Tab).");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static T Sistema<T>(GameObject raiz, string nombre) where T : Component
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(raiz.transform, false);
            return go.AddComponent<T>();
        }

        // ------------------------------------------------------------------ datos y prefabs de residuos
        static TipoResiduo[] CrearTipos()
        {
            var m = new Dictionary<string, Material>
            {
                ["PET"] = Mat("Residuo_PET", new Color(0.72f, 0.86f, 0.94f), 0.85f),
                ["Tapa"] = Mat("Residuo_TapaAzul", new Color(0.10f, 0.30f, 0.80f), 0.4f),
                ["Bolsa"] = Mat("Residuo_BolsaBlanca", new Color(0.92f, 0.92f, 0.90f), 0.35f),
                ["Vidrio"] = Mat("Residuo_VidrioVerde", new Color(0.16f, 0.40f, 0.20f), 0.92f),
                ["Lata"] = Mat("Residuo_LataRoja", new Color(0.78f, 0.12f, 0.10f), 0.6f, 0.6f),
                ["Aluminio"] = Mat("Residuo_Aluminio", new Color(0.75f, 0.76f, 0.78f), 0.7f, 0.9f),
                ["Comida1"] = Mat("Residuo_ComidaParda", new Color(0.50f, 0.32f, 0.15f), 0.2f),
                ["Comida2"] = Mat("Residuo_ComidaNaranja", new Color(0.88f, 0.55f, 0.18f), 0.3f),
                ["Comida3"] = Mat("Residuo_ComidaVerde", new Color(0.45f, 0.55f, 0.20f), 0.25f),
                ["Cascara"] = Mat("Residuo_Cascara", new Color(0.90f, 0.74f, 0.20f), 0.3f),
                ["CascaraOsc"] = Mat("Residuo_CascaraOscura", new Color(0.45f, 0.33f, 0.12f), 0.2f),
            };

            var tipos = new TipoResiduo[TIPOS.Length];
            for (int i = 0; i < TIPOS.Length; i++)
            {
                var d = TIPOS[i];
                var so = Tipo(d);
                so.prefab = Prefab(d, so, m);
                EditorUtility.SetDirty(so);
                tipos[i] = so;
            }
            return tipos;
        }

        static TipoResiduo Tipo(Def d)
        {
            string ruta = DIR_DATOS + "/Residuo_" + d.archivo + ".asset";
            var so = AssetDatabase.LoadAssetAtPath<TipoResiduo>(ruta);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<TipoResiduo>();
                AssetDatabase.CreateAsset(so, ruta);
            }
            so.nombre = d.nombre;
            so.categoria = d.categoria;
            // nunca se pisa un dato ya escrito por el equipo
            if (string.IsNullOrWhiteSpace(so.datoEducativo)) so.datoEducativo = TipoResiduo.DatoPendiente;
            return so;
        }

        static GameObject Prefab(Def d, TipoResiduo tipo, Dictionary<string, Material> m)
        {
            var raiz = new GameObject("Residuo_" + d.archivo);
            var modelo = new GameObject("Modelo").transform;
            modelo.SetParent(raiz.transform, false);
            modelo.localScale = Vector3.one * 1.5f;   // algo más grande que en la realidad, para verlos en la puna
            var z90 = new Vector3(0, 0, 90);
            switch (d.archivo)
            {
                case "BotellaPET":
                    Pieza(modelo, PrimitiveType.Cylinder, "Cuerpo", new Vector3(0, 0.045f, 0), z90, new Vector3(0.09f, 0.12f, 0.09f), m["PET"]);
                    Pieza(modelo, PrimitiveType.Cylinder, "Cuello", new Vector3(0.145f, 0.045f, 0), z90, new Vector3(0.035f, 0.03f, 0.035f), m["PET"]);
                    Pieza(modelo, PrimitiveType.Cylinder, "Tapa", new Vector3(0.18f, 0.045f, 0), z90, new Vector3(0.04f, 0.012f, 0.04f), m["Tapa"]);
                    break;
                case "Bolsa":
                    Pieza(modelo, PrimitiveType.Sphere, "Bolsa", new Vector3(0, 0.035f, 0), new Vector3(0, 20, 0), new Vector3(0.32f, 0.07f, 0.24f), m["Bolsa"]);
                    Pieza(modelo, PrimitiveType.Sphere, "Pliegue", new Vector3(0.09f, 0.055f, 0.04f), new Vector3(10, -30, 0), new Vector3(0.17f, 0.08f, 0.14f), m["Bolsa"]);
                    Pieza(modelo, PrimitiveType.Sphere, "Asa", new Vector3(-0.15f, 0.03f, -0.05f), new Vector3(0, 40, 0), new Vector3(0.10f, 0.03f, 0.05f), m["Bolsa"]);
                    break;
                case "BotellaVidrio":
                    Pieza(modelo, PrimitiveType.Cylinder, "Cuerpo", new Vector3(0, 0.04f, 0), z90, new Vector3(0.08f, 0.11f, 0.08f), m["Vidrio"]);
                    Pieza(modelo, PrimitiveType.Cylinder, "Cuello", new Vector3(0.15f, 0.04f, 0), z90, new Vector3(0.03f, 0.05f, 0.03f), m["Vidrio"]);
                    break;
                case "Lata":
                    Pieza(modelo, PrimitiveType.Cylinder, "Cuerpo", new Vector3(0, 0.033f, 0), z90, new Vector3(0.066f, 0.06f, 0.066f), m["Lata"]);
                    Pieza(modelo, PrimitiveType.Cylinder, "Tapa", new Vector3(0.061f, 0.033f, 0), z90, new Vector3(0.06f, 0.002f, 0.06f), m["Aluminio"]);
                    break;
                case "RestosComida":
                    Pieza(modelo, PrimitiveType.Sphere, "Resto1", new Vector3(0, 0.03f, 0), new Vector3(0, 15, 0), new Vector3(0.11f, 0.06f, 0.08f), m["Comida1"]);
                    Pieza(modelo, PrimitiveType.Sphere, "Resto2", new Vector3(0.08f, 0.025f, 0.04f), Vector3.zero, new Vector3(0.07f, 0.05f, 0.07f), m["Comida2"]);
                    Pieza(modelo, PrimitiveType.Sphere, "Resto3", new Vector3(-0.07f, 0.02f, 0.05f), new Vector3(0, 50, 0), new Vector3(0.07f, 0.04f, 0.05f), m["Comida3"]);
                    break;
                default: // Cascaras
                    Pieza(modelo, PrimitiveType.Sphere, "Cascara1", new Vector3(0, 0.015f, 0), new Vector3(0, 0, 0), new Vector3(0.20f, 0.03f, 0.05f), m["Cascara"]);
                    Pieza(modelo, PrimitiveType.Sphere, "Cascara2", new Vector3(0.03f, 0.018f, 0.04f), new Vector3(0, 40, 0), new Vector3(0.18f, 0.03f, 0.05f), m["Cascara"]);
                    Pieza(modelo, PrimitiveType.Sphere, "Cascara3", new Vector3(-0.02f, 0.017f, -0.04f), new Vector3(0, -35, 0), new Vector3(0.17f, 0.03f, 0.05f), m["CascaraOsc"]);
                    break;
            }
            raiz.AddComponent<Residuo>().tipo = tipo;
            // SaveAsPrefabAsset sobre un prefab existente lo reemplaza y mantiene su GUID
            var pf = PrefabUtility.SaveAsPrefabAsset(raiz, DIR + "/Prefabs/Residuo_" + d.archivo + ".prefab");
            Object.DestroyImmediate(raiz);
            return pf;
        }

        // ------------------------------------------------------------------ geometría de la escena
        static Geo Leer(GameObject puna, Terrain t)
        {
            var g = new Geo { t = t, sendero = SENDERO_RESPALDO, lago = new Vector2(-90f, 60f), lagoR = 55f };
            var ichu = Object.FindFirstObjectByType<IchuPuna>();
            if (ichu != null)
            {
                if (ichu.sendero != null && ichu.sendero.Length > 1) g.sendero = ichu.sendero;
                g.lago = ichu.lagoCentro; g.lagoR = ichu.lagoRadio;
            }
            var laguna = puna.transform.Find("Laguna");
            if (laguna != null) { g.lago = new Vector2(laguna.position.x, laguna.position.z); g.aguaY = laguna.position.y; }
            else g.aguaY = Altura(t, g.lago);

            const int N = 72;
            g.orilla = new float[N];
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float r = g.lagoR * 0.5f;
                for (; r < g.lagoR * 2.5f; r += 0.5f)
                    if (Altura(t, g.lago + d * r) > g.aguaY + 0.05f) break;
                g.orilla[i] = r;
            }
            return g;
        }

        static float Orilla(Geo g, Vector2 dir)
        {
            float a = Mathf.Atan2(dir.y, dir.x);
            if (a < 0) a += Mathf.PI * 2f;
            int i = Mathf.RoundToInt(a / (Mathf.PI * 2f) * g.orilla.Length) % g.orilla.Length;
            return g.orilla[i];
        }

        static float Altura(Terrain t, Vector2 p) => t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y;

        static bool Dentro(Terrain t, Vector2 p, float margen)
        {
            var o = t.transform.position; var s = t.terrainData.size;
            return p.x > o.x + margen && p.x < o.x + s.x - margen && p.y > o.z + margen && p.y < o.z + s.z - margen;
        }

        static float Pendiente(Terrain t, Vector2 p)
        {
            var o = t.transform.position; var s = t.terrainData.size;
            return t.terrainData.GetSteepness((p.x - o.x) / s.x, (p.y - o.z) / s.z);
        }

        static Vector3 Normal(Terrain t, Vector2 p)
        {
            var o = t.transform.position; var s = t.terrainData.size;
            return t.terrainData.GetInterpolatedNormal((p.x - o.x) / s.x, (p.y - o.z) / s.z);
        }

        static float DistSendero(Geo g, Vector2 p)
        {
            float m = float.MaxValue;
            for (int i = 0; i < g.sendero.Length - 1; i++)
            {
                var a = g.sendero[i]; var ab = g.sendero[i + 1] - a;
                float f = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
                m = Mathf.Min(m, Vector2.Distance(p, a + ab * f));
            }
            return m;
        }

        static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

        // ------------------------------------------------------------------ contenedores
        static List<Vector2> Contenedores(GameObject raiz, Geo g, GameObject puna)
        {
            var grupo = new GameObject("Contenedores").transform;
            grupo.SetParent(raiz.transform, false);

            var inicio = puna.transform.Find("Inicio_Jugador");
            Vector2 origen = inicio != null ? XZ(inicio.position) : g.sendero[0];
            Vector2 f = (g.sendero[1] - g.sendero[0]).normalized;     // dirección del sendero
            Vector2 izq = new Vector2(-f.y, f.x);                      // el hito 1 queda a la derecha
            var frente = new Vector3(-izq.x, 0, -izq.y);               // la cara con la etiqueta mira al sendero
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var placa = Mat("Contenedor_Placa", new Color(0.08f, 0.08f, 0.09f), 0.3f);

            var posiciones = new List<Vector2>();
            var cats = new[] { CategoriaResiduo.Plastico, CategoriaResiduo.Vidrio, CategoriaResiduo.Metal, CategoriaResiduo.Organico };
            for (int i = 0; i < cats.Length; i++)
            {
                var cat = cats[i];
                Vector2 p = origen + f * (5f + i * 1.7f) + izq * 3.6f;
                posiciones.Add(p);
                // Colores de la NTP 900.058-2019 (ver Categorias.ColorContenedor). VERIFICAR en la norma.
                var c = Categorias.ColorContenedor(cat);
                var mCuerpo = Mat("Contenedor_" + cat, c, 0.35f);
                var mTapa = Mat("Contenedor_" + cat + "_Tapa", c * 0.75f + new Color(0, 0, 0, 0.25f), 0.35f);

                var go = new GameObject("Contenedor_" + cat);
                go.transform.SetParent(grupo, false);
                go.transform.SetPositionAndRotation(new Vector3(p.x, Altura(g.t, p) - 0.03f, p.y), Quaternion.LookRotation(frente));
                go.AddComponent<Contenedor>().categoria = cat;

                Pieza(go.transform, PrimitiveType.Cube, "Cuerpo", new Vector3(0, 0.5f, 0), Vector3.zero, new Vector3(0.8f, 1.0f, 0.65f), mCuerpo, true);
                Pieza(go.transform, PrimitiveType.Cube, "Tapa", new Vector3(0, 1.04f, 0), Vector3.zero, new Vector3(0.86f, 0.08f, 0.71f), mTapa);
                Pieza(go.transform, PrimitiveType.Cube, "Placa", new Vector3(0, 0.74f, 0.33f), Vector3.zero, new Vector3(0.68f, 0.24f, 0.02f), placa);

                var etiqueta = new GameObject("Etiqueta");
                etiqueta.transform.SetParent(go.transform, false);
                etiqueta.transform.localPosition = new Vector3(0, 0.74f, 0.345f);
                etiqueta.transform.localRotation = Quaternion.Euler(0, 180f, 0);   // TextMesh se lee desde −Z
                var tm = etiqueta.AddComponent<TextMesh>();
                tm.text = Categorias.Nombre(cat).ToUpperInvariant();
                tm.font = fuente; tm.fontSize = 64; tm.characterSize = 0.017f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.white;
                etiqueta.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
            }
            return posiciones;
        }

        // ------------------------------------------------------------------ residuos
        static int Residuos(GameObject raiz, Geo g, TipoResiduo[] tipos, List<Vector2> contenedores)
        {
            var grupo = new GameObject("Residuos").transform;
            grupo.SetParent(raiz.transform, false);
            var r = new System.Random(SEMILLA);
            var puestos = new List<Vector2>();

            bool Libre(Vector2 p)
            {
                if (!Dentro(g.t, p, 8f) || Altura(g.t, p) < g.aguaY + 0.15f || Pendiente(g.t, p) > 28f) return false;
                foreach (var q in puestos) if ((q - p).sqrMagnitude < 16f) return false;
                foreach (var q in contenedores) if ((q - p).sqrMagnitude < 64f) return false;
                return true;
            }
            float Rand(float a, float b) => a + (float)r.NextDouble() * (b - a);

            // junto al sendero
            for (int k = 0, intentos = 0; k < EN_SENDERO && intentos < 500; intentos++)
            {
                int s = r.Next(g.sendero.Length - 1);
                var a = g.sendero[s]; var b = g.sendero[s + 1];
                var d = (b - a).normalized;
                var p = Vector2.Lerp(a, b, Rand(0.1f, 0.9f)) + new Vector2(d.y, -d.x) * (r.Next(2) == 0 ? -1f : 1f) * Rand(1.5f, 3.5f);
                if (Libre(p)) { puestos.Add(p); k++; }
            }

            // junto a los hitos que no están en la laguna
            var hitos = new List<PuntoInfo>(Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None));
            hitos.RemoveAll(h => Vector2.Distance(XZ(h.transform.position), g.lago) < g.lagoR * 2f);
            hitos.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            for (int k = 0, intentos = 0; k < EN_HITOS && hitos.Count > 0 && intentos < 500; intentos++)
            {
                var h = hitos[(k * hitos.Count / EN_HITOS + intentos / 50) % hitos.Count];
                float an = Rand(0f, Mathf.PI * 2f);
                var p = XZ(h.transform.position) + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * Rand(2.5f, 5f);
                if (Libre(p)) { puestos.Add(p); k++; }
            }

            // en la orilla seca de la laguna (por fuera del borde invisible)
            int iniLaguna = puestos.Count;
            for (int k = 0, intentos = 0; k < EN_LAGUNA && intentos < 800; intentos++)
            {
                float an = Rand(0f, Mathf.PI * 2f);
                var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
                var p = g.lago + d * (Orilla(g, d) + Rand(1.5f, 4f));
                if (Libre(p)) { puestos.Add(p); k++; }
            }
            if (puestos.Count < EN_SENDERO + EN_HITOS + EN_LAGUNA)
                Debug.LogWarning("[Mecánicas] Solo se pudieron colocar " + puestos.Count + " residuos.");

            // tipos repartidos: los 6 se repiten en orden mezclado
            var orden = new int[puestos.Count];
            for (int i = 0; i < orden.Length; i++) orden[i] = i % tipos.Length;
            for (int i = orden.Length - 1; i > 0; i--) { int j = r.Next(i + 1); (orden[i], orden[j]) = (orden[j], orden[i]); }

            int cerca = 0;
            for (int i = 0; i < puestos.Count; i++)
            {
                var p = puestos[i];
                var tipo = tipos[orden[i]];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(tipo.prefab, grupo);
                go.name = "Residuo_" + (i + 1).ToString("00") + "_" + TIPOS[orden[i]].archivo;
                var rot = Quaternion.FromToRotation(Vector3.up, Normal(g.t, p)) * Quaternion.Euler(0, Rand(0f, 360f), 0);
                go.transform.SetPositionAndRotation(new Vector3(p.x, Altura(g.t, p) + 0.01f, p.y), rot);
                var res = go.GetComponent<Residuo>();
                res.cercaLaguna = i >= iniLaguna || Vector2.Distance(p, g.lago) < g.lagoR * 1.9f;
                if (res.cercaLaguna) cerca++;
                PrefabUtility.RecordPrefabInstancePropertyModifications(res);
            }
            return cerca;
        }

        // ------------------------------------------------------------------ bofedal (champas alrededor de la laguna)
        static int Bofedal(GameObject raiz, Geo g)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var esfera = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);

            var r = new System.Random(SEMILLA + 1);
            float Rand(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var piezas = new List<CombineInstance>();
            for (int intentos = 0; piezas.Count < CHAMPAS && intentos < CHAMPAS * 15; intentos++)
            {
                float an = Rand(0f, Mathf.PI * 2f);
                var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
                float o = Orilla(g, d) + 0.6f;
                var p = g.lago + d * Mathf.Lerp(o, Mathf.Max(o + 2f, g.lagoR * 1.9f), Mathf.Pow((float)r.NextDouble(), 1.6f));
                if (!Dentro(g.t, p, 4f) || DistSendero(g, p) < 2.5f || Altura(g.t, p) < g.aguaY + 0.05f || Pendiente(g.t, p) > 25f) continue;
                float s = Rand(0.7f, 1.7f);
                var esc = new Vector3(s, s * Rand(0.22f, 0.32f), s * Rand(0.75f, 1.15f));
                var rot = Quaternion.FromToRotation(Vector3.up, Normal(g.t, p)) * Quaternion.Euler(0, Rand(0f, 360f), 0);
                var pos = new Vector3(p.x, Altura(g.t, p) - esc.y * 0.2f, p.y);
                piezas.Add(new CombineInstance { mesh = esfera, transform = Matrix4x4.TRS(pos, rot, esc) });
            }

            var malla = new Mesh { name = "Bofedal_Champas", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            malla.CombineMeshes(piezas.ToArray(), true, true);
            malla.RecalculateBounds();
            malla = Reutilizar(malla, DIR + "/Mallas/Bofedal_Champas.asset");

            var go = new GameObject("Bofedal_Champas");
            go.transform.SetParent(raiz.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat("Bofedal_Champa", new Color(0.30f, 0.40f, 0.18f), 0.1f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return piezas.Count;
        }

        // ------------------------------------------------------------------ utilidades
        static GameObject Pieza(Transform padre, PrimitiveType tipo, string nombre, Vector3 pos, Vector3 rot, Vector3 esc, Material m, bool colision = false)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localEulerAngles = rot; go.transform.localScale = esc;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static Material Mat(string nombre, Color c, float liso, float metal = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", liso);
            m.SetFloat("_Metallic", metal);
            return Reutilizar(m, DIR + "/Materiales/" + nombre + ".mat");
        }

        // Si el asset ya existe se sobrescribe con el recién generado (mismo GUID); si no, se crea.
        static T Reutilizar<T>(T nuevo, string ruta) where T : Object
        {
            var existente = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (existente == null)
            {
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
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }
    }
}
