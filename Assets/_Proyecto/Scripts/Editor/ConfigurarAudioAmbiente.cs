using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using Guardianes.Ambiente;
using Guardianes.Audio;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Crea o reutiliza "=== AUDIO (generado) ===" con un único <see cref="AudioAmbientePuna"/>
    /// apuntando al grupo Master/Ambiente de Mezcla_Puna.mixer. Repetible: no duplica objetos ni
    /// componentes y no toca VientoPuna ni las raíces de otros menús.
    /// </summary>
    public static class ConfigurarAudioAmbiente
    {
        const string RAIZ = "=== AUDIO (generado) ===";
        const string HIJO = "Audio_Ambiente";
        const string MEZCLADOR = "Assets/_Proyecto/Audio/Mezcla_Puna.mixer";
        const string GRUPO = "Ambiente";
        const string ESCENA = "Carlos_Sandbox";

        [MenuItem("Guardianes/Pulido/★ Configurar audio ambiente", priority = 2)]
        public static void Configurar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA &&
                !EditorUtility.DisplayDialog("Audio ambiente",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿Continuar igual?",
                    "Sí", "Cancelar"))
                return;

            var mezclador = AssetDatabase.LoadAssetAtPath<AudioMixer>(MEZCLADOR);
            if (mezclador == null)
            {
                EditorUtility.DisplayDialog("Audio ambiente", "No se encontró el mezclador:\n" + MEZCLADOR, "OK");
                return;
            }
            AudioMixerGroup grupo = null;
            foreach (var g in mezclador.FindMatchingGroups("Master/" + GRUPO))
                if (g.name == GRUPO) { grupo = g; break; }
            if (grupo == null)
            {
                EditorUtility.DisplayDialog("Audio ambiente",
                    "El mezclador no tiene el grupo Master/" + GRUPO + ".\nCréalo en la ventana Audio Mixer, guarda el proyecto y vuelve a ejecutar el menú.", "OK");
                return;
            }

            // raíz propia: se reutiliza si ya existe (sobran copias → se eliminan)
            GameObject raiz = null;
            foreach (var go in escena.GetRootGameObjects())
            {
                if (go.name != RAIZ) continue;
                if (raiz == null) raiz = go;
                else Undo.DestroyObjectImmediate(go);
            }
            if (raiz == null)
            {
                raiz = new GameObject(RAIZ);
                Undo.RegisterCreatedObjectUndo(raiz, "Configurar audio ambiente");
            }

            var hijo = raiz.transform.Find(HIJO);
            if (hijo == null)
            {
                var go = new GameObject(HIJO);
                Undo.RegisterCreatedObjectUndo(go, "Configurar audio ambiente");
                Undo.SetTransformParent(go.transform, raiz.transform, "Configurar audio ambiente");
                hijo = go.transform;
            }

            // un solo componente en toda la raíz
            AudioAmbientePuna comp = null;
            foreach (var c in raiz.GetComponentsInChildren<AudioAmbientePuna>(true))
            {
                if (comp == null && c.transform == hijo) { comp = c; continue; }
                Undo.DestroyObjectImmediate(c);
            }
            if (comp == null) comp = Undo.AddComponent<AudioAmbientePuna>(hijo.gameObject);

            Undo.RecordObject(comp, "Configurar audio ambiente");
            comp.ambiente = grupo;
            EditorUtility.SetDirty(comp);

            int fuera = Object.FindObjectsByType<AudioAmbientePuna>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length - 1;
            if (fuera > 0)
                Debug.LogWarning("[AudioAmbiente] Hay " + fuera + " AudioAmbientePuna más fuera de " + RAIZ + "; revísalos.");
            if (Object.FindFirstObjectByType<VientoPuna>() == null)
                Debug.LogWarning("[AudioAmbiente] La escena no tiene VientoPuna (Guardianes → Ambientación → ★ Armar Puna).");

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Selection.activeGameObject = hijo.gameObject;
            Debug.Log("[AudioAmbiente] Listo: " + RAIZ + "/" + HIJO + " → " + mezclador.name + "/Master/" + GRUPO + ".");
        }
    }
}
