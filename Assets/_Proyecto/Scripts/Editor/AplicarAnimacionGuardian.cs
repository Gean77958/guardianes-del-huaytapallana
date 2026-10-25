using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Animacion;
using Guardianes.Jugador;
using Guardianes.Personaje;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Añade (o reutiliza) un único <see cref="AnimacionGuardian"/> en el modelo visual
    /// "=== PERSONAJE (generado) ===/Guardian_Visual". Repetible y sin duplicados.
    /// Nota: "★ Mejorar modelo del Guardián" rehace Guardian_Visual; después hay que volver a ejecutar este menú.
    /// </summary>
    public static class AplicarAnimacionGuardian
    {
        const string RAIZ = "=== PERSONAJE (generado) ===";
        const string VISUAL = "Guardian_Visual";
        const string ESCENA = "Carlos_Sandbox";
        const string U = "Aplicar animación procedural";

        [MenuItem("Guardianes/Personaje/★ Aplicar animación procedural", priority = 3)]
        public static void Aplicar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA &&
                !EditorUtility.DisplayDialog("Animación",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿Continuar igual?",
                    "Sí", "Cancelar"))
                return;

            // modelo visual dentro de su raíz
            Transform visual = null;
            foreach (var go in escena.GetRootGameObjects())
                if (go.name == RAIZ) { visual = go.transform.Find(VISUAL); if (visual != null) break; }
            if (visual == null)
            {
                EditorUtility.DisplayDialog("Animación",
                    "No se encontró " + RAIZ + "/" + VISUAL + ".\nPrimero: Guardianes → Personaje → ★ Mejorar modelo del Guardián.", "OK");
                return;
            }

            var gv = visual.GetComponent<GuardianVisual>();
            var guardian = gv != null && gv.guardian != null ? gv.guardian : Object.FindFirstObjectByType<GuardianJugador>();
            if (guardian == null)
            {
                EditorUtility.DisplayDialog("Animación", "No hay GuardianJugador en la escena.", "OK");
                return;
            }

            var faltan = AnimacionGuardian.Faltantes(visual);
            if (faltan.Count == AnimacionGuardian.Articulaciones.Length)
            {
                EditorUtility.DisplayDialog("Animación",
                    VISUAL + " no tiene ninguna articulación conocida.\nVuelve a ejecutar ★ Mejorar modelo del Guardián.", "OK");
                return;
            }

            // un solo componente en el modelo; los que estén en otros objetos de la raíz sobran
            AnimacionGuardian comp = null;
            foreach (var c in visual.root.GetComponentsInChildren<AnimacionGuardian>(true))
            {
                if (comp == null && c.transform == visual) { comp = c; continue; }
                Undo.DestroyObjectImmediate(c);
            }
            if (comp == null) comp = Undo.AddComponent<AnimacionGuardian>(visual.gameObject);

            Undo.RecordObject(comp, U);
            comp.guardian = guardian;
            comp.modelo = visual;
            EditorUtility.SetDirty(comp);

            int otros = Object.FindObjectsByType<AnimacionGuardian>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length - 1;
            if (otros > 0) Debug.LogWarning("[Animación] Hay " + otros + " AnimacionGuardian más fuera de " + RAIZ + "; revísalos.");
            if (faltan.Count > 0) Debug.LogWarning("[Animación] Faltan articulaciones (se omitirán): " + string.Join(", ", faltan));

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Selection.activeGameObject = visual.gameObject;
            Debug.Log("[Animación] Listo: AnimacionGuardian en " + RAIZ + "/" + VISUAL + " (" +
                      (AnimacionGuardian.Articulaciones.Length - faltan.Count) + " articulaciones). Pulsa Play para verla.");
        }
    }
}
