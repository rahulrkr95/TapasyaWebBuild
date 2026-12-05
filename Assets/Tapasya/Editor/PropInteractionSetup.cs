using System;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tapasya.Editor
{
    public static class PropInteractionSetup
    {
        public const string ThrowPath = "Assets/AnimationArchive/Unused/Player/Interaction/Armature@Throw Object.fbx";
        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/'); Folder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
        [MenuItem("Tools/Tapasya/Set Up Light Object Pickup And Throw")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            Folder("Assets/Animations/Player/Interaction"); Folder("Assets/Resources/Interaction");
            if (!AssetDatabase.LoadMainAssetAtPath(ThrowPath))
            {
                string error = AssetDatabase.MoveAsset("Assets/AnimationArchive/Armature@Throw Object.fbx", ThrowPath);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(ThrowPath);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importCameras = importer.importLights = false;
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = "ThrowObject"; c.loopTime = c.loopPose = false;
                c.lockRootRotation = c.lockRootPositionXZ = c.lockRootHeightY = true;
                c.keepOriginalOrientation = c.keepOriginalPositionXZ = c.keepOriginalPositionY = true;
            }
            importer.clipAnimations = clips; importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(ThrowPath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
            if (!clip.humanMotion) throw new InvalidOperationException("Throw clip is not humanoid.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var root = controller.layers[0].stateMachine;
            var combat = root.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
            var state = combat.states.FirstOrDefault(s => s.state.name == "ThrowObject").state;
            if (!state)
            {
                state = combat.AddState("ThrowObject");
                var exit = state.AddTransition(root.defaultState); exit.hasExitTime = false; exit.duration = .08f; exit.hasFixedDuration = true;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive");
            }
            state.motion = clip; state.speed = 1; EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
            const string movePath = "Assets/Resources/Interaction/ThrowObject.asset";
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(movePath);
            if (!move) { move = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move, movePath); }
            move.stateName = "Base Layer.Combat.ThrowObject"; move.playbackSpeed = 1; move.damage = 0; move.inPlace = true; EditorUtility.SetDirty(move);
            const string inputPath = "Assets/Tapasya/Input/Shastra.inputactions";
            var actions = InputActionAsset.FromJson(File.ReadAllText(inputPath));
            var map = actions.FindActionMap("Player", true);
            if (map.FindAction("PickupThrow") == null)
            {
                var action = map.AddAction("PickupThrow", InputActionType.Button);
                action.AddBinding("<Keyboard>/f", groups: "KeyboardMouse"); action.AddBinding("<Gamepad>/buttonWest", groups: "Gamepad");
                File.WriteAllText(inputPath, actions.ToJson()); AssetDatabase.ImportAsset(inputPath);
            }
            UnityEngine.Object.DestroyImmediate(actions);
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Tapasya/Scenes/ForestArena.unity");
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity", OpenSceneMode.Additive);
            bool wasDirty = scene.isDirty;
            var group = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Future throwable props" || g.name == "Throwable props");
            if (!group) { ArenaThrowablePropsSetup.Place(); group = scene.GetRootGameObjects().First(g => g.name == "Future throwable props"); }
            Undo.RecordObject(group, "Enable throwable props"); group.name = "Throwable props";
            int count = 0;
            foreach (Transform child in group.transform)
            {
                if (!child.GetComponent<Collider>()) continue;
                var body = child.GetComponent<Rigidbody>(); if (!body) body = Undo.AddComponent<Rigidbody>(child.gameObject);
                body.mass = child.name.Contains("crate") ? 3 : child.name.Contains("pot") ? 1.5f : 1;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                if (!child.GetComponent<LightThrowable>()) Undo.AddComponent<LightThrowable>(child.gameObject);
                count++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            MoveReferencedArchiveAnimations();
            Debug.Log("PROP INTERACTION SETUP PASS: humanoid throw, F/gamepad X input, screen button and " + count + " light props.");
        }
        [MenuItem("Tools/Tapasya/Move Used Archive Animations")]
        public static void MoveReferencedArchiveAnimations()
        {
            var roots = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Tapasya" })
                .Concat(AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Tapasya" }))
                .Concat(AssetDatabase.FindAssets("t:RuntimeAnimatorController", new[] { "Assets/Tapasya", "Assets/Animations" }))
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("/RPG/")).ToArray();
            var used = AssetDatabase.GetDependencies(roots, true).Where(p => p.StartsWith("Assets/AnimationArchive/") &&
                (p.EndsWith(".anim") || (p.EndsWith(".fbx") && AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Any()))).Distinct().ToArray();
            var rows = File.Exists(AnimationAssetPaths.MapPath) ? File.ReadAllLines(AnimationAssetPaths.MapPath).ToList() : new System.Collections.Generic.List<string>();
            foreach (string source in used)
            {
                string file = Path.GetFileName(source);
                string category = source.Contains("/Enemies/") ? "Enemies" : file.Contains("Equip") || file.Contains("Disarm") ? "Equipment" : file.Contains("Throw") ? "Interaction" : "Gameplay";
                string folder = (category == "Enemies" ? "Assets/Animations/" : "Assets/Animations/Player/") + category; Folder(folder);
                string guid = AssetDatabase.AssetPathToGUID(source), destination = folder + "/" + file;
                if (AssetDatabase.LoadMainAssetAtPath(destination)) destination = folder + "/" + Path.GetFileNameWithoutExtension(file) + "_" + guid.Substring(0, 6) + Path.GetExtension(file);
                string error = AssetDatabase.MoveAsset(source, destination);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                for (int i = 0; i < rows.Count; i++)
                {
                    var parts = rows[i].Split('\t'); if (parts.Length == 3 && parts[1] == source) rows[i] = parts[0] + "\t" + destination + "\t" + guid;
                }
                rows.Add(source + "\t" + destination + "\t" + guid);
            }
            rows.Add("Assets/AnimationArchive/Armature@Throw Object.fbx\t" + ThrowPath + "\t" + AssetDatabase.AssetPathToGUID(ThrowPath));
            File.WriteAllLines(AnimationAssetPaths.MapPath, rows.Distinct()); AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Artifacts/InteractionReview");
            File.WriteAllLines("Artifacts/InteractionReview/moved-animations.tsv", rows.Where(r => r.StartsWith("Assets/AnimationArchive/")));
        }
    }
}
