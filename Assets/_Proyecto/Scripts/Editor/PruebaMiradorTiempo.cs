using UnityEditor;
using UnityEngine;
using Guardianes.Recorrido;

namespace Guardianes.EditorTools
{
    /// <summary>Prueba rápida del Mirador del tiempo (Zona 3) sin recorrer toda la zona.</summary>
    public static class PruebaMiradorTiempo
    {
        [MenuItem("Guardianes/Pruebas (en Play)/Ver Mirador del tiempo (Zona 3)", priority = 4)]
        static void Ver()
        {
            if (!Application.isPlaying) { EditorUtility.DisplayDialog("Mirador del tiempo", "Dale Play en Zona3_Glaciar primero.", "OK"); return; }
            var f = Object.FindFirstObjectByType<FinalJuego>();
            MiradorTiempo.Iniciar(f != null ? f.transform.position : Vector3.zero, () => Debug.Log("[Mirador del tiempo] terminado"));
        }

        [MenuItem("Guardianes/Pruebas (en Play)/Registrar una especie (tarjeta)", priority = 5)]
        static void Especie()
        {
            if (!Application.isPlaying) { EditorUtility.DisplayDialog("Guía de especies", "Dale Play en una zona primero.", "OK"); return; }
            GuiaEspecies.Probar();
        }

        [MenuItem("Guardianes/Pruebas (en Play)/Llevar al Guardián a la laguna o a los seracs", priority = 6)]
        static void Laguna()
        {
            if (!Application.isPlaying) return;
            var g = Object.FindFirstObjectByType<Guardianes.Jugador.GuardianJugador>();
            var obj = GameObject.Find("Arroyo_2") ?? GameObject.Find("Laguna_Turquesa") ?? GameObject.Find("Serac");
            if (g == null || obj == null) return;
            var lim = Object.FindFirstObjectByType<LimiteRecorrido>(); if (lim != null) lim.enabled = false;   // solo para mirar
            var b = obj.GetComponent<Renderer>().bounds;
            var p = b.center + new Vector3(-12f, 0f, -14f);
            var t = Terrain.activeTerrain; if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y + 1f;
            var cc = g.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            g.transform.position = p; g.transform.LookAt(new Vector3(b.center.x, p.y, b.center.z));
            if (cc != null) cc.enabled = true;
            var cam = Object.FindFirstObjectByType<Guardianes.Jugador.CamaraTerceraPersona>(); if (cam != null) cam.yaw = g.transform.eulerAngles.y;
        }
    }
}
