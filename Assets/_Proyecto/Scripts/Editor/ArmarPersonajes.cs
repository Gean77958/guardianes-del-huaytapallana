using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Guardianes.EditorTools
{
    /// <summary>
    /// Prepara los personajes y animaciones descargados de Mixamo (FBX for Unity): rig humanoide, clips en el sitio
    /// y en bucle, y un Animator común (quieto, caminar, correr, saltar, hablar, recoger) que comparten todos.
    /// </summary>
    public static class ArmarPersonajes
    {
        const string Base = "Assets/_Proyecto/Terceros/Mixamo/Resources/Mixamo";

        [MenuItem("Guardianes/Personaje/Preparar personajes de Mixamo")]
        public static void Preparar()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Base }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var mi = AssetImporter.GetAtPath(p) as ModelImporter;
                if (mi == null) continue;
                bool anim = p.Contains("/Animaciones/");
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = anim;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                if (anim)
                {
                    var clips = mi.defaultClipAnimations;
                    string n = System.IO.Path.GetFileNameWithoutExtension(p);
                    bool bucle = n.Contains("Idle") || n.Contains("Caminar") || n.Contains("Correr") || n.Contains("Hablar");
                    foreach (var c in clips)
                    {
                        c.name = n.Replace("Anim_", "");
                        c.loopTime = bucle; c.loopPose = bucle;
                        c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
                        c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
                    }
                    mi.clipAnimations = clips;
                }
                mi.SaveAndReimport();
                if (!anim)
                {
                    // las texturas vienen incrustadas en el FBX: se extraen para que los materiales las usen
                    string dir = Base + "/Texturas/" + System.IO.Path.GetFileNameWithoutExtension(p);
                    if (!AssetDatabase.IsValidFolder(dir)) System.IO.Directory.CreateDirectory(dir);
                    mi.ExtractTextures(dir);
                    AssetDatabase.Refresh();
                    foreach (var tg in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                    {
                        string tp = AssetDatabase.GUIDToAssetPath(tg);
                        var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                        if (ti == null) continue;
                        bool normal = tp.ToLowerInvariant().Contains("normal");
                        if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                        if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; ti.SaveAndReimport(); }
                    }
                    mi.SaveAndReimport();
                }
            }
            Controlador();
            AssetDatabase.SaveAssets();
            Debug.Log("[Personajes] Mixamo listo: rig humanoide y Animator en " + Base + "/Mixamo_Personaje.controller");
        }

        static AnimationClip Clip(string n) =>
            AssetDatabase.LoadAllAssetsAtPath(Base + "/Animaciones/Anim_" + n + ".fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

        static void Controlador()
        {
            string ruta = Base + "/Mixamo_Personaje.controller";
            AssetDatabase.DeleteAsset(ruta);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ruta);
            ac.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            ac.AddParameter("EnSuelo", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Saltar", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Hablando", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Recoger", AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;

            var loco = sm.AddState("Locomocion");
            var bt = new BlendTree { name = "Locomocion", blendParameter = "Velocidad", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(bt, ac);
            bt.AddChild(Clip("Idle"), 0f); bt.AddChild(Clip("Caminar"), 3.2f); bt.AddChild(Clip("Correr"), 6.5f);
            loco.motion = bt;
            sm.defaultState = loco;

            var saltar = sm.AddState("Saltar"); saltar.motion = Clip("Saltar");
            var hablar = sm.AddState("Hablar"); hablar.motion = Clip("Hablar");
            var recoger = sm.AddState("Recoger"); recoger.motion = Clip("Recoger");

            var t = sm.AddAnyStateTransition(saltar); t.AddCondition(AnimatorConditionMode.If, 0, "Saltar"); t.duration = 0.1f; t.canTransitionToSelf = false;
            var t2 = saltar.AddTransition(loco); t2.hasExitTime = true; t2.exitTime = 0.85f; t2.duration = 0.15f;
            var t3 = loco.AddTransition(hablar); t3.AddCondition(AnimatorConditionMode.If, 0, "Hablando"); t3.duration = 0.25f; t3.hasExitTime = false;
            var t4 = hablar.AddTransition(loco); t4.AddCondition(AnimatorConditionMode.IfNot, 0, "Hablando"); t4.duration = 0.25f; t4.hasExitTime = false;
            var t5 = sm.AddAnyStateTransition(recoger); t5.AddCondition(AnimatorConditionMode.If, 0, "Recoger"); t5.duration = 0.12f; t5.canTransitionToSelf = false;
            var t6 = recoger.AddTransition(loco); t6.hasExitTime = true; t6.exitTime = 0.8f; t6.duration = 0.2f;
            EditorUtility.SetDirty(ac);
        }
    }
}
