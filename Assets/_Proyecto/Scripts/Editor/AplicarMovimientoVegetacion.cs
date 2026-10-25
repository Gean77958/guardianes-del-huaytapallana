using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Guardianes.Ambiente;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Crea o reutiliza "=== VEGETACION ANIMADA (generado) ===/Movimiento_Vegetacion" con un único
    /// <see cref="MovimientoVegetacionPuna"/>. No añade nada a "=== PUNA (generado) ===": el componente
    /// encuentra el ichu y los queñuales en Play. Repetible y sin duplicados.
    /// </summary>
    public static class AplicarMovimientoVegetacion
    {
        const string RAIZ = "=== VEGETACION ANIMADA (generado) ===";
        const string HIJO = "Movimiento_Vegetacion";
        const string PUNA = "=== PUNA (generado) ===";
        const string ESCENA = "Carlos_Sandbox";
        const string U = "Aplicar movimiento de vegetación";

        [MenuItem("Guardianes/Ambientación/★ Aplicar movimiento de vegetación", priority = 4)]
        public static void Aplicar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA &&
                !EditorUtility.DisplayDialog("Vegetación",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿Continuar igual?",
                    "Sí", "Cancelar"))
                return;

            // raíz propia (las copias sobrantes se eliminan)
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
                Undo.RegisterCreatedObjectUndo(raiz, U);
            }

            // un solo hijo
            Transform hijo = null;
            for (int i = raiz.transform.childCount - 1; i >= 0; i--)
            {
                var c = raiz.transform.GetChild(i);
                if (c.name != HIJO) continue;
                if (hijo != null) Undo.DestroyObjectImmediate(hijo.gameObject);
                hijo = c;
            }
            if (hijo == null)
            {
                var go = new GameObject(HIJO);
                Undo.RegisterCreatedObjectUndo(go, U);
                Undo.SetTransformParent(go.transform, raiz.transform, U);
                hijo = go.transform;
            }
            // las copas se crean aquí en Play: raíz e hijo en el origen, sin giro ni escala
            Undo.RecordObject(raiz.transform, U);
            raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); raiz.transform.localScale = Vector3.one;
            Undo.RecordObject(hijo, U);
            hijo.localPosition = Vector3.zero; hijo.localRotation = Quaternion.identity; hijo.localScale = Vector3.one;

            // un solo componente en la raíz
            MovimientoVegetacionPuna comp = null;
            foreach (var c in raiz.GetComponentsInChildren<MovimientoVegetacionPuna>(true))
            {
                if (comp == null && c.transform == hijo) { comp = c; continue; }
                Undo.DestroyObjectImmediate(c);
            }
            if (comp == null) comp = Undo.AddComponent<MovimientoVegetacionPuna>(hijo.gameObject);

            int otros = Object.FindObjectsByType<MovimientoVegetacionPuna>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length - 1;
            if (otros > 0) Debug.LogWarning("[Vegetación] Hay " + otros + " MovimientoVegetacionPuna más fuera de " + RAIZ + "; solo funcionará uno.");

            // aviso si no hay qué animar
            int ichu = Object.FindObjectsByType<IchuPuna>(FindObjectsSortMode.None).Length;
            var puna = GameObject.Find(PUNA);
            var grupo = puna != null ? puna.transform.Find(comp.grupoQuenuales) : null;
            int quenuales = grupo != null ? grupo.childCount : 0;
            if (ichu == 0 && quenuales == 0)
                Debug.LogWarning("[Vegetación] No hay ichu ni queñuales en la escena (Guardianes → Ambientación → ★ Armar Puna).");

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Selection.activeGameObject = hijo.gameObject;
            Debug.Log("[Vegetación] Listo: " + RAIZ + "/" + HIJO + ". En Play se animarán " + ichu + " IchuPuna y " + quenuales + " queñuales.");
        }
    }
}
