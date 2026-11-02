using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Guardianes.Ambiente;
using P = Guardianes.EditorTools.AmbientarPuna;
using L = Guardianes.EditorTools.AmbientarLaderas;
using G = Guardianes.EditorTools.AmbientarGlaciar;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Diseño 3D propio de las zonas 2 y 3 (la Zona 1 usa el arte de Carlos). Todo en raíces propias, repetible.
    ///  Zona 2 · Laderas: laguna glaciar turquesa con oleaje y espuma en la orilla, arroyos de deshielo que bajan del
    ///    frente del glaciar a la laguna y el desagüe por el cauce del aluvión (agua que corre), bloques erráticos que
    ///    dejó el hielo, gaviotas andinas volando sobre la laguna, pajonal y grava pintados, cielo de la tarde.
    ///  Zona 3 · Glaciar: seracs de hielo cristalino, nieve soplada por el viento en las crestas, banderines que flamean,
    ///    hielo brillante y cielo frío de altura.
    /// Quita lo copiado del estilo de Carlos en estas dos zonas para que cada una tenga identidad propia.
    /// </summary>
    public static class Diseno3DZonas
    {
        const string DIR = "Assets/_Proyecto/Ambientacion/Diseno";
        const string RAIZ_L = "=== DISEÑO LADERAS (generado) ===";
        const string RAIZ_G = "=== DISEÑO GLACIAR (generado) ===";
        const string MARCA_CARLOS = " [arte Carlos]";

        // ================================================================== ZONA 2
        [MenuItem("Guardianes/Arte/★ Diseño 3D propio – Zona 2 Laderas", priority = 30)]
        public static void Laderas()
        {
            var esc = Abrir("Assets/_Proyecto/Escenas/Zona2_Laderas.unity");
            var t = Terrain.activeTerrain;
            if (t == null) { Aviso("La escena no tiene terreno."); return; }
            Carpeta(DIR);
            var raiz = Raiz(esc, RAIZ_L);
            var r = new System.Random(2024);
            var log = new List<string>();
            QuitarCarlos(esc);
            try
            {
                // ---------- cielo, luz y terreno propios
                EditorUtility.DisplayProgressBar("Laderas", "Cielo y terreno…", 0.05f);
                Cielo("Cielo_Laderas", new Color(0.36f, 0.52f, 0.80f), 1.0f, 1.4f, new Color(0.47f, 0.44f, 0.38f));
                Ambiente(new Color(0.50f, 0.62f, 0.86f), new Color(0.66f, 0.68f, 0.70f), new Color(0.34f, 0.31f, 0.26f), new Color(0.72f, 0.80f, 0.90f));
                SolEn(esc, Quaternion.Euler(46f, -28f, 0f), new Color(1f, 0.96f, 0.88f), 2.0f);
                Capa("Assets/_Proyecto/Ambientacion/Laderas/Laderas_Pasto.terrainlayer", GuardarTex(TexPajonal(), DIR + "/Laderas_Pajonal.png", false), 7f, 0.04f);
                Capa("Assets/_Proyecto/Ambientacion/Laderas/Laderas_Grava.terrainlayer", GuardarTex(TexGrava(), DIR + "/Laderas_Grava_Pintada.png", false), 5f, 0.08f);

                // ---------- laguna nueva
                EditorUtility.DisplayProgressBar("Laderas", "Laguna turquesa…", 0.2f);
                var vieja = GameObject.Find("Laguna_Glaciar");
                float nivel = vieja != null ? vieja.transform.position.y : t.SampleHeight(new Vector3(L.LAGO.x, 0, L.LAGO.y)) + t.transform.position.y;
                if (vieja != null) { var mr = vieja.GetComponent<MeshRenderer>(); if (mr != null) mr.enabled = false; }
                var orilla = Orilla(t, L.LAGO, nivel, 180, 160f);
                var colorAgua = GuardarTex(TexAgua(), DIR + "/Agua_Turquesa.png", false);
                var normalAgua = GuardarTex(TexNormalAgua(), DIR + "/Agua_Normal.png", true);
                var mAgua = MatLit("Laguna_Turquesa_Animada", new Color(0.62f, 0.92f, 0.9f, 0.9f), 0.72f, colorAgua, normalAgua, true, 3f);
                var lag = Objeto(raiz, "Laguna_Turquesa", Guardar(MallaLaguna(L.LAGO, orilla, nivel), "Malla_Laguna_Turquesa"), mAgua, false);
                var aa = lag.AddComponent<AguaAnimada>(); aa.velocidadColor = new Vector2(0.004f, 0.006f); aa.velocidadNormal = new Vector2(0.018f, 0.03f);
                var mEsp = MatLit("Espuma_Orilla", new Color(1f, 1f, 1f, 0.55f), 0.3f, GuardarTex(TexEspuma(), DIR + "/Espuma.png", false), null, true, 1f);
                mEsp.renderQueue = 3010; EditorUtility.SetDirty(mEsp);
                var esp = Objeto(raiz, "Espuma_Orilla", Guardar(MallaAnillo(L.LAGO, orilla, nivel + 0.04f, -1.6f, 0.4f, t), "Malla_Espuma_Orilla"), mEsp, false);
                var ae = esp.AddComponent<AguaAnimada>(); ae.velocidadColor = new Vector2(0.03f, 0f); ae.velocidadNormal = Vector2.zero; ae.pulso = 0.2f; ae.ritmoPulso = 0.35f;
                log.Add("Laguna turquesa con oleaje y espuma (nivel " + nivel.ToString("0.0") + " m)");

                // ---------- arroyos de deshielo
                EditorUtility.DisplayProgressBar("Laderas", "Arroyos de deshielo…", 0.4f);
                var mArroyo = MatLit("Arroyo_Deshielo", new Color(0.82f, 0.97f, 1f, 0.92f), 0.85f, GuardarTex(TexArroyo(), DIR + "/Arroyo.png", false), normalAgua, true, 1f);
                var gA = Grupo(raiz, "Arroyos_Deshielo");
                var mLecho = MatLit("Lecho_Mojado", new Color(0.30f, 0.29f, 0.27f, 0.85f), 0.65f, GuardarTex(TexLecho(), DIR + "/Lecho_Mojado.png", false), null, true, 1f);
                mLecho.renderQueue = 2990; EditorUtility.SetDirty(mLecho);   // el lecho se dibuja antes que el agua
                int nA = 0;
                foreach (float x0 in new[] { -95f, 15f, 125f })
                {
                    var ini = new Vector2(x0, L.FrenteZ(x0) - 6f);
                    var camino = Bajar(t, ini, nivel, 260);
                    if (camino.Count < 6) continue;
                    Objeto(gA, "Lecho_" + (nA + 1), Guardar(MallaCinta(t, camino, 7f, 0.1f), "Malla_Lecho_" + (nA + 1)), mLecho, false);
                    var go = Objeto(gA, "Arroyo_" + (++nA), Guardar(MallaCinta(t, camino, 3.6f, 0.22f), "Malla_Arroyo_" + nA), mArroyo, false);
                    var an = go.AddComponent<AguaAnimada>(); an.velocidadColor = new Vector2(0f, -0.9f); an.velocidadNormal = new Vector2(0f, -0.6f);
                }
                // desagüe: de la orilla sur de la laguna por el cauce del aluvión
                var sal = L.CAUCE[0];
                var desague = Bajar(t, sal, -99999f, 420);
                if (desague.Count > 6)
                {
                    Objeto(gA, "Lecho_Desague", Guardar(MallaCinta(t, desague, 9f, 0.1f), "Malla_Lecho_Desague"), mLecho, false);
                    var go = Objeto(gA, "Desague_Laguna", Guardar(MallaCinta(t, desague, 4.5f, 0.22f), "Malla_Desague"), mArroyo, false);
                    var an = go.AddComponent<AguaAnimada>(); an.velocidadColor = new Vector2(0f, -1.2f); an.velocidadNormal = new Vector2(0f, -0.8f);
                    nA++;
                }
                log.Add(nA + " arroyos que corren (deshielo y desagüe)");

                // ---------- bloques erráticos
                EditorUtility.DisplayProgressBar("Laderas", "Bloques erráticos…", 0.6f);
                var mRoca = MatLit("Bloque_Roca", Color.white, 0.12f, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Proyecto/Ambientacion/Laderas/Roca_Pintada.png"), null, false, 3f);
                var mLiquen = MatLit("Bloque_Liquen", new Color(0.86f, 0.9f, 0.7f), 0.1f, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Proyecto/Ambientacion/Laderas/Roca_Pintada.png"), null, false, 3f);
                var gB = Grupo(raiz, "Bloques_Erraticos");
                var mallas = new Mesh[5]; for (int i = 0; i < 5; i++) mallas[i] = Guardar(MallaBloque(r), "Malla_Bloque_" + i);
                int nB = 0;
                for (int k = 0; k < 3000 && nB < 22; k++)
                {
                    var p = new Vector2(Rf(r, -330, 330), Rf(r, -420, 340));
                    float ds = L.DistPoli(p, L.SENDERO);
                    if (ds < 16f || ds > 110f || Vector2.Distance(p, L.LAGO) < 100f) continue;
                    float s = Rf(r, 5f, 11f);
                    var go = Objeto(gB, "Bloque_Erratico", mallas[r.Next(5)], r.NextDouble() < 0.4 ? mLiquen : mRoca, true);
                    go.transform.position = L.Suelo(t, p) - Vector3.up * s * 0.25f;
                    go.transform.rotation = Quaternion.Euler(Rf(r, -8, 8), Rf(r, 0, 360), Rf(r, -8, 8));
                    go.transform.localScale = new Vector3(s * Rf(r, 0.9f, 1.4f), s * Rf(r, 0.7f, 1f), s);
                    go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                    nB++;
                }
                log.Add(nB + " bloques erráticos");

                // ---------- gaviotas andinas
                var gAves = Grupo(raiz, "Aves_Laguna");
                gAves.position = new Vector3(L.LAGO.x, nivel, L.LAGO.y);
                var mBlanco = MatLit("Gaviota_Blanco", new Color(0.95f, 0.95f, 0.93f), 0.2f, null, null, false, 1f);
                var mGris = MatLit("Gaviota_Gris", new Color(0.62f, 0.64f, 0.68f), 0.2f, null, null, false, 1f);
                var mCafe = MatLit("Gaviota_Cabeza", new Color(0.25f, 0.2f, 0.17f), 0.2f, null, null, false, 1f);
                for (int i = 0; i < 6; i++) Gaviota(gAves, mBlanco, mGris, mCafe);
                log.Add("6 gaviotas andinas sobre la laguna");

                raiz.gameObject.AddComponent<VidaZona>();
                Guardar(esc);
            }
            finally { EditorUtility.ClearProgressBar(); }
            Aviso("Diseño 3D de Laderas listo:\n" + string.Join("\n", log));
        }

        // ================================================================== ZONA 3
        [MenuItem("Guardianes/Arte/★ Diseño 3D propio – Zona 3 Glaciar", priority = 31)]
        public static void Glaciar()
        {
            var esc = Abrir("Assets/_Proyecto/Escenas/Zona3_Glaciar.unity");
            var t = Terrain.activeTerrain;
            if (t == null) { Aviso("La escena no tiene terreno."); return; }
            Carpeta(DIR);
            var raiz = Raiz(esc, RAIZ_G);
            var r = new System.Random(5557);
            var log = new List<string>();
            QuitarCarlos(esc);
            try
            {
                EditorUtility.DisplayProgressBar("Glaciar", "Cielo y hielo…", 0.05f);
                Cielo("Cielo_Glaciar_Alto", new Color(0.28f, 0.44f, 0.86f), 0.7f, 1.2f, new Color(0.62f, 0.66f, 0.72f));
                Ambiente(new Color(0.34f, 0.44f, 0.68f), new Color(0.5f, 0.55f, 0.63f), new Color(0.38f, 0.4f, 0.45f), new Color(0.72f, 0.79f, 0.9f));
                SolEn(esc, Quaternion.Euler(38f, 40f, 0f), new Color(1f, 0.97f, 0.92f), 1.1f);   // sol más bajo: relieve y sombras que se leen
                Capa("Assets/_Proyecto/Ambientacion/Glaciar/Glaciar_Nieve.terrainlayer", GuardarTex(TexNieveViento(), DIR + "/Glaciar_Nieve_Contraste.png", false), 18f, 0.18f);
                CapaBrillo("Assets/_Proyecto/Ambientacion/Glaciar/Glaciar_Hielo.terrainlayer", 0.55f);
                CapaBrillo("Assets/_Proyecto/Ambientacion/Glaciar/Glaciar_Nieve.terrainlayer", 0.22f);

                // ---------- seracs de hielo cristalino
                EditorUtility.DisplayProgressBar("Glaciar", "Seracs de hielo…", 0.3f);
                var mHielo = MatLit("Serac_Cristal", new Color(0.66f, 0.86f, 0.98f), 0.9f, null, null, false, 1f, new Color(0.04f, 0.1f, 0.16f));
                var mHondo = MatLit("Serac_Hondo", new Color(0.42f, 0.66f, 0.9f), 0.88f, null, null, false, 1f, new Color(0.02f, 0.06f, 0.12f));
                var mallasS = new Mesh[6]; for (int i = 0; i < 6; i++) mallasS[i] = Guardar(MallaSerac(r), "Malla_Serac_" + i);
                var gS = Grupo(raiz, "Seracs");
                int nS = 0, grupos = 0;
                for (int k = 0; k < 1200 && grupos < 16; k++)
                {
                    var c = new Vector2(Rf(r, -380, 380), Rf(r, -300, 380));
                    float ds = L.DistPoli(c, G.SENDERO);
                    if (ds < 14f || ds > 80f || Vector2.Distance(c, G.LAGO) < G.LAGO_R * 1.3f || Vector2.Distance(c, G.MIRADOR) < 30f) continue;
                    grupos++;
                    int cuantos = 4 + r.Next(5);
                    for (int i = 0; i < cuantos; i++)
                    {
                        var p = c + new Vector2(Rf(r, -9, 9), Rf(r, -9, 9));
                        if (L.DistPoli(p, G.SENDERO) < 11f) continue;
                        float s = Rf(r, 3f, 6.5f);
                        var go = Objeto(gS, "Serac", mallasS[r.Next(6)], r.NextDouble() < 0.3 ? mHondo : mHielo, true);
                        go.transform.position = G.Suelo(t, p) - Vector3.up * 0.6f;
                        go.transform.rotation = Quaternion.Euler(Rf(r, -9, 9), Rf(r, 0, 360), Rf(r, -9, 9));
                        go.transform.localScale = new Vector3(s, s * Rf(r, 1.4f, 2.6f), s * Rf(r, 0.8f, 1.2f));
                        go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                        nS++;
                    }
                }
                log.Add(nS + " seracs de hielo cristalino en " + grupos + " grupos");

                // ---------- huella del sendero (nieve pisada con pisadas)
                EditorUtility.DisplayProgressBar("Glaciar", "Huella del sendero…", 0.45f);
                var mHuella = MatLit("Huella_Sendero", new Color(0.78f, 0.8f, 0.86f, 1f), 0.25f, GuardarTex(TexHuella(), DIR + "/Huella_Sendero.png", false), null, true, 1f);
                mHuella.renderQueue = 2995; EditorUtility.SetDirty(mHuella);
                var pts = new List<Vector2>();
                for (int i = 0; i < G.SENDERO.Length - 1; i++)
                {
                    float largo = Vector2.Distance(G.SENDERO[i], G.SENDERO[i + 1]);
                    for (float d = 0; d < largo; d += 2f) pts.Add(Vector2.Lerp(G.SENDERO[i], G.SENDERO[i + 1], d / largo));
                }
                pts.Add(G.SENDERO[G.SENDERO.Length - 1]);
                for (int k = 0; k < 2; k++) pts = Chaikin(pts);
                Objeto(raiz, "Huella_Sendero", Guardar(MallaCinta(t, pts, 3.4f, 0.06f), "Malla_Huella_Sendero"), mHuella, false);
                log.Add("Huella del sendero marcada en la nieve");

                // ---------- afloramientos de roca (nunataks) con nieve encima, a los lados del camino
                EditorUtility.DisplayProgressBar("Glaciar", "Rocas con nieve…", 0.5f);
                var mRocaO = MatLit("Nunatak_Roca", new Color(0.55f, 0.52f, 0.5f), 0.12f, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Proyecto/Ambientacion/Laderas/Roca_Pintada.png"), null, false, 2f);
                var mNieveC = MatLit("Nunatak_Nieve", new Color(0.93f, 0.95f, 1f), 0.3f, null, null, false, 1f);
                var mallasR = new Mesh[5]; for (int i = 0; i < 5; i++) mallasR[i] = Guardar(MallaBloque(r), "Malla_Nunatak_" + i);
                var gR = Grupo(raiz, "Nunataks");
                int nR = 0;
                float tot = L.Largo(G.SENDERO);
                for (float sd = 10f; sd < tot - 20f; sd += Rf(r, 28f, 45f))
                {
                    var c = L.EnPoli(G.SENDERO, sd, out var dir);
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        if (r.NextDouble() < 0.35) continue;
                        var p = c + new Vector2(dir.y, -dir.x) * lado * Rf(r, 13f, 34f);
                        if (L.DistPoli(p, G.SENDERO) < 10f || Vector2.Distance(p, G.LAGO) < G.LAGO_R * 1.2f) continue;
                        int piezas = 1 + r.Next(3);
                        for (int q = 0; q < piezas; q++)
                        {
                            var pq = p + new Vector2(Rf(r, -4, 4), Rf(r, -4, 4));
                            float s = Rf(r, 2.5f, 6f);
                            var roca = Objeto(gR, "Nunatak", mallasR[r.Next(5)], mRocaO, true);
                            roca.transform.position = G.Suelo(t, pq) - Vector3.up * s * 0.2f;
                            roca.transform.rotation = Quaternion.Euler(Rf(r, -10, 10), Rf(r, 0, 360), Rf(r, -10, 10));
                            roca.transform.localScale = new Vector3(s * Rf(r, 1f, 1.5f), s * Rf(r, 0.8f, 1.3f), s);
                            roca.AddComponent<MeshCollider>().sharedMesh = roca.GetComponent<MeshFilter>().sharedMesh;
                            // gorro de nieve
                            var gorro = Objeto(roca.transform, "Nieve", mallasR[r.Next(5)], mNieveC, false);
                            gorro.transform.localPosition = new Vector3(0f, 0.32f, 0f);
                            gorro.transform.localScale = new Vector3(0.92f, 0.32f, 0.92f);
                            nR++;
                        }
                    }
                }
                log.Add(nR + " rocas oscuras con nieve encima junto al camino");

                // ---------- letrero legible
                Letrero("Cartel_Cerrado", "ÁREA CERRADA DESDE 2025", "Solo investigación · Ordenanza Regional 418-2025", raiz, t);

                // ---------- nieve soplada en las crestas
                EditorUtility.DisplayProgressBar("Glaciar", "Nieve soplada…", 0.6f);
                var mNieve = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Proyecto/Ambientacion/Resources/Mota_Polvo.mat");
                var gV = Grupo(raiz, "Nieve_Soplada");
                var crestas = Crestas(t, 6, 170f);
                foreach (var c in crestas) Ventisca(gV, c, mNieve);
                log.Add(crestas.Count + " crestas con nieve soplada por el viento");

                raiz.gameObject.AddComponent<VidaZona>();
                log.Add("Banderines que flamean con el viento");
                Guardar(esc);
            }
            finally { EditorUtility.ClearProgressBar(); }
            Aviso("Diseño 3D del Glaciar listo:\n" + string.Join("\n", log));
        }

        // ================================================================== fotos de revisión
        [MenuItem("Guardianes/Arte/📷 Capturas del diseño 3D (escena actual)", priority = 32)]
        public static void Capturas()
        {
            string dir = Path.GetFullPath("Temp/Capturas/Diseno"); Directory.CreateDirectory(dir);
            int n = 0;
            var ter = Terrain.activeTerrain; float pe = ter != null ? ter.heightmapPixelError : 5f;
            if (ter != null) ter.heightmapPixelError = 1f;   // terreno a máximo detalle para que no tape las cintas de agua
            foreach (var cinta in new[] { "Arroyo_2", "Desague_Laguna" })
            {
                var go = GameObject.Find(cinta); if (go == null) continue;
                var mf = go.GetComponent<MeshFilter>(); var vs = mf.sharedMesh.vertices;
                var c = go.transform.TransformPoint(vs[vs.Length / 2]);
                P.Foto(dir, "C_" + cinta, c + new Vector3(-9f, 6f, -9f), c);
                n++;
            }
            foreach (var nombre in new[] { "Laguna_Turquesa", "Arroyo_2", "Arroyo_3", "Desague_Laguna", "Bloque_Erratico", "Gaviota_Andina", "Serac", "Ventisca", "Banderin" })
            {
                var go = GameObject.Find(nombre); if (go == null) continue;
                var r = go.GetComponentInChildren<Renderer>();
                var b = r != null ? r.bounds : new Bounds(go.transform.position, Vector3.one * 10f);
                if (nombre == "Ventisca") b = new Bounds(go.transform.position, Vector3.one * 60f);
                float d = Mathf.Clamp(b.extents.magnitude * 2.2f, 8f, 160f);
                var desde = b.center + new Vector3(-0.6f, 0.45f, -0.65f).normalized * d;
                var t = Terrain.activeTerrain;
                if (t != null) desde.y = Mathf.Max(desde.y, t.SampleHeight(desde) + t.transform.position.y + 2f);
                P.Foto(dir, "D_" + nombre, desde, b.center);
                n++;
            }
            if (ter != null) ter.heightmapPixelError = pe;
            Debug.Log("[Diseño 3D] " + n + " capturas en " + dir);
        }

        [MenuItem("Guardianes/Arte/Diagnóstico de arroyos", priority = 33)]
        static void Diagnostico()
        {
            var t = Terrain.activeTerrain;
            foreach (var n in new[] { "Arroyo_1", "Arroyo_2", "Desague_Laguna" })
            {
                var go = GameObject.Find(n); if (go == null) { Debug.Log("[Diag] no hay " + n); continue; }
                var m = go.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var tr = m.triangles;
                int arriba = 0, abajo = 0; float minD = 999, maxD = -999; float largoMax = 0;
                for (int i = 0; i < tr.Length; i += 3)
                {
                    var a = go.transform.TransformPoint(v[tr[i]]); var b = go.transform.TransformPoint(v[tr[i + 1]]); var c = go.transform.TransformPoint(v[tr[i + 2]]);
                    if (Vector3.Cross(b - a, c - a).y > 0) arriba++; else abajo++;
                    largoMax = Mathf.Max(largoMax, (b - a).magnitude, (c - a).magnitude);
                }
                foreach (var p in v) { var w = go.transform.TransformPoint(p); float d = w.y - (t.SampleHeight(w) + t.transform.position.y); minD = Mathf.Min(minD, d); maxD = Mathf.Max(maxD, d); }
                var mr = go.GetComponent<MeshRenderer>();
                if (n == "Arroyo_2" && SceneView.lastActiveSceneView != null)
                {
                    var c0 = go.transform.TransformPoint(v[v.Length / 2]);
                    SceneView.lastActiveSceneView.LookAt(c0, Quaternion.Euler(35f, 30f, 0f), 18f);
                    Selection.activeGameObject = null;
                }
                Debug.Log("[Diag] " + n + ": verts " + v.Length + " tris arriba " + arriba + " abajo " + abajo + " | altura sobre terreno " + minD.ToString("0.00") + "…" + maxD.ToString("0.00") +
                          " | arista máx " + largoMax.ToString("0.0") + " | pos " + go.transform.position + " | mat " + (mr.sharedMaterial != null ? mr.sharedMaterial.name + " q" + mr.sharedMaterial.renderQueue : "null") + " enabled " + mr.enabled);
            }
        }

        // ================================================================== escena
        static Scene Abrir(string ruta)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return default;
            return EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        }

        static Transform Raiz(Scene esc, string nombre)
        {
            foreach (var go in esc.GetRootGameObjects()) if (go.name == nombre) Object.DestroyImmediate(go);
            var r = new GameObject(nombre); SceneManager.MoveGameObjectToScene(r, esc); return r.transform;
        }

        static void QuitarCarlos(Scene esc)
        {
            foreach (var go in esc.GetRootGameObjects()) if (go.name.EndsWith(MARCA_CARLOS)) Object.DestroyImmediate(go);
        }

        static void Guardar(Scene esc)
        {
            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
            AssetDatabase.SaveAssets();
        }

        static Transform Grupo(Transform padre, string n) { var g = new GameObject(n).transform; g.SetParent(padre, false); return g; }

        static GameObject Objeto(Transform padre, string n, Mesh m, Material mat, bool sombra)
        {
            var go = new GameObject(n); go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        // ================================================================== cielo y luz
        static void Cielo(string nombre, Color tinte, float atmosfera, float exposicion, Color suelo)
        {
            var sh = Shader.Find("Skybox/Procedural"); if (sh == null) return;
            var m = new Material(sh) { name = nombre };
            m.SetFloat("_SunSize", 0.035f); m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", atmosfera); m.SetColor("_SkyTint", tinte);
            m.SetColor("_GroundColor", suelo); m.SetFloat("_Exposure", exposicion);
            RenderSettings.skybox = GuardarAsset(m, DIR + "/" + nombre + ".mat");
        }

        static void Ambiente(Color cielo, Color horizonte, Color suelo, Color niebla)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = cielo; RenderSettings.ambientEquatorColor = horizonte; RenderSettings.ambientGroundColor = suelo;
            RenderSettings.fogColor = niebla;
        }

        static void SolEn(Scene esc, Quaternion rot, Color c, float intensidad)
        {
            foreach (var go in esc.GetRootGameObjects())
                foreach (var l in go.GetComponentsInChildren<Light>(true))
                    if (l.type == LightType.Directional)
                    {
                        l.transform.rotation = rot; l.color = c; l.intensity = intensidad;
                        l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
                        RenderSettings.sun = l; return;
                    }
        }

        static void Capa(string ruta, Texture2D tex, float tam, float liso)
        {
            var capa = AssetDatabase.LoadAssetAtPath<TerrainLayer>(ruta);
            if (capa == null || tex == null) return;
            capa.diffuseTexture = tex; capa.tileSize = new Vector2(tam, tam); capa.smoothness = liso;
            EditorUtility.SetDirty(capa);
        }

        static void CapaBrillo(string ruta, float liso)
        {
            var capa = AssetDatabase.LoadAssetAtPath<TerrainLayer>(ruta);
            if (capa == null) return;
            capa.smoothness = liso; capa.metallic = 0f; EditorUtility.SetDirty(capa);
        }

        // ================================================================== materiales y texturas
        static Material MatLit(string nombre, Color c, float liso, Texture2D tex, Texture2D normal, bool transparente, float tile, Color? emision = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", liso);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * tile); }
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal); m.SetTextureScale("_BumpMap", Vector2.one * tile);
                m.SetFloat("_BumpScale", 0.35f); m.EnableKeyword("_NORMALMAP");
            }
            if (emision.HasValue) { m.SetColor("_EmissionColor", emision.Value); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            if (transparente)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
            }
            return GuardarAsset(m, DIR + "/" + nombre + ".mat");
        }

        static float Tile(float u, float v, float f, float s)
        {
            float a = Mathf.PerlinNoise(u * f + s, v * f + s), b = Mathf.PerlinNoise((u - 1) * f + s, v * f + s);
            float c = Mathf.PerlinNoise(u * f + s, (v - 1) * f + s), d = Mathf.PerlinNoise((u - 1) * f + s, (v - 1) * f + s);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static Texture2D Nueva(int n) => new Texture2D(n, n, TextureFormat.RGBA32, false);

        // agua: turquesa con vetas de "harina de roca" y reflejos claros
        // lecho mojado: grava oscura y brillante que se desvanece hacia los bordes
        static Texture2D TexLecho()
        {
            int n = 128; var t = Nueva(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float k = Tile(u, v, 14f, 6f);
                var c = Color.Lerp(new Color(0.22f, 0.21f, 0.2f), new Color(0.42f, 0.4f, 0.37f), k);
                c.a = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 4f) * (0.75f + k * 0.25f);
                t.SetPixel(x, y, c);
            }
            t.Apply(); return t;
        }

        // nieve con más contraste: ondulaciones de viento marcadas y sombras azuladas (no se quema al sol)
        static Texture2D TexNieveViento()
        {
            int n = 512; var t = Nueva(n); var r = new System.Random(77);
            var claro = new Color(0.84f, 0.87f, 0.92f); var hueco = new Color(0.56f, 0.64f, 0.8f);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float dist = Tile(u, v, 3f, 11f) * 1.8f;
                float onda = Mathf.Pow(Mathf.Sin((v * 7f + dist) * Mathf.PI * 2f) * 0.5f + 0.5f, 1.6f);
                float k = Mathf.Lerp(onda, Tile(u, v, 10f, 3f), 0.3f);
                var c = Color.Lerp(hueco, claro, Mathf.SmoothStep(0.1f, 0.9f, k));
                if (r.NextDouble() < 0.002) c = Color.white;
                c.a = 1f; t.SetPixel(x, y, c);
            }
            t.Apply(); return t;
        }

        // huella: nieve pisada gris azulada con pisadas alternadas y bordes que se funden con la nieve
        static Texture2D TexHuella()
        {
            int n = 256; var t = Nueva(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                var c = Color.Lerp(new Color(0.52f, 0.56f, 0.64f), new Color(0.68f, 0.71f, 0.78f), Tile(u, v, 6f, 2f));
                // pisadas: óvalos alternados izquierda/derecha cada 1/4 de baldosa
                float fila = v * 4f; int i = Mathf.FloorToInt(fila); float fv = fila - i;
                float cx = (i % 2 == 0) ? 0.4f : 0.6f;
                float dx = (u - cx) / 0.07f, dy = (fv - 0.5f) / 0.28f;
                if (dx * dx + dy * dy < 1f) c *= 0.78f;
                float borde = Mathf.Min(u, 1f - u);
                c.a = Mathf.Clamp01(borde * 5f);
                t.SetPixel(x, y, c);
            }
            t.Apply(); return t;
        }

        static Texture2D TexAgua()
        {
            int n = 256; var t = Nueva(n);
            var hondo = new Color(0.13f, 0.52f, 0.58f); var claro = new Color(0.36f, 0.76f, 0.74f);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float k = Tile(u, v, 3f, 1f) * 0.6f + Tile(u, v, 9f, 4f) * 0.4f;
                var c = Color.Lerp(hondo, claro, k);
                float brillo = Mathf.Abs(Mathf.Sin((u * 6f + Tile(u, v, 4f, 9f) * 2.5f) * Mathf.PI * 2f));
                if (brillo < 0.05f) c = Color.Lerp(c, new Color(0.75f, 0.95f, 0.95f), (0.05f - brillo) * 8f);
                c.a = 1f; t.SetPixel(x, y, c);
            }
            t.Apply(); return t;
        }

        // ondas: altura con senos cruzados y ruido → normales
        static Texture2D TexNormalAgua()
        {
            int n = 256; var h = new float[n, n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                h[x, y] = Mathf.Sin((u * 5f + v * 2f) * Mathf.PI * 2f) * 0.35f + Mathf.Sin((u * -3f + v * 6f) * Mathf.PI * 2f) * 0.3f + Tile(u, v, 10f, 3f) * 0.6f;
            }
            var t = Nueva(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = h[(x + 1) % n, y] - h[(x + n - 1) % n, y], dy = h[x, (y + 1) % n] - h[x, (y + n - 1) % n];
                var nn = new Vector3(-dx * 3f, -dy * 3f, 1f).normalized;
                t.SetPixel(x, y, new Color(nn.x * 0.5f + 0.5f, nn.y * 0.5f + 0.5f, nn.z * 0.5f + 0.5f, 1f));
            }
            t.Apply(); return t;
        }

        static Texture2D TexEspuma()
        {
            int n = 128; var t = Nueva(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float k = Tile(u, v, 8f, 2f);
                float borde = Mathf.Sin(v * Mathf.PI);
                float a = Mathf.Clamp01((k - 0.42f) * 3f) * borde;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply(); return t;
        }

        // arroyo: agua clara con hebras de espuma alargadas en el sentido de la corriente (V)
        static Texture2D TexArroyo()
        {
            int n = 128; var t = Nueva(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float k = Tile(u, v * 0.25f, 12f, 5f);
                var c = Color.Lerp(new Color(0.32f, 0.66f, 0.72f), new Color(0.55f, 0.82f, 0.86f), Tile(u, v, 4f, 1f));
                if (k > 0.6f) c = Color.Lerp(c, Color.white, (k - 0.6f) * 3.5f);
                float orilla = Mathf.Min(u, 1f - u);
                c.a = Mathf.Clamp01(orilla * 8f) * 0.95f;
                t.SetPixel(x, y, c);
            }
            t.Apply(); return t;
        }

        // pajonal: matas de ichu (círculos dorados y oliva) sobre suelo pardo
        static Texture2D TexPajonal()
        {
            int n = 512; var t = Nueva(n);
            var suelo = new Color(0.40f, 0.36f, 0.25f); var paja = new Color(0.74f, 0.66f, 0.38f); var oliva = new Color(0.52f, 0.56f, 0.30f);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float mata = Tile(u, v, 22f, 7f);
                float tono = Tile(u, v, 4f, 13f);
                var hierba = Color.Lerp(oliva, paja, tono);
                float hebra = Tile(u * 3f % 1f, v, 40f, 3f);
                var c = Color.Lerp(suelo, hierba, Mathf.SmoothStep(0.42f, 0.58f, mata));
                c *= 0.88f + hebra * 0.24f; c.a = 1f;
                t.SetPixel(x, y, c);
            }
            t.Apply(); return t;
        }

        // grava de morrena: piedrecillas grises y pardas
        static Texture2D TexGrava()
        {
            int n = 256; var t = Nueva(n); var r = new System.Random(9);
            var baseC = new Color(0.40f, 0.37f, 0.33f);
            var px = new Color[n * n];
            for (int i = 0; i < px.Length; i++) { float k = Tile((i % n) / (float)n, (i / n) / (float)n, 10f, 2f); px[i] = baseC * (0.85f + k * 0.3f); px[i].a = 1f; }
            for (int s = 0; s < 900; s++)
            {
                int cx = r.Next(n), cy = r.Next(n); float rad = 1.5f + (float)r.NextDouble() * 4f;
                var c = Color.Lerp(new Color(0.48f, 0.46f, 0.43f), new Color(0.62f, 0.56f, 0.48f), (float)r.NextDouble());
                for (int dy = -6; dy <= 6; dy++) for (int dx = -6; dx <= 6; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy * 1.4f); if (d > rad) continue;
                    int i = ((cy + dy + n) % n) * n + (cx + dx + n) % n;
                    var cc = c * (1.05f - d / rad * 0.25f); cc.a = 1f; px[i] = cc;
                }
            }
            t.SetPixels(px); t.Apply(); return t;
        }

        // ================================================================== mallas
        /// Radio de la orilla real por ángulo (primer punto donde el terreno asoma sobre el agua).
        static float[] Orilla(Terrain t, Vector2 c, float nivel, int na, float rMax)
        {
            var o = new float[na];
            for (int a = 0; a < na; a++)
            {
                float ang = a * Mathf.PI * 2f / na; var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float rs = rMax;
                for (float rr = 4f; rr <= rMax; rr += 0.5f)
                {
                    var p = c + d * rr;
                    if (t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y > nivel) { rs = rr; break; }
                }
                o[a] = rs;
            }
            var s = new float[na];
            for (int a = 0; a < na; a++) s[a] = (o[(a + na - 1) % na] + 2f * o[a] + o[(a + 1) % na]) * 0.25f;
            return s;
        }

        static Mesh MallaLaguna(Vector2 c, float[] orilla, float nivel)
        {
            int na = orilla.Length, nr = 16;
            var v = new List<Vector3> { new Vector3(c.x, nivel, c.y) }; var uv = new List<Vector2> { new Vector2(c.x, c.y) / 40f };
            var tr = new List<int>();
            for (int i = 1; i <= nr; i++)
                for (int a = 0; a < na; a++)
                {
                    float ang = a * Mathf.PI * 2f / na, rr = (orilla[a] + 2.5f) * Mathf.Pow(i / (float)nr, 0.7f);
                    var p = new Vector3(c.x + Mathf.Cos(ang) * rr, nivel, c.y + Mathf.Sin(ang) * rr);
                    v.Add(p); uv.Add(new Vector2(p.x, p.z) / 40f);
                }
            int Id(int i, int a) => i == 0 ? 0 : 1 + (i - 1) * na + ((a % na) + na) % na;
            for (int a = 0; a < na; a++) { tr.Add(0); tr.Add(Id(1, a + 1)); tr.Add(Id(1, a)); }
            for (int i = 1; i < nr; i++) for (int a = 0; a < na; a++)
            { tr.Add(Id(i, a)); tr.Add(Id(i, a + 1)); tr.Add(Id(i + 1, a)); tr.Add(Id(i, a + 1)); tr.Add(Id(i + 1, a + 1)); tr.Add(Id(i + 1, a)); }
            var m = new Mesh { name = "Laguna" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        static Mesh MallaAnillo(Vector2 c, float[] orilla, float y, float dentro, float fuera, Terrain t)
        {
            int na = orilla.Length; var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int a = 0; a <= na; a++)
            {
                float ang = a * Mathf.PI * 2f / na, rr = orilla[a % na];
                var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                v.Add(new Vector3(c.x, y, c.y) + d * (rr + dentro)); v.Add(new Vector3(c.x, y, c.y) + d * (rr + fuera));
                float u = a / 6f; uv.Add(new Vector2(u, 0f)); uv.Add(new Vector2(u, 1f));
            }
            for (int a = 0; a < na; a++) { int i = a * 2; tr.Add(i); tr.Add(i + 2); tr.Add(i + 1); tr.Add(i + 1); tr.Add(i + 2); tr.Add(i + 3); }
            var m = new Mesh { name = "Anillo" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// Camino del agua: siempre hacia el punto más bajo cercano, hasta llegar al nivel de la laguna.
        static List<Vector2> Bajar(Terrain t, Vector2 p, float nivelFin, int pasos)
        {
            var l = new List<Vector2> { p }; Vector2 dirPrev = Vector2.zero;
            float H(Vector2 q) => t.SampleHeight(new Vector3(q.x, 0, q.y)) + t.transform.position.y;
            for (int i = 0; i < pasos; i++)
            {
                float h0 = H(p); if (h0 <= nivelFin + 0.2f) break;
                Vector2 mejor = p; float hm = h0;
                for (int k = 0; k < 16; k++)
                {
                    float an = k * Mathf.PI / 8f; var q = p + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * 3f;
                    float hq = H(q) + Vector2.Dot(dirPrev, (q - p).normalized) * -0.05f;   // prefiere seguir derecho
                    if (hq < hm) { hm = hq; mejor = q; }
                }
                if (mejor == p) { if (dirPrev == Vector2.zero) break; mejor = p + dirPrev * 3f; }
                dirPrev = (mejor - p).normalized; p = mejor; l.Add(p);
                var tp = t.transform.position; var sz = t.terrainData.size;
                if (p.x < tp.x + 5 || p.x > tp.x + sz.x - 5 || p.y < tp.z + 5 || p.y > tp.z + sz.z - 5) break;
            }
            for (int k = 0; k < 2; k++) l = Chaikin(l);
            return l;
        }

        static List<Vector2> Chaikin(List<Vector2> a)
        {
            if (a.Count < 3) return a;
            var b = new List<Vector2> { a[0] };
            for (int i = 0; i < a.Count - 1; i++) { b.Add(Vector2.Lerp(a[i], a[i + 1], 0.25f)); b.Add(Vector2.Lerp(a[i], a[i + 1], 0.75f)); }
            b.Add(a[a.Count - 1]); return b;
        }

        static Mesh MallaCinta(Terrain t, List<Vector2> pts, float ancho, float alto)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            float s = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                var d = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                var nrm = new Vector2(-d.y, d.x);
                float w = ancho * (0.75f + 0.25f * Mathf.PerlinNoise(i * 0.15f, 3f)) * Mathf.Clamp01(i / 6f + 0.3f);
                if (i > 0) s += Vector2.Distance(pts[i], pts[i - 1]);
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    var q = pts[i] + nrm * lado * w * 0.5f;
                    // la altura más alta alrededor (1,5 m): la cinta nunca queda enterrada entre muestras del terreno
                    float hy = float.MinValue;
                    for (int k = 0; k < 5; k++)
                    {
                        var o = k == 0 ? Vector2.zero : (k == 1 ? d : k == 2 ? -d : k == 3 ? nrm : -nrm) * 1.5f;
                        hy = Mathf.Max(hy, t.SampleHeight(new Vector3(q.x + o.x, 0, q.y + o.y)));
                    }
                    v.Add(new Vector3(q.x, hy + t.transform.position.y + alto, q.y));
                    uv.Add(new Vector2(lado < 0 ? 0f : 1f, s / 6f));
                }
            }
            for (int i = 0; i < pts.Count - 1; i++) { int a = i * 2; tr.Add(a); tr.Add(a + 1); tr.Add(a + 2); tr.Add(a + 1); tr.Add(a + 3); tr.Add(a + 2); }   // caras hacia arriba
            var m = new Mesh { name = "Cinta", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        // bloque errático: icosaedro deformado y facetado, con UV esférica
        static Mesh MallaBloque(System.Random r)
        {
            var src = P.MallaRoca(r);
            var v = src.vertices; var tri = src.triangles;
            var v2 = new List<Vector3>(); var uv = new List<Vector2>(); var t2 = new List<int>();
            for (int i = 0; i < tri.Length; i++)
            {
                var p = v[tri[i]]; v2.Add(p); t2.Add(i);
                var d = p.normalized; uv.Add(new Vector2(Mathf.Atan2(d.z, d.x) / (2f * Mathf.PI) + 0.5f, d.y * 0.5f + 0.5f));
            }
            var m = new Mesh { name = "Bloque" }; m.SetVertices(v2); m.SetUVs(0, uv); m.SetTriangles(t2, 0);
            m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        // serac: prisma de 5–7 caras con la cima quebrada (facetado, como un cristal)
        static Mesh MallaSerac(System.Random r)
        {
            int lados = 5 + r.Next(3);
            var anillos = new List<Vector3[]>();
            float[] alturas = { 0f, 0.45f + Rf(r, -0.08f, 0.08f), 0.85f };
            float[] radios = { 1f, Rf(r, 0.8f, 0.95f), Rf(r, 0.45f, 0.7f) };
            for (int k = 0; k < 3; k++)
            {
                var a = new Vector3[lados];
                for (int i = 0; i < lados; i++)
                {
                    float an = (i + Rf(r, -0.2f, 0.2f)) * Mathf.PI * 2f / lados;
                    float rr = radios[k] * Rf(r, 0.8f, 1.15f);
                    a[i] = new Vector3(Mathf.Cos(an) * rr, alturas[k] + (k == 2 ? Rf(r, -0.12f, 0.2f) : 0f), Mathf.Sin(an) * rr * 0.75f);
                }
                anillos.Add(a);
            }
            var cima = new Vector3(Rf(r, -0.2f, 0.2f), Rf(r, 1.0f, 1.2f), Rf(r, -0.15f, 0.15f));
            var v = new List<Vector3>(); var tr = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c) { int i = v.Count; v.Add(a); v.Add(b); v.Add(c); tr.Add(i); tr.Add(i + 1); tr.Add(i + 2); }
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < lados; i++)
                {
                    int j = (i + 1) % lados;
                    Tri(anillos[k][i], anillos[k + 1][i], anillos[k][j]); Tri(anillos[k][j], anillos[k + 1][i], anillos[k + 1][j]);
                }
            for (int i = 0; i < lados; i++) Tri(anillos[2][i], cima, anillos[2][(i + 1) % lados]);
            var m = new Mesh { name = "Serac" }; m.SetVertices(v); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        // ================================================================== letrero
        /// Rehace un cartel existente con tabla oscura, franja roja y letras claras con sombra (legible a 10 m).
        static void Letrero(string nombre, string titulo, string sub, Transform raiz, Terrain t)
        {
            GameObject viejo = null;   // también si quedó desactivado de una ejecución anterior
            foreach (var go in raiz.gameObject.scene.GetRootGameObjects())
                foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                    if (tr.name == nombre) { viejo = tr.gameObject; break; }
            if (viejo == null) return;
            var pos = viejo.transform.position; var rot = viejo.transform.rotation;
            viejo.SetActive(false);
            var c = new GameObject(nombre + "_Legible"); c.transform.SetParent(raiz, false);
            c.transform.SetPositionAndRotation(pos, rot);
            var madera = MatLit("Letrero_Madera", new Color(0.24f, 0.16f, 0.1f), 0.15f, null, null, false, 1f);
            var rojo = MatLit("Letrero_Rojo", new Color(0.75f, 0.12f, 0.08f), 0.2f, null, null, false, 1f);
            Prim(c.transform, PrimitiveType.Cylinder, "Poste_I", new Vector3(-1.7f, 1.2f, 0), Vector3.zero, new Vector3(0.16f, 1.2f, 0.16f), madera);
            Prim(c.transform, PrimitiveType.Cylinder, "Poste_D", new Vector3(1.7f, 1.2f, 0), Vector3.zero, new Vector3(0.16f, 1.2f, 0.16f), madera);
            Prim(c.transform, PrimitiveType.Cube, "Tabla", new Vector3(0, 2.25f, 0), Vector3.zero, new Vector3(3.9f, 1.5f, 0.12f), madera);
            Prim(c.transform, PrimitiveType.Cube, "Franja", new Vector3(0, 2.78f, 0), Vector3.zero, new Vector3(3.94f, 0.42f, 0.14f), rojo);
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (int lado in new[] { -1, 1 })
            {
                float z = 0.075f * lado; var giro = lado < 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                Texto(c.transform, fuente, "ZONA PROTEGIDA", new Vector3(0, 2.78f, z), giro, 0.022f, Color.white);
                Texto(c.transform, fuente, titulo, new Vector3(0, 2.36f, z), giro, 0.026f, new Color(1f, 0.92f, 0.62f));
                Texto(c.transform, fuente, sub, new Vector3(0, 1.92f, z), giro, 0.0125f, new Color(0.92f, 0.92f, 0.9f));
            }
        }

        static void Texto(Transform padre, Font f, string s, Vector3 pos, Quaternion rot, float tam, Color c)
        {
            for (int k = 0; k < 2; k++)   // k = 0 sombra, k = 1 letra
            {
                var tx = new GameObject(k == 0 ? "Sombra" : "Texto"); tx.transform.SetParent(padre, false);
                tx.transform.localRotation = rot;
                tx.transform.localPosition = pos + rot * new Vector3(k == 0 ? 0.015f : 0f, k == 0 ? -0.015f : 0f, k == 0 ? -0.002f : -0.006f);
                var tm = tx.AddComponent<TextMesh>(); tm.text = s; tm.font = f; tm.fontSize = 80; tm.characterSize = tam;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontStyle = FontStyle.Bold;
                tm.color = k == 0 ? new Color(0, 0, 0, 0.8f) : c;
                if (f != null) tx.GetComponent<MeshRenderer>().sharedMaterial = f.material;
            }
        }

        // ================================================================== piezas vivas
        static void Gaviota(Transform padre, Material blanco, Material gris, Material cabeza)
        {
            var go = new GameObject("Gaviota_Andina"); go.transform.SetParent(padre, false);
            Prim(go.transform, PrimitiveType.Capsule, "Cuerpo", Vector3.zero, new Vector3(90, 0, 0), new Vector3(0.16f, 0.24f, 0.16f), blanco);
            Prim(go.transform, PrimitiveType.Sphere, "Cabeza", new Vector3(0, 0.05f, 0.24f), Vector3.zero, Vector3.one * 0.12f, cabeza);
            Prim(go.transform, PrimitiveType.Cube, "Cola", new Vector3(0, 0, -0.24f), Vector3.zero, new Vector3(0.12f, 0.02f, 0.12f), blanco);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var piv = new GameObject(lado < 0 ? "Ala_I" : "Ala_D").transform; piv.SetParent(go.transform, false);
                piv.localPosition = new Vector3(0.06f * lado, 0.02f, 0f);
                Prim(piv, PrimitiveType.Cube, "Pluma", new Vector3(0.32f * lado, 0, 0), Vector3.zero, new Vector3(0.62f, 0.02f, 0.2f), gris);
                Prim(piv, PrimitiveType.Cube, "Punta", new Vector3(0.66f * lado, 0, -0.02f), Vector3.zero, new Vector3(0.12f, 0.021f, 0.14f), cabeza);
            }
            go.transform.localScale = Vector3.one * 2.2f;   // se leen desde la orilla
        }

        static void Prim(Transform padre, PrimitiveType tipo, string n, Vector3 pos, Vector3 rot, Vector3 esc, Material m)
        {
            var go = GameObject.CreatePrimitive(tipo); go.name = n;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false); go.transform.localPosition = pos; go.transform.localEulerAngles = rot; go.transform.localScale = esc;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        static List<Vector3> Crestas(Terrain t, int cuantas, float separacion)
        {
            var td = t.terrainData; var o = t.transform.position;
            var cand = new List<Vector3>();
            for (float z = 20; z < td.size.z - 20; z += 30) for (float x = 20; x < td.size.x - 20; x += 30)
            {
                float h = td.GetInterpolatedHeight(x / td.size.x, z / td.size.z);
                cand.Add(new Vector3(o.x + x, o.y + h, o.z + z));
            }
            cand.Sort((a, b) => b.y.CompareTo(a.y));
            var res = new List<Vector3>();
            foreach (var c in cand)
            {
                bool lejos = true; foreach (var q in res) if (new Vector2(q.x - c.x, q.z - c.z).sqrMagnitude < separacion * separacion) lejos = false;
                if (lejos) res.Add(c);
                if (res.Count >= cuantas) break;
            }
            return res;
        }

        static void Ventisca(Transform padre, Vector3 p, Material mat)
        {
            var go = new GameObject("Ventisca"); go.transform.SetParent(padre, false); go.transform.position = p + Vector3.up * 2f;
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5.5f); m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(3f, 8f); m.maxParticles = 300; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new Color(1f, 1f, 1f, 0.32f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var e = ps.emission; e.rateOverTime = 26f;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(70f, 3f, 25f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(1.5f, 4f); v.y = new ParticleSystem.MinMaxCurve(0.2f, 1.5f); v.z = new ParticleSystem.MinMaxCurve(-10f, -6f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var n = ps.noise; n.enabled = true; n.strength = 1.2f; n.frequency = 0.15f;
            var pr = go.GetComponent<ParticleSystemRenderer>(); if (mat != null) pr.sharedMaterial = mat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ================================================================== utilidades
        static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static Mesh Guardar(Mesh m, string nombre) => GuardarAsset(m, DIR + "/" + nombre + ".asset");

        static T GuardarAsset<T>(T nuevo, string ruta) where T : Object
        {
            var ex = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (ex == null) { AssetDatabase.CreateAsset(nuevo, ruta); return nuevo; }
            if (nuevo is Mesh nm && ex is Mesh em)
            {
                // copia limpia de la malla (formato de índices incluido), sin cambiar el GUID
                em.Clear(); em.indexFormat = nm.indexFormat;
                em.SetVertices(nm.vertices); em.SetUVs(0, nm.uv); em.SetTriangles(nm.triangles, 0);
                em.normals = nm.normals; em.tangents = nm.tangents; em.RecalculateBounds();
                EditorUtility.SetDirty(em); Object.DestroyImmediate(nuevo); return ex;
            }
            string n = ex.name; EditorUtility.CopySerialized(nuevo, ex); ex.name = n; EditorUtility.SetDirty(ex);
            Object.DestroyImmediate(nuevo); return ex;
        }

        static Texture2D GuardarTex(Texture2D tex, string ruta, bool normal)
        {
            File.WriteAllBytes(Path.GetFullPath(ruta), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.alphaIsTransparency = !normal;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        static void Carpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            Carpeta(padre); AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        static void Aviso(string m) { Debug.Log("[Diseño 3D] " + m.Replace("\n", " | ")); EditorUtility.DisplayDialog("Diseño 3D", m, "OK"); }
    }
}
