using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Paneles interpretativos (como los de un parque nacional) en las 3 zonas, en lugar de los carteles de texto 3D
    /// que se encimaban y se leían a través de la madera:
    ///  · estructura de madera con techito, tabla grande (4,4 × 2,6 m) y lienzo UI en espacio de mundo (tipografía Inter),
    ///    que sí queda tapado por la madera (solo se ve por delante);
    ///  · franja de color de la zona, título grande, explicación corta y fuente.
    /// Uno de bienvenida al inicio de cada zona (qué es el lugar y qué hay que hacer) y los de los datos del recorrido.
    /// Repetible: borra "=== PANELES (generado) ===" y vuelve a crearlos.
    /// </summary>
    public static class PanelesInterpretativos
    {
        const string RAIZ = "=== PANELES (generado) ===";
        const string FUENTE = "Assets/_Proyecto/UI/Resources/Fuentes/Inter-";
        const string DIR = "Assets/_Proyecto/Ambientacion/Diseno";

        class Panel
        {
            public string reemplaza;      // nombre del cartel viejo (se oculta y se usa su lugar); null = junto al inicio
            public string cabecera, titulo, texto, fuente;
            public Color color;
            public Vector3 desplazamiento = new Vector3(5.5f, 0f, 7f);   // si va junto al inicio (derecha, adelante)
            public float corrimiento;   // metros hacia un costado (para no tapar a un guía)
        }

        static readonly Color PUNA = new Color(0.86f, 0.62f, 0.16f), LADERAS = new Color(0.16f, 0.58f, 0.62f), GLACIAR = new Color(0.22f, 0.45f, 0.82f), ALERTA = new Color(0.78f, 0.14f, 0.1f);

        [MenuItem("Guardianes/Arte/★ Paneles interpretativos grandes (3 zonas)", priority = 34)]
        public static void Crear()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int total = 0;
            total += Zona("Assets/_Proyecto/Escenas/Zona1_Puna.unity", new List<Panel>
            {
                new Panel { cabecera = "ZONA 1 · PUNA · 4 400 m s. n. m.", color = PUNA,
                    titulo = "Aquí empieza el agua del valle",
                    texto = "El nevado Huaytapallana es el apu de los huancas: su hielo y sus lagunas alimentan los ríos que llegan a Huancayo. Habla con Don Mateo, descubre los 7 lugares y lleva cada residuo a su contenedor.",
                    fuente = "Misión · ODS 13 Acción por el clima · ODS 6 Agua limpia" },
            });
            total += Zona("Assets/_Proyecto/Escenas/Zona2_Laderas.unity", new List<Panel>
            {
                new Panel { cabecera = "ZONA 2 · LADERAS DEL GLACIAR", color = LADERAS,
                    titulo = "Un valle que excavó el hielo",
                    texto = "Este valle en forma de U lo talló el glaciar. Los lomos de piedra a los lados (morrenas) marcan hasta dónde llegaba. Sube con Rosa por el sendero: verás cuánto se ha retirado el hielo.",
                    fuente = "Guía: Rosa, guardaparque del ACR Huaytapallana" },
                new Panel { reemplaza = "Linea_1976", cabecera = "LÍNEA DEL HIELO", color = new Color(0.55f, 0.35f, 0.75f),
                    titulo = "Aquí llegaba el hielo en 1976",
                    texto = "Entre 1976 y 2006 el frente del glaciar se retiró unos 548 metros valle arriba. Todo lo que caminas desde aquí antes era hielo.",
                    fuente = "Fuente: INGEMMET, boletín CPG15-086" },
                new Panel { reemplaza = "Linea_2006", cabecera = "LÍNEA DEL HIELO", color = new Color(0.36f, 0.42f, 0.8f),
                    titulo = "Aquí llegaba el hielo en 2006",
                    texto = "Hoy el frente está todavía más arriba: el glaciar sigue retrocediendo cada año por el aumento de la temperatura.",
                    fuente = "Fuente: INGEMMET; INAIGEM (2023)" },
                new Panel { reemplaza = "Cartel_Hoy", cabecera = "FRENTE DEL GLACIAR · HOY", color = GLACIAR,
                    titulo = "El hielo que da agua",
                    texto = "Del frente baja el agua de deshielo que llena la laguna. Cuando el glaciar se achica, hay menos agua en la época seca para la gente, los animales y los bofedales.",
                    fuente = "Fuente: INAIGEM, Inventario de glaciares (2023)" },
            });
            total += Zona("Assets/_Proyecto/Escenas/Zona3_Glaciar.unity", new List<Panel>
            {
                new Panel { reemplaza = "Cartel_Cerrado", corrimiento = -4.5f, cabecera = "ZONA PROTEGIDA · ÁREA CERRADA DESDE 2025", color = ALERTA,
                    titulo = "Solo investigación",
                    texto = "El Área de Conservación Regional Huaytapallana se cerró al turismo por el riesgo de avalanchas y desprendimientos de hielo sobre la laguna Lasuntay. Sigue los banderines y no te acerques a las grietas.",
                    fuente = "Fuente: Gobierno Regional de Junín, Ordenanza Regional N.° 418-2025-GRJ/CR" },
            });
            EditorSceneManager.OpenScene("Assets/_Proyecto/Escenas/Zona3_Glaciar.unity", OpenSceneMode.Single);
            Debug.Log("[Paneles] " + total + " paneles interpretativos creados en las 3 zonas.");
            EditorUtility.DisplayDialog("Paneles interpretativos", total + " paneles grandes y legibles en las 3 zonas.", "OK");
        }

        static int Zona(string ruta, List<Panel> paneles)
        {
            var esc = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            foreach (var go in esc.GetRootGameObjects()) if (go.name == RAIZ) Object.DestroyImmediate(go);
            var raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, esc);
            var t = Terrain.activeTerrain;
            Transform inicio = Buscar(esc, "Inicio_Jugador");
            Vector3 pIni = inicio != null ? inicio.position : Vector3.zero;
            // carteles viejos (y el intento anterior) fuera
            foreach (var n in new[] { "Cartel_Cerrado_Legible" }) { var v = Buscar(esc, n); if (v != null) Object.DestroyImmediate(v.gameObject); }

            var madera = Mat("Panel_Madera", new Color(0.36f, 0.24f, 0.15f));
            var maderaOsc = Mat("Panel_Madera_Oscura", new Color(0.2f, 0.13f, 0.08f));
            var techo = Mat("Panel_Techo", new Color(0.42f, 0.18f, 0.12f));
            int n0 = 0;
            foreach (var p in paneles)
            {
                Vector3 pos; Vector3 mira;
                if (p.reemplaza != null)
                {
                    var viejo = Buscar(esc, p.reemplaza);
                    if (viejo == null) continue;
                    // el cartel puede ser hijo (Linea_1976/Cartel): se usa el cartel, si existe
                    var cartel = viejo.Find("Cartel") ?? viejo;
                    pos = cartel.position;
                    foreach (var tm in viejo.GetComponentsInChildren<TextMesh>(true)) tm.gameObject.SetActive(false);
                    foreach (Transform hijo in cartel) if (hijo.name.StartsWith("Tabla") || hijo.name.StartsWith("Poste")) hijo.gameObject.SetActive(false);
                    if (cartel == viejo && viejo.name.StartsWith("Cartel")) viejo.gameObject.SetActive(false);
                }
                else
                {
                    var fw = inicio != null ? inicio.forward : Vector3.forward; fw.y = 0; fw.Normalize();
                    var right = Vector3.Cross(Vector3.up, fw);
                    pos = pIni + right * p.desplazamiento.x + fw * p.desplazamiento.z;
                }
                if (t != null) pos.y = t.SampleHeight(pos) + t.transform.position.y;
                mira = pIni - pos; mira.y = 0; if (mira.sqrMagnitude < 1f) mira = Vector3.back;
                if (p.corrimiento != 0f) { pos += Vector3.Cross(Vector3.up, mira.normalized) * p.corrimiento; if (t != null) pos.y = t.SampleHeight(pos) + t.transform.position.y; }
                Construir(raiz.transform, p, pos, mira.normalized, madera, maderaOsc, techo);
                n0++;
            }
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            return n0;
        }

        // ------------------------------------------------------------------ panel
        static void Construir(Transform padre, Panel p, Vector3 pos, Vector3 haciaJugador, Material madera, Material oscura, Material techo)
        {
            const float W = 4.4f, H = 2.6f, BASE = 1.0f;
            var go = new GameObject("Panel_" + p.titulo.Replace(" ", "_"));
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-haciaJugador));   // +Z hacia atrás; el frente mira al jugador
            // estructura
            Pieza(go.transform, PrimitiveType.Cube, "Poste_I", new Vector3(-W / 2 - 0.1f, (BASE + H + 0.3f) / 2, 0.05f), new Vector3(0.22f, BASE + H + 0.3f, 0.22f), oscura, true);
            Pieza(go.transform, PrimitiveType.Cube, "Poste_D", new Vector3(W / 2 + 0.1f, (BASE + H + 0.3f) / 2, 0.05f), new Vector3(0.22f, BASE + H + 0.3f, 0.22f), oscura, true);
            Pieza(go.transform, PrimitiveType.Cube, "Tabla", new Vector3(0, BASE + H / 2, 0.08f), new Vector3(W + 0.1f, H + 0.1f, 0.12f), madera, true);
            Pieza(go.transform, PrimitiveType.Cube, "Marco_Sup", new Vector3(0, BASE + H + 0.06f, 0f), new Vector3(W + 0.3f, 0.12f, 0.2f), oscura, false);
            Pieza(go.transform, PrimitiveType.Cube, "Marco_Inf", new Vector3(0, BASE - 0.06f, 0f), new Vector3(W + 0.3f, 0.12f, 0.2f), oscura, false);
            var t1 = Pieza(go.transform, PrimitiveType.Cube, "Techo_A", new Vector3(0, BASE + H + 0.38f, -0.22f), new Vector3(W + 0.8f, 0.08f, 0.75f), techo, false);
            t1.transform.localRotation = Quaternion.Euler(-24f, 0, 0);
            var t2 = Pieza(go.transform, PrimitiveType.Cube, "Techo_B", new Vector3(0, BASE + H + 0.38f, 0.3f), new Vector3(W + 0.8f, 0.08f, 0.75f), techo, false);
            t2.transform.localRotation = Quaternion.Euler(24f, 0, 0);

            // lienzo (solo por delante: z negativo local)
            var cvGo = new GameObject("Lienzo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cvGo.transform.SetParent(go.transform, false);
            var rt = (RectTransform)cvGo.transform;
            rt.sizeDelta = new Vector2(W * 100f, H * 100f);
            rt.localScale = Vector3.one * 0.01f;
            rt.localPosition = new Vector3(0, BASE + H / 2, -0.005f);
            rt.localRotation = Quaternion.identity;   // el UI se ve desde -Z: mismo lado que el jugador
            var cv = cvGo.GetComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace;
            cvGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;

            var fReg = AssetDatabase.LoadAssetAtPath<Font>(FUENTE + "Regular.otf");
            var fBold = AssetDatabase.LoadAssetAtPath<Font>(FUENTE + "Bold.otf");
            if (fReg == null) fReg = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fBold == null) fBold = fReg;

            Caja(rt, "Fondo", Vector2.zero, Vector2.one, new Color(0.95f, 0.92f, 0.84f));               // papel claro
            Caja(rt, "Franja", new Vector2(0, 0.80f), Vector2.one, p.color);
            Caja(rt, "Linea", new Vector2(0.04f, 0.19f), new Vector2(0.96f, 0.2f), new Color(0, 0, 0, 0.25f));
            Txt(rt, "Cabecera", p.cabecera, fBold, 20, Color.white, new Vector2(0.04f, 0.80f), new Vector2(0.96f, 1f), TextAnchor.MiddleLeft);
            Txt(rt, "Titulo", p.titulo, fBold, 34, new Color(0.12f, 0.1f, 0.08f), new Vector2(0.04f, 0.61f), new Vector2(0.96f, 0.79f), TextAnchor.MiddleLeft);
            Txt(rt, "Texto", p.texto, fReg, 19, new Color(0.18f, 0.16f, 0.14f), new Vector2(0.04f, 0.22f), new Vector2(0.96f, 0.6f), TextAnchor.UpperLeft);
            Txt(rt, "Fuente", p.fuente, fReg, 13, new Color(0.3f, 0.28f, 0.25f), new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.18f), TextAnchor.MiddleLeft).fontStyle = FontStyle.Italic;
        }

        static void Caja(RectTransform padre, string n, Vector2 min, Vector2 max, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
            var im = go.GetComponent<Image>(); im.color = c; im.raycastTarget = false;
        }

        static Text Txt(RectTransform padre, string n, string s, Font f, int tam, Color c, Vector2 min, Vector2 max, TextAnchor al)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Text));
            var r = (RectTransform)go.transform; r.SetParent(padre, false);
            r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
            var t = go.GetComponent<Text>(); t.text = s; t.font = f; t.fontSize = tam; t.color = c; t.alignment = al;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(8, tam / 2); t.resizeTextMaxSize = tam;
            t.raycastTarget = false; t.lineSpacing = 1.05f;
            return t;
        }

        static GameObject Pieza(Transform padre, PrimitiveType tipo, string n, Vector3 pos, Vector3 esc, Material m, bool colision)
        {
            var go = GameObject.CreatePrimitive(tipo); go.name = n;
            if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false); go.transform.localPosition = pos; go.transform.localScale = esc;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static Material Mat(string n, Color c)
        {
            string ruta = DIR + "/" + n + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n }; AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.15f); EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Buscar(Scene esc, string nombre)
        {
            foreach (var go in esc.GetRootGameObjects())
                foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                    if (tr.name == nombre) return tr;
            return null;
        }
    }
}
