using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Ambiente;
using F = Guardianes.EditorTools.ArmarFaunaPuna;
using L = Guardianes.EditorTools.AmbientarLaderas;
using G = Guardianes.EditorTools.AmbientarGlaciar;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Fauna de las zonas altas (la Puna ya tiene la suya):
    ///  - Zona 2 Laderas: vicuñas en la parte baja del valle, vizcachas sobre las rocas del canchal y cóndores.
    ///  - Zona 3 Glaciar: vizcachas en las rocas de la morrena baja y cóndores más altos.
    /// Mismos modelos de primitivas que la Puna. Se regenera borrando "=== FAUNA (generado) ===".
    /// </summary>
    public static class ArmarFaunaAltura
    {
        const string RAIZ = "=== FAUNA (generado) ===";

        [MenuItem("Guardianes/Ambientación/★ Fauna de Laderas y Glaciar (escena actual)", priority = 12)]
        public static void Armar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            bool laderas = GameObject.Find(L.RAIZ) != null, glaciar = GameObject.Find(G.RAIZ) != null;
            var t = Terrain.activeTerrain;
            if ((!laderas && !glaciar) || t == null)
            {
                EditorUtility.DisplayDialog("Fauna", "Abre Zona2_Laderas o Zona3_Glaciar (ya armadas).", "OK");
                return;
            }
            var viejo = GameObject.Find(RAIZ); if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);

            var mCanela = F.Mat("Vicuna_Canela", new Color(0.76f, 0.50f, 0.28f));
            var mBlanco = F.Mat("Vicuna_Blanco", new Color(0.93f, 0.90f, 0.84f));
            var mOscuro = F.Mat("Vicuna_Pezunas", new Color(0.18f, 0.14f, 0.12f));
            var mNegro = F.Mat("Condor_Negro", new Color(0.07f, 0.07f, 0.08f));
            var mCollar = F.Mat("Condor_Collar", new Color(0.95f, 0.95f, 0.93f));
            var mCabeza = F.Mat("Condor_Cabeza", new Color(0.55f, 0.36f, 0.34f));
            var mGris = F.Mat("Vizcacha_Gris", new Color(0.56f, 0.53f, 0.48f));
            var mCrema = F.Mat("Vizcacha_Crema", new Color(0.80f, 0.74f, 0.62f));
            var mPunta = F.Mat("Vizcacha_Cola", new Color(0.12f, 0.10f, 0.09f));

            var sendero = laderas ? L.SENDERO : G.SENDERO;
            var r = new System.Random(laderas ? 202 : 303);
            int nV = 0, nZ = 0;

            // ---------- vicuñas (solo Laderas, en la parte baja: más arriba no hay pasto)
            if (laderas)
            {
                var gV = new GameObject("Vicunas").transform; gV.SetParent(raiz.transform);
                var centros = new List<Vector2>();
                for (int k = 0; k < 400 && centros.Count < 2; k++)
                {
                    var c = new Vector2(Rf(r, -330, 330), Rf(r, -430, -230));
                    float ds = Dist(c, sendero);
                    if (ds < 40f || ds > 120f || Pend(t, c) > 16f) continue;
                    if (centros.Count > 0 && Vector2.Distance(c, centros[0]) < 120f) continue;
                    centros.Add(c);
                }
                foreach (var c in centros)
                {
                    int cant = 3 + r.Next(3);
                    for (int i = 0; i < cant; i++)
                    {
                        var p = c + new Vector2(Rf(r, -14, 14), Rf(r, -14, 14));
                        if (Pend(t, p) > 22f) continue;
                        var v = F.Vicuna(gV, "Vicuna_" + (++nV), mCanela, mBlanco, mOscuro, Rf(r, 0.9f, 1.1f));
                        v.transform.position = Suelo(t, p);
                        v.transform.rotation = Quaternion.Euler(0, Rf(r, 0, 360), 0);
                        v.GetComponent<Vicuna>().radio = 18f;
                    }
                }
            }

            // ---------- vizcachas sobre rocas grandes, visibles desde el sendero
            var gZ = new GameObject("Vizcachas").transform; gZ.SetParent(raiz.transform);
            var rocasRaiz = GameObject.Find(laderas ? L.RAIZ : G.RAIZ).transform.Find(laderas ? "Rocas_Canchal" : "Rocas");
            var candidatas = new List<Renderer>();
            if (rocasRaiz != null)
                foreach (Transform roca in rocasRaiz)
                {
                    var rr = roca.GetComponent<Renderer>();
                    if (rr == null || roca.localScale.x < 1.3f) continue;
                    var p = new Vector2(roca.position.x, roca.position.z);
                    float ds = Dist(p, sendero);
                    if (ds < 12f || ds > 45f) continue;
                    if (glaciar && p.y > 150f) continue;              // solo la morrena baja, no sobre el hielo
                    candidatas.Add(rr);
                }
            // repartidas a lo largo del recorrido
            candidatas.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z));
            int quiere = laderas ? 7 : 4;
            var usadas = new List<Vector3>();
            for (int i = 0; i < candidatas.Count && nZ < quiere; i++)
            {
                int idx = (int)((i + 0.5f) * candidatas.Count / (float)Mathf.Max(1, quiere * 3));
                var rr = candidatas[Mathf.Min(idx * 3 % candidatas.Count, candidatas.Count - 1)];
                bool cerca = false; foreach (var u in usadas) if ((u - rr.transform.position).sqrMagnitude < 40f * 40f) cerca = true;
                if (cerca) { rr = candidatas[i]; cerca = false; foreach (var u in usadas) if ((u - rr.transform.position).sqrMagnitude < 40f * 40f) cerca = true; }
                if (cerca) continue;
                usadas.Add(rr.transform.position);
                var b = rr.bounds;
                var z = Vizcacha(gZ, "Vizcacha_" + (++nZ), mGris, mCrema, mPunta);
                z.transform.position = new Vector3(b.center.x, b.max.y - 0.08f, b.center.z);
                var hacia = Cercano(new Vector2(b.center.x, b.center.z), sendero) - new Vector2(b.center.x, b.center.z);
                z.transform.rotation = Quaternion.LookRotation(new Vector3(hacia.x, 0, hacia.y)) * Quaternion.Euler(0, Rf(r, -60, 60), 0);
            }

            // ---------- cóndores sobre el valle / la cumbre
            var gC = new GameObject("Condores").transform; gC.SetParent(raiz.transform);
            Vector2[] vuelos = laderas ? new[] { new Vector2(40, -120), new Vector2(-60, 200) } : new[] { new Vector2(0, 150), new Vector2(-180, -60) };
            for (int i = 0; i < vuelos.Length; i++)
            {
                var co = F.Condor(gC, "Condor_" + (i + 1), mNegro, mCollar, mCabeza);
                var cc = co.GetComponent<Condor>();
                cc.centro = Suelo(t, vuelos[i]);
                cc.radio = 95f + i * 30f; cc.altura = (glaciar ? 70f : 50f) + i * 15f;
                cc.velAngular = i == 0 ? 0.10f : -0.085f; cc.desfase = i * 2.3f;
                co.transform.position = cc.centro + new Vector3(cc.radio, cc.altura, 0);
            }

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
            string msg = escena.name + ": " + (laderas ? nV + " vicuñas, " : "") + nZ + " vizcachas y " + vuelos.Length + " cóndores.";
            Debug.Log("[Fauna] " + msg);
            EditorUtility.DisplayDialog("Fauna", msg, "OK");
        }

        // ------------------------------------------------------------------ vizcacha (~45 cm sentada)
        static GameObject Vizcacha(Transform padre, string nombre, Material gris, Material crema, Material punta)
        {
            var go = new GameObject(nombre); go.transform.SetParent(padre);
            var cuerpo = new GameObject("Cuerpo").transform; cuerpo.SetParent(go.transform, false);
            cuerpo.localPosition = new Vector3(0, 0, -0.08f);   // pivote atrás: al erguirse se para sobre las patas
            F.Pieza(cuerpo, PrimitiveType.Sphere, "Lomo", new Vector3(0, 0.16f, 0.06f), new Vector3(-25, 0, 0), new Vector3(0.24f, 0.26f, 0.34f), gris);
            F.Pieza(cuerpo, PrimitiveType.Sphere, "Pecho", new Vector3(0, 0.14f, 0.15f), Vector3.zero, new Vector3(0.17f, 0.2f, 0.14f), crema);
            F.Pieza(cuerpo, PrimitiveType.Sphere, "Anca_I", new Vector3(-0.08f, 0.08f, 0f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.18f), gris);
            F.Pieza(cuerpo, PrimitiveType.Sphere, "Anca_D", new Vector3(0.08f, 0.08f, 0f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.18f), gris);
            F.Pieza(cuerpo, PrimitiveType.Capsule, "Mano_I", new Vector3(-0.04f, 0.04f, 0.2f), new Vector3(70, 0, 0), new Vector3(0.035f, 0.04f, 0.035f), crema);
            F.Pieza(cuerpo, PrimitiveType.Capsule, "Mano_D", new Vector3(0.04f, 0.04f, 0.2f), new Vector3(70, 0, 0), new Vector3(0.035f, 0.04f, 0.035f), crema);

            var cabeza = new GameObject("Cabeza").transform; cabeza.SetParent(cuerpo, false); cabeza.localPosition = new Vector3(0, 0.3f, 0.16f);
            F.Pieza(cabeza, PrimitiveType.Sphere, "Craneo", Vector3.zero, Vector3.zero, new Vector3(0.13f, 0.12f, 0.15f), gris);
            F.Pieza(cabeza, PrimitiveType.Sphere, "Hocico", new Vector3(0, -0.015f, 0.07f), Vector3.zero, new Vector3(0.08f, 0.07f, 0.07f), crema);
            F.Pieza(cabeza, PrimitiveType.Sphere, "Nariz", new Vector3(0, 0f, 0.105f), Vector3.zero, Vector3.one * 0.02f, punta);
            F.Pieza(cabeza, PrimitiveType.Sphere, "Ojo_I", new Vector3(-0.05f, 0.02f, 0.045f), Vector3.zero, Vector3.one * 0.025f, punta);
            F.Pieza(cabeza, PrimitiveType.Sphere, "Ojo_D", new Vector3(0.05f, 0.02f, 0.045f), Vector3.zero, Vector3.one * 0.025f, punta);
            Transform Oreja(string n, float lado)
            {
                var piv = new GameObject(n).transform; piv.SetParent(cabeza, false); piv.localPosition = new Vector3(0.035f * lado, 0.05f, -0.02f);
                F.Pieza(piv, PrimitiveType.Capsule, "Oreja", new Vector3(0, 0.07f, 0), Vector3.zero, new Vector3(0.035f, 0.07f, 0.02f), gris);
                return piv;
            }
            var oI = Oreja("Oreja_I", -1f); var oD = Oreja("Oreja_D", 1f);

            // cola larga y enroscada hacia arriba con punta oscura (rasgo típico)
            var cola = new GameObject("Cola").transform; cola.SetParent(cuerpo, false); cola.localPosition = new Vector3(0, 0.1f, -0.15f);
            F.Pieza(cola, PrimitiveType.Capsule, "Tramo1", new Vector3(0, -0.04f, -0.05f), new Vector3(100, 0, 0), new Vector3(0.05f, 0.07f, 0.05f), gris);
            F.Pieza(cola, PrimitiveType.Capsule, "Tramo2", new Vector3(0, 0.0f, -0.13f), new Vector3(30, 0, 0), new Vector3(0.05f, 0.06f, 0.05f), gris);
            F.Pieza(cola, PrimitiveType.Sphere, "Punta", new Vector3(0, 0.06f, -0.15f), Vector3.zero, new Vector3(0.06f, 0.08f, 0.06f), punta);

            var v = go.AddComponent<Vizcacha>();
            v.cuerpo = cuerpo; v.cabeza = cabeza; v.orejaI = oI; v.orejaD = oD; v.cola = cola;
            go.transform.localScale = Vector3.one * 1.35f;   // un poco más grande para que se lea desde el sendero
            return go;
        }

        // ------------------------------------------------------------------ utilidades
        static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static Vector3 Suelo(Terrain t, Vector2 p) => new Vector3(p.x, t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y, p.y);

        static float Pend(Terrain t, Vector2 p)
        {
            var td = t.terrainData; var o = t.transform.position;
            return td.GetSteepness((p.x - o.x) / td.size.x, (p.y - o.z) / td.size.z);
        }

        static Vector2 Cercano(Vector2 p, Vector2[] s)
        {
            Vector2 mejor = s[0]; float dm = float.MaxValue;
            for (int i = 0; i < s.Length - 1; i++)
            {
                Vector2 a = s[i], ab = s[i + 1] - a;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                var q = a + ab * k; float d = (q - p).sqrMagnitude;
                if (d < dm) { dm = d; mejor = q; }
            }
            return mejor;
        }

        static float Dist(Vector2 p, Vector2[] s) => Vector2.Distance(p, Cercano(p, s));
    }
}
