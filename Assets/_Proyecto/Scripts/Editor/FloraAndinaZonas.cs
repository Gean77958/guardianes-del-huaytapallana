using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using L = Guardianes.EditorTools.AmbientarLaderas;
using P = Guardianes.EditorTools.CrearPruebaArteHolotna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Lleva la flora altoandina de la prueba artística de Carlos (ichu y queñual de PruebaArte)
    /// a las escenas reales del juego:
    ///  - Zona 1 (Puna): reemplaza las mallas de los queñuales por el modelo nuevo (mismo lugar y
    ///    tamaño) y agrega matas de ichu detalladas a los lados del sendero.
    ///  - Zona 2 (Laderas): ichu detallado en la parte baja y bosquecillos de queñual en las laderas
    ///    bajas (Polylepis crece en la puna y laderas, no sobre el hielo).
    /// Todo lo nuevo va bajo "=== FLORA ANDINA (generado) ===" y se regenera sin duplicados.
    /// No depende del paquete Holotna.
    /// </summary>
    public static class FloraAndinaZonas
    {
        const string RAIZ = "=== FLORA ANDINA (generado) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/PruebaArte/";
        const string PUNA = "=== PUNA (generado) ===";
        const int VAR = 4;

        static readonly string[] PROTEGIDOS =
        {
            "=== RECORRIDO", "=== MECANICAS", "=== PERSONAJE", "=== GUIA", "=== RESIDUOS",
        };

        [MenuItem("Guardianes/Ambientación/★ Flora andina de Carlos en la escena actual", priority = 11)]
        public static void Aplicar()
        {
            var escena = SceneManager.GetActiveScene();
            bool esPuna = P.BuscarRaiz(escena, PUNA) != null;
            bool esLaderas = P.BuscarRaiz(escena, L.RAIZ) != null;
            if (!esPuna && !esLaderas)
            {
                EditorUtility.DisplayDialog("Flora andina", "Abre Zona1_Puna o Zona2_Laderas (ya armadas) y vuelve a intentar.", "OK");
                return;
            }
            var terreno = Terrain.activeTerrain;
            if (terreno == null) { EditorUtility.DisplayDialog("Flora andina", "La escena no tiene terreno.", "OK"); return; }

            var mallasQ = Mallas("Quenual_Proto_");
            var mallasI = Mallas("Ichu_Proto_");
            var mCorteza = AssetDatabase.LoadAssetAtPath<Material>(DIR + "Quenua_Proto_Corteza.mat");
            var mHojas = AssetDatabase.LoadAssetAtPath<Material>(DIR + "Quenua_Proto_Hojas.mat");
            var mIchu = AssetDatabase.LoadAssetAtPath<Material>(DIR + "Ichu_Proto.mat");
            if (mallasQ == null || mallasI == null || mCorteza == null || mHojas == null || mIchu == null)
            {
                EditorUtility.DisplayDialog("Flora andina",
                    "Faltan los recursos de PruebaArte (ichu/queñual). Haz Fetch/Pull de la rama de Carlos o usa " +
                    "'Guardianes → Arte → ★ Crear flora andina' una vez.", "OK");
                return;
            }

            var viejo = P.BuscarRaiz(escena, RAIZ);
            if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);
            SceneManager.MoveGameObjectToScene(raiz, escena);

            var protegidos = new List<Vector2>();
            foreach (var go in escena.GetRootGameObjects())
                foreach (var pref in PROTEGIDOS)
                    if (go.name.StartsWith(pref))
                        foreach (var t in go.GetComponentsInChildren<Transform>(true))
                            if (t != go.transform) protegidos.Add(new Vector2(t.position.x, t.position.z));
            var ini = GameObject.Find("Inicio_Jugador");
            Vector2 inicio = ini != null ? new Vector2(ini.transform.position.x, ini.transform.position.z) : Vector2.zero;

            var zona = esPuna
                ? new Zona { sendero = P.SENDERO, lago = P.LAGO, lagoR = P.LAGO_R, zMax = 99999f, semilla = 4711 }
                : new Zona { sendero = L.SENDERO, lago = L.LAGO, lagoR = L.LAGO_R, zMax = -180f, semilla = 4722 };
            var r = new System.Random(zona.semilla);
            var flora = new List<Vector3>();
            string resumen;

            if (esPuna)
            {
                int cambiados = CambiarQuenuales(escena, mallasQ, mCorteza, mHojas, flora);
                int nI = Ichu(raiz.transform, terreno, zona, r, inicio, protegidos, flora, mallasI, mIchu, 260);
                resumen = cambiados + " queñuales con el modelo nuevo y " + nI + " matas de ichu junto al sendero.";
            }
            else
            {
                int nQ = Quenuales(raiz.transform, terreno, zona, r, inicio, protegidos, flora, mallasQ, mCorteza, mHojas);
                int nI = Ichu(raiz.transform, terreno, zona, r, inicio, protegidos, flora, mallasI, mIchu, 160);
                resumen = nQ + " queñuales en bosquecillos y " + nI + " matas de ichu en la parte baja.";
            }

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Selection.activeGameObject = raiz;
            Debug.Log("[Flora andina] " + escena.name + ": " + resumen);
            EditorUtility.DisplayDialog("Flora andina", escena.name + ": " + resumen, "OK");
        }

        class Zona { public Vector2[] sendero; public Vector2 lago; public float lagoR, zMax; public int semilla; }

        // ------------------------------------------------------------------ Puna: cambiar modelo
        static int CambiarQuenuales(Scene escena, Mesh[] mallas, Material corteza, Material hojas, List<Vector3> flora)
        {
            var puna = P.BuscarRaiz(escena, PUNA);
            var g = puna != null ? puna.transform.Find("Quenuales") : null;
            if (g == null) return 0;
            int n = 0;
            foreach (Transform q in g)
            {
                var mf = q.GetComponent<MeshFilter>();
                var mr = q.GetComponent<MeshRenderer>();
                if (mf == null || mr == null || mf.sharedMesh == null) continue;
                float altoViejo = mf.sharedMesh.bounds.size.y * q.localScale.y;
                if (!mf.sharedMesh.name.StartsWith("Quenual_Proto_"))
                {
                    var nueva = mallas[n % VAR];
                    float k = altoViejo / Mathf.Max(0.1f, nueva.bounds.size.y);
                    mf.sharedMesh = nueva;
                    q.localScale = Vector3.one * k;
                }
                mr.sharedMaterials = new[] { corteza, hojas };
                mr.shadowCastingMode = ShadowCastingMode.On;
                q.name = "Quenual";
                flora.Add(new Vector3(q.position.x, q.position.z, 1.6f));
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ Laderas: bosquecillos
        static int Quenuales(Transform raiz, Terrain t, Zona z, System.Random r, Vector2 inicio, List<Vector2> prot,
                             List<Vector3> flora, Mesh[] mallas, Material corteza, Material hojas)
        {
            var g = new GameObject("Quenuales").transform; g.SetParent(raiz, false);
            int[] miembros = { 5, 4, 4, 3, 3, 2, 1, 1 };
            var centros = new List<Vector2>();
            int n = 0;
            foreach (int cuantos in miembros)
            {
                Vector2 c = Vector2.zero; bool ok = false;
                for (int i = 0; i < 300 && !ok; i++)
                {
                    c = PuntoSendero(r, z, 18f, 70f);
                    ok = Libre(c, t, z, inicio, 16f, 24f, 28f) && Lejos(c, prot, 8f) && c.y < z.zMax + 40f;
                    foreach (var o in centros) if (Vector2.Distance(o, c) < 30f) ok = false;
                }
                if (!ok) continue;
                centros.Add(c);
                var grupo = new GameObject(cuantos > 1 ? "Bosquecillo_" + centros.Count : "Quenual_Solitario").transform;
                grupo.SetParent(g, false);
                for (int k = 0, i = 0; k < cuantos && i < 80; i++)
                {
                    float an = (float)r.NextDouble() * Mathf.PI * 2f;
                    Vector2 p = k == 0 ? c : c + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * P.Rf(r, 2.6f, 6f);
                    if (!Libre(p, t, z, inicio, 14f, 22f, 30f) || !Lejos(p, prot, 6f) || Choca(p, flora, 1.5f)) continue;
                    var go = Poner(grupo, "Quenual", mallas[r.Next(VAR)], new[] { corteza, hojas }, t, p,
                                   k == 0 ? P.Rf(r, 1.05f, 1.3f) : P.Rf(r, 0.75f, 1.1f), P.Rf(r, 0f, 360f), 0.08f, true);
                    var col = go.AddComponent<CapsuleCollider>();
                    col.radius = 0.35f; col.height = 2.4f; col.center = new Vector3(0f, 1.2f, 0f);
                    flora.Add(new Vector3(p.x, p.y, 1.5f));
                    k++; n++;
                }
            }
            return n;
        }

        // ------------------------------------------------------------------ ichu detallado
        static int Ichu(Transform raiz, Terrain t, Zona z, System.Random r, Vector2 inicio, List<Vector2> prot,
                        List<Vector3> flora, Mesh[] mallas, Material mat, int cantidad)
        {
            var g = new GameObject("Ichu_Detallado").transform; g.SetParent(raiz, false);
            int n = 0;
            for (int intento = 0; n < cantidad && intento < cantidad * 30; intento++)
            {
                // matas en pequeños pajonales: centro + 2–6 alrededor
                Vector2 c = PuntoSendero(r, z, 3.2f, 20f);
                if (c.y > z.zMax) continue;
                int racimo = 2 + r.Next(5);
                for (int m = 0; m < racimo && n < cantidad; m++)
                {
                    float an = (float)r.NextDouble() * Mathf.PI * 2f;
                    Vector2 p = m == 0 ? c : c + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * P.Rf(r, 0.6f, 2.4f);
                    if (p.y > z.zMax || !Libre(p, t, z, inicio, 2.6f, 4f, 32f) || !Lejos(p, prot, 2.2f) || Choca(p, flora, 0.45f)) continue;
                    double x = r.NextDouble();
                    int v = x < 0.2 ? 0 : x < 0.45 ? 1 : x < 0.75 ? 2 : 3; // verde, oliva, mixto, pajizo
                    Poner(g, "Ichu", mallas[v], new[] { mat }, t, p, P.Rf(r, 0.75f, 1.25f), P.Rf(r, 0f, 360f), 0.03f, false);
                    flora.Add(new Vector3(p.x, p.y, 0.45f));
                    n++;
                }
            }
            return n;
        }

        // ------------------------------------------------------------------ utilidades
        static Mesh[] Mallas(string prefijo)
        {
            var m = new Mesh[VAR];
            for (int i = 0; i < VAR; i++)
            {
                m[i] = AssetDatabase.LoadAssetAtPath<Mesh>(DIR + prefijo + i + ".asset");
                if (m[i] == null) return null;
            }
            return m;
        }

        static Vector2 PuntoSendero(System.Random r, Zona z, float dMin, float dMax)
        {
            float largo = 0f;
            for (int i = 0; i < z.sendero.Length - 1; i++) largo += Vector2.Distance(z.sendero[i], z.sendero[i + 1]);
            float s = (float)r.NextDouble() * largo;
            int tr = 0;
            while (tr < z.sendero.Length - 2 && s > Vector2.Distance(z.sendero[tr], z.sendero[tr + 1]))
            {
                s -= Vector2.Distance(z.sendero[tr], z.sendero[tr + 1]); tr++;
            }
            Vector2 a = z.sendero[tr], b = z.sendero[tr + 1];
            Vector2 dir = (b - a).normalized, normal = new Vector2(-dir.y, dir.x);
            return a + dir * s + normal * (r.NextDouble() < 0.5 ? -1f : 1f) * P.Rf(r, dMin, dMax);
        }

        static float DistSendero(Vector2 p, Vector2[] s)
        {
            float m = float.MaxValue;
            for (int i = 0; i < s.Length - 1; i++)
            {
                Vector2 a = s[i], ab = s[i + 1] - a;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                m = Mathf.Min(m, Vector2.Distance(p, a + ab * k));
            }
            return m;
        }

        static bool Libre(Vector2 p, Terrain t, Zona z, Vector2 inicio, float dSendero, float dInicio, float pendMax)
        {
            if (DistSendero(p, z.sendero) < dSendero) return false;
            if (Vector2.Distance(p, inicio) < dInicio) return false;
            if (Vector2.Distance(p, z.lago) < z.lagoR * 1.25f) return false;
            var td = t.terrainData; var o = t.transform.position;
            float u = (p.x - o.x) / td.size.x, v = (p.y - o.z) / td.size.z;
            return u > 0.02f && u < 0.98f && v > 0.02f && v < 0.98f && td.GetSteepness(u, v) <= pendMax;
        }

        static bool Lejos(Vector2 p, List<Vector2> l, float d)
        {
            foreach (var q in l) if ((q - p).sqrMagnitude < d * d) return false;
            return true;
        }

        static bool Choca(Vector2 p, List<Vector3> l, float radio)
        {
            foreach (var c in l)
            {
                float d = radio + c.z;
                if ((new Vector2(c.x, c.y) - p).sqrMagnitude < d * d) return true;
            }
            return false;
        }

        static GameObject Poner(Transform padre, string nombre, Mesh malla, Material[] mats, Terrain t, Vector2 p,
                                float esc, float giro, float hundir, bool sombra)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            float y = t.SampleHeight(new Vector3(p.x, 0f, p.y)) + t.transform.position.y;
            go.transform.position = new Vector3(p.x, y - hundir, p.y);
            go.transform.rotation = Quaternion.Euler(0f, giro, 0f);
            go.transform.localScale = Vector3.one * esc;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }
    }
}
