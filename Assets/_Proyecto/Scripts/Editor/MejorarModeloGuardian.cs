using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Guardianes.Jugador;
using Guardianes.Personaje;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Modelo low-poly del Guardián: chaqueta roja de montaña con detalles amarillos, brazos con
    /// antebrazos y guantes, piernas separadas con botas, mochila de exploración, cabeza y chullo.
    /// Mallas facetadas generadas por secciones elípticas (no primitivas), guardadas en
    /// Assets/_Proyecto/Modelos/Guardian (se reutilizan con el mismo GUID).
    ///
    /// Vive en "=== PERSONAJE (generado) ===" y sigue al Guardián con <see cref="GuardianVisual"/>.
    /// Solo apaga los MeshRenderer del modelo original (Guardian/Cuerpo/*); nunca el GameObject con
    /// GuardianJugador ni su CharacterController. Repetible: rehace solo el contenido de su raíz.
    ///
    /// Articulaciones (pivotes listos para animar; +Z = adelante):
    /// Cadera → Torso → Cabeza → Chullo · Torso → Mochila · Torso → Brazo_X → Antebrazo_X → Mano_X ·
    /// Cadera → Muslo_X → Pierna_X → Pie_X   (X = I izquierda, D derecha)
    /// </summary>
    public static class MejorarModeloGuardian
    {
        const string RAIZ = "=== PERSONAJE (generado) ===";
        const string VISUAL = "Guardian_Visual";
        const string ESCENA = "Carlos_Sandbox";
        const string DIR = "Assets/_Proyecto/Modelos/Guardian";
        const string DIR_ORIGINAL = "Assets/_Proyecto/Ambientacion/Recorrido";   // materiales del Guardián original
        const string U = "Mejorar modelo del Guardián";

        struct Anillo { public float y, rx, rz, z, x; }
        static Anillo A(float y, float rx, float rz, float z = 0f, float x = 0f) => new Anillo { y = y, rx = rx, rz = rz, z = z, x = x };

        static readonly Dictionary<string, Mesh> mallas = new Dictionary<string, Mesh>();
        static Material mChaqueta, mChaquetaOsc, mAmarillo, mPiel, mOjos, mPantalon, mCuero, mGuante, mBota, mSuela, mMochila, mLana;

        // ------------------------------------------------------------------ menús
        [MenuItem("Guardianes/Personaje/★ Mejorar modelo del Guardián", priority = 1)]
        public static void Mejorar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA &&
                !EditorUtility.DisplayDialog("Personaje",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿Continuar igual?",
                    "Sí", "Cancelar"))
                return;

            var guardian = Object.FindFirstObjectByType<GuardianJugador>();
            if (guardian == null)
            {
                EditorUtility.DisplayDialog("Personaje", "No hay GuardianJugador en la escena.\nPrimero: Guardianes → Recorrido → ★ Armar recorrido jugable.", "OK");
                return;
            }

            Carpeta(DIR + "/Mallas"); Carpeta(DIR + "/Materiales");
            mallas.Clear();
            Materiales();

            // raíz propia: se reutiliza y se vacía (solo contiene lo de este menú)
            var raiz = Raiz(escena, true);
            for (int i = raiz.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);

            var visual = new GameObject(VISUAL);
            Undo.RegisterCreatedObjectUndo(visual, U);
            visual.transform.SetParent(raiz.transform, false);
            Construir(visual.transform);

            var comp = visual.AddComponent<GuardianVisual>();
            comp.guardian = guardian;
            var origen = guardian.cuerpo != null ? guardian.cuerpo : guardian.transform;
            visual.transform.SetPositionAndRotation(origen.position, origen.rotation);

            int ocultos = MostrarOriginal(guardian, false);

            int otros = Object.FindObjectsByType<GuardianVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length - 1;
            if (otros > 0) Debug.LogWarning("[Personaje] Hay " + otros + " GuardianVisual más fuera de " + RAIZ + "; revísalos.");

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = visual;
            Debug.Log("[Personaje] Listo: " + RAIZ + "/" + VISUAL + " (" + visual.GetComponentsInChildren<MeshRenderer>().Length +
                      " piezas, " + mallas.Count + " mallas). Renderizadores originales ocultos: " + ocultos + ".");
        }

        [MenuItem("Guardianes/Personaje/Restaurar modelo original", priority = 2)]
        public static void Restaurar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            var raiz = Raiz(escena, false);
            if (raiz != null) Undo.DestroyObjectImmediate(raiz);
            var guardian = Object.FindFirstObjectByType<GuardianJugador>();
            int n = guardian != null ? MostrarOriginal(guardian, true) : 0;
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Debug.Log("[Personaje] Modelo original restaurado (" + n + " renderizadores).");
        }

        static GameObject Raiz(Scene escena, bool crear)
        {
            GameObject raiz = null;
            foreach (var go in escena.GetRootGameObjects())
            {
                if (go.name != RAIZ) continue;
                if (raiz == null) raiz = go;
                else Undo.DestroyObjectImmediate(go);   // copias sobrantes
            }
            if (raiz == null && crear)
            {
                raiz = new GameObject(RAIZ);
                Undo.RegisterCreatedObjectUndo(raiz, U);
            }
            return raiz;
        }

        // Solo los MeshRenderer bajo Guardian/Cuerpo: el GameObject, el CharacterController y el script siguen igual.
        static int MostrarOriginal(GuardianJugador g, bool visible)
        {
            var baseT = g.cuerpo != null ? g.cuerpo : g.transform;
            int n = 0;
            foreach (var r in baseT.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.enabled != visible)
                {
                    Undo.RecordObject(r, U);
                    r.enabled = visible;
                    EditorUtility.SetDirty(r);
                }
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ materiales
        static void Materiales()
        {
            // los del Guardián original (si existen) para mantener la paleta del recorrido
            mChaqueta = Reuso("Guardian_Poncho", "Guardian_Chaqueta", new Color(0.70f, 0.12f, 0.12f), 0.2f);
            mAmarillo = Reuso("Guardian_Franja", "Guardian_Detalle", new Color(0.95f, 0.78f, 0.20f), 0.25f);
            mPiel = Reuso("Guardian_Piel", "Guardian_PielModelo", new Color(0.62f, 0.42f, 0.30f), 0.15f);
            mPantalon = Reuso("Guardian_Pantalon", "Guardian_PantalonModelo", new Color(0.13f, 0.13f, 0.18f), 0.1f);
            mCuero = Reuso("Guardian_Mochila", "Guardian_Cuero", new Color(0.36f, 0.24f, 0.14f), 0.15f);
            mOjos = Reuso("Guardian_Ojos", "Guardian_OjosModelo", new Color(0.05f, 0.05f, 0.05f), 0.3f);
            // propios
            mChaquetaOsc = Propio("Guardian_ChaquetaOscura", new Color(0.42f, 0.07f, 0.07f), 0.2f);
            mGuante = Propio("Guardian_Guante", new Color(0.17f, 0.16f, 0.15f), 0.15f);
            mBota = Propio("Guardian_Bota", new Color(0.32f, 0.20f, 0.11f), 0.2f);
            mSuela = Propio("Guardian_Suela", new Color(0.07f, 0.07f, 0.07f), 0.05f);
            mMochila = Propio("Guardian_MochilaTela", new Color(0.28f, 0.33f, 0.22f), 0.1f);
            mLana = Propio("Guardian_ChulloLana", new Color(0.86f, 0.80f, 0.68f), 0.05f);
        }

        static Material Reuso(string original, string propio, Color c, float liso)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(DIR_ORIGINAL + "/" + original + ".mat");
            return m != null ? m : Propio(propio, c, liso);
        }

        static Material Propio(string nombre, Color c, float liso)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", liso);
            return Reutilizar(m, DIR + "/Materiales/" + nombre + ".mat");
        }

        // ------------------------------------------------------------------ modelo
        static void Construir(Transform v)
        {
            var modelo = Nodo(v, "Modelo", Vector3.zero);

            // ---------- cadera y torso (suelas en y = 0, como el original)
            var cadera = Nodo(modelo, "Cadera", new Vector3(0f, 0.95f, 0f));
            Pieza(cadera, "Pelvis", Loft("Pelvis", 10, A(-0.13f, 0.150f, 0.100f), A(-0.05f, 0.160f, 0.110f), A(0.04f, 0.155f, 0.105f)), mPantalon);

            var torso = Nodo(cadera, "Torso", new Vector3(0f, 0.03f, 0f));
            var anTorso = new[]
            {
                A(-0.12f, 0.165f, 0.115f), A(-0.03f, 0.158f, 0.110f), A(0.10f, 0.172f, 0.120f), A(0.24f, 0.182f, 0.125f),
                A(0.34f, 0.175f, 0.115f), A(0.40f, 0.130f, 0.090f), A(0.45f, 0.072f, 0.066f), A(0.48f, 0.066f, 0.060f)
            };
            Pieza(torso, "Chaqueta", Loft("Chaqueta", 12, anTorso), mChaqueta);
            Pieza(torso, "Chaqueta_Franja", Loft("Chaqueta_Franja", 12, A(-0.125f, 0.171f, 0.121f), A(-0.095f, 0.168f, 0.119f)), mAmarillo);
            Pieza(torso, "Cremallera", Loft("Cremallera", 4, Tira(anTorso, 0f, -0.11f, 0.43f, 0.007f, 0.004f).ToArray()), mAmarillo);
            Pieza(torso, "Cuello_Chaqueta", Loft("Cuello_Chaqueta", 10, A(0.42f, 0.100f, 0.085f), A(0.50f, 0.080f, 0.070f)), mChaquetaOsc);
            Pieza(torso, "Cuello", Loft("Cuello", 8, A(0.44f, 0.045f, 0.045f), A(0.53f, 0.042f, 0.044f)), mPiel);

            // correas de la mochila por delante, pasando sobre los hombros
            var correa = Tira(anTorso, 0.095f, 0.02f, 0.39f, 0.016f, 0.005f);
            correa.Add(A(0.43f, 0.017f, 0.050f, -0.02f));
            var mCorrea = Loft("Correa", 4, correa.ToArray());
            Pieza(torso, "Correa_I", mCorrea, mCuero, new Vector3(-0.095f, 0f, 0f));
            Pieza(torso, "Correa_D", mCorrea, mCuero, new Vector3(0.095f, 0f, 0f));

            // ---------- cabeza
            var cabeza = Nodo(torso, "Cabeza", new Vector3(0f, 0.48f, 0f));
            Pieza(cabeza, "Cara", Loft("Cabeza", 10,
                A(0.03f, 0.050f, 0.055f, 0.010f), A(0.07f, 0.095f, 0.100f, 0.010f), A(0.13f, 0.112f, 0.115f, 0.005f),
                A(0.19f, 0.110f, 0.112f), A(0.24f, 0.088f, 0.090f), A(0.275f, 0.040f, 0.042f)), mPiel);
            var mOjo = Loft("Ojo", 6, A(-0.012f, 0.011f, 0.005f), A(0.012f, 0.011f, 0.005f));
            Pieza(cabeza, "Ojo_I", mOjo, mOjos, new Vector3(-0.04f, 0.155f, 0.112f));
            Pieza(cabeza, "Ojo_D", mOjo, mOjos, new Vector3(0.04f, 0.155f, 0.112f));
            Pieza(cabeza, "Nariz", Loft("Nariz", 5, A(0.10f, 0.016f, 0.012f), A(0.14f, 0.011f, 0.009f)), mPiel, new Vector3(0f, 0f, 0.12f));
            Pieza(cabeza, "Boca", Loft("Boca", 6, A(-0.004f, 0.025f, 0.004f), A(0.004f, 0.022f, 0.004f)), mChaquetaOsc, new Vector3(0f, 0.085f, 0.11f));

            // chullo andino: lana con bandas, punta hacia atrás, orejeras con cordones y pompón
            var chullo = Nodo(cabeza, "Chullo", new Vector3(0f, 0.19f, 0f), new Vector3(-6f, 0f, 0f));
            Pieza(chullo, "Chullo_Lana", Loft("Chullo", 10,
                A(-0.045f, 0.118f, 0.121f), A(0.00f, 0.117f, 0.119f), A(0.05f, 0.098f, 0.100f),
                A(0.10f, 0.062f, 0.064f, -0.010f), A(0.14f, 0.030f, 0.032f, -0.020f), A(0.16f, 0.012f, 0.012f, -0.025f)), mLana);
            Pieza(chullo, "Chullo_Borde", Loft("Chullo_Borde", 10, A(-0.045f, 0.122f, 0.125f), A(-0.02f, 0.122f, 0.124f)), mAmarillo);
            Pieza(chullo, "Chullo_Banda", Loft("Chullo_Banda", 10, A(0.015f, 0.115f, 0.117f), A(0.035f, 0.109f, 0.111f)), mChaqueta);
            Pieza(chullo, "Chullo_Banda2", Loft("Chullo_Banda2", 10, A(0.06f, 0.094f, 0.096f), A(0.075f, 0.086f, 0.088f)), mAmarillo);
            Pieza(chullo, "Pompon", Loft("Pompon", 6, A(-0.035f, 0.015f, 0.015f), A(-0.02f, 0.032f, 0.032f), A(0.01f, 0.034f, 0.034f), A(0.03f, 0.018f, 0.018f)),
                mChaqueta, new Vector3(0f, 0.17f, -0.027f));
            var mOrejera = Loft("Orejera", 6, A(-0.12f, 0.010f, 0.030f), A(-0.04f, 0.016f, 0.050f));
            var mCordon = Loft("Cordon", 4, A(-0.21f, 0.006f, 0.006f), A(-0.12f, 0.006f, 0.006f));
            var mBorla = Loft("Borla", 5, A(-0.235f, 0.012f, 0.012f), A(-0.205f, 0.008f, 0.008f));
            for (int s = -1; s <= 1; s += 2)
            {
                string L = s < 0 ? "_I" : "_D";
                var p = new Vector3(0.118f * s, 0f, 0f);
                Pieza(chullo, "Orejera" + L, mOrejera, mLana, p);
                Pieza(chullo, "Cordon" + L, mCordon, mAmarillo, p);
                Pieza(chullo, "Borla" + L, mBorla, mChaqueta, p);
            }

            // ---------- mochila de exploración
            var mochila = Nodo(torso, "Mochila", new Vector3(0f, 0f, -0.20f));
            Pieza(mochila, "Mochila_Cuerpo", Loft("Mochila_Cuerpo", 8, A(0.00f, 0.140f, 0.070f), A(0.05f, 0.155f, 0.080f), A(0.30f, 0.150f, 0.078f), A(0.37f, 0.130f, 0.065f)), mMochila);
            Pieza(mochila, "Mochila_Tapa", Loft("Mochila_Tapa", 8, A(0.30f, 0.155f, 0.083f, -0.003f), A(0.40f, 0.135f, 0.070f)), mCuero);
            Pieza(mochila, "Mochila_Bolsillo", Loft("Mochila_Bolsillo", 8, A(0.06f, 0.100f, 0.035f), A(0.20f, 0.095f, 0.033f)), mCuero, new Vector3(0f, 0f, -0.075f));
            Pieza(mochila, "Saco_Dormir", Loft("Mochila_Rollo", 8, A(-0.16f, 0.050f, 0.050f), A(0.16f, 0.050f, 0.050f)), mChaquetaOsc,
                new Vector3(0f, 0.43f, 0f), new Vector3(0f, 0f, 90f));

            // ---------- brazos, antebrazos y manos (separados del torso unos grados)
            var mManga = Loft("Manga", 8, A(-0.29f, 0.052f, 0.055f), A(-0.16f, 0.060f, 0.063f), A(-0.03f, 0.068f, 0.070f), A(0.03f, 0.060f, 0.062f), A(0.06f, 0.035f, 0.035f));
            var mAntebrazo = Loft("Manga_Antebrazo", 8, A(-0.25f, 0.046f, 0.048f), A(-0.12f, 0.053f, 0.055f), A(0.02f, 0.057f, 0.060f));
            var mPuno = Loft("Puno", 8, A(-0.255f, 0.051f, 0.053f), A(-0.225f, 0.054f, 0.056f));
            var mGuanteM = Loft("Guante", 8, A(-0.11f, 0.017f, 0.028f, 0.006f), A(-0.085f, 0.025f, 0.040f, 0.006f), A(-0.035f, 0.030f, 0.045f), A(0.00f, 0.030f, 0.042f), A(0.02f, 0.033f, 0.040f));
            var mPulgar = Loft("Pulgar", 6, A(-0.07f, 0.011f, 0.012f, 0.045f), A(-0.035f, 0.014f, 0.015f, 0.040f), A(-0.015f, 0.013f, 0.013f, 0.030f));

            // ---------- muslos, piernas y botas (piernas separadas)
            var mMuslo = Loft("Pantalon_Muslo", 8, A(-0.43f, 0.058f, 0.062f), A(-0.30f, 0.066f, 0.070f), A(-0.12f, 0.074f, 0.080f), A(0.02f, 0.075f, 0.080f));
            var mPierna = Loft("Pantalon_Pierna", 8, A(-0.30f, 0.050f, 0.054f), A(-0.15f, 0.056f, 0.062f, 0.005f), A(0.02f, 0.060f, 0.064f));
            var mBotaM = Loft("Bota", 10, A(-0.085f, 0.060f, 0.120f, 0.040f), A(-0.06f, 0.064f, 0.125f, 0.045f), A(-0.03f, 0.058f, 0.095f, 0.030f),
                A(0.00f, 0.054f, 0.065f, 0.010f), A(0.09f, 0.057f, 0.062f), A(0.11f, 0.060f, 0.064f));
            var mSuelaM = Loft("Suela", 10, A(-0.10f, 0.066f, 0.130f, 0.045f), A(-0.08f, 0.066f, 0.130f, 0.045f));
            var mCana = Loft("Cana_Bota", 10, A(0.085f, 0.062f, 0.067f), A(0.115f, 0.063f, 0.068f));
            var mCordones = Loft("Cordones", 4, A(-0.035f, 0.022f, 0.006f, 0.118f), A(0.00f, 0.022f, 0.006f, 0.075f), A(0.08f, 0.020f, 0.006f, 0.066f));

            for (int s = -1; s <= 1; s += 2)
            {
                string L = s < 0 ? "_I" : "_D";

                var brazo = Nodo(torso, "Brazo" + L, new Vector3(0.22f * s, 0.37f, 0f), new Vector3(0f, 0f, 7f * s));
                Pieza(brazo, "Manga" + L, mManga, mChaqueta);
                var antebrazo = Nodo(brazo, "Antebrazo" + L, new Vector3(0f, -0.28f, 0f));
                Pieza(antebrazo, "Manga_Antebrazo" + L, mAntebrazo, mChaqueta);
                Pieza(antebrazo, "Puno" + L, mPuno, mAmarillo);
                var mano = Nodo(antebrazo, "Mano" + L, new Vector3(0f, -0.25f, 0f));
                Pieza(mano, "Guante" + L, mGuanteM, mGuante);
                Pieza(mano, "Pulgar" + L, mPulgar, mGuante);

                var muslo = Nodo(cadera, "Muslo" + L, new Vector3(0.09f * s, -0.06f, 0f));
                Pieza(muslo, "Pantalon_Muslo" + L, mMuslo, mPantalon);
                var pierna = Nodo(muslo, "Pierna" + L, new Vector3(0f, -0.42f, 0f));
                Pieza(pierna, "Pantalon_Pierna" + L, mPierna, mPantalon);
                var pie = Nodo(pierna, "Pie" + L, new Vector3(0f, -0.37f, 0f));
                Pieza(pie, "Bota" + L, mBotaM, mBota);
                Pieza(pie, "Suela" + L, mSuelaM, mSuela);
                Pieza(pie, "Cana_Bota" + L, mCana, mCuero);
                Pieza(pie, "Cordones" + L, mCordones, mAmarillo);
            }
        }

        // ------------------------------------------------------------------ geometría
        // Malla facetada (low-poly) que une secciones elípticas horizontales, de abajo arriba, con tapas.
        static Mesh Loft(string nombre, int lados, params Anillo[] an)
        {
            if (mallas.TryGetValue(nombre, out var hecha)) return hecha;
            var t = new List<Vector3>();
            float paso = Mathf.PI * 2f / lados, ini = paso * 0.5f;
            Vector3 P(Anillo a, int k)
            {
                float g = ini + paso * k;
                return new Vector3(a.x + a.rx * Mathf.Cos(g), a.y, a.z + a.rz * Mathf.Sin(g));
            }
            void Tri(Vector3 a, Vector3 b, Vector3 c) { t.Add(a); t.Add(b); t.Add(c); }

            for (int i = 0; i < an.Length - 1; i++)
                for (int k = 0; k < lados; k++)
                {
                    Vector3 a = P(an[i], k), b = P(an[i], k + 1), c = P(an[i + 1], k + 1), d = P(an[i + 1], k);
                    Tri(a, d, b); Tri(b, d, c);
                }
            var f = an[an.Length - 1];
            Vector3 c0 = new Vector3(an[0].x, an[0].y, an[0].z), c1 = new Vector3(f.x, f.y, f.z);
            for (int k = 0; k < lados; k++)
            {
                Tri(c0, P(an[0], k), P(an[0], k + 1));
                Tri(c1, P(f, k + 1), P(f, k));
            }

            var idx = new int[t.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            var m = new Mesh { name = nombre };
            m.SetVertices(t);
            m.SetTriangles(idx, 0);
            m.RecalculateNormals();   // vértices sin compartir → caras planas
            m.RecalculateBounds();
            m = Reutilizar(m, DIR + "/Mallas/" + nombre + ".asset");
            mallas[nombre] = m;
            return m;
        }

        // Tira pegada a la cara delantera de una malla de anillos (cremallera, correas), en la columna x.
        static List<Anillo> Tira(Anillo[] an, float x, float y0, float y1, float ancho, float grosor)
        {
            var l = new List<Anillo>();
            void Add(float y) => l.Add(A(y, ancho, grosor, FrenteZ(an, y, x) + grosor * 0.25f));
            Add(y0);
            foreach (var a in an) if (a.y > y0 + 0.005f && a.y < y1 - 0.005f) Add(a.y);
            Add(y1);
            return l;
        }

        static float FrenteZ(Anillo[] an, float y, float x)
        {
            int i = 0;
            while (i < an.Length - 2 && y > an[i + 1].y) i++;
            float t = Mathf.Clamp01(Mathf.InverseLerp(an[i].y, an[i + 1].y, y));
            float rx = Mathf.Lerp(an[i].rx, an[i + 1].rx, t), rz = Mathf.Lerp(an[i].rz, an[i + 1].rz, t), z0 = Mathf.Lerp(an[i].z, an[i + 1].z, t);
            float k = Mathf.Clamp01(Mathf.Abs(x) / rx);
            return z0 + rz * Mathf.Sqrt(1f - k * k);
        }

        static Transform Nodo(Transform padre, string nombre, Vector3 pos, Vector3 rot = default)
        {
            var tr = new GameObject(nombre).transform;
            tr.SetParent(padre, false);
            tr.localPosition = pos; tr.localEulerAngles = rot;
            return tr;
        }

        static void Pieza(Transform padre, string nombre, Mesh malla, Material mat, Vector3 pos = default, Vector3 rot = default)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localEulerAngles = rot;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        // ------------------------------------------------------------------ utilidades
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
