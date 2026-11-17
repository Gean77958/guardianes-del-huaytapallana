using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Ambiente;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Fauna de la Puna: 3 tropillas de vicuñas (pastan y huyen del Guardián) y 2 cóndores planeando.
    /// Modelos hechos con primitivas. Se puede volver a ejecutar: borra "=== FAUNA (generado) ===".
    /// </summary>
    public static class ArmarFaunaPuna
    {
        const string RAIZ = "=== FAUNA (generado) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/Fauna";

        [MenuItem("Guardianes/Ambientación/Fauna de la Puna (vicuñas y cóndores)", priority = 3)]
        public static void Armar()
        {
            var t = Object.FindFirstObjectByType<Terrain>();
            if (t == null) { EditorUtility.DisplayDialog("Fauna", "Primero arma la Puna: Guardianes → Ambientación → ★ Armar Puna.", "OK"); return; }
            var viejo = GameObject.Find(RAIZ); if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);
            Carpeta(DIR);

            var mCanela = Mat("Vicuna_Canela", new Color(0.76f, 0.50f, 0.28f));
            var mBlanco = Mat("Vicuna_Blanco", new Color(0.93f, 0.90f, 0.84f));
            var mOscuro = Mat("Vicuna_Pezunas", new Color(0.18f, 0.14f, 0.12f));
            var mNegro = Mat("Condor_Negro", new Color(0.07f, 0.07f, 0.08f));
            var mCollar = Mat("Condor_Collar", new Color(0.95f, 0.95f, 0.93f));
            var mCabeza = Mat("Condor_Cabeza", new Color(0.55f, 0.36f, 0.34f));

            // lago: para no poner vicuñas en el agua
            var lag = GameObject.Find("Laguna");
            Vector2 lago = lag != null ? new Vector2(lag.transform.position.x, lag.transform.position.z) : new Vector2(-90, 60);

            var gV = new GameObject("Vicunas").transform; gV.SetParent(raiz.transform);
            Vector2[] tropillas = { new Vector2(200, 80), new Vector2(-230, -170), new Vector2(-60, 260) };
            var r = new System.Random(11);
            int n = 0;
            foreach (var c in tropillas)
            {
                int cant = 4 + r.Next(3);
                for (int i = 0; i < cant; i++)
                {
                    Vector2 p;
                    int intentos = 0;
                    do { p = c + new Vector2((float)(r.NextDouble() * 2 - 1) * 18f, (float)(r.NextDouble() * 2 - 1) * 18f); }
                    while (Vector2.Distance(p, lago) < 110f && ++intentos < 20);
                    var v = Vicuna(gV, "Vicuna_" + (++n), mCanela, mBlanco, mOscuro, (float)(0.9 + r.NextDouble() * 0.2));
                    v.transform.position = new Vector3(p.x, t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y, p.y);
                    v.transform.rotation = Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0);
                }
            }

            var gC = new GameObject("Condores").transform; gC.SetParent(raiz.transform);
            Vector2[] vuelos = { new Vector2(40, 250), new Vector2(-150, -60) };
            for (int i = 0; i < vuelos.Length; i++)
            {
                var co = Condor(gC, "Condor_" + (i + 1), mNegro, mCollar, mCabeza);
                var cc = co.GetComponent<Condor>();
                cc.centro = new Vector3(vuelos[i].x, t.SampleHeight(new Vector3(vuelos[i].x, 0, vuelos[i].y)) + t.transform.position.y, vuelos[i].y);
                cc.radio = 85f + i * 25f; cc.altura = 45f + i * 12f; cc.velAngular = i == 0 ? 0.11f : -0.09f; cc.desfase = i * 2.1f;
                co.transform.position = cc.centro + new Vector3(cc.radio, cc.altura, 0);
            }

            var escena = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Debug.Log("[Fauna] " + n + " vicuñas en 3 tropillas y " + vuelos.Length + " cóndores.");
        }

        internal static GameObject Vicuna(Transform padre, string nombre, Material canela, Material blanco, Material oscuro, float esc)
        {
            var go = new GameObject(nombre); go.transform.SetParent(padre);
            go.transform.localScale = Vector3.one * esc;
            Pieza(go.transform, PrimitiveType.Capsule, "Cuerpo", new Vector3(0, 0.85f, 0), new Vector3(90, 0, 0), new Vector3(0.42f, 0.55f, 0.42f), canela);
            Pieza(go.transform, PrimitiveType.Capsule, "Barriga", new Vector3(0, 0.76f, 0), new Vector3(90, 0, 0), new Vector3(0.36f, 0.48f, 0.36f), blanco);
            Pieza(go.transform, PrimitiveType.Sphere, "Cola", new Vector3(0, 0.92f, -0.55f), Vector3.zero, new Vector3(0.12f, 0.14f, 0.12f), canela);
            var patas = new Transform[4];
            Vector3[] cad = { new Vector3(-0.12f, 0.8f, 0.36f), new Vector3(0.12f, 0.8f, 0.36f), new Vector3(-0.12f, 0.8f, -0.34f), new Vector3(0.12f, 0.8f, -0.34f) };
            for (int i = 0; i < 4; i++)
            {
                var piv = new GameObject("Pata_" + i).transform; piv.SetParent(go.transform, false); piv.localPosition = cad[i];
                Pieza(piv, PrimitiveType.Cylinder, "Hueso", new Vector3(0, -0.4f, 0), Vector3.zero, new Vector3(0.07f, 0.4f, 0.07f), canela);
                Pieza(piv, PrimitiveType.Cylinder, "Pezuna", new Vector3(0, -0.78f, 0), Vector3.zero, new Vector3(0.075f, 0.03f, 0.075f), oscuro);
                patas[i] = piv;
            }
            var cuello = new GameObject("Cuello").transform; cuello.SetParent(go.transform, false); cuello.localPosition = new Vector3(0, 1.0f, 0.42f);
            Pieza(cuello, PrimitiveType.Cylinder, "Cuello", new Vector3(0, 0.3f, 0.06f), new Vector3(12, 0, 0), new Vector3(0.13f, 0.32f, 0.13f), canela);
            Pieza(cuello, PrimitiveType.Sphere, "Pechera", new Vector3(0, -0.02f, 0.1f), Vector3.zero, new Vector3(0.24f, 0.3f, 0.22f), blanco);
            Pieza(cuello, PrimitiveType.Capsule, "Cabeza", new Vector3(0, 0.63f, 0.17f), new Vector3(90, 0, 0), new Vector3(0.15f, 0.15f, 0.15f), canela);
            Pieza(cuello, PrimitiveType.Sphere, "Hocico", new Vector3(0, 0.6f, 0.3f), Vector3.zero, new Vector3(0.1f, 0.09f, 0.1f), oscuro);
            Pieza(cuello, PrimitiveType.Cube, "Oreja_I", new Vector3(-0.05f, 0.74f, 0.12f), new Vector3(-10, 0, -15), new Vector3(0.03f, 0.1f, 0.03f), canela);
            Pieza(cuello, PrimitiveType.Cube, "Oreja_D", new Vector3(0.05f, 0.74f, 0.12f), new Vector3(-10, 0, 15), new Vector3(0.03f, 0.1f, 0.03f), canela);
            var vi = go.AddComponent<Vicuna>(); vi.cuello = cuello; vi.patas = patas;
            return go;
        }

        internal static GameObject Condor(Transform padre, string nombre, Material negro, Material collar, Material cabeza)
        {
            var go = new GameObject(nombre); go.transform.SetParent(padre);
            Pieza(go.transform, PrimitiveType.Capsule, "Cuerpo", Vector3.zero, new Vector3(90, 0, 0), new Vector3(0.35f, 0.55f, 0.35f), negro);
            Pieza(go.transform, PrimitiveType.Sphere, "Collar", new Vector3(0, 0.02f, 0.5f), Vector3.zero, Vector3.one * 0.32f, collar);
            Pieza(go.transform, PrimitiveType.Sphere, "Cabeza", new Vector3(0, 0.05f, 0.72f), Vector3.zero, Vector3.one * 0.18f, cabeza);
            Pieza(go.transform, PrimitiveType.Cube, "Cola", new Vector3(0, 0, -0.68f), Vector3.zero, new Vector3(0.42f, 0.04f, 0.36f), negro);
            Transform Ala(string n, float lado)
            {
                var piv = new GameObject(n).transform; piv.SetParent(go.transform, false); piv.localPosition = new Vector3(0.15f * lado, 0.02f, 0);
                Pieza(piv, PrimitiveType.Cube, "Pluma", new Vector3(0.85f * lado, 0, 0), Vector3.zero, new Vector3(1.7f, 0.05f, 0.62f), negro);
                Pieza(piv, PrimitiveType.Cube, "Banda", new Vector3(0.7f * lado, 0.03f, -0.1f), Vector3.zero, new Vector3(1.2f, 0.02f, 0.2f), collar);
                for (int k = 0; k < 4; k++)
                    Pieza(piv, PrimitiveType.Cube, "Primaria_" + k, new Vector3((1.8f + k * 0.04f) * lado, 0, 0.18f - k * 0.13f), new Vector3(0, -12f * lado * (k - 1.5f), 0), new Vector3(0.45f, 0.03f, 0.09f), negro);
                return piv;
            }
            var co = go.AddComponent<Condor>();
            co.alaI = Ala("Ala_I", -1f); co.alaD = Ala("Ala_D", 1f);
            return go;
        }

        internal static void Pieza(Transform padre, PrimitiveType tipo, string nombre, Vector3 pos, Vector3 rot, Vector3 esc, Material m)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localEulerAngles = rot; go.transform.localScale = esc;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        internal static Material Mat(string nombre, Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.1f);
            string ruta = DIR + "/" + nombre + ".mat";
            var ex = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (ex != null) { ex.CopyPropertiesFromMaterial(m); EditorUtility.SetDirty(ex); return ex; }
            AssetDatabase.CreateAsset(m, ruta); return m;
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
