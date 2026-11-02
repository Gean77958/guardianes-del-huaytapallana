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
    }
}
