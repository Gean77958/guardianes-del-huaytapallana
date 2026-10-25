using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Mecanicas;
using Guardianes.Recorrido;
using R = Guardianes.EditorTools.ArmarRecorridoPuna;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Pone residuos y contenedores en la Zona 2 (Laderas) y la Zona 3 (Glaciar) usando los mismos
    /// TipoResiduo, prefabs y sistemas de Mecánicas (índice de salud, recolector, KPIs y HUD) que la Zona 1.
    /// No modifica los scripts de Mecánicas. Repetible: borra "=== RESIDUOS ZONA (generado) ===".
    /// </summary>
    public static class ArmarResiduosZona
    {
        const string RAIZ = "=== RESIDUOS ZONA (generado) ===";

        [MenuItem("Guardianes/Mecánicas/Residuos para Laderas o Glaciar (escena actual)", priority = 2)]
        public static void ArmarMenu()
        {
            var esc = EditorSceneManager.GetActiveScene().name;
            if (esc.StartsWith("Zona2")) Armar(AmbientarLaderas.SENDERO, AmbientarLaderas.LAGO, AmbientarLaderas.LAGO_R, 41);
            else if (esc.StartsWith("Zona3")) Armar(AmbientarGlaciar.SENDERO, AmbientarGlaciar.LAGO, AmbientarGlaciar.LAGO_R, 43);
            else EditorUtility.DisplayDialog("Residuos", "Abre Zona2_Laderas o Zona3_Glaciar.", "OK");
        }

        internal static void Armar(Vector2[] sendero, Vector2 lago, float lagoR, int semilla)
        {
            var t = Terrain.activeTerrain; var ini = GameObject.Find("Inicio_Jugador");
            if (t == null || ini == null) { Debug.LogWarning("[Residuos zona] Falta el terreno o Inicio_Jugador."); return; }
            var viejo = GameObject.Find(RAIZ); if (viejo != null) Object.DestroyImmediate(viejo);
            var raiz = new GameObject(RAIZ);

            if (Object.FindFirstObjectByType<IndiceSalud>() == null) Sistema<IndiceSalud>(raiz, "Sistema_IndiceSalud");
            if (Object.FindFirstObjectByType<KPIsPartida>() == null) Sistema<KPIsPartida>(raiz, "Sistema_KPIs");
            if (Object.FindFirstObjectByType<RecolectorResiduos>() == null) Sistema<RecolectorResiduos>(raiz, "Sistema_Recolector");
            if (Object.FindFirstObjectByType<HUDMecanicas>() == null) Sistema<HUDMecanicas>(raiz, "HUD_Mecanicas");

            // tipos de residuo ya creados por Mecánicas
            var tipos = new List<TipoResiduo>();
            foreach (var guid in AssetDatabase.FindAssets("t:TipoResiduo"))
            {
                var tr = AssetDatabase.LoadAssetAtPath<TipoResiduo>(AssetDatabase.GUIDToAssetPath(guid));
                if (tr != null && tr.prefab != null) tipos.Add(tr);
            }
            if (tipos.Count == 0) { Debug.LogWarning("[Residuos zona] No hay TipoResiduo: ejecuta antes Mecánicas en la Zona 1."); return; }
            tipos.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            // contenedores a la izquierda del inicio (el guía queda a la derecha)
            var f3 = ini.transform.forward; var f = new Vector2(f3.x, f3.z).normalized;
            var izq = new Vector2(-f.y, f.x); var origen = new Vector2(ini.transform.position.x, ini.transform.position.z);
            var gC = new GameObject("Contenedores").transform; gC.SetParent(raiz.transform);
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var placa = R.Mat("Contenedor_Placa_Zona", new Color(0.08f, 0.08f, 0.09f), false);
            var conts = new List<Vector2>();
            var cats = new[] { CategoriaResiduo.Plastico, CategoriaResiduo.Vidrio, CategoriaResiduo.Metal, CategoriaResiduo.Organico };
            for (int i = 0; i < cats.Length; i++)
            {
                var cat = cats[i]; var p = origen + f * (5f + i * 1.7f) + izq * 3.6f; conts.Add(p);
                var col = Categorias.ColorContenedor(cat);
                var go = new GameObject("Contenedor_" + cat); go.transform.SetParent(gC);
                go.transform.SetPositionAndRotation(new Vector3(p.x, Alt(t, p) - 0.03f, p.y), Quaternion.LookRotation(new Vector3(-izq.x, 0, -izq.y)));
                go.AddComponent<Contenedor>().categoria = cat;
                R.Pieza(go.transform, PrimitiveType.Cube, "Cuerpo", new Vector3(0, 0.5f, 0), new Vector3(0.8f, 1f, 0.65f), R.Mat("Contenedor_Zona_" + cat, col, false), true);
                R.Pieza(go.transform, PrimitiveType.Cube, "Tapa", new Vector3(0, 1.04f, 0), new Vector3(0.86f, 0.08f, 0.71f), R.Mat("Contenedor_Zona_" + cat + "_Tapa", col * 0.75f + new Color(0, 0, 0, 0.25f), false));
                R.Pieza(go.transform, PrimitiveType.Cube, "Placa", new Vector3(0, 0.74f, 0.33f), new Vector3(0.68f, 0.24f, 0.02f), placa);
                var et = new GameObject("Etiqueta"); et.transform.SetParent(go.transform, false);
                et.transform.localPosition = new Vector3(0, 0.74f, 0.345f); et.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                var tm = et.AddComponent<TextMesh>(); tm.text = Categorias.Nombre(cat).ToUpperInvariant(); tm.font = fuente; tm.fontSize = 64; tm.characterSize = 0.017f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.white;
                et.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
            }

            // residuos: junto al sendero, junto a los hitos y en la orilla de la laguna
            var r = new System.Random(semilla); float Rand(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var puestos = new List<Vector2>(); var cercaL = new List<bool>();
            var grietas = Object.FindObjectsByType<Grieta>(FindObjectsSortMode.None);
            bool Libre(Vector2 p)
            {
                if (Mathf.Abs(p.x) > 470 || Mathf.Abs(p.y) > 470 || t.terrainData.GetSteepness((p.x - t.transform.position.x) / 1000f, (p.y - t.transform.position.z) / 1000f) > 26f) return false;
                if (Vector2.Distance(p, lago) < lagoR * 1.15f) return false;
                foreach (var q in puestos) if ((q - p).sqrMagnitude < 25f) return false;
                foreach (var q in conts) if ((q - p).sqrMagnitude < 64f) return false;
                foreach (var g in grietas)
                {
                    var l = g.transform.InverseTransformPoint(new Vector3(p.x, g.transform.position.y, p.y));
                    if (Mathf.Abs(l.x) < g.medioTamano.x + 3f && Mathf.Abs(l.z) < g.medioTamano.z + 3f) return false;
                }
                return true;
            }
            for (int k = 0, n = 0; k < 600 && n < 6; k++)
            {
                int s = r.Next(sendero.Length - 1); var a = sendero[s]; var b = sendero[s + 1]; var d = (b - a).normalized;
                var p = Vector2.Lerp(a, b, Rand(0.15f, 0.9f)) + new Vector2(d.y, -d.x) * (r.Next(2) == 0 ? -1f : 1f) * Rand(1.8f, 3.5f);
                if (Libre(p)) { puestos.Add(p); cercaL.Add(false); n++; }
            }
            var hitos = new List<PuntoInfo>(Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None));
            for (int k = 0, n = 0; k < 600 && n < 3 && hitos.Count > 0; k++)
            {
                var h = hitos[r.Next(hitos.Count)]; float an = Rand(0, Mathf.PI * 2);
                var p = new Vector2(h.transform.position.x, h.transform.position.z) + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * Rand(2.5f, 5f);
                if (Libre(p)) { puestos.Add(p); cercaL.Add(false); n++; }
            }
            for (int k = 0, n = 0; k < 900 && n < 3; k++)
            {
                float an = Rand(0, Mathf.PI * 2); var dd = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
                var p = lago + dd * lagoR * Rand(1.3f, 1.6f);
                if (Libre(p) && Alt(t, p) > 0f) { puestos.Add(p); cercaL.Add(true); n++; }
            }
            var gR = new GameObject("Residuos").transform; gR.SetParent(raiz.transform);
            for (int i = 0; i < puestos.Count; i++)
            {
                var p = puestos[i]; var tipo = tipos[(i + semilla) % tipos.Count];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(tipo.prefab, gR);
                go.name = "Residuo_" + (i + 1).ToString("00") + "_" + tipo.name;
                var nrm = t.terrainData.GetInterpolatedNormal((p.x - t.transform.position.x) / 1000f, (p.y - t.transform.position.z) / 1000f);
                go.transform.SetPositionAndRotation(new Vector3(p.x, Alt(t, p) + 0.01f, p.y), Quaternion.FromToRotation(Vector3.up, nrm) * Quaternion.Euler(0, Rand(0, 360), 0));
                var res = go.GetComponent<Residuo>(); if (res != null) { res.cercaLaguna = cercaL[i]; PrefabUtility.RecordPrefabInstancePropertyModifications(res); }
            }
            var escena = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena);
            Debug.Log("[Residuos zona] " + puestos.Count + " residuos y 4 contenedores en " + escena.name + ".");
        }

        static float Alt(Terrain t, Vector2 p) => t.SampleHeight(new Vector3(p.x, 0, p.y)) + t.transform.position.y;
        static T Sistema<T>(GameObject raiz, string n) where T : Component { var go = new GameObject(n); go.transform.SetParent(raiz.transform, false); return go.AddComponent<T>(); }
    }

    /// <summary>Atajos para probar el juego en Play (no se usan en el juego final).</summary>
    public static class PruebasJuego
    {
        [MenuItem("Guardianes/Pruebas (en Play)/Descubrir todos los hitos", priority = 1)]
        public static void Descubrir()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Solo en Play."); return; }
            foreach (var p in Object.FindObjectsByType<PuntoInfo>(FindObjectsSortMode.None))
                if (!p.descubierto) { p.descubierto = true; RecorridoHUD.Instancia?.Descubrir(p); }
        }

        [MenuItem("Guardianes/Pruebas (en Play)/Llevar al Guardián al final de la zona", priority = 2)]
        public static void AlFinal()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Solo en Play."); return; }
            Transform meta = null;
            var s = Object.FindFirstObjectByType<SalidaZona>(); if (s != null) meta = s.transform;
            var f = Object.FindFirstObjectByType<FinalJuego>(); if (f != null) meta = f.transform;
            var j = RecorridoHUD.Jugador; if (meta == null || j == null) return;
            var cc = j.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            j.position = meta.position - meta.forward * 10f + Vector3.up * 1.5f;
            if (cc != null) cc.enabled = true;
        }

        [MenuItem("Guardianes/Pruebas (en Play)/Llevar al Guardián a una grieta", priority = 3)]
        public static void AGrieta()
        {
            if (!Application.isPlaying) return;
            var g = Object.FindFirstObjectByType<Grieta>(); var j = RecorridoHUD.Jugador; if (g == null || j == null) return;
            var cc = j.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            j.position = g.transform.position + Vector3.up * 0.3f; if (cc != null) cc.enabled = true;
        }
    }
}
