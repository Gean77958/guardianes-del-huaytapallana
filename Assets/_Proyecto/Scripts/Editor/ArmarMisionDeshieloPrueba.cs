using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Ambiente;
using Guardianes.Mecanicas;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Arma la misión «El secreto del deshielo» SOLO en Carlos_Laderas_ArtTest (nunca en Zona2_Laderas).
    /// Todo queda bajo «=== MISIÓN DESHIELO (prueba) ===»; cada ejecución lo borra y lo vuelve a crear.
    /// Los puntos están dentro del corredor jugable de LimiteRecorrido (±40 m del recorrido de hitos), medido en Play.
    /// </summary>
    public static class ArmarMisionDeshieloPrueba
    {
        const string RAIZ = "=== MISIÓN DESHIELO (prueba) ===";
        const string DIR = AmbientarLaderasPrueba.DIR + "/Mision";

        [MenuItem("Guardianes/Pruebas/Laderas: armar misión «El secreto del deshielo»", priority = 62)]
        static void Menu() => Debug.Log("[Misión deshielo] " + Armar());

        public static string Armar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.path != AmbientarLaderasPrueba.ESCENA) throw new System.Exception("La escena activa no es Carlos_Laderas_ArtTest (" + escena.path + ").");
            var viejo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == RAIZ);
            if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ).transform;
            var t = Terrain.activeTerrain;

            if (!AssetDatabase.IsValidFolder(DIR)) AssetDatabase.CreateFolder(AmbientarLaderasPrueba.DIR, "Mision");
            var mGota = Mat("Mision_Gota", new Color(0.2f, 0.55f, 0.95f), 0.7f);
            var mPista = Mat("Mision_Destello", new Color(1f, 0.78f, 0.3f), 3f);
            var mBase = Mat("Mision_Base", Color.white, 0f);
            var mMadera = Mat("Mision_Estaca", new Color(0.45f, 0.33f, 0.22f), 0f);
            var mLuz = Mat("Mision_LuzAlerta", new Color(1f, 0.15f, 0.1f), 4f);
            var mMetal = Mat("Mision_Metal", new Color(0.62f, 0.65f, 0.68f), 0f);
            var mPanel = Mat("Mision_PanelSolar", new Color(0.08f, 0.12f, 0.28f), 0f);

            // ---------------------------------------------------------------- muestras (aguas arriba)
            var agua = GameObject.Find("Agua_Arroyo_A");
            var vAgua = agua != null ? agua.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => agua.transform.TransformPoint(v)).ToArray() : new Vector3[0];
            Vector3 Orilla(Vector2 q)
            {
                var c = vAgua.OrderBy(v => (new Vector2(v.x, v.z) - q).sqrMagnitude).FirstOrDefault();
                return vAgua.Length > 0 ? c : Suelo(t, q);
            }
            var gM = new GameObject("Muestras_Arroyo").transform; gM.SetParent(raiz, false);
            var m1 = Muestra(gM, 1, Orilla(new Vector2(-80, -54)), mGota, mMadera, mBase,
                "Muestra 1 · Tramo bajo del arroyo", "8 °C", 8f, new Color(0.62f, 0.68f, 0.66f), "gris lechosa y turbia",
                "arena fina y limo, granos redondeados", 0.15f, false,
                "El agua está turbia y gris, aunque hoy no ha llovido. ¿Qué la enturbia?",
                new[] { "Polvo de roca muy fino que el glaciar muele al moverse: la «harina glaciar».", "Basura que la gente arrojó al arroyo.", "Algas que crecen en el agua fría." }, 0,
                "Bien visto. El glaciar funciona como una lija gigante: al moverse muele la roca hasta dejarla en polvo. Ese polvo, la «harina glaciar», queda flotando en el agua y le da su color gris o turquesa.",
                "Agua a 8 °C, turbia por la harina glaciar (roca molida por el hielo). Sedimento fino y de granos redondeados.");
            var m2 = Muestra(gM, 2, Orilla(new Vector2(-67, 16)), mGota, mMadera, mBase,
                "Muestra 2 · Tramo medio", "5 °C", 5f, new Color(0.52f, 0.72f, 0.72f), "gris turquesa",
                "grava y cantos rodados", 0.5f, false,
                "Río abajo el agua estaba a 8 °C; aquí está a 5 °C. ¿Qué te dice eso?",
                new[] { "Que el sol calienta más aquí arriba.", "Que el agua nace de algo más frío, río arriba.", "Que aquí brota agua caliente bajo la tierra." }, 1,
                "Exacto. Mientras baja, el agua se entibia con el sol y el aire. Si río arriba está más fría, su origen es algo muy frío: hay que seguir subiendo.",
                "Agua a 5 °C: más fría que río abajo. Sedimento de grava y cantos rodados.");
            var m3 = Muestra(gM, 3, Orilla(new Vector2(-52, 61)), mGota, mMadera, mBase,
                "Muestra 3 · Bajo la laguna", "2 °C", 2f, new Color(0.45f, 0.78f, 0.8f), "turquesa lechosa, helada",
                "piedras angulosas mezcladas con arena", 0.85f, true,
                "Aquí las piedras tienen aristas filosas; río abajo eran redondas. ¿Por qué?",
                new[] { "Alguien las rompió con un martillo.", "Son de un tipo de roca distinto.", "Recién se soltaron de la morrena: el agua aún no las ha pulido al arrastrarlas." }, 2,
                "¡Eso es! El arroyo arrastra las piedras y, golpe a golpe, les gasta las aristas. Estas acaban de soltarse de la morrena que represa la laguna: el agua nace justo ahí arriba, del deshielo.",
                "Agua a 2 °C, turquesa por la harina glaciar. Piedras angulosas: recién salen de la morrena que represa la laguna.");

            // ---------------------------------------------------------------- pistas de las morrenas
            var gP = new GameObject("Pistas_Morrenas").transform; gP.SetParent(raiz, false);
            var bloque = GameObject.Find("Bloques_Erraticos")?.GetComponentsInChildren<Transform>()
                .Where(x => x.name == "Bloque_Erratico").OrderBy(x => (new Vector2(x.position.x, x.position.z) - new Vector2(40, -397)).sqrMagnitude).FirstOrDefault();
            Vector3 pBloque = bloque != null ? bloque.position : Suelo(t, new Vector2(40, -397));
            if (bloque != null)
            {   // el punto, en la cara del bloque que mira al sendero
                var r = bloque.GetComponentInChildren<Renderer>(); float ext = r != null ? Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) : 1.5f;
                var hacia = new Vector3(56f, 0f, -397f) - new Vector3(pBloque.x, 0f, pBloque.z);
                pBloque = Suelo(t, new Vector2(pBloque.x, pBloque.z) + new Vector2(hacia.x, hacia.z).normalized * (ext + 1.2f));
            }
            var p1 = Pista(gP, 1, pBloque, bloque, EfectoPista.Estrias, mPista, "Roca rayada por el hielo", "Estrías",
                "Este bloque tiene rayas paralelas: son estrías glaciares. El hielo arrastró la roca valle abajo y la rayó con las piedras que llevaba atrapadas. El glaciar llegó hasta aquí.",
                "un bloque enorme cerca del inicio del sendero");
            var p2 = Pista(gP, 2, Suelo(t, new Vector2(150, 172)), null, EfectoPista.Brillo, mPista, "Morrena lateral", "Morrena",
                "Una loma larga de piedras de todos los tamaños, mezcladas sin orden. El río ordena las piedras por tamaño; el hielo no. Es el borde que el glaciar empujó a su costado: marca lo ancho que fue.",
                "la loma de piedras del borde este del valle");
            var p3 = Pista(gP, 3, Suelo(t, new Vector2(-10, 150)), null, EfectoPista.Piedras, mPista, "Dique de morrena", "Sin cemento",
                "La laguna está represada por la morrena: piedras y arena sueltas, sin nada que las una. Una ola por un bloque de hielo que cae o una crecida pueden romper un dique así y causar un aluvión.",
                "la orilla de la laguna, sobre el arroyo");

            // ---------------------------------------------------------------- colonia de vizcachas junto al arroyo
            var modelo = Object.FindObjectsByType<Vizcacha>(FindObjectsSortMode.None).Where(v => !v.name.StartsWith("Vizcacha_Colonia")).OrderBy(v => v.name).FirstOrDefault();
            var roca = GameObject.Find("Orillas_Rocas")?.transform;
            var gV = new GameObject("Colonia_Vizcachas").transform; gV.SetParent(raiz, false);
            if (modelo != null)
            {
                var sitios = new[] { new Vector2(-56, -52), new Vector2(-45, -60), new Vector2(-62, -4) };
                for (int i = 0; i < sitios.Length; i++)
                {
                    var suelo = Suelo(t, sitios[i]);
                    float alto = 0f;
                    if (roca != null && roca.childCount > 0)
                    {
                        var rr = Object.Instantiate(roca.GetChild((i * 7) % roca.childCount).gameObject, gV);
                        rr.name = "Roca_Colonia_" + (i + 1);
                        rr.transform.position = suelo; rr.transform.localScale = rr.transform.localScale * 1.4f;
                        var b = rr.GetComponentInChildren<Renderer>().bounds; alto = b.max.y - suelo.y;
                        rr.transform.position -= Vector3.up * Mathf.Max(0f, alto * 0.35f); alto *= 0.65f;
                    }
                    var v = Object.Instantiate(modelo.gameObject, gV);
                    v.name = "Vizcacha_Colonia_" + (i + 1);
                    v.transform.SetPositionAndRotation(suelo + Vector3.up * alto, Quaternion.Euler(0f, 160f + i * 40f, 0f));
                }
            }

            // ---------------------------------------------------------------- encuentro con la guía y sensor del dique
            var enc = new GameObject("Encuentro_Guia").transform; enc.SetParent(raiz, false);
            enc.position = Suelo(t, new Vector2(-30, 95));
            var mira = Suelo(t, new Vector2(-48, 70)) - enc.position; mira.y = 0f;
            enc.rotation = Quaternion.LookRotation(mira);

            // estación de alerta sobre el arroyo, detrás de la guía: el Guardián llega desde el sur y la ve subir
            var est = new GameObject("Estacion_Alerta").transform; est.SetParent(raiz, false);
            est.position = Suelo(t, new Vector2(-26, 105));
            Prim(PrimitiveType.Cylinder, est, new Vector3(0, 1.5f, 0), new Vector3(0.12f, 1.5f, 0.12f), mMetal);
            var panel = Prim(PrimitiveType.Cube, est, new Vector3(0, 2.6f, 0.25f), new Vector3(0.9f, 0.05f, 0.6f), mPanel); panel.localRotation = Quaternion.Euler(-35f, 0, 0);
            Prim(PrimitiveType.Cube, est, new Vector3(0, 1.1f, -0.15f), new Vector3(0.4f, 0.5f, 0.25f), mMetal);
            var luz = Prim(PrimitiveType.Sphere, est, new Vector3(0, 3.1f, 0), Vector3.one * 0.22f, mLuz);
            var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(luz, false);
            l.type = LightType.Point; l.color = new Color(1f, 0.2f, 0.15f); l.range = 7f; l.intensity = 3f; l.shadows = LightShadows.None;
            est.gameObject.SetActive(false);

            // ---------------------------------------------------------------- controlador
            var ctl = new GameObject("MisionDeshielo").AddComponent<MisionDeshielo>();
            ctl.transform.SetParent(raiz, false);
            p1.corto = "estrías glaciares"; p2.corto = "morrena lateral"; p3.corto = "dique de piedras sueltas";
            ctl.muestras = new[] { m1, m2, m3 };
            ctl.pistas = new[] { p1, p2, p3 };
            ctl.puntoEncuentro = enc; ctl.estacionMonitoreo = est.gameObject; ctl.luzEstacion = luz;
            foreach (var p in ctl.muestras.Concat(ctl.pistas)) { p.matFrasco = mMetal; p.matLiquido = mBase; p.matRastro = mBase; }

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            return "3 muestras, 3 pistas, " + gV.GetComponentsInChildren<Vizcacha>().Length + " vizcachas de colonia, encuentro y sensor. Escena guardada.";
        }

        static PuntoInvestigacion Muestra(Transform padre, int n, Vector3 pos, Material gota, Material madera, Material blanco, string titulo, string cifra,
            float temp, Color colorAgua, string descAgua, string sed, float grano, bool anguloso, string pregunta, string[] ops, int correcta, string explicacion, string hallazgo)
        {
            var go = new GameObject("Muestra_" + n);
            go.transform.SetParent(padre, false); go.transform.position = pos;
            var p = go.AddComponent<PuntoInvestigacion>();
            p.tipo = TipoInvestigacion.Muestra; p.orden = n; p.titulo = titulo; p.cifra = cifra; p.hallazgo = hallazgo; p.fuente = "Lectura de campo (prototipo)";
            p.temperatura = temp; p.colorAgua = colorAgua; p.descripcionAgua = descAgua; p.sedimento = sed; p.granoSedimento = grano; p.anguloso = anguloso;
            p.pregunta = pregunta; p.opciones = ops; p.correcta = correcta; p.explicacion = explicacion; p.radio = 4f;
            // estaca de investigación con una gota que flota sobre el agua
            var est = Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0.9f, 0.6f, 0f), new Vector3(0.08f, 0.6f, 0.08f), madera);
            est.name = "Estaca";
            var marca = new GameObject("Marcador").transform; marca.SetParent(go.transform, false); marca.localPosition = new Vector3(0f, 2.1f, 0f);
            Prim(PrimitiveType.Sphere, marca, Vector3.zero, new Vector3(0.38f, 0.5f, 0.38f), gota);
            Prim(PrimitiveType.Cylinder, marca, new Vector3(0, -0.45f, 0), new Vector3(0.9f, 0.01f, 0.9f), gota);
            p.marcador = marca;
            return p;
        }

        static PuntoInvestigacion Pista(Transform padre, int n, Vector3 pos, Transform objetivo, EfectoPista ef, Material mat, string titulo, string cifra, string hallazgo, string zona)
        {
            var go = new GameObject("Pista_" + n + "_" + titulo.Replace(' ', '_'));
            go.transform.SetParent(padre, false); go.transform.position = pos;
            var p = go.AddComponent<PuntoInvestigacion>();
            p.tipo = TipoInvestigacion.Pista; p.orden = n; p.titulo = titulo; p.cifra = cifra; p.hallazgo = hallazgo; p.zona = zona;
            p.fuente = "Pista de campo"; p.efecto = ef; p.objetivo = objetivo; p.radio = 3.5f; p.radioVisible = 32f;
            var marca = new GameObject("Destello").transform; marca.SetParent(go.transform, false); marca.localPosition = new Vector3(0f, 1.3f, 0f);
            var c = Prim(PrimitiveType.Cube, marca, Vector3.zero, Vector3.one * 0.32f, mat); c.localRotation = Quaternion.Euler(45f, 0f, 45f);
            p.marcador = marca;
            return p;
        }

        static Vector3 Suelo(Terrain t, Vector2 q)
        {
            var p = new Vector3(q.x, 0f, q.y);
            p.y = t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
            return p;
        }

        static Transform Prim(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Material m)
        {
            var go = GameObject.CreatePrimitive(tipo);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false); go.transform.localPosition = pos; go.transform.localScale = escala;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static Material Mat(string nombre, Color c, float emision)
        {
            string ruta = DIR + "/" + nombre + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.35f);
            if (emision > 0f)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emision);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
