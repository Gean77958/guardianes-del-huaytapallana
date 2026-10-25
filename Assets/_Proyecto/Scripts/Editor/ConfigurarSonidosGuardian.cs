using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using Guardianes.Audio;
using Guardianes.Jugador;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Crea o reutiliza "=== AUDIO (generado) ===/Audio_Guardian" con un único <see cref="AudioGuardian"/> y dos
    /// AudioSource (efectos y respiración). No borra ni reconstruye la raíz (el viento sigue conectado) y no toca
    /// el objeto del Guardián. Usa los clips de Assets/_Proyecto/Audio cuyo nombre contenga paso/pisada/footstep,
    /// salto/jump, aterriz/land o respir/breath; los que falten se generan por código en Play.
    /// </summary>
    public static class ConfigurarSonidosGuardian
    {
        const string RAIZ = "=== AUDIO (generado) ===";
        const string HIJO = "Audio_Guardian";
        const string ESCENA = "Carlos_Sandbox";
        const string MEZCLADOR = "Assets/_Proyecto/Audio/Mezcla_Puna.mixer";
        const string DIR_AUDIO = "Assets/_Proyecto/Audio";
        static readonly string[] GRUPOS = { "Jugador", "Guardian", "Efectos", "SFX", "Master" };   // por preferencia
        const string U = "Aplicar sonidos del guardián";

        [MenuItem("Guardianes/Pulido/★ Aplicar sonidos del guardián", priority = 3)]
        public static void Aplicar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            if (escena.name != ESCENA &&
                !EditorUtility.DisplayDialog("Sonidos del Guardián",
                    "La escena activa es '" + escena.name + "'. Esta herramienta está pensada para " + ESCENA + ". ¿Continuar igual?",
                    "Sí", "Cancelar"))
                return;

            var guardian = Object.FindFirstObjectByType<GuardianJugador>();
            if (guardian == null)
            {
                EditorUtility.DisplayDialog("Sonidos del Guardián", "No hay GuardianJugador en la escena.\nPrimero: Guardianes → Recorrido → ★ Armar recorrido jugable.", "OK");
                return;
            }

            // raíz de audio: se reutiliza tal cual (no se borra ni se vacía)
            GameObject raiz = null;
            foreach (var go in escena.GetRootGameObjects())
                if (go.name == RAIZ) { raiz = go; break; }
            if (raiz == null)
            {
                raiz = new GameObject(RAIZ);
                Undo.RegisterCreatedObjectUndo(raiz, U);
            }

            // un solo Audio_Guardian
            Transform hijo = null;
            for (int i = raiz.transform.childCount - 1; i >= 0; i--)
            {
                var c = raiz.transform.GetChild(i);
                if (c.name != HIJO) continue;
                if (hijo != null) Undo.DestroyObjectImmediate(hijo.gameObject);   // copia sobrante
                hijo = c;
            }
            if (hijo == null)
            {
                var go = new GameObject(HIJO);
                Undo.RegisterCreatedObjectUndo(go, U);
                Undo.SetTransformParent(go.transform, raiz.transform, U);
                hijo = go.transform;
            }
            hijo.position = guardian.transform.position + Vector3.up * 0.5f;

            // un solo AudioGuardian en la raíz, y exactamente dos AudioSource en Audio_Guardian
            AudioGuardian comp = null;
            foreach (var c in raiz.GetComponentsInChildren<AudioGuardian>(true))
            {
                if (comp == null && c.transform == hijo) { comp = c; continue; }
                Undo.DestroyObjectImmediate(c);
            }
            if (comp == null) comp = Undo.AddComponent<AudioGuardian>(hijo.gameObject);

            var fuentes = new List<AudioSource>(hijo.GetComponents<AudioSource>());
            for (int i = fuentes.Count - 1; i >= 2; i--) { Undo.DestroyObjectImmediate(fuentes[i]); fuentes.RemoveAt(i); }
            while (fuentes.Count < 2) fuentes.Add(Undo.AddComponent<AudioSource>(hijo.gameObject));

            var grupo = Grupo(out string nombreGrupo);

            Undo.RecordObject(comp, U);
            comp.guardian = guardian;
            comp.salida = grupo;
            comp.fuenteEfectos = fuentes[0];
            comp.fuenteRespiracion = fuentes[1];
            int encontrados = AsignarClips(comp);
            EditorUtility.SetDirty(comp);

            Fuente(fuentes[0], grupo, false);
            Fuente(fuentes[1], grupo, true);

            int otros = Object.FindObjectsByType<AudioGuardian>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length - 1;
            if (otros > 0) Debug.LogWarning("[SonidosGuardián] Hay " + otros + " AudioGuardian más fuera de " + RAIZ + "; revísalos.");

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Selection.activeGameObject = hijo.gameObject;
            Debug.Log("[SonidosGuardián] Listo: " + RAIZ + "/" + HIJO + " → salida '" + nombreGrupo + "'. Clips de " + DIR_AUDIO + ": " +
                      encontrados + " (el resto, provisional generado por código en Play).");
        }

        static AudioMixerGroup Grupo(out string nombre)
        {
            nombre = "salida directa (sin mezclador)";
            var mezclador = AssetDatabase.LoadAssetAtPath<AudioMixer>(MEZCLADOR);
            if (mezclador == null) return null;
            var todos = mezclador.FindMatchingGroups(string.Empty);
            foreach (var n in GRUPOS)
                foreach (var g in todos)
                    if (g != null && g.name == n) { nombre = mezclador.name + "/" + n; return g; }
            return null;
        }

        static void Fuente(AudioSource a, AudioMixerGroup grupo, bool bucle)
        {
            Undo.RecordObject(a, U);
            a.playOnAwake = false;
            a.loop = bucle;
            a.outputAudioMixerGroup = grupo;
            a.spatialBlend = 0.5f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 8f; a.maxDistance = 40f;
            a.dopplerLevel = 0f;
            a.volume = bucle ? 0f : 1f;
            a.clip = null;   // AudioGuardian pone el de respiración al empezar
            EditorUtility.SetDirty(a);
        }

        // Clips existentes por nombre; los no encontrados quedan vacíos (provisionales en Play).
        static int AsignarClips(AudioGuardian comp)
        {
            var pasos = new List<AudioClip>();
            AudioClip salto = null, aterrizaje = null, respiracion = null;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { DIR_AUDIO }))
            {
                var ruta = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
                if (clip == null) continue;
                string n = clip.name.ToLowerInvariant();
                if (n.Contains("paso") || n.Contains("pisada") || n.Contains("footstep")) pasos.Add(clip);
                else if (n.Contains("salto") || n.Contains("jump")) salto = salto ?? clip;
                else if (n.Contains("aterriz") || n.Contains("land")) aterrizaje = aterrizaje ?? clip;
                else if (n.Contains("respir") || n.Contains("breath")) respiracion = respiracion ?? clip;
            }
            pasos.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            comp.pasos = pasos.ToArray();
            comp.salto = salto; comp.aterrizaje = aterrizaje; comp.respiracion = respiracion;
            return pasos.Count + (salto != null ? 1 : 0) + (aterrizaje != null ? 1 : 0) + (respiracion != null ? 1 : 0);
        }
    }
}
