using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Vegetación decorativa con recursos del proyecto (sin modelar nada):
    /// ichu de prueba (PruebaArte/Ichu_Proto_0-3 + materiales de la Puna) y planta en cojín (Laderas/Malla_Cojin + Planta_Cojin).
    /// Todo se llama «Decor_*» (nunca «Ichu», «Quenua» ni «_ichu»): no cuenta para especies ni misiones.
    /// · Parte baja: pajonal en manchas y matas sueltas.   · Junto al arroyo: cojines y pasto húmedo.
    /// · Bofedales: grupos densos de cojines.   · Morrenas: muy escasa.   · Cerca del glaciar (z > 300): nada.
    /// </summary>
    public static partial class AmbientarLaderasPrueba
    {
        const string PA = "Assets/_Proyecto/Ambientacion/";
        static Mesh Ms(string p) { var m = AssetDatabase.LoadAssetAtPath<Mesh>(PA + p); if (m == null) throw new System.Exception("Falta " + p); return m; }
        static Material Mt(string p) { var m = AssetDatabase.LoadAssetAtPath<Material>(PA + p); if (m == null) throw new System.Exception("Falta " + p); return m; }

        static Mesh[] ichuM; static Mesh cojinM;
        static Material ichuProto, ichuDorado, ichuPaja, ichuVerdoso, cojinMat;
        static int nFlora;

        static void RecursosFlora()
        {
            ichuM = Enumerable.Range(0, 4).Select(i => Ms("PruebaArte/Ichu_Proto_" + i + ".asset")).ToArray();
            cojinM = Ms("Laderas/Mallas/Malla_Cojin.asset");
            ichuProto = Mt("PruebaArte/Ichu_Proto.mat"); ichuDorado = Mt("Puna/Ichu_Dorado.mat"); ichuPaja = Mt("Puna/Ichu_Paja.mat");
            ichuVerdoso = Mt("Puna/Ichu_Verdoso.mat"); cojinMat = Mt("Laderas/Planta_Cojin.mat");
        }

        static GameObject Planta(Ctx c, Transform g, string nombre, Mesh malla, Material mat, Vector2 p, Vector3 escala, float inclinar)
        {
            var go = new GameObject(nombre + "_" + (nFlora++));
            go.transform.SetParent(g, false);
            var n = Normal(p);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, inclinar)) * Quaternion.Euler(0f, c.Rf(0f, 360f), 0f);
            go.transform.localScale = escala;
            go.transform.position = new Vector3(p.x, Alto(p) - 0.04f * escala.y, p.y);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            if (escala.y < 0.6f) mr.shadowCastingMode = ShadowCastingMode.Off;
            c.Ocupar(p, 0.35f * Mathf.Max(escala.x, escala.z));
            return go;
        }

        static bool Mata(Ctx c, Transform g, Vector2 p, float tam, int tono)   // tono: 0 seco, 1 mixto, 2 húmedo
        {
            float s = (0.7f + 0.8f * tam) * c.Rf(0.85f, 1.15f);
            if (p.y > 300f || Pendiente(p) > 30f) return false;
            if (!Libre(c, p, 0.45f * s, s * 1.4f, 2.5f, tono == 2) || c.Choca(p, 0.3f * s)) return false;
            double t = c.r.NextDouble();
            Material m = tono == 2 ? (t < 0.7 ? ichuVerdoso : ichuProto)
                       : tono == 1 ? (t < 0.3 ? ichuVerdoso : t < 0.65 ? ichuProto : ichuDorado)
                       : (t < 0.4 ? ichuDorado : t < 0.75 ? ichuPaja : ichuProto);
            Planta(c, g, tono == 2 ? "Decor_Pasto_Humedo" : "Decor_Pajonal", ichuM[c.Ri(4)], m, p, new Vector3(s * 0.9f, s * c.Rf(1.0f, 1.35f), s * 0.9f), 0.5f);
            return true;
        }

        static bool Cojin(Ctx c, Transform g, Vector2 p, float s)
        {
            if (p.y > 320f || Pendiente(p) > 28f) return false;
            if (!Libre(c, p, 0.6f * s, 0.36f, 1.8f, true) || c.Choca(p, 0.45f * s)) return false;
            Planta(c, g, "Decor_Cojin", cojinM, cojinMat, p, new Vector3(s * 1.3f, s * 0.5f, s * c.Rf(1.0f, 1.3f)), 0.85f);
            return true;
        }

        static string Flora(Ctx c, Transform raiz)
        {
            RecursosFlora(); nFlora = 0;
            var g = new GameObject("Vegetacion").transform; g.SetParent(raiz, false);
            int paj = 0, rib = 0, bof = 0, mor = 0, med = 0;

            // 1. pajonal de la parte baja: manchas (núcleos) y matas sueltas
            var gP = new GameObject("Pajonal_Bajo").transform; gP.SetParent(g, false);
            var nucleos = new List<Vector2>();
            for (int k = 0; k < 3000 && nucleos.Count < 34; k++)
            {
                var p = new Vector2(c.Rf(-330f, 330f), c.Rf(-475f, -150f));
                if (Fbm(p, 0.018f, 71f) < 0.5f || nucleos.Any(q => Vector2.Distance(q, p) < 18f)) continue;
                nucleos.Add(p);
            }
            foreach (var nu in nucleos)
            {
                float rn = c.Rf(2.2f, 4.8f); int m = c.Ri(9) + 6;
                for (int j = 0; j < m * 3 && m > 0; j++)
                {
                    var d = Dir(c); float r = rn * Mathf.Sqrt(c.Rf(0f, 1f));
                    if (Mata(c, gP, nu + d * r, 0.5f + 0.5f * (1f - r / rn), 0)) { paj++; m--; }
                }
            }
            for (int k = 0, puestas = 0; k < 2500 && puestas < 170; k++)
            {
                var p = new Vector2(c.Rf(-360f, 360f), c.Rf(-478f, -120f));
                float prob = (1f - S01(-260f, -120f, p.y)) * (0.25f + 0.75f * Fbm(p, 0.03f, 72f));
                if (!c.P(prob)) continue;
                if (Mata(c, gP, p, c.Rf(0.2f, 0.6f), 0)) { paj++; puestas++; }
            }

            // 2. ribera del arroyo: cojines pegados a la orilla y pasto húmedo en la parte baja
            var gR = new GameObject("Ribera_Arroyo").transform; gR.SetParent(g, false);
            for (int i = 2; i < c.rio.Count - 2; i++)
            {
                var d = (c.rio[i + 1] - c.rio[i - 1]).normalized; var nn = new Vector2(-d.y, d.x);
                float w = Mathf.Max(c.rioAncho[i], 1.2f) * 0.5f;
                float gate = Fbm(c.rio[i], 0.06f, 81f);
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    if (!c.P(0.18f + 0.5f * gate)) continue;
                    float dist = w + 0.6f + Mathf.Pow(c.Rf(0f, 1f), 1.6f) * 5f;
                    var p = c.rio[i] + nn * lado * dist + d * c.Rf(-0.5f, 0.5f);
                    if (c.P(0.75)) { if (Cojin(c, gR, p, c.Rf(0.4f, 1.1f))) rib++; }
                    else if (p.y < 60f && Mata(c, gR, p, c.Rf(0.1f, 0.45f), 2)) rib++;
                }
            }

            // 3. bofedales: grupos densos de cojines con pasto húmedo en el borde
            var gB = new GameObject("Bofedales").transform; gB.SetParent(g, false);
            foreach (var (bc, br) in c.bofedales)
            {
                for (int grp = 0; grp < 9; grp++)
                {
                    var cg = bc + Dir(c) * br * Mathf.Sqrt(c.Rf(0f, 0.8f)); float rg = c.Rf(1.2f, 2.6f);
                    for (int j = 0, puestos = 0; j < 30 && puestos < 7; j++)
                        if (Cojin(c, gB, cg + Dir(c) * rg * Mathf.Sqrt(c.Rf(0f, 1f)), c.Rf(0.5f, 1.3f))) { bof++; puestos++; }
                }
                for (int j = 0, puestos = 0; j < 60 && puestos < 14; j++)
                    if (Mata(c, gB, bc + Dir(c) * br * c.Rf(0.8f, 1.15f), c.Rf(0.1f, 0.5f), 2)) { bof++; puestos++; }
            }

            // 4. morrenas: muy escasa (cojines sueltos y algún ichu bajo en la parte baja)
            var gM = new GameObject("Morrenas_Escasa").transform; gM.SetParent(g, false);
            foreach (var cresta in new[] { MORRENA_O, MORRENA_E })
            {
                var pts = Remuestrear(cresta, 4f);
                for (int k = 0, puestos = 0; k < 400 && puestos < 18; k++)
                {
                    var p = pts[c.Ri(pts.Count)] + Dir(c) * c.Rf(0f, 18f);
                    bool ok = p.y < 80f && c.P(0.3) ? Mata(c, gM, p, c.Rf(0f, 0.3f), 0) : Cojin(c, gM, p, c.Rf(0.35f, 0.8f));
                    if (ok) { mor++; puestos++; }
                }
            }

            // 5. ladera media (−150 < z < 200): matas y cojines muy dispersos, cada vez menos al subir
            var gL = new GameObject("Ladera_Media").transform; gL.SetParent(g, false);
            for (int k = 0, puestos = 0; k < 3000 && puestos < 110; k++)
            {
                var p = new Vector2(c.Rf(-300f, 300f), c.Rf(-150f, 200f));
                float prob = (1f - S01(-150f, 200f, p.y)) * Fbm(p, 0.025f, 91f);
                if (!c.P(prob * prob)) continue;
                bool ok = c.P(0.55) ? Cojin(c, gL, p, c.Rf(0.4f, 1.0f)) : Mata(c, gL, p, c.Rf(0.1f, 0.5f), 1);
                if (ok) { med++; puestos++; }
            }

            return "Vegetación Decor_: " + paj + " pajonal bajo, " + rib + " ribera, " + bof + " bofedales (" + c.bofedales.Count + "), " +
                   mor + " morrenas, " + med + " ladera media · total " + nFlora;
        }
    }
}
