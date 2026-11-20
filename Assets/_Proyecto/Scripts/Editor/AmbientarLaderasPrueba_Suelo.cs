using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Capas y pintura del suelo de la COPIA del terreno. Las capas son nuevas (PruebaArte/Laderas/Terreno/) y solo
    /// referencian texturas que ya existen; ninguna usa Roca_Pintada.png (sus líneas parecían curvas de nivel).
    /// La pintura se calcula desde cero con ruido a varias escalas (rompe la repetición), pendiente, cercanía a las
    /// morrenas, al cauce y al arroyo. Del original solo se conservan el hielo y la franja del sendero.
    /// </summary>
    public static partial class AmbientarLaderasPrueba
    {
        const string DIR_TER = DIR + "/Terreno";
        // índice → (nombre, textura, tamaño de repetición, lisura)
        static readonly (string n, string tex, float tile, float liso)[] CAPAS =
        {
            ("Laderas_P_Grava",    "Assets/_Proyecto/Ambientacion/Laderas/Laderas_Grava.png",                 11f, 0.05f),  // 0 grava y arena del valle
            ("Laderas_P_Pajonal",  "Assets/_Proyecto/Ambientacion/Diseno/Laderas_Pajonal.png",                 9f, 0.04f),  // 1 pajonal (= capa 1 original)
            ("Laderas_P_Roca",     "Assets/_Proyecto/Ambientacion/Puna/Puna_Roca.png",                         13f, 0.08f), // 2 roca de pendiente
            ("Laderas_P_Hielo",    "Assets/_Proyecto/Ambientacion/Laderas/Laderas_Hielo.png",                  6f, 0.35f),  // 3 hielo (= capa 3 original)
            ("Laderas_P_Detritos", "Assets/_Proyecto/Ambientacion/Diseno/Laderas_Grava_Pintada.png",           4.5f, 0.06f),// 4 detritos y cantos (= capa 0 original)
            ("Laderas_P_Humedo",   "Assets/_Proyecto/Ambientacion/PruebaArte/Puna/Terreno/Suelo_Humedo_Pintado.png", 6f, 0.25f), // 5 suelo húmedo
            ("Laderas_P_Bofedal",  "Assets/_Proyecto/Ambientacion/Puna/Puna_Bofedal.png",                       7f, 0.12f), // 6 bofedal
            ("Laderas_P_Tierra",   "Assets/_Proyecto/Ambientacion/Puna/Puna_Tierra.png",                        9f, 0.04f), // 7 tierra
        };
        static readonly int[] ORIG_A_NUEVA = { 4, 1, 2, 3 };   // capas del original → índices nuevos

        static void CrearCapas(TerrainData td)
        {
            Carpeta(DIR_TER);
            var capas = new TerrainLayer[CAPAS.Length];
            for (int i = 0; i < CAPAS.Length; i++)
            {
                string ruta = DIR_TER + "/" + CAPAS[i].n + ".terrainlayer";
                var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(ruta);
                if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, ruta); }
                l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(CAPAS[i].tex);
                if (l.diffuseTexture == null) throw new System.Exception("Falta la textura " + CAPAS[i].tex);
                l.tileSize = new Vector2(CAPAS[i].tile, CAPAS[i].tile);
                l.tileOffset = new Vector2(i * 1.37f, i * 2.11f);        // desfase: las capas no repiten en el mismo sitio
                l.metallic = 0f; l.smoothness = CAPAS[i].liso;
                EditorUtility.SetDirty(l);
                capas[i] = l;
            }
            td.terrainLayers = capas;
        }

        static string Suelo(Ctx c)
        {
            var td = T.terrainData; var o = T.transform.position; var size = td.size;
            var orig = AssetDatabase.LoadAssetAtPath<TerrainData>(TD_ORIGINAL);
            int res = td.alphamapResolution;
            if (orig.alphamapResolution != res) throw new System.Exception("Resolución de pintura distinta al original.");
            var A0 = orig.GetAlphamaps(0, 0, res, res);
            int L = CAPAS.Length; var A = new float[res, res, L];
            float paso = size.x / res;

            // distancia al arroyo y ancho local (solo hasta 14 m)
            var dRio = new float[res, res]; var wRio = new float[res, res];
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) dRio[z, x] = 999f;
            for (int i = 0; i < c.rio.Count; i++)
            {
                var p = c.rio[i]; float w = c.rioAncho[i];
                int cx = Mathf.FloorToInt((p.x - o.x) / paso), cz = Mathf.FloorToInt((p.y - o.z) / paso), R = Mathf.CeilToInt(14f / paso);
                for (int z = Mathf.Max(0, cz - R); z <= Mathf.Min(res - 1, cz + R); z++)
                    for (int x = Mathf.Max(0, cx - R); x <= Mathf.Min(res - 1, cx + R); x++)
                    {
                        float d = Vector2.Distance(p, new Vector2(o.x + (x + 0.5f) * paso, o.z + (z + 0.5f) * paso));
                        if (d < dRio[z, x]) { dRio[z, x] = d; wRio[z, x] = Mathf.Max(w, 1.2f); }
                    }
            }

            var pesos = new float[L];
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    var p = new Vector2(o.x + (x + 0.5f) * paso, o.z + (z + 0.5f) * paso);
                    float pend = Pendiente(p);
                    float nA = Fbm(p, 0.011f, 3f), nB = Fbm(p, 0.045f, 9f), nC = Ruido(p, 0.13f, 17f), nT = Fbm(p, 0.02f, 41f);
                    float alto = S01(-300f, 250f, p.y + (nA - 0.5f) * 160f);              // 0 parte baja → 1 cerca del glaciar
                    float dCresta = Mathf.Min(DistPoli(p, MORRENA_O), DistPoli(p, MORRENA_E));
                    float morr = Mathf.Exp(-(dCresta / 17f) * (dCresta / 17f)) * (0.6f + 0.6f * nB);
                    float cauce = 1f - S01(8f, 22f, DistPoli(p, CAUCE));
                    float llano = 1f - S01(18f, 28f, pend);

                    float cresta = Mathf.Exp(-(dCresta / 9f) * (dCresta / 9f)) * (0.5f + 0.8f * nC);
                    pesos[0] = (0.5f + 0.45f * nB) * llano + alto * 0.35f;                                      // grava y arena
                    pesos[1] = (1f - alto) * (0.35f + S01(0.3f, 0.6f, nA * 0.6f + nB * 0.4f)) * 1.9f * llano;  // pajonal (domina abajo, en manchas)
                    pesos[2] = S01(20f, 32f, pend) * 1.5f + S01(30f, 45f, pend) + morr * 0.4f + alto * 0.18f * nC; // roca
                    pesos[3] = 0f;
                    pesos[4] = cresta * 1.1f + cauce * 0.35f + S01(16f, 28f, pend) * 0.12f;                     // cantos: solo crestas y cauce
                    pesos[5] = 0f; pesos[6] = 0f;
                    pesos[7] = S01(0.5f, 0.68f, nT) * (0.55f + 0.5f * alto) * llano;                            // tierra
                    // arroyo: cantos en la orilla, suelo húmedo alrededor (también en los tramos secos)
                    float d = dRio[z, x], w = wRio[z, x] * 0.5f;
                    if (d < 14f)
                    {
                        float orilla = Mathf.Exp(-((d - w - 0.6f) / 1.1f) * ((d - w - 0.6f) / 1.1f));
                        float humedo = 1f - S01(w + 1.2f, w + 6.5f + 2.5f * nB, d);
                        pesos[4] += orilla * 1.3f + (d < w ? 1.2f : 0f);
                        pesos[5] += humedo * 1.7f;
                        pesos[1] *= 1f - humedo * 0.7f; pesos[0] *= 1f - humedo * 0.5f;
                    }
                    foreach (var (bc, br) in c.bofedales)
                    {
                        float b = 1f - S01(br * 0.5f, br * (1.05f + 0.35f * (nB - 0.5f)), Vector2.Distance(p, bc));
                        pesos[6] += b * 2.4f; pesos[5] += b * 0.5f; pesos[4] *= 1f - b * 0.8f;
                    }
                    float suma = 0f;
                    for (int k = 0; k < L; k++) { pesos[k] = Mathf.Pow(Mathf.Max(0f, pesos[k]), 1.7f); suma += pesos[k]; }
                    if (suma < 1e-5f) { pesos[0] = 1f; suma = 1f; }
                    for (int k = 0; k < L; k++) pesos[k] /= suma;

                    // hielo del original tal cual; franja del sendero con su pintura original
                    float hielo = A0[z, x, 3];
                    float fs = 1f - S01(2.8f, 5.5f, DistPoli(p, SENDERO));
                    for (int k = 0; k < L; k++)
                    {
                        float v = pesos[k] * (1f - hielo);
                        if (fs > 0f)
                        {
                            float vo = 0f; for (int j = 0; j < 4; j++) if (ORIG_A_NUEVA[j] == k) vo += A0[z, x, j];
                            v = Mathf.Lerp(v, vo, fs);
                        }
                        A[z, x, k] = v;
                    }
                    A[z, x, 3] += hielo * (1f - fs);
                }
            td.SetAlphamaps(0, 0, A);
            EditorUtility.SetDirty(td);
            return "Suelo: " + L + " capas propias (" + DIR_TER + "), pintura nueva " + res + "×" + res + " · hielo y franja del sendero conservados del original";
        }
    }
}
