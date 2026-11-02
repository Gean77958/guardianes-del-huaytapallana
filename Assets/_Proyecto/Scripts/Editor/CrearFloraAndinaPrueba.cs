using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using P = Guardianes.EditorTools.CrearPruebaArteHolotna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Prototipos de flora altoandina para comparar en Carlos_ArtTest:
    ///  - Ichu (Jarava ichu): matas de hojas largas, finas y arqueadas, oliva y pajizo.
    ///  - Queñual (Polylepis): tallos múltiples retorcidos, corteza marrón rojiza que se descascara
    ///    y copa compacta de hojitas pequeñas verde oscuro grisáceo.
    /// Queñuales como protagonistas (bosquecillos de 2–4 y uno solitario) e ichu en pajonales de
    /// densidad variable, bajo "=== FLORA ANDINA (prueba) ===". Mallas, texturas y materiales propios
    /// en Assets/_Proyecto/Ambientacion/PruebaArte (se reemplazan al regenerar, conservando sus GUID).
    /// No toca la distribución Holotna ni los generadores originales.
    /// </summary>
    public static class CrearFloraAndinaPrueba
    {
        const string RAIZ = "=== FLORA ANDINA (prueba) ===";
        const string DIR = "Assets/_Proyecto/Ambientacion/PruebaArte";
        const int SEMILLA = 4700;

        [MenuItem("Guardianes/Arte/★ Crear flora andina (ichu y queñual de prueba)", priority = 2)]
        public static void Crear()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(P.PRUEBA) == null)
            {
                EditorUtility.DisplayDialog("Flora andina", "Primero crea Carlos_ArtTest con '★ Crear prueba visual Holotna'.", "OK");
                return;
            }
            var escena = SceneManager.GetActiveScene();
            if (escena.path != P.PRUEBA)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                escena = EditorSceneManager.OpenScene(P.PRUEBA, OpenSceneMode.Single);
            }
            var terreno = P.BuscarTerreno();
            if (terreno == null) { EditorUtility.DisplayDialog("Flora andina", "La escena no tiene terreno.", "OK"); return; }

            Carpeta(DIR);
            // ---------- recursos propios
            var texIchu = Textura("Ichu_Proto_Degradado", TexIchu(), false, TextureWrapMode.Clamp);
            var texCorteza = Textura("Quenua_Proto_Corteza", TexCorteza(), false, TextureWrapMode.Repeat);
            var texHojas = Textura("Quenua_Proto_Hojas", TexHojas(), true, TextureWrapMode.Clamp);
            var mIchu = Mat("Ichu_Proto", texIchu, 0.12f, false, true);
            var mCorteza = Mat("Quenua_Proto_Corteza", texCorteza, 0.08f, false, false);
            var mHojas = Mat("Quenua_Proto_Hojas", texHojas, 0.1f, true, true);

            var r = new System.Random(SEMILLA);
            const int VAR = 4;
            var mallasIchu = new Mesh[VAR];
            for (int i = 0; i < VAR; i++) mallasIchu[i] = GuardarMalla(MallaIchu(r, i), "Ichu_Proto_" + i);
            var mallasQ = new Mesh[VAR];
            for (int i = 0; i < VAR; i++) mallasQ[i] = GuardarMalla(MallaQuenual(r, i), "Quenual_Proto_" + i);

            // ---------- escena (solo se reemplaza la raíz propia: sin duplicados)
            var viejo = P.BuscarRaiz(escena, RAIZ);
            if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);
            SceneManager.MoveGameObjectToScene(raiz, escena);

            Vector2 inicio = P.SENDERO[0];
            var ini = GameObject.Find("Inicio_Jugador");
            if (ini != null) inicio = new Vector2(ini.transform.position.x, ini.transform.position.z);

            // Hitos, residuos, Guardián y apachetas: zona protegida. Holotna: no mezclar.
            var protegidos = new List<Vector2>();
            foreach (var n in P.PROTEGIDOS) Agregar(P.BuscarRaiz(escena, n), protegidos);
            var puna = P.BuscarRaiz(escena, "=== PUNA (generado) ===");
            if (puna != null && puna.transform.Find("Apachetas") != null)
                foreach (Transform a in puna.transform.Find("Apachetas")) protegidos.Add(new Vector2(a.position.x, a.position.z));
            var holotna = new List<Vector2>();
            Agregar(P.BuscarRaiz(escena, P.RAIZ), holotna);
            var flora = new List<Vector3>(); // x, z, radio

            // ---------- queñuales: protagonistas, en bosquecillos de 2–4 y alguno solitario
            var gQ = new GameObject("Quenual_Prototipo").transform; gQ.SetParent(raiz.transform, false);
            int[] miembros = { 4, 3, 3, 2, 1 };
            var centros = new List<Vector2>();
            int nQ = 0;
            for (int gIdx = 0; gIdx < miembros.Length; gIdx++)
            {
                Vector2 c = Vector2.zero; bool ok = false;
                for (int intento = 0; intento < 200 && !ok; intento++)
                {
                    c = PuntoSendero(r, 16f, 36f);
                    ok = Libre(c, terreno, inicio, 14f, 24f, 26f) && Lejos(c, protegidos, 6f) && Lejos(c, holotna, 4f);
                    foreach (var o in centros) if (Vector2.Distance(o, c) < 28f) ok = false;
                }
                if (!ok) continue;
                centros.Add(c);
                var grupo = new GameObject(miembros[gIdx] > 1 ? "Bosquecillo_" + gIdx : "Quenual_Solitario").transform;
                grupo.SetParent(gQ, false);
                for (int k = 0, intento = 0; k < miembros[gIdx] && intento < 80; intento++)
                {
                    float an = (float)r.NextDouble() * Mathf.PI * 2f;
                    Vector2 p = k == 0 ? c : c + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * P.Rf(r, 2.6f, 5.5f);
                    if (!Libre(p, terreno, inicio, 13f, 22f, 28f) || !Lejos(p, protegidos, 5f) || !Lejos(p, holotna, 3.5f) || Choca(p, flora, 1.4f))
                        continue;
                    float esc = k == 0 ? P.Rf(r, 1.05f, 1.3f) : P.Rf(r, 0.75f, 1.1f);
                    var go = Poner(grupo, "Quenual_" + nQ, mallasQ[r.Next(VAR)], new[] { mCorteza, mHojas }, terreno, p,
                                   esc, P.Rf(r, 0f, 360f), 0.06f, true);
                    var col = go.AddComponent<CapsuleCollider>();
                    col.radius = 0.35f; col.height = 2.2f; col.center = new Vector3(0f, 1.1f, 0f);
                    flora.Add(new Vector3(p.x, p.y, 1.4f));
                    k++; nQ++;
                }
            }

            // ---------- ichu: pajonales de densidad variable + matas sueltas
            var gI = new GameObject("Ichu_Prototipo").transform; gI.SetParent(raiz.transform, false);
            int nIchu = 0;
            // (cantidad, radio, separación): denso, medio, ralo
            Vector3[] pajonal = {
                new Vector3(13, 3.2f, 0.75f), new Vector3(11, 3.0f, 0.8f), new Vector3(8, 3.5f, 1.0f), new Vector3(7, 3.2f, 1.0f),
                new Vector3(5, 3.8f, 1.4f), new Vector3(4, 3.0f, 1.4f), new Vector3(3, 2.5f, 1.3f), new Vector3(9, 4.0f, 0.9f) };
            for (int k = 0; k < pajonal.Length; k++)
            {
                // los tres últimos rodean bosquecillos de queñual (transición natural)
                Vector2 c = Vector2.zero; bool ok = false;
                for (int intento = 0; intento < 120 && !ok; intento++)
                {
                    if (k >= pajonal.Length - 3 && centros.Count > 0)
                    {
                        float an = (float)r.NextDouble() * Mathf.PI * 2f;
                        c = centros[k % centros.Count] + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * P.Rf(r, 5f, 8f);
                    }
                    else c = PuntoSendero(r, 4f, 16f);
                    ok = Libre(c, terreno, inicio, 3.2f, 5f, 30f);
                }
                if (!ok) continue;
                var grupo = new GameObject("Pajonal_" + k).transform; grupo.SetParent(gI, false);
                int quiere = (int)pajonal[k].x;
                for (int m = 0, intento = 0; m < quiere && intento < quiere * 25; intento++)
                {
                    float an = (float)r.NextDouble() * Mathf.PI * 2f;
                    Vector2 p = c + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * pajonal[k].y * Mathf.Sqrt((float)r.NextDouble());
                    if (!PonerIchu(grupo, p, pajonal[k].z, r, terreno, inicio, protegidos, holotna, flora, mallasIchu, mIchu, nIchu)) continue;
                    m++; nIchu++;
                }
            }
            var sueltas = new GameObject("Matas_Sueltas").transform; sueltas.SetParent(gI, false);
            for (int m = 0, intento = 0; m < 12 && intento < 400; intento++)
            {
                Vector2 p = PuntoSendero(r, 3f, 22f);
                if (!PonerIchu(sueltas, p, 2.5f, r, terreno, inicio, protegidos, holotna, flora, mallasIchu, mIchu, nIchu)) continue;
                m++; nIchu++;
            }

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = raiz;

            string lod = RevisarLOD();
            string msg = "Flora andina: " + nQ + " queñuales en " + centros.Count + " grupos y " + nIchu + " matas de ichu.\n" + lod +
                         "\n\nCompara activando y desactivando '" + RAIZ + "'.";
            Debug.Log("[Flora andina] " + msg);
            EditorUtility.DisplayDialog("Flora andina", msg, "OK");
        }

        static bool PonerIchu(Transform grupo, Vector2 p, float sep, System.Random r, Terrain t, Vector2 inicio,
                              List<Vector2> protegidos, List<Vector2> holotna, List<Vector3> flora, Mesh[] mallas, Material mat, int n)
        {
            if (!Libre(p, t, inicio, 2.6f, 3f, 32f) || !Lejos(p, protegidos, 2.5f) || !Lejos(p, holotna, 1.1f) || Choca(p, flora, sep * 0.5f))
                return false;
            // pesos de variante: verde apagado, oliva, mixto, pajizo
            double x = r.NextDouble();
            int v = x < 0.2 ? 0 : x < 0.45 ? 1 : x < 0.75 ? 2 : 3;
            Poner(grupo, "Ichu_" + n, mallas[v], new[] { mat }, t, p, P.Rf(r, 0.75f, 1.25f), P.Rf(r, 0f, 360f), 0.03f, false);
            flora.Add(new Vector3(p.x, p.y, sep * 0.5f));
            return true;
        }

        // Punto a un lado de los dos primeros tramos del sendero, con más densidad cerca del inicio.
        static Vector2 PuntoSendero(System.Random r, float dMin, float dMax)
        {
            const int TRAMOS = 2;
            float largo = 0f;
            for (int i = 0; i < TRAMOS; i++) largo += Vector2.Distance(P.SENDERO[i], P.SENDERO[i + 1]);
            float s = Mathf.Pow((float)r.NextDouble(), 1.2f) * largo;
            int tr = 0;
            while (tr < TRAMOS - 1 && s > Vector2.Distance(P.SENDERO[tr], P.SENDERO[tr + 1]))
            {
                s -= Vector2.Distance(P.SENDERO[tr], P.SENDERO[tr + 1]); tr++;
            }
            Vector2 a = P.SENDERO[tr], b = P.SENDERO[tr + 1];
            Vector2 dir = (b - a).normalized, normal = new Vector2(-dir.y, dir.x);
            return a + dir * s + normal * (r.NextDouble() < 0.5 ? -1f : 1f) * P.Rf(r, dMin, dMax);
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

        // ------------------------------------------------------------------ LOD de Holotna
        static string RevisarLOD()
        {
            var con = new List<string>(); var sin = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Holotna/Mountain/Prefabs" }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var lg = go != null ? go.GetComponentInChildren<LODGroup>(true) : null;
                if (lg != null) con.Add(go.name + "(" + lg.lodCount + ")"); else if (go != null) sin.Add(go.name);
            }
            string s = "LOD Holotna con LODGroup: " + (con.Count > 0 ? string.Join(", ", con) : "ninguno");
            if (sin.Count > 0) s += "\nSin LODGroup: " + string.Join(", ", sin);
            Debug.Log("[Flora andina] " + s);
            return s;
        }

        // ------------------------------------------------------------------ colocación
        static void Agregar(GameObject raiz, List<Vector2> l)
        {
            if (raiz == null) return;
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (t != raiz.transform) l.Add(new Vector2(t.position.x, t.position.z));
        }

        /// Fuera del camino, lejos del inicio y de la laguna, dentro del terreno y sin pendiente fuerte.
        static bool Libre(Vector2 p, Terrain t, Vector2 inicio, float dSendero, float dInicio, float pendMax)
        {
            if (P.DistSendero(p) < dSendero) return false;
            if (Vector2.Distance(p, inicio) < dInicio) return false;
            if (Vector2.Distance(p, P.LAGO) < P.LAGO_R * 1.3f) return false;
            var td = t.terrainData; var o = t.transform.position;
            float u = (p.x - o.x) / td.size.x, v = (p.y - o.z) / td.size.z;
            if (u < 0.02f || u > 0.98f || v < 0.02f || v > 0.98f || td.GetSteepness(u, v) > pendMax) return false;
            return true;
        }

        static GameObject Poner(Transform padre, string nombre, Mesh malla, Material[] mats, Terrain t, Vector2 p,
                                float esc, float giro, float hundir, bool sombraFuerte)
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
            mr.shadowCastingMode = sombraFuerte ? ShadowCastingMode.On : ShadowCastingMode.TwoSided;
            go.isStatic = true;
            return go;
        }

        // ------------------------------------------------------------------ mallas
        class Malla
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int>[] sub;
            public Malla(int subs) { sub = new List<int>[subs]; for (int i = 0; i < subs; i++) sub[i] = new List<int>(); }
            public int Vert(Vector3 p, Vector3 nn, Vector2 u) { v.Add(p); n.Add(nn); uv.Add(u); return v.Count - 1; }
            public Mesh Crear(string nombre)
            {
                var m = new Mesh { name = nombre, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
                m.subMeshCount = sub.Length;
                for (int i = 0; i < sub.Length; i++) m.SetTriangles(sub[i], i);
                m.RecalculateBounds(); m.RecalculateTangents();
                return m;
            }
        }

        /// Mata de ichu: ~90 hojas en tiras finas que salen de una base estrecha y se arquean hacia afuera.
        static Mesh MallaIchu(System.Random r, int variante)
        {
            var m = new Malla(1);
            int hojas = 80 + r.Next(30);
            // proporción de hojas: verde apagado / oliva / (resto) pajizo
            float[] verde = { 0.55f, 0.20f, 0.20f, 0.05f }, oliva = { 0.35f, 0.60f, 0.35f, 0.20f };
            const int SEG = 6;
            for (int h = 0; h < hojas; h++)
            {
                float az = (float)r.NextDouble() * Mathf.PI * 2f;
                var fuera = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                float rb = Mathf.Sqrt((float)r.NextDouble()) * 0.14f;
                Vector3 pos = fuera * rb;
                // las del centro salen más rectas; las de afuera, más abiertas
                float ang = Mathf.Lerp(4f, 34f, rb / 0.14f) + P.Rf(r, -4f, 6f);
                float curva = P.Rf(r, 35f, 75f);
                float largo = P.Rf(r, 0.5f, 0.9f) * (1.05f - 0.25f * rb / 0.14f);
                float ancho = P.Rf(r, 0.010f, 0.017f);
                var lateral = Vector3.Cross(Vector3.up, fuera).normalized;
                float gira = P.Rf(r, -0.5f, 0.5f);
                double tono = r.NextDouble();
                int banda = tono < verde[variante] ? 0 : tono < verde[variante] + oliva[variante] ? 1 : 2;
                float u = (banda * 8 + r.Next(8) + 0.5f) / 24f;
                var nBase = (Vector3.up * 0.75f + fuera * 0.35f).normalized;

                int prev = -1;
                Vector3 p = pos;
                for (int s = 0; s <= SEG; s++)
                {
                    float t = s / (float)SEG;
                    float a = (ang + curva * t * t) * Mathf.Deg2Rad;
                    var d = Vector3.up * Mathf.Cos(a) + fuera * Mathf.Sin(a);
                    if (s > 0) p += d * (largo / SEG);
                    var lat = Quaternion.AngleAxis(gira * t * 60f, d) * lateral;
                    float w = ancho * Mathf.Pow(1f - t, 0.8f) + 0.0008f;
                    var nn = Vector3.Slerp(nBase, Vector3.up, 0.3f * t);
                    int i0 = m.Vert(p - lat * w, nn, new Vector2(u, t));
                    int i1 = m.Vert(p + lat * w, nn, new Vector2(u, t));
                    if (prev >= 0)
                    {
                        m.sub[0].AddRange(new[] { prev, i0, prev + 1, prev + 1, i0, i1 });
                    }
                    prev = i0;
                }
            }
            return m.Crear("Ichu_Proto_" + variante);
        }

        /// Queñual: 2–3 tallos retorcidos desde la base, ramas cortas y copa compacta de racimos de hojitas.
        static Mesh MallaQuenual(System.Random r, int variante)
        {
            var m = new Malla(2);
            var racimos = new List<Vector3>();
            int[] nTallos = { 3, 2, 1, 2 };
            float[] alturas = { 2.4f, 2.9f, 2.6f, 2.2f };
            int tallos = nTallos[variante % 4];
            float alto = alturas[variante % 4];
            // variante 3: copa empujada hacia un lado (árbol expuesto al viento)
            var viento = variante == 3 ? new Vector3(0.55f, 0f, 0.15f) : Vector3.zero;
            float sem = (float)r.NextDouble() * 100f;
            for (int k = 0; k < tallos; k++)
            {
                float az = (k / (float)tallos) * Mathf.PI * 2f + P.Rf(r, -0.4f, 0.4f);
                var fuera = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                float incl = P.Rf(r, 12f, 26f) * Mathf.Deg2Rad;
                var d = (Vector3.up * Mathf.Cos(incl) + fuera * Mathf.Sin(incl)).normalized;
                var pts = new List<Vector3>(); var rad = new List<float>();
                Vector3 p = fuera * 0.08f;
                float r0 = (k == 0 ? 0.17f : 0.13f);
                int N = 9; float paso = alto / N * (k == 0 ? 1f : 0.85f);
                for (int i = 0; i <= N; i++)
                {
                    pts.Add(p);
                    float t = i / (float)N;
                    rad.Add(Mathf.Lerp(r0, r0 * 0.4f, t) * (i == 0 ? 1.45f : 1f));
                    // giro helicoidal + ruido: tronco retorcido
                    float nx = Mathf.PerlinNoise(sem + k * 7f, t * 3f) - 0.5f, nz = Mathf.PerlinNoise(sem + k * 7f + 31f, t * 3f) - 0.5f;
                    var hel = new Vector3(Mathf.Cos(t * 7f + k), 0f, Mathf.Sin(t * 7f + k)) * 0.25f;
                    d = (d + new Vector3(nx, 0f, nz) * 0.9f + hel + Vector3.up * 0.15f).normalized;
                    p += d * paso;
                    if (i >= 4 && i < N && r.NextDouble() < 0.55)
                        Rama(m, r, pts[i], Vector3.Cross(d, Vector3.up).normalized * (r.NextDouble() < 0.5 ? 1 : -1) + fuera * 0.6f,
                             rad[i] * 0.55f, racimos, sem + i);
                }
                Tubo(m, 0, pts, rad, 7, sem + k);
                racimos.Add(pts[pts.Count - 1] + Vector3.up * 0.2f);
            }

            // copa irregular: algunos racimos se desplazan con el viento y otros suman un racimo vecino
            for (int i = 0; i < racimos.Count; i++) racimos[i] += viento * (racimos[i].y / alto);
            int base0 = racimos.Count;
            for (int i = 0; i < base0; i++)
                if (r.NextDouble() < 0.4)
                    racimos.Add(racimos[i] + Vector3.Scale(Random3(r), new Vector3(0.7f, 0.3f, 0.7f)));

            // centro común para que las normales den volumen redondeado
            var centro = Vector3.zero; foreach (var c in racimos) centro += c; centro /= racimos.Count;
            foreach (var c in racimos)
            {
                float R = r.NextDouble() < 0.2 ? P.Rf(r, 0.4f, 0.5f) : P.Rf(r, 0.55f, 0.9f);
                int cartas = (int)(R * 40f) + r.Next(8);
                float u0 = r.NextDouble() < 0.5 ? 0f : 0.5f; // dos tonos de hoja en la textura
                for (int i = 0; i < cartas; i++)
                {
                    var dirc = Random3(r);
                    var pos = c + Vector3.Scale(dirc * R * (0.5f + 0.5f * Mathf.Sqrt((float)r.NextDouble())), new Vector3(1f, 0.7f, 1f));
                    var nn = ((pos - c).normalized * 0.6f + (pos - centro).normalized * 0.3f + Vector3.up * 0.25f).normalized;
                    var q = Quaternion.LookRotation(Random3(r), Random3(r));
                    float s = P.Rf(r, 0.28f, 0.42f) * 0.5f;
                    int a = m.Vert(pos + q * new Vector3(-s, -s, 0), nn, new Vector2(u0, 0));
                    int b = m.Vert(pos + q * new Vector3(-s, s, 0), nn, new Vector2(u0, 1));
                    int cc = m.Vert(pos + q * new Vector3(s, s, 0), nn, new Vector2(u0 + 0.5f, 1));
                    int dd = m.Vert(pos + q * new Vector3(s, -s, 0), nn, new Vector2(u0 + 0.5f, 0));
                    m.sub[1].AddRange(new[] { a, b, cc, a, cc, dd });
                }
            }
            return m.Crear("Quenual_Proto_" + variante);
        }

        static void Rama(Malla m, System.Random r, Vector3 desde, Vector3 dirLateral, float r0, List<Vector3> racimos, float sem)
        {
            var d = (dirLateral.normalized + Vector3.up * P.Rf(r, 0.5f, 0.9f)).normalized;
            var pts = new List<Vector3>(); var rad = new List<float>();
            Vector3 p = desde; int N = 4; float largo = P.Rf(r, 0.7f, 1.2f);
            for (int i = 0; i <= N; i++)
            {
                pts.Add(p); rad.Add(Mathf.Lerp(r0, 0.02f, i / (float)N));
                d = (d + new Vector3(Mathf.PerlinNoise(sem, i) - 0.5f, 0.1f, Mathf.PerlinNoise(sem + 9f, i) - 0.5f) * 0.6f).normalized;
                p += d * (largo / N);
            }
            Tubo(m, 0, pts, rad, 5, sem);
            racimos.Add(p + Vector3.up * 0.1f);
        }

        /// Tubo con anillos irregulares (corteza nudosa). Corrige el orden de triángulos para que miren afuera.
        static void Tubo(Malla m, int sub, List<Vector3> pts, List<float> rad, int lados, float sem)
        {
            int b0 = m.v.Count;
            Vector3 t0 = (pts[1] - pts[0]).normalized;
            Vector3 nr = Vector3.Cross(t0, Mathf.Abs(t0.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            float largo = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 tan = i == 0 ? pts[1] - pts[0] : i == pts.Count - 1 ? pts[i] - pts[i - 1] : pts[i + 1] - pts[i - 1];
                tan.Normalize();
                nr = Vector3.ProjectOnPlane(nr, tan).normalized;
                var bi = Vector3.Cross(tan, nr);
                if (i > 0) largo += Vector3.Distance(pts[i], pts[i - 1]);
                for (int s = 0; s <= lados; s++)
                {
                    float a = s / (float)lados * Mathf.PI * 2f;
                    var d = nr * Mathf.Cos(a) + bi * Mathf.Sin(a);
                    float nudo = 1f + 0.22f * (Mathf.PerlinNoise(sem + (s % lados) * 1.7f, largo * 3f) - 0.5f) * 2f;
                    m.Vert(pts[i] + d * rad[i] * nudo, d, new Vector2(s / (float)lados * 2f, largo * 1.3f));
                }
            }
            for (int i = 0; i < pts.Count - 1; i++)
                for (int s = 0; s < lados; s++)
                {
                    int a = b0 + i * (lados + 1) + s, b = a + lados + 1;
                    Tri(m, sub, a, b, a + 1); Tri(m, sub, a + 1, b, b + 1);
                }
        }

        static void Tri(Malla m, int sub, int a, int b, int c)
        {
            var f = Vector3.Cross(m.v[b] - m.v[a], m.v[c] - m.v[a]);
            if (Vector3.Dot(f, m.n[a] + m.n[b] + m.n[c]) < 0f) { int x = b; b = c; c = x; }
            m.sub[sub].Add(a); m.sub[sub].Add(b); m.sub[sub].Add(c);
        }

        static Vector3 Random3(System.Random r)
        {
            Vector3 v;
            do v = new Vector3(P.Rf(r, -1f, 1f), P.Rf(r, -1f, 1f), P.Rf(r, -1f, 1f)); while (v.sqrMagnitude > 1f || v.sqrMagnitude < 0.01f);
            return v.normalized;
        }

        // ------------------------------------------------------------------ texturas (pintadas por código)
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        /// 24 columnas en 3 bandas de 8: verde apagado, oliva y pajizo (con variación dentro de cada banda).
        /// A lo largo de la hoja: base oscura, punta clara y seca.
        static Texture2D TexIchu()
        {
            var t = new Texture2D(24, 64, TextureFormat.RGBA32, true);
            Color punta = C(0.90f, 0.83f, 0.62f);
            Color[,] bandas = {
                { C(0.36f, 0.42f, 0.26f), C(0.46f, 0.50f, 0.32f) },  // verde apagado (nada saturado)
                { C(0.43f, 0.45f, 0.22f), C(0.56f, 0.54f, 0.30f) },  // oliva
                { C(0.70f, 0.61f, 0.37f), C(0.84f, 0.73f, 0.46f) } }; // pajizo
            for (int x = 0; x < 24; x++)
            {
                int bd = x / 8;
                var b = Color.Lerp(bandas[bd, 0], bandas[bd, 1], (x % 8) / 7f);
                for (int y = 0; y < 64; y++)
                {
                    float v = y / 63f;
                    var c = Color.Lerp(b * 0.55f, b, Mathf.SmoothStep(0f, 1f, v / 0.35f));
                    c = Color.Lerp(c, punta, Mathf.SmoothStep(0f, 1f, (v - 0.6f) / 0.4f) * 0.55f);
                    c.a = 1f; t.SetPixel(x, y, c);
                }
            }
            t.Apply(); return t;
        }

        /// Corteza de queñual: vetas marrón rojizo, grietas oscuras y placas anaranjadas que se descascaran.
        static Texture2D TexCorteza()
        {
            const int W = 128, H = 256;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
            Color oscuro = C(0.27f, 0.13f, 0.08f), rojizo = C(0.53f, 0.26f, 0.15f), placa = C(0.76f, 0.46f, 0.29f);
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    float u = x / (float)W, v = y / (float)H;
                    float veta = Ruido(u, v, 3.2f, 3f, 11f);
                    float fino = Ruido(u, v, 9f, 14f, 47f);
                    float pl = Ruido(u, v, 2f, 5f, 83f);
                    var c = Color.Lerp(oscuro, rojizo, Mathf.SmoothStep(0.25f, 0.65f, veta * 0.75f + fino * 0.25f));
                    if (pl > 0.6f) c = Color.Lerp(c, placa, Mathf.SmoothStep(0.6f, 0.7f, pl) * (0.8f + 0.2f * fino));
                    else if (pl > 0.56f) c *= 0.7f; // borde de la placa
                    c.a = 1f; t.SetPixel(x, y, c);
                }
            t.Apply(); return t;
        }

        /// Hojitas pequeñas (folíolos) en racimo, verde oscuro grisáceo con envés claro. Alfa recortado.
        /// Dos mitades: izquierda más oscura, derecha algo más oliva (cada racimo usa una).
        static Texture2D TexHojas()
        {
            const int S = 128, W = S * 2;
            var t = new Texture2D(W, S, TextureFormat.RGBA32, true);
            var px = new Color[W * S];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.26f, 0.33f, 0.22f, 0f);
            var r = new System.Random(91);
            Color enves = C(0.55f, 0.60f, 0.48f);
            for (int k = 0; k < 150; k++)
            {
                int mitad = k < 75 ? 0 : 1;
                Color a = mitad == 0 ? C(0.18f, 0.28f, 0.17f) : C(0.26f, 0.33f, 0.19f);
                Color b = mitad == 0 ? C(0.32f, 0.41f, 0.28f) : C(0.42f, 0.46f, 0.29f);
                float cx = mitad * S + P.Rf(r, 12f, S - 12f), cy = P.Rf(r, 12f, S - 12f);
                float la = P.Rf(r, 6f, 9f), an = P.Rf(r, 2.4f, 3.6f), rot = P.Rf(r, 0f, Mathf.PI);
                var col = Color.Lerp(a, b, (float)r.NextDouble());
                if (r.NextDouble() < 0.15) col = Color.Lerp(col, enves, 0.6f);
                float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
                for (int x = (int)(cx - la - 1); x <= cx + la + 1; x++)
                    for (int y = (int)(cy - la - 1); y <= cy + la + 1; y++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float lx = dx * cs + dy * sn, ly = -dx * sn + dy * cs;
                        float e = (lx * lx) / (la * la) + (ly * ly) / (an * an);
                        if (e > 1f) continue;
                        var c = col * (0.85f + 0.15f * (1f - e)); c.a = 1f;
                        px[y * W + x] = c;
                    }
            }
            t.SetPixels(px); t.Apply(); return t;
        }

        /// Ruido periódico en u y v (la textura se repite sin costuras).
        static float Ruido(float u, float v, float fu, float fv, float off)
        {
            float N(float vv)
            {
                float ang = u * Mathf.PI * 2f, rr = fu * 0.16f;
                return Mathf.PerlinNoise(off + Mathf.Cos(ang) * rr, vv * fv + Mathf.Sin(ang) * rr);
            }
            return N(v) * (1f - v) + N(v - 1f) * v;
        }

        // ------------------------------------------------------------------ guardar recursos
        static Texture2D Textura(string nombre, Texture2D tex, bool alfa, TextureWrapMode wrap)
        {
            string ruta = DIR + "/" + nombre + ".png";
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = alfa;
            imp.mipMapsPreserveCoverage = alfa;
            imp.alphaTestReferenceValue = 0.5f;
            imp.wrapMode = wrap;
            imp.filterMode = FilterMode.Bilinear;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        static Material Mat(string nombre, Texture2D tex, float liso, bool recorte, bool dosCaras)
        {
            string ruta = DIR + "/" + nombre + ".mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(sh) { name = nombre }; AssetDatabase.CreateAsset(m, ruta); }
            else m.shader = sh;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", liso);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetFloat("_Cull", dosCaras ? 0f : 2f);
            m.doubleSidedGI = dosCaras;
            m.SetFloat("_AlphaClip", recorte ? 1f : 0f);
            m.SetFloat("_Cutoff", 0.5f);
            if (recorte) { m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; }
            else { m.DisableKeyword("_ALPHATEST_ON"); m.renderQueue = -1; }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Mesh GuardarMalla(Mesh nueva, string nombre)
        {
            string ruta = DIR + "/" + nombre + ".asset";
            var vieja = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (vieja == null) { AssetDatabase.CreateAsset(nueva, ruta); return nueva; }
            vieja.Clear();
            EditorUtility.CopySerialized(nueva, vieja);
            Object.DestroyImmediate(nueva);
            EditorUtility.SetDirty(vieja);
            return vieja;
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
