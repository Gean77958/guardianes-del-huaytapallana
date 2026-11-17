using System.IO;
using UnityEditor;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Toma fotos del juego (1600x900) y las guarda en la carpeta Capturas/ en la raíz del repo
    /// (fuera de Assets), junto a un README.md con la galería para verla directo en GitHub.
    /// </summary>
    public static class CapturasJuego
    {
        [MenuItem("Guardianes/📷 Capturas del juego (para GitHub)", priority = 50)]
        public static void Tomar()
        {
            var t = Terrain.activeTerrain;
            if (t == null) { EditorUtility.DisplayDialog("Capturas", "Abre una escena con la Puna armada.", "OK"); return; }
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Capturas"));
            Directory.CreateDirectory(dir);
            Vector3 Suelo(Vector3 p, float alto) => new Vector3(p.x, t.SampleHeight(p) + t.transform.position.y + alto, p.z);

            var g = GameObject.Find("Guardian");
            if (g != null)
            {
                var f = g.transform.forward;
                Foto(dir, "01_guardian_sendero", g.transform.position - f * 6f + Vector3.up * 2.6f, g.transform.position + Vector3.up * 1.2f + f * 25f);
            }
            var h1 = GameObject.Find("Hito_1_El");
            if (h1 != null)
            {
                var p = h1.transform.position;
                Foto(dir, "02_hito_apu", Suelo(p + new Vector3(-5f, 0, -6f), 2.2f), p + Vector3.up * 2.4f);
            }
            var lag = GameObject.Find("Laguna"); var h3 = GameObject.Find("Hito_3_Laguna");
            if (lag != null && h3 != null)
            {
                var d = (h3.transform.position - lag.transform.position); d.y = 0; d.Normalize();
                Foto(dir, "03_laguna", Suelo(h3.transform.position + d * 14f, 4f), lag.transform.position + Vector3.up * 2f);
            }
            var v = GameObject.Find("Vicuna_2");
            if (v != null)
            {
                var p = v.transform.position;
                Foto(dir, "04_vicunas", Suelo(p + new Vector3(7f, 0, -7f), 1.6f), p + Vector3.up * 1.0f);
            }
            var h7 = GameObject.Find("Hito_7_Mirador");
            if (h7 != null) Foto(dir, "05_mirador_nevado", h7.transform.position + new Vector3(0, 2.2f, -8f), new Vector3(0, 260, 1750));
            var c = GameObject.Find("Condor_1");
            if (c != null)
            {
                var p = c.transform.position;
                Foto(dir, "06_condor", p + new Vector3(-9f, -4f, -9f), p);
            }
            Foto(dir, "07_vista_aerea", new Vector3(320, 230, -470), new Vector3(0, 30, 120));

            File.WriteAllText(Path.Combine(dir, "README.md"),
                "# Capturas – Zona 1: Puna\n\n" +
                "Generadas con el menú **Guardianes → 📷 Capturas del juego (para GitHub)** en `Jhovani_Sandbox`.\n" +
                "El HUD (tarjetas, contador) solo aparece en Play, por eso no sale en estas fotos.\n\n" +
                "| | |\n|---|---|\n" +
                "| ![Guardián en el sendero](01_guardian_sendero.png) Guardián en el sendero | ![Hito del apu](02_hito_apu.png) Hito 1: el apu de los huancas |\n" +
                "| ![Laguna](03_laguna.png) Laguna de origen glaciar | ![Vicuñas](04_vicunas.png) Vicuñas |\n" +
                "| ![Mirador](05_mirador_nevado.png) Mirador del Huaytapallana | ![Cóndor](06_condor.png) Cóndor andino |\n" +
                "| ![Vista aérea](07_vista_aerea.png) Vista aérea de la Puna | |\n");
            Debug.Log("[Capturas] Guardadas en " + dir);
            EditorUtility.RevealInFinder(Path.Combine(dir, "README.md"));
        }

        static void Foto(string dir, string nombre, Vector3 pos, Vector3 mirar)
        {
            const int W = 1600, H = 900;
            var go = new GameObject("_camFoto") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.transform.position = pos; cam.transform.LookAt(mirar);
            cam.fieldOfView = 55; cam.nearClipPlane = 0.1f; cam.farClipPlane = 6000f; cam.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = prev; cam.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }
    }
}
