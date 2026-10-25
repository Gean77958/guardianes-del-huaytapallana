using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Jugador;
using Guardianes.Recorrido;
using L = Guardianes.EditorTools.AmbientarLaderas;
using R = Guardianes.EditorTools.ArmarRecorridoPuna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Convierte las Laderas (Zona 2) en un nivel jugable: Guardián, 7 hitos con datos verificados,
    /// HUD, borde de la laguna y salida hacia la Zona 3 – Glaciar.
    /// Requiere haber ejecutado antes "★ Armar Laderas". Se puede volver a ejecutar.
    /// </summary>
    public static class ArmarRecorridoLaderas
    {
        const string RAIZ = "=== RECORRIDO LADERAS (generado) ===";
        const string ESCENA = "Assets/_Proyecto/Escenas/Zona2_Laderas.unity";

        struct Dato { public string titulo, cifra, texto, fuente; public Color color; }

        // En el orden en que aparecen subiendo por el sendero.
        static readonly Dato[] DATOS =
        {
            new Dato { titulo = "Aquí llegaba el hielo en 1976", cifra = "548 m",
                texto = "Entre 1976 y 2006 el frente del glaciar sobre la laguna Lasuntay retrocedió 548 m. Las líneas de piedras pintadas de esta ladera están a esa escala.",
                fuente = "INGEMMET, boletín CPG15-086", color = new Color(0.30f, 0.50f, 0.90f) },
            new Dato { titulo = "Falla del Huaytapallana", cifra = "1969",
                texto = "Este escalón en el suelo marca una falla geológica activa. El 1 de octubre de 1969 un sismo asociado a ella causó daños en la zona.",
                fuente = "INGEMMET, boletín CPG15-086", color = new Color(0.90f, 0.55f, 0.25f) },
            new Dato { titulo = "Aluvión de 1990", cifra = "+3 000",
                texto = "El 28 de diciembre de 1990 un aluvión bajó por la subcuenca del río Shullcas y dejó más de 3 000 damnificados en Huancayo y sus anexos.",
                fuente = "INGEMMET, boletín CPG15-086", color = new Color(0.85f, 0.30f, 0.25f) },
            new Dato { titulo = "Morrena", cifra = "MORRENA",
                texto = "Esta loma de piedras y arena la empujó el glaciar cuando era más grande. Las morrenas marcan hasta dónde llegó el hielo.",
                fuente = "Dato geológico general (glaciología)", color = new Color(0.75f, 0.70f, 0.60f) },
            new Dato { titulo = "Dique de morrena", cifra = "DIQUE",
                texto = "Lagunas como Lasuntay y Chuspicocha están represadas por diques de morrena, no de roca firme. Por eso se vigilan como lagunas de riesgo.",
                fuente = "INGEMMET (CPG15-086); SINIA – MINAM, monitoreo de lagunas", color = new Color(0.35f, 0.75f, 0.80f) },
            new Dato { titulo = "La nieve se va más arriba", cifra = "+158 m",
                texto = "La línea de equilibrio del glaciar (arriba se acumula nieve, abajo se derrite) subió unos 158 m entre 1976 y 2006.",
                fuente = "INGEMMET, boletín CPG15-086", color = new Color(0.95f, 0.85f, 0.40f) },
            new Dato { titulo = "Glaciares del Perú", cifra = "−56 %",
                texto = "Perú perdió el 56 % de su superficie glaciar en 58 años. El Huaytapallana está entre las cordilleras que perdieron entre 55 % y 80 %.",
                fuente = "INAIGEM, Inventario Nacional de Glaciares 2023 (Caretas, 17/04/2024)", color = new Color(0.85f, 0.95f, 1.00f) },
        };

        [MenuItem("Guardianes/Recorrido/★ Armar recorrido Laderas – Zona 2 (escena actual)", priority = 11)]
        public static void Armar()
        {
            var lad = GameObject.Find(L.RAIZ);
            var t = Object.FindFirstObjectByType<Terrain>();
            if (lad == null || t == null)
            {
                EditorUtility.DisplayDialog("Recorrido Laderas", "Primero arma las Laderas: Guardianes → Ambientación → ★ Armar Laderas.", "OK");
                return;
            }
            var viejo = GameObject.Find(RAIZ);
            if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);

            // ---------- Guardián y cámara
            var inicio = lad.transform.Find("Inicio_Jugador");
            var g = R.CrearGuardian(raiz.transform,
                inicio != null ? inicio.position : L.Suelo(t, L.SENDERO[0]),
                inicio != null ? inicio.rotation : Quaternion.identity);
            g.GetComponent<GuardianJugador>().gastoCorrer = 0.26f;   // más alto: el aliento se acaba antes
            var mPoste = R.Mat("Hito_Poste", new Color(0.45f, 0.32f, 0.20f), false);
            var mVisto = R.Mat("Hito_Visto", new Color(0.55f, 0.55f, 0.55f), false);

            // ---------- borde de la laguna glaciar
            var lag = lad.transform.Find("Laguna_Glaciar");
            float aguaY = lag != null ? lag.position.y : 0f;
            var gB = new GameObject("Borde_Laguna").transform; gB.SetParent(raiz.transform);
            const int N = 56;
            for (int i = 0; i < N; i++)
            {
                float an = i / (float)N * Mathf.PI * 2f;
                var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
                float r = 5f;
                for (; r < 160f; r += 0.5f)
                {
                    var q = L.LAGO + d * r;
                    if (t.SampleHeight(new Vector3(q.x, 0, q.y)) + t.transform.position.y > aguaY + 0.05f) break;
                }
                var p = L.LAGO + d * (r - 0.5f);
                var b = new GameObject("Borde_" + i);
                b.transform.SetParent(gB);
                b.transform.position = new Vector3(p.x, aguaY + 1f, p.y);
                b.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y));
                b.AddComponent<BoxCollider>().size = new Vector3(2f * Mathf.PI * r / N * 1.3f, 4f, 1f);
            }

            // ---------- hitos (posiciones según el diseño del nivel)
            var S = L.SENDERO;
            float largo = L.Largo(S);
            float s2006 = largo - 110f, s1976 = s2006 - L.RETROCESO;
            Vector2 Junto(float s, float lado) { var c = L.EnPoli(S, s, out var dir); return c + new Vector2(dir.y, -dir.x) * lado; }
            // cruce del sendero con la escarpa de la falla
            float sFalla = 0f;
            for (float s = 0; s < largo; s += 2f) { var c = L.EnPoli(S, s, out _); if (c.y > -55f + c.x * 0.08f) { sFalla = s; break; } }
            // punto del cauce más cercano al sendero
            Vector2 cauce = L.EnPoli(L.CAUCE, 160f, out var dCauce);
            Vector2 dique = L.LAGO + new Vector2(Mathf.Cos(-60f * Mathf.Deg2Rad), Mathf.Sin(-60f * Mathf.Deg2Rad)) * L.LAGO_R * 1.3f;
            Vector2[] pos =
            {
                Junto(s1976, -4f),                          // 1 línea de 1976
                Junto(sFalla + 4f, 5f),                     // 2 escarpa de la falla
                cauce + new Vector2(dCauce.y, -dCauce.x) * -15f, // 3 orilla este del cauce del aluvión
                Junto(640f, 30f),                           // 4 sobre la morrena lateral este
                dique,                                      // 5 cresta del dique de la laguna
                Junto(s2006 + 30f, 7f),                     // 6 cerca de la línea de 2006
                Junto(largo - 12f, -6f),                    // 7 frente del glaciar
            };
            var gP = new GameObject("Hitos_Informacion").transform; gP.SetParent(raiz.transform);
            for (int i = 0; i < DATOS.Length; i++)
            {
                var dt = DATOS[i];
                R.CrearHito(gP, t, pos[i], i, "Laderas_Hito_", dt.titulo, dt.cifra, dt.texto, dt.fuente, dt.color, mPoste, mVisto);
            }

            // ---------- salida hacia la Zona 3
            CrearSalida(raiz.transform, L.Suelo(t, L.SENDERO[S.Length - 1] + (S[S.Length - 1] - S[S.Length - 2]).normalized * 3f),
                "Zona3_Glaciar", "Subes al glaciar…");

            // ---------- HUD
            var hud = new GameObject("HUD_Recorrido"); hud.transform.SetParent(raiz.transform);
            var h = hud.AddComponent<RecorridoHUD>();
            h.zona = "ZONA 2 · LADERAS";
            h.altitud = "Morrenas al pie del glaciar";
            h.mensajeFinal = "¡LADERAS COMPLETAS!  Sigue el sendero hasta el frente del glaciar.";

            var escena = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = g;
            Debug.Log("[Recorrido Laderas] Listo: Guardián + " + DATOS.Length + " hitos + HUD + salida a Zona 3. Pulsa Play.");
        }

        /// <summary>Abre Zona2_Laderas, arma ambientación + recorrido y guarda, todo de una vez.</summary>
        [MenuItem("Guardianes/★ Armar Zona 2 completa (abre Zona2_Laderas)", priority = 0)]
        public static void ArmarTodo()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
            L.Armar();
            Armar();
            ArmarGuias.Poner(ArmarGuias.ROSA);
            ArmarResiduosZona.Armar(L.SENDERO, L.LAGO, L.LAGO_R, 41);
            var esc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(esc); EditorSceneManager.SaveScene(esc);
        }

        internal static SalidaZona CrearSalida(Transform padre, Vector3 pos, string escena, string mensaje)
        {
            var go = new GameObject("Salida_" + escena);
            go.transform.SetParent(padre);
            go.transform.position = pos;
            var sz = go.AddComponent<SalidaZona>();
            sz.siguienteEscena = escena; sz.mensajeAlPasar = mensaje;
            var mPiedra = R.Mat("Salida_Piedra", new Color(0.45f, 0.43f, 0.40f), false);
            var mLuz = R.Mat("Salida_Luz", new Color(0.45f, 0.85f, 1f), true);
            R.Pieza(go.transform, PrimitiveType.Cylinder, "Pilar_I", new Vector3(-2.2f, 1.8f, 0), new Vector3(0.7f, 1.8f, 0.7f), mPiedra, true);
            R.Pieza(go.transform, PrimitiveType.Cylinder, "Pilar_D", new Vector3(2.2f, 1.8f, 0), new Vector3(0.7f, 1.8f, 0.7f), mPiedra, true);
            R.Pieza(go.transform, PrimitiveType.Cube, "Dintel", new Vector3(0, 3.8f, 0), new Vector3(5.4f, 0.5f, 0.8f), mPiedra, true);
            var an = new GameObject("Anillo").transform; an.SetParent(go.transform, false); an.localPosition = new Vector3(0, 1.9f, 0);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                R.Pieza(an, PrimitiveType.Sphere, "Luz_" + i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 1.3f, Vector3.one * 0.28f, mLuz);
            }
            sz.anillo = an;
            return sz;
        }

        /// <summary>Agrega una salida a la siguiente zona después del último hito (sirve para la Zona 1).</summary>
        [MenuItem("Guardianes/Recorrido/Agregar salida a la siguiente zona (escena actual)", priority = 20)]
        public static void AgregarSalida()
        {
            var hitos = GameObject.Find("Hitos_Informacion");
            var g = GameObject.Find("Guardian");
            if (hitos == null || hitos.transform.childCount == 0 || g == null)
            {
                EditorUtility.DisplayDialog("Salida", "Primero arma el recorrido de esta escena.", "OK");
                return;
            }
            var ultimo = hitos.transform.GetChild(hitos.transform.childCount - 1).position;
            var dir = ultimo - g.transform.position; dir.y = 0; dir.Normalize();
            var p = ultimo + dir * 12f;
            var t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            var viejo = GameObject.Find("Salida_Siguiente");
            if (viejo != null) Object.DestroyImmediate(viejo);
            var sz = CrearSalida(hitos.transform.parent, p, "", "Sigues subiendo hacia las laderas…");
            sz.name = "Salida_Siguiente";
            sz.transform.rotation = Quaternion.LookRotation(dir);
            var escena = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Selection.activeGameObject = sz.gameObject;
        }
    }
}
