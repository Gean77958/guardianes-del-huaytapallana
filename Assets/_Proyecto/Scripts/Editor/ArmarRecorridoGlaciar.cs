using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Jugador;
using Guardianes.Recorrido;
using G = Guardianes.EditorTools.AmbientarGlaciar;
using R = Guardianes.EditorTools.ArmarRecorridoPuna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Recorrido jugable de la Zona 3 – Glaciar: Guardián, 7 hitos con datos verificados, HUD, borde de la laguna,
    /// guía (Ana) y el mirador final. Requiere "★ Armar Glaciar". También trae los menús "★ Armar Zona 1/2/3 completa".
    /// </summary>
    public static class ArmarRecorridoGlaciar
    {
        const string RAIZ = "=== RECORRIDO GLACIAR (generado) ===";

        struct Dato { public string titulo, cifra, texto, fuente; public Color color; public Vector2 pos; }

        static Dato[] Datos()
        {
            float X(float z) => G.XSendero(z);
            return new[]
            {
                new Dato { titulo = "Área cerrada", cifra = "2025", pos = new Vector2(X(-400) + 6, -400),
                    texto = "En 2025 el Gobierno Regional cerró el acceso al nevado por el riesgo de aludes sobre la laguna Lasuntay y para proteger el agua de Huancayo.",
                    fuente = "Ordenanza Regional 418-2025-GRJ/CR; Gestión (17/06/2025)", color = new Color(0.9f, 0.3f, 0.25f) },
                new Dato { titulo = "Área de Conservación Regional", cifra = "22 406 ha", pos = new Vector2(X(-300) - 6, -300),
                    texto = "Desde 2011 el Huaytapallana es Área de Conservación Regional: 22 406 hectáreas para cuidar sus ecosistemas y su agua.",
                    fuente = "D.S. N.° 018-2011-MINAM", color = new Color(0.4f, 0.8f, 0.45f) },
                new Dato { titulo = "Basura en el apu", cifra = "80 t", pos = new Vector2(X(-160) + 6, -160),
                    texto = "Tras las fiestas de 2024 se retiraron más de 80 toneladas de residuos del Huaytapallana, sobre todo botellas de vidrio y plástico.",
                    fuente = "Diario Correo (01/10/2024)", color = new Color(0.95f, 0.75f, 0.2f) },
                new Dato { titulo = "Lagunas de origen glaciar", cifra = "8 466", pos = new Vector2(-140f, -60f),
                    texto = "El Perú tiene 8 466 lagunas de origen glaciar. Al derretirse los glaciares aparecen o crecen lagunas como la Lasuntay.",
                    fuente = "INAIGEM, Inventario 2023 (Caretas, 17/04/2024)", color = new Color(0.35f, 0.75f, 0.9f) },
                new Dato { titulo = "Masa glaciar perdida", cifra = "−70 %", pos = new Vector2(X(40) + 6, 40),
                    texto = "Según la Gerencia Regional de Recursos Naturales y el INAIGEM, el nevado perdió cerca del 70 % de su masa glaciar en los últimos años.",
                    fuente = "Panamericana (18/06/2025)", color = new Color(0.75f, 0.85f, 1f) },
                new Dato { titulo = "Lo que quedaba del hielo", cifra = "17,1 km²", pos = new Vector2(X(240) - 6, 240),
                    texto = "La cordillera Huaytapallana tenía 40,2 km² de glaciar en 1976 y 17,1 km² en 2006: perdió el 57 % en 30 años.",
                    fuente = "INGEMMET, boletín CPG15-086", color = new Color(0.6f, 0.75f, 0.95f) },
                new Dato { titulo = "La cumbre del apu", cifra = "5 557 m", pos = new Vector2(X(355) + 7, 355),
                    texto = "El nevado Huaytapallana (Lasuntay) es el pico más alto de la cordillera: mide unos 5 557 metros sobre el nivel del mar.",
                    fuente = "Wikipedia, \"Huaytapallana\"", color = new Color(1f, 1f, 1f) },
            };
        }

        [MenuItem("Guardianes/Recorrido/★ Armar recorrido Glaciar – Zona 3 (escena actual)", priority = 12)]
        public static void Armar()
        {
            var gl = GameObject.Find(G.RAIZ); var t = Object.FindFirstObjectByType<Terrain>();
            if (gl == null || t == null) { EditorUtility.DisplayDialog("Recorrido Glaciar", "Primero arma el Glaciar: Guardianes → Ambientación → ★ Armar Glaciar.", "OK"); return; }
            var viejo = GameObject.Find(RAIZ); if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);

            var inicio = gl.transform.Find("Inicio_Jugador");
            var g = R.CrearGuardian(raiz.transform, inicio.position, inicio.rotation);
            var gj = g.GetComponent<GuardianJugador>(); gj.gastoCorrer = 0.3f; gj.recuperacion = 0.1f;
            var mPoste = R.Mat("Hito_Poste", new Color(0.45f, 0.32f, 0.20f), false);
            var mVisto = R.Mat("Hito_Visto", new Color(0.55f, 0.55f, 0.55f), false);

            // borde de la laguna
            var lag = gl.transform.Find("Laguna_Lasuntay"); float aguaY = lag.position.y;
            var gB = new GameObject("Borde_Laguna").transform; gB.SetParent(raiz.transform);
            const int N = 56;
            for (int i = 0; i < N; i++)
            {
                float an = i / (float)N * Mathf.PI * 2f; var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); float r = 5f;
                for (; r < 170f; r += 0.5f) { var q = G.LAGO + d * r; if (t.SampleHeight(new Vector3(q.x, 0, q.y)) + t.transform.position.y > aguaY + 0.05f) break; }
                var p = G.LAGO + d * (r - 0.5f);
                var b = new GameObject("Borde_" + i); b.transform.SetParent(gB);
                b.transform.position = new Vector3(p.x, aguaY + 1f, p.y); b.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y));
                b.AddComponent<BoxCollider>().size = new Vector3(2f * Mathf.PI * r / N * 1.3f, 4f, 1f);
            }

            var gP = new GameObject("Hitos_Informacion").transform; gP.SetParent(raiz.transform);
            var datos = Datos();
            for (int i = 0; i < datos.Length; i++)
            {
                var dt = datos[i];
                var pi = R.CrearHito(gP, t, dt.pos, i, "Glaciar_Hito_", dt.titulo, dt.cifra, dt.texto, dt.fuente, dt.color, mPoste, mVisto);
            }

            var hud = new GameObject("HUD_Recorrido"); hud.transform.SetParent(raiz.transform);
            var h = hud.AddComponent<RecorridoHUD>();
            h.zona = "ZONA 3 · GLACIAR"; h.altitud = "Área cerrada desde 2025 · sigue los banderines";
            h.mensajeFinal = "¡Descubriste todo el glaciar! Sube al mirador de piedra para terminar.";

            ArmarGuias.Poner(ArmarGuias.ANA);

            var escena = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena); AssetDatabase.SaveAssets();
            Selection.activeGameObject = g;
            Debug.Log("[Recorrido Glaciar] Listo: Guardián, 7 hitos, HUD, guía y mirador final.");
        }

        [MenuItem("Guardianes/★ Armar Zona 3 completa (abre Zona3_Glaciar)", priority = 0)]
        public static void ArmarZona3()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/_Proyecto/Escenas/Zona3_Glaciar.unity", OpenSceneMode.Single);
            G.Armar(); Armar();
            ArmarResiduosZona.Armar(G.SENDERO, G.LAGO, G.LAGO_R, 43);
        }

        [MenuItem("Guardianes/★ Armar Zona 1 completa (abre Zona1_Puna)", priority = 0)]
        public static void ArmarZona1()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/_Proyecto/Escenas/Zona1_Puna.unity", OpenSceneMode.Single);
            AmbientarPuna.Armar();
            ArmarRecorridoPuna.Armar();
            ArmarFaunaPuna.Armar();
            ArmarGuias.Poner(ArmarGuias.MATEO);
            ArmarRecorridoLaderas.AgregarSalida();
            var esc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
        }
    }
}
