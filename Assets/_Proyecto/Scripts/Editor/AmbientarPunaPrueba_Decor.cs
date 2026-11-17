using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Vegetación, rocas, bofedal y mirador de la propuesta aprobada (zonas V1, R1+Q1, Q3, V3, R2+Q2, R3-R5, B, V4, M)
    /// y sustitución 1:1 de los elementos de Holotna de Carlos_ArtTest. Todo bajo RAIZ; nombres «Decor_*».
    /// </summary>
    public static partial class AmbientarPunaPrueba
    {
        // ------------------------------------------------------------------ recursos (todos versionados en Git)
        const string PA = "Assets/_Proyecto/Ambientacion/";
        static Mesh M(string p) { var m = AssetDatabase.LoadAssetAtPath<Mesh>(PA + p); if (m == null) throw new System.Exception("Falta " + p); return m; }
        static Material Mt(string p) { var m = AssetDatabase.LoadAssetAtPath<Material>(PA + p); if (m == null) throw new System.Exception("Falta " + p); return m; }

        class Recursos
        {
            public Mesh[] ichu, quenual; public Mesh cojin, disco;
            public Material ichuProto, ichuDorado, ichuPaja, ichuVerdoso, corteza, hojas, cojinMat, agua;
            public Recursos()
            {
                ichu = Enumerable.Range(0, 4).Select(i => M("PruebaArte/Ichu_Proto_" + i + ".asset")).ToArray();
                quenual = Enumerable.Range(0, 4).Select(i => M("PruebaArte/Quenual_Proto_" + i + ".asset")).ToArray();
                cojin = M("Laderas/Mallas/Malla_Cojin.asset"); disco = M("Puna/Mallas/Malla_Laguna.asset");
                ichuProto = Mt("PruebaArte/Ichu_Proto.mat"); ichuDorado = Mt("Puna/Ichu_Dorado.mat"); ichuPaja = Mt("Puna/Ichu_Paja.mat"); ichuVerdoso = Mt("Puna/Ichu_Verdoso.mat");
                corteza = Mt("PruebaArte/Quenua_Proto_Corteza.mat"); hojas = Mt("PruebaArte/Quenua_Proto_Hojas.mat");
                cojinMat = Mt("Laderas/Planta_Cojin.mat");
                agua = Mt("PruebaArte/AguaGlaciar/Materiales/Laguna_Turquesa.mat");
            }
        }

        // ------------------------------------------------------------------ reglas de colocación
        enum Col { Ninguno, Capsula, Convexo }

        class Ctx
        {
            public System.Random r;
            public Vector2 lago; public float radioLago;
            public readonly List<Vector2> hitos = new List<Vector2>(), residuos = new List<Vector2>();
            public readonly List<Bounds> acopios = new List<Bounds>(), existentes = new List<Bounds>();
            public readonly List<(Vector3 a, Vector3 b)> vistas = new List<(Vector3, Vector3)>();
            public readonly List<(Vector2 p, float r)> altos = new List<(Vector2, float)>();     // lo nuevo que ya ocupa sitio
            public readonly List<(Vector2 c, float r, int tipo)> manchas = new List<(Vector2, float, int)>(); // para pintar el suelo
            public float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);
            public int Ri(int n) => r.Next(n);
        }

        static Ctx Contexto(Scene esc, HashSet<GameObject> ignorar)
        {
            var c = new Ctx { r = new System.Random(4400) };
            var agua = CrearPruebaArteHolotna.BuscarRaiz(esc, MejorarAguaGlaciarPrueba.RAIZ);
            var lag = agua != null ? agua.transform.Find("Laguna_Turquesa") : null;
            c.lago = lag != null ? new Vector2(lag.position.x, lag.position.z) : new Vector2(-91f, 63f);
            c.radioLago = 63f;
            var rec = CrearPruebaArteHolotna.BuscarRaiz(esc, "=== RECORRIDO (generado) ===");
            var borde = rec != null ? rec.transform.Find("Borde_Laguna") : null;
            if (borde != null) { float m = 0f; foreach (Transform b in borde) m = Mathf.Max(m, Vector2.Distance(new Vector2(b.position.x, b.position.z), c.lago)); if (m > 0f) c.radioLago = m; }
            foreach (var h in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None)) c.hitos.Add(XZ(h.transform.position));
            foreach (var r in Object.FindObjectsByType<Residuo>(FindObjectsSortMode.None)) c.residuos.Add(XZ(r.transform.position));
            foreach (var e in Object.FindObjectsByType<EstacionAcopio>(FindObjectsSortMode.None))
            {
                var rs = e.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); b.Expand(new Vector3(6f, 0f, 6f)); c.acopios.Add(b);
            }
            foreach (var root in esc.GetRootGameObjects())
            {
                if (root.name == RAIZ) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r.GetComponentInParent<Terrain>() != null) continue;
                    bool ign = false; for (var t = r.transform; t != null; t = t.parent) if (ignorar.Contains(t.gameObject)) { ign = true; break; }
                    if (ign) continue;
                    var b = r.bounds; if (b.size.x > 25f || b.size.z > 25f) continue;
                    c.existentes.Add(b);
                }
            }
            var cam = Camera.main; var gj = Object.FindFirstObjectByType<Jugador.GuardianJugador>();
            var cumbres = new[] { new Vector3(-26f, 840f, 1796f), new Vector3(-935f, 420f, 1844f) };
            if (cam != null)
            {
                foreach (var h in c.hitos) c.vistas.Add((cam.transform.position, new Vector3(h.x, Alto(h.x, h.y) + 1.2f, h.y)));
                if (gj != null) c.vistas.Add((cam.transform.position, gj.transform.position + Vector3.up));
                foreach (var cu in cumbres) c.vistas.Add((cam.transform.position, cu));
            }
            // de cada hito al siguiente (lo que se ve al llegar) y del mirador a las cumbres
            var orden = Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None).OrderBy(h => h.name).ToArray();
            for (int i = 0; i + 1 < orden.Length; i++) c.vistas.Add((orden[i].transform.position + Vector3.up * 2.7f, orden[i + 1].transform.position + Vector3.up * 1.2f));
            var mir = orden.FirstOrDefault(h => h.name.StartsWith("Hito_7"));
            if (mir != null) foreach (var cu in cumbres) c.vistas.Add((mir.transform.position + Vector3.up * 2.7f, cu));
            return c;
        }

        static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

        /// ¿Se puede poner algo de radio «rad» y altura «alto» en p? (agua solo si se pide)
        static bool Libre(Ctx c, Vector2 p, float rad, float alto, bool enSendero = false, bool cercaHito = false)
        {
            if (Mathf.Abs(p.x) > 480f || Mathf.Abs(p.y) > 480f) return false;
            if (!enSendero && CrearPruebaArteHolotna.DistSendero(p) < 4f + rad) return false;
            float dh = alto > 1.2f ? 12f : 4f;
            if (!cercaHito) foreach (var h in c.hitos) if (Vector2.Distance(h, p) < dh + rad) return false;
            foreach (var q in c.residuos) if (Vector2.Distance(q, p) < 2.5f + rad) return false;
            foreach (var b in c.acopios) if (p.x > b.min.x - rad && p.x < b.max.x + rad && p.y > b.min.z - rad && p.y < b.max.z + rad) return false;
            if (Vector2.Distance(p, c.lago) < c.radioLago + 2f + rad) return false;
            foreach (var b in c.existentes)
                if (p.x > b.min.x - rad && p.x < b.max.x + rad && p.y > b.min.z - rad && p.y < b.max.z + rad) return false;
            var n = Terrain.activeTerrain.terrainData.GetInterpolatedNormal((p.x + 500f) / 1000f, (p.y + 500f) / 1000f);
            if (n.y < (alto > 1.2f ? 0.88f : 0.78f)) return false;
            if (alto > 0.9f)
            {
                var caja = new Bounds(new Vector3(p.x, Alto(p.x, p.y) + alto * 0.6f, p.y), new Vector3(rad * 3f, alto * 1.2f, rad * 3f));   // margen: la pieza real va inclinada
                foreach (var (a, b) in c.vistas)
                {
                    var d = b - a; float L = d.magnitude;
                    if (caja.IntersectRay(new Ray(a, d / L), out float t) && t < L - 1f) return false;
                }
            }
            return true;
        }

        static bool LejosDeAltos(Ctx c, Vector2 p, float rad)
        {
            foreach (var (q, r) in c.altos) if (Vector2.Distance(p, q) < rad + r) return false;
            return true;
        }

        // ------------------------------------------------------------------ piezas
        static Transform Grupo(Transform padre, string n) { var t = new GameObject(n).transform; t.SetParent(padre, false); return t; }

        static GameObject Pieza(Transform padre, string nombre, Mesh malla, Material[] mats, Vector2 p, float rotY, Vector3 escala, float hundir, float inclinar, Col col)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            Asentar(go.transform, p, rotY, escala, hundir, inclinar);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            Colisionador(go, malla, escala, col);
            go.isStatic = true;
            return go;
        }

        static void Asentar(Transform t, Vector2 p, float rotY, Vector3 escala, float hundir, float inclinar)
        {
            var n = Terrain.activeTerrain.terrainData.GetInterpolatedNormal((p.x + 500f) / 1000f, (p.y + 500f) / 1000f);
            t.position = new Vector3(p.x, Alto(p.x, p.y) - hundir, p.y);
            t.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, inclinar)) * Quaternion.Euler(0f, rotY, 0f);
            t.localScale = escala;
        }

        static void Colisionador(GameObject go, Mesh malla, Vector3 escala, Col col)
        {
            if (col == Col.Capsula)
            {
                var cc = go.AddComponent<CapsuleCollider>();
                cc.radius = 0.35f; cc.height = 3f; cc.center = new Vector3(0f, 1.5f, 0f);
            }
            else if (col == Col.Convexo) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = malla; mc.convex = true; }
        }

        // ------------------------------------------------------------------ distribución natural
        /// Puntos en una elipse (centro, radios, ángulo) con densidad que cae hacia el borde y ruido; separados minDist.
        static List<Vector2> Puntos(Ctx c, Vector2 centro, float rx, float rz, float ang, int n, float minDist, float caida = 1.6f, int intentos = 60)
        {
            var res = new List<Vector2>();
            float s = Mathf.Sin(ang * Mathf.Deg2Rad), co = Mathf.Cos(ang * Mathf.Deg2Rad);
            float semilla = c.Rf(0f, 100f);
            for (int k = 0; k < n * intentos && res.Count < n; k++)
            {
                float u = c.Rf(-1f, 1f), v = c.Rf(-1f, 1f); float d2 = u * u + v * v; if (d2 > 1f) continue;
                float prob = Mathf.Exp(-d2 * caida) * (0.45f + 0.75f * Mathf.PerlinNoise(semilla + u * 2.3f, semilla + v * 2.3f));
                if (c.r.NextDouble() > prob) continue;
                var lp = new Vector2(u * rx, v * rz);
                var p = centro + new Vector2(lp.x * co - lp.y * s, lp.x * s + lp.y * co);
                bool ok = true; foreach (var q in res) if ((q - p).sqrMagnitude < minDist * minDist) { ok = false; break; }
                if (ok) res.Add(p);
            }
            return res;
        }

        static float Centralidad(Vector2 p, Vector2 c, float r) => Mathf.Clamp01(1f - Vector2.Distance(p, c) / r);

        static int ichuN, quenN, rocaN, cojinN, aguaN;

        /// Pajonal: varios núcleos y matas alrededor de cada uno (más altas y juntas en el centro).
        static int Pajonal(Ctx c, Recursos R, Transform g, Vector2 centro, float rx, float rz, float ang, int nucleos, int porNucleo, float tono = 0f, float dispersas = 0.25f)
        {
            int n0 = ichuN;
            foreach (var nu in Puntos(c, centro, rx, rz, ang, nucleos, 6f))
            {
                float rn = c.Rf(2.2f, 4.2f);
                int m = Mathf.Max(4, Mathf.RoundToInt(porNucleo * 1.5f * c.Rf(0.7f, 1.3f)));
                c.manchas.Add((nu, rn * 1.6f, 3));
                foreach (var p in Puntos(c, nu, rn, rn * c.Rf(0.6f, 1f), c.Rf(0f, 180f), m, 1.05f, 1.0f))
                    Mata(c, R, g, p, 0.55f + 0.75f * Centralidad(p, nu, rn), tono);
            }
            foreach (var p in Puntos(c, centro, rx * 1.25f, rz * 1.25f, ang, Mathf.RoundToInt(nucleos * porNucleo * dispersas), 3f, 0.4f))
                Mata(c, R, g, p, c.Rf(0.45f, 0.8f), tono);
            return ichuN - n0;
        }

        static void Mata(Ctx c, Recursos R, Transform g, Vector2 p, float tam, float tono)
        {
            float s = (0.85f + 0.9f * tam) * c.Rf(0.85f, 1.15f);       // 0,8–1,6 m de alto: macollo de ichu real
            float altoMata = s * 1.4f * 0.76f;
            if (!Libre(c, p, 0.6f * s, altoMata) || !LejosDeAltos(c, p, 0.5f)) return;
            Material m;
            double t = c.r.NextDouble();
            if (t < tono) m = R.ichuVerdoso; else if (t < 0.45) m = R.ichuProto; else if (t < 0.8) m = R.ichuDorado; else m = R.ichuPaja;
            Pieza(g, "Decor_Pajonal_" + (ichuN++), R.ichu[c.Ri(4)], new[] { m }, p, c.Rf(0f, 360f), new Vector3(s * 0.9f, s * c.Rf(1.1f, 1.4f), s * 0.9f), 0.05f, 0.5f, Col.Ninguno);
        }

        static void Quenual(Ctx c, Recursos R, Transform g, Vector2 p, float s)
        {
            var go = Pieza(g, "Decor_Arbolito_" + (quenN++), R.quenual[c.Ri(4)], new[] { R.corteza, R.hojas }, p, c.Rf(0f, 360f), Vector3.one * s, 0.08f, 0.15f, Col.Capsula);
            c.altos.Add((p, 2.2f * s));
        }

        static void Cojin(Ctx c, Recursos R, Transform g, Vector2 p, float s)
        {
            if (!Libre(c, p, 0.8f * s, 0.4f, cercaHito: false) || !LejosDeAltos(c, p, 0.3f)) return;
            Pieza(g, "Decor_Cojin_" + (cojinN++), R.cojin, new[] { R.cojinMat }, p, c.Rf(0f, 360f), new Vector3(s * 1.3f, s * 0.55f, s * 1.25f), 0.02f, 0.8f, Col.Ninguno);
        }

        static void Piedra(Ctx c, Recursos R, Transform g, Vector2 p, float s, bool enSendero = false)
        {
            if (!enSendero && (!Libre(c, p, 0.4f * s, 0.4f) || !LejosDeAltos(c, p, 0.2f))) return;
            var (m, sk, incl) = ElegirK("Decor_Piedra", s * c.Rf(0.9f, 1.3f), s * c.Rf(0.3f, 0.7f), false, c.r);
            RocaKenney(g, "Decor_Piedra_" + (rocaN++), m, p, c.Rf(0f, 360f), sk, incl, c.r.NextDouble() < 0.18);
        }

        /// Afloramiento: piezas grandes (Kenney, con collider), medianas propias y pedregal. «escala» ≈ altura del pináculo mayor.
        static bool Afloramiento(Ctx c, Recursos R, Transform g, Vector2 centro, float altoMax, int grandes, int medianas, int pedregal, int arbolitos)
        {
            // buscar el sitio libre más cercano al centro previsto (hasta 18 m)
            Vector2 sitio = centro; bool hallado = false;
            for (int k = 0; k < 400 && !hallado; k++)
            {
                var p = centro + Random2(c) * (k * 0.045f);
                if (Libre(c, p, 4.5f, altoMax) && LejosDeAltos(c, p, 6f)) { sitio = p; hallado = true; }
            }
            if (!hallado) return false;
            // todo con modelos Kenney (escala uniforme). R1 y R2 (≥ 3,5 m): masa alta stone_tallA; el resto, losas medianas.
            bool grupoAlto = altoMax >= 3.5f;
            {
                var (m, sk, incl) = ElegirK("Decor_Penasco", altoMax * 1.25f, altoMax, grupoAlto, c.r);
                RocaKenney(g, "Decor_Penasco_" + (rocaN++), m, sitio, c.Rf(0f, 360f), sk, incl, false);
            }
            var tall = new[] { "rock_tallA", "rock_tallE", "stone_tallB" };
            for (int i = 1; i < grandes + 1; i++)
            {
                var m = tall[c.Ri(3)];
                float s = altoMax * c.Rf(0.4f, 0.65f) / K(m).tam.y;
                var p = sitio + Random2(c) * c.Rf(2.6f, 4.2f);
                RocaKenney(g, "Decor_Pinaculo_" + (rocaN++), m, p, c.Rf(0f, 360f), s, 0.2f, false);
            }
            for (int i = 0; i < medianas; i++)
            {
                var p = sitio + Random2(c) * c.Rf(2.5f, 5.5f);
                if (c.r.NextDouble() < 0.4)
                    RocaKenney(g, "Decor_Losa_" + (rocaN++), c.r.NextDouble() < 0.5 ? "rock_largeC" : "rock_largeE", p, c.Rf(0f, 360f), c.Rf(2f, 3f), 0.6f, false);
                else
                {
                    float s = c.Rf(1.2f, 2.2f);
                    var (m, sk, incl) = ElegirK("Decor_Roca", s * 1.1f, s * c.Rf(0.45f, 0.75f), grupoAlto, c.r);
                    RocaKenney(g, "Decor_Roca_" + (rocaN++), m, p, c.Rf(0f, 360f), sk, incl, c.r.NextDouble() < 0.12);
                }
            }
            foreach (var p in Puntos(c, sitio, 8f, 6.5f, c.Rf(0f, 180f), pedregal, 0.8f, 0.6f))
                if (Vector2.Distance(p, sitio) > 2f) Piedra(c, R, g, p, c.Rf(0.25f, 0.6f), true);
            c.altos.Add((sitio, 5.5f));
            c.manchas.Add((sitio, 7f, 0));
            // arbolitos al reparo (lado norte, el del viento dominante es el sur)
            int puestos = 0;
            for (int k = 0; k < 200 && puestos < arbolitos; k++)
            {
                var p = sitio + new Vector2(c.Rf(-9f, 9f), c.Rf(4f, 11f));
                if (!Libre(c, p, 2.9f, 4.8f) || !LejosDeAltos(c, p, 1.8f)) continue;
                Quenual(c, R, g, p, c.Rf(0.8f, 1.15f)); puestos++;
            }
            return true;
        }

        static Vector2 Random2(Ctx c) { float a = c.Rf(0f, Mathf.PI * 2f); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }

        // ================================================================== ambientación completa
        public static string Ambientar()
        {
            var esc = EscenaPrueba();
            if (AssetDatabase.GetAssetPath(Terrain.activeTerrain.terrainData) != TD_COPIA) return "El terreno activo no es la copia; ejecuta antes PrepararTerreno.";
            var R = new Recursos();
            ichuN = quenN = rocaN = cojinN = aguaN = 0;

            // raíz propia: se vacía y se rehace (no se toca ninguna otra raíz salvo desactivar lo de Holotna sustituido)
            var raiz = CrearPruebaArteHolotna.BuscarRaiz(esc, RAIZ);
            if (raiz == null) { raiz = new GameObject(RAIZ); SceneManager.MoveGameObjectToScene(raiz, esc); Undo.RegisterCreatedObjectUndo(raiz, "Ambientar Puna"); }
            for (int i = raiz.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);

            var holotna = BuscarHolotna(esc);
            var ignorar = new HashSet<GameObject>(holotna.Select(h => h.go));
            var c = Contexto(esc, ignorar);
            var log = new List<string>();
            var t = raiz.transform;

            // ---- sustitución de Holotna (mismas posiciones)
            var gH = Grupo(t, "Sustitutos_Holotna");
            int sust = SustituirHolotna(c, R, gH, holotna);
            log.Add("Holotna sustituido: " + sust + " piezas (originales desactivadas)");

            // ---- rocas primero (fijan los sitios altos)
            var gR = Grupo(t, "Rocas");
            var gQ = Grupo(t, "Arbolitos");
            var formaciones = new (string n, Vector2 c, float alto, int g, int m, int p, int q)[]
            {
                ("R1+Q1", new Vector2(65f, -238f), 3.8f, 2, 4, 14, 4),
                ("R2+Q2", new Vector2(5f, -55f), 4.8f, 3, 5, 18, 2),
                ("R3", new Vector2(150f, 40f), 3.2f, 1, 4, 10, 0),
                ("R4", new Vector2(-160f, 0f), 2.6f, 1, 3, 9, 0),
                ("R5", new Vector2(-25f, 250f), 3f, 1, 4, 10, 0),
            };
            foreach (var f in formaciones)
            {
                var gf = Grupo(gR, "Afloramiento_" + f.n);
                int q0 = quenN; var gq = f.q > 0 ? Grupo(gQ, "Reparo_" + f.n) : gf;
                bool ok = Afloramiento(c, R, gf, f.c, f.alto, f.g, f.m, f.p, 0);
                if (ok && f.q > 0)
                {
                    // arbolitos al reparo de ESTE afloramiento
                    var sitio = c.altos[c.altos.Count - 1].p; int puestos = 0;
                    for (int k = 0; k < 300 && puestos < f.q; k++)
                    {
                        var p = sitio + new Vector2(c.Rf(-10f, 10f), c.Rf(5f, 12f));
                        if (!Libre(c, p, 2.9f, 4.8f) || !LejosDeAltos(c, p, 1.8f)) continue;
                        Quenual(c, R, gq, p, c.Rf(0.8f, 1.15f)); puestos++;
                    }
                }
                log.Add(f.n + (ok ? ": afloramiento + " + (quenN - q0) + " arbolitos" : ": SIN SITIO LIBRE"));
            }

            // ---- Q3: bosquecillo junto al Hito 5 (≥ 12 m del hito)
            {
                var gq = Grupo(gQ, "Bosquecillo_Q3"); int puestos = 0;
                foreach (var p in Puntos(c, new Vector2(198f, -228f), 13f, 10f, 30f, 14, 4.2f, 0.9f))
                {
                    if (puestos >= 6) break;
                    if (!Libre(c, p, 2.9f, 4.8f) || !LejosDeAltos(c, p, 1.8f)) continue;
                    Quenual(c, R, gq, p, c.Rf(0.75f, 1.2f)); puestos++;
                }
                var gs = Grupo(gq, "Sotobosque");
                Pajonal(c, R, gs, new Vector2(198f, -228f), 14f, 11f, 30f, 3, 4, 0.3f, 0.1f);
                foreach (var p in Puntos(c, new Vector2(194f, -232f), 12f, 9f, 0f, 6, 2f)) Piedra(c, R, gs, p, c.Rf(0.4f, 0.9f));
                log.Add("Q3: " + puestos + " arbolitos");
            }

            // ---- vegetación
            var gV = Grupo(t, "Pajonales");
            log.Add("V1: " + Pajonal(c, R, Grupo(gV, "V1_este"), new Vector2(172f, -272f), 14f, 16f, 20f, 4, 6) + " + " +
                    Pajonal(c, R, Grupo(gV, "V1_oeste"), new Vector2(104f, -282f), 12f, 14f, -15f, 3, 6) + " matas");
            // V3: manchas alargadas en la dirección del viento (≈35°)
            log.Add("V3: " + Pajonal(c, R, Grupo(gV, "V3a"), new Vector2(100f, -60f), 22f, 12f, 35f, 5, 6) + " + " +
                    Pajonal(c, R, Grupo(gV, "V3b"), new Vector2(30f, -25f), 18f, 10f, 35f, 4, 6) + " + " +
                    Pajonal(c, R, Grupo(gV, "V3c"), new Vector2(100f, 25f), 16f, 9f, 35f, 3, 5) + " matas");
            var gC = Grupo(t, "Cojines");
            foreach (var cc in new[] { new Vector2(92f, -52f), new Vector2(36f, -18f), new Vector2(104f, 20f) })
                foreach (var p in Puntos(c, cc, 6f, 5f, 0f, 4, 1.4f)) Cojin(c, R, gC, p, c.Rf(0.5f, 0.9f));
            // V4: subida al mirador, cada vez más ralo con la altura
            {
                var g4 = Grupo(gV, "V4"); int n0 = ichuN;
                foreach (var p in Puntos(c, new Vector2(45f, 250f), 26f, 45f, 0f, 40, 3.2f, 0.3f))
                {
                    float ralo = Mathf.InverseLerp(205f, 300f, p.y);           // 0 abajo → 1 arriba
                    if (c.r.NextDouble() < ralo * 0.75) continue;
                    if (c.r.NextDouble() < 0.22) Cojin(c, R, gC, p, c.Rf(0.45f, 0.8f));
                    else if (c.r.NextDouble() < 0.15) Piedra(c, R, g4, p, c.Rf(0.3f, 0.7f));
                    else Mata(c, R, g4, p, c.Rf(0.5f, 1f) * (1f - ralo * 0.4f), 0f);
                }
                log.Add("V4: " + (ichuN - n0) + " matas");
            }

            // ---- B: bofedal junto al Hito 4
            log.Add(Bofedal(c, R, Grupo(t, "Bofedal"), new Vector2(-38f, 128f)));

            // ---- M: mirador
            log.Add(Mirador(c, R, Grupo(t, "Mirador")));

            // ---- suelo (copia del terreno)
            log.Add(PintarTerreno(c));

            log.Add("Totales: " + ichuN + " matas de ichu, " + quenN + " arbolitos, " + cojinN + " cojines, " + rocaN + " rocas/piedras, " + aguaN + " ojos de agua");
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            AssetDatabase.SaveAssets();
            return string.Join("\n", log);
        }

        // ------------------------------------------------------------------ B: bofedal
        static string Bofedal(Ctx c, Recursos R, Transform g, Vector2 centro)
        {
            // centro húmedo: ojos de agua y colonias de cojines; anillo exterior: ichu verdoso
            var gA = Grupo(g, "Ojos_de_agua"); var gC = Grupo(g, "Cojines"); var gI = Grupo(g, "Pajonal_humedo");
            var ojos = new List<(Vector2 p, float r)>();
            foreach (var p in Puntos(c, centro, 24f, 14f, 20f, 14, 9f, 0.6f))
            {
                if (ojos.Count >= 6) break;
                float rad = c.Rf(2f, 4f);
                if (!Libre(c, p, rad + 1f, 0.2f) || !LejosDeAltos(c, p, rad)) continue;
                // a ras del suelo: se ve en los huecos y el terreno lo recorta de forma irregular
                float hmed = 0f; for (int k = 0; k < 8; k++) { var q = p + Random2(c) * rad * 0.7f; hmed += Alto(q.x, q.y); } hmed /= 8f;
                var go = new GameObject("Decor_OjoAgua_" + (aguaN++)); go.transform.SetParent(gA, false);
                go.transform.position = new Vector3(p.x, hmed + 0.04f, p.y);
                go.transform.rotation = Quaternion.Euler(0f, c.Rf(0f, 360f), 0f);
                float d = rad * 2f / R.disco.bounds.size.x; go.transform.localScale = new Vector3(d, 1f, d * c.Rf(0.6f, 0.9f));
                go.AddComponent<MeshFilter>().sharedMesh = R.disco; go.AddComponent<MeshRenderer>().sharedMaterial = R.agua; go.isStatic = true;
                ojos.Add((p, rad)); c.altos.Add((p, rad)); c.manchas.Add((p, rad * 2.2f, 2));
            }
            // colonias de cojines alrededor de los ojos y en el centro
            var colonias = ojos.Select(o => o.p + Random2(c) * (o.r + 2f)).ToList();
            colonias.AddRange(Puntos(c, centro, 18f, 10f, 20f, 3, 8f));
            foreach (var col in colonias)
                foreach (var p in Puntos(c, col, c.Rf(3f, 5f), c.Rf(2.5f, 4f), c.Rf(0f, 180f), c.Ri(5) + 6, 1.1f, 1f))
                    Cojin(c, R, gC, p, c.Rf(0.55f, 1.25f));
            int ich = Pajonal(c, R, gI, centro + new Vector2(6f, 8f), 30f, 19f, 20f, 5, 4, 0.75f, 0.35f);
            c.manchas.Add((centro, 24f, 1));
            return "B: " + ojos.Count + " ojos de agua, " + cojinN + " cojines (acumulado), " + ich + " matas de ichu húmedo";
        }

        // ------------------------------------------------------------------ M: mirador
        static string Mirador(Ctx c, Recursos R, Transform g)
        {
            var hito = new Vector2(9f, 321f);
            // base de piedra baja (≤ 0,6 m) en arco detrás del hito, sin tapar nada
            var gb = Grupo(g, "Base_Piedra"); int n = 0;
            for (float a = -110f; a <= 110f; a += c.Rf(22f, 32f))
            {
                var p = hito + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * c.Rf(5f, 6.5f);
                if (!Libre(c, p, 1.3f, 0.5f, cercaHito: true)) continue;   // radio de la laja Kenney (hasta 2,4 m de ancho)
                var (m, sk, incl) = ElegirK("Decor_LajaMirador", c.Rf(1.4f, 2f), 0.5f, false, c.r);
                RocaKenney(gb, "Decor_LajaMirador_" + (rocaN++), m, p, c.Rf(0f, 360f), sk, incl, false);
                n++;
            }
            // dos afloramientos a los lados que enmarcan la vista
            bool i1 = Afloramiento(c, R, Grupo(g, "Marco_oeste"), new Vector2(-25f, 335f), 2.8f, 1, 3, 8, 0);
            bool i2 = Afloramiento(c, R, Grupo(g, "Marco_este"), new Vector2(45f, 330f), 2.4f, 1, 3, 8, 0);
            foreach (var p in Puntos(c, hito + new Vector2(0f, 12f), 22f, 10f, 0f, 10, 3f, 0.6f)) Mata(c, R, g, p, c.Rf(0.45f, 0.75f), 0f);
            return "M: " + n + " lajas en la base, marcos " + (i1 ? "oeste ✓ " : "oeste ✗ ") + (i2 ? "este ✓" : "este ✗");
        }

        // ------------------------------------------------------------------ Holotna → recursos propios (mismas posiciones)
        class Hol { public GameObject go; public string tipo; public Bounds b; public bool col; public string grupo; }

        static List<Hol> BuscarHolotna(Scene esc)
        {
            var res = new List<Hol>();
            foreach (var root in esc.GetRootGameObjects())
            {
                if (root.name == RAIZ) continue;
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    var go = tr.gameObject;
                    if (!PrefabUtility.IsAnyPrefabInstanceRoot(go)) continue;
                    var origen = PrefabUtility.GetCorrespondingObjectFromOriginalSource(go);
                    var src = origen != null ? AssetDatabase.GetAssetPath(origen) : null;
                    if (string.IsNullOrEmpty(src) || !src.StartsWith("Assets/Holotna/")) continue;
                    var rs = go.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    string n = System.IO.Path.GetFileNameWithoutExtension(src);
                    string tipo = n.StartsWith("Rock") ? "roca" : n.StartsWith("Pebbles") ? "piedras" : n.StartsWith("Bush") ? "arbusto" :
                                  n.StartsWith("Grass") ? "pasto" : n.StartsWith("Flower") ? "flor" : n.StartsWith("Tree") ? "arbol" : "otro";
                    res.Add(new Hol { go = go, tipo = tipo, b = b, col = go.GetComponentInChildren<Collider>(true) != null, grupo = tr.parent != null ? tr.parent.name : root.name });
                }
            }
            return res;
        }

        static int SustituirHolotna(Ctx c, Recursos R, Transform g, List<Hol> lista)
        {
            int n = 0;
            var grupos = new Dictionary<string, Transform>();
            foreach (var h in lista)
            {
                if (!grupos.TryGetValue(h.grupo, out var gg)) { gg = Grupo(g, h.grupo); grupos[h.grupo] = gg; }
                var p = new Vector2(h.b.center.x, h.b.center.z);
                float ancho = Mathf.Max(h.b.size.x, h.b.size.z), alto = h.b.size.y;
                switch (h.tipo)
                {
                    case "roca":
                    {
                        var (m, sk, incl) = ElegirK("Decor_Roca", ancho, alto, false, c.r);
                        RocaKenney(gg, "Decor_Roca_" + (rocaN++), m, p, h.go.transform.eulerAngles.y, sk, incl, c.r.NextDouble() < 0.12);
                        break;
                    }
                    case "piedras":
                    {
                        int k = Mathf.Clamp(Mathf.RoundToInt(ancho * 2.5f), 2, 5);
                        for (int i = 0; i < k; i++) Piedra(c, R, gg, p + Random2(c) * c.Rf(0f, ancho * 0.45f), c.Rf(0.18f, 0.38f), true);
                        break;
                    }
                    case "arbusto": Pieza(gg, "Decor_Cojin_" + (cojinN++), R.cojin, new[] { R.cojinMat }, p, c.Rf(0f, 360f), new Vector3(ancho * 1.1f, Mathf.Min(alto, 0.9f) * 1.1f, ancho), 0.02f, 0.8f, Col.Ninguno); break;
                    case "pasto": Pieza(gg, "Decor_Pajonal_" + (ichuN++), R.ichu[c.Ri(4)], new[] { c.r.NextDouble() < 0.5 ? R.ichuVerdoso : R.ichuProto }, p, c.Rf(0f, 360f), Vector3.one * c.Rf(0.5f, 0.75f), 0.04f, 0.6f, Col.Ninguno); break;
                    case "flor": Pieza(gg, "Decor_Cojin_" + (cojinN++), R.cojin, new[] { R.cojinMat }, p, c.Rf(0f, 360f), new Vector3(0.45f, 0.25f, 0.42f) * c.Rf(0.8f, 1.2f), 0.02f, 0.8f, Col.Ninguno); break;
                    case "arbol":
                        if (Libre(c, p, 2.9f, 4.8f) && LejosDeAltos(c, p, 1.8f)) Quenual(c, R, gg, p, c.Rf(0.85f, 1.05f));
                        break;
                    default: continue;
                }
                Undo.RecordObject(h.go, "Desactivar Holotna"); h.go.SetActive(false); n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ suelo (copia del terreno; el sendero no se toca)
        static string PintarTerreno(Ctx c)
        {
            var t = Terrain.activeTerrain; var td = t.terrainData;
            var fuente = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_FUENTE);
            int res = td.alphamapResolution, capas = td.alphamapLayers;
            var a = fuente.GetAlphamaps(0, 0, res, res);       // siempre se parte del original (repetible)
            int PAJA = 0, VERDE = 1, OCRE = 2, SEND = 3, ROCA = 4, HUM = 5;
            if (capas < 6) return "Suelo: el terreno no tiene las 6 capas esperadas.";
            float px = td.size.x / res;
            // altura suavizada para encontrar hondonadas (más verdes) y lomas (más secas)
            int hr = td.heightmapResolution; var hh = td.GetHeights(0, 0, hr, hr); var hs = Gauss(hh, hr, 12f);
            int cambiados = 0;
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    float wx = -500f + (x + 0.5f) * px, wz = -500f + (z + 0.5f) * px;
                    if (Mathf.Abs(wx) > 470f || Mathf.Abs(wz) > 470f) continue;
                    var p = new Vector2(wx, wz);
                    int ix = Mathf.Clamp(Mathf.RoundToInt((float)x / res * (hr - 1)), 0, hr - 1), iz = Mathf.Clamp(Mathf.RoundToInt((float)z / res * (hr - 1)), 0, hr - 1);
                    float conc = (hs[iz, ix] - hh[iz, ix]) * td.size.y;          // >0 hondonada
                    float rn = Mathf.PerlinNoise(wx * 0.011f + 13f, wz * 0.011f + 7f), rd = Mathf.PerlinNoise(wx * 0.06f + 3f, wz * 0.06f + 5f);
                    var add = new float[capas];
                    float rv = Mathf.PerlinNoise(wx * 0.02f + 41f, wz * 0.02f + 17f);
                    add[VERDE] += Mathf.Clamp01(conc * 0.45f) * 0.8f * (0.6f + 0.4f * rd) + Mathf.Clamp01((rv - 0.6f) * 3f) * 0.45f;
                    add[OCRE] += Mathf.Clamp01((rn - 0.56f) * 3f) * 0.55f * (0.5f + 0.5f * rd) + Mathf.Clamp01(-conc * 0.25f) * 0.3f;
                    // orilla de la laguna: franja verde-húmeda irregular
                    float dl = Vector2.Distance(p, c.lago) - c.radioLago;
                    if (dl > -1f && dl < 12f) { float k = (1f - Mathf.Clamp01(dl / 12f)) * (0.5f + 0.5f * rd); add[VERDE] += 0.35f * k; add[HUM] += dl < 5f ? 0.3f * k : 0f; }
                    foreach (var (cc, r, tipo) in c.manchas)
                    {
                        float d = Vector2.Distance(p, cc); float borde = r * (0.8f + 0.4f * rd);
                        if (d > borde * 1.9f) continue;
                        float nucleo = 1f - Mathf.Clamp01(d / borde), anillo = 1f - Mathf.Clamp01(Mathf.Abs(d - borde * 1.3f) / (borde * 0.5f));
                        if (tipo == 0) { add[ROCA] += 0.85f * nucleo; add[OCRE] += 0.6f * anillo; }                       // roca + pedregal
                        else if (tipo == 1) { add[HUM] += 1f * Mathf.Clamp01(nucleo * 1.8f) * (0.7f + 0.3f * rd); add[VERDE] += 0.75f * anillo; } // bofedal
                        else if (tipo == 2) { add[HUM] += 0.9f * nucleo; }                                                   // borde de ojo de agua
                        else { add[OCRE] += 0.4f * nucleo * (0.6f + 0.4f * rd); add[PAJA] += 0.3f * nucleo; }            // suelo dorado bajo el pajonal
                    }
                    float tot = 0f; for (int k = 0; k < capas; k++) tot += add[k];
                    if (tot < 0.01f) continue;
                    // mezclar sin tocar el peso del sendero
                    float ws = a[z, x, SEND], resto = 1f - ws, otros = 0f;
                    for (int k = 0; k < capas; k++) if (k != SEND) otros += a[z, x, k];
                    float fuerza = Mathf.Clamp01(tot);
                    for (int k = 0; k < capas; k++)
                    {
                        if (k == SEND) continue;
                        float actual = otros > 0f ? a[z, x, k] / otros : (k == PAJA ? 1f : 0f);
                        float objetivo = add[k] / tot;
                        a[z, x, k] = resto * Mathf.Lerp(actual, objetivo, fuerza);
                    }
                    cambiados++;
                }
            Undo.RegisterCompleteObjectUndo(td, "Pintar suelo Puna");
            td.SetAlphamaps(0, 0, a);
            EditorUtility.SetDirty(td);
            return "Suelo: " + cambiados + " texeles mezclados (sendero intacto) en la copia del terreno";
        }
    }
}
