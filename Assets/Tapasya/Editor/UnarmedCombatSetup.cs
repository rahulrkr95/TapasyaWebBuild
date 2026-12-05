using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class UnarmedCombatSetup
    {
        public const string AnimationRoot = "Assets/Animations/Player/";
        const string Fists = AnimationRoot + "Combat/Unarmed/";
        const string Styles = "Assets/Resources/CombatStyles/";
        const string Moves = "Assets/Tapasya/Combat/Unarmed/";
        const string PlayerPrefab = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
        static void Folder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/'); Folder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
        static void Move(string source, string destination)
        {
            Folder(destination.Substring(0, destination.LastIndexOf('/')));
            if (!AssetDatabase.LoadMainAssetAtPath(source))
            { if (!AssetDatabase.LoadMainAssetAtPath(destination)) throw new InvalidOperationException("Missing animation " + source); return; }
            string error = AssetDatabase.MoveAsset(source, destination);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        }
        static AnimationClip Configure(string path, string name, int first, int last, bool loop = false, bool original = false, float rotation = 0)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importCameras = importer.importLights = false;
            var settings = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            var clip = settings[0]; clip.name = name; clip.firstFrame = first; clip.lastFrame = last;
            clip.loopTime = loop; clip.loopPose = loop;
            clip.rotationOffset = rotation;
            clip.lockRootRotation = true; clip.keepOriginalOrientation = original;
            clip.lockRootHeightY = true; clip.keepOriginalPositionY = true;
            clip.lockRootPositionXZ = original; clip.keepOriginalPositionXZ = original;
            importer.clipAnimations = new[] { clip }; importer.SaveAndReimport();
            return ShastraAnimationSetup.Clip(path);
        }
        static void State(AnimatorStateMachine machine, AnimatorStateMachine root, string name, AnimationClip clip, bool mirror = false, bool exit = true)
        {
            var state = machine.states.FirstOrDefault(s => s.state.name == name).state;
            if (!state) state = machine.AddState(name);
            state.motion = clip; state.speed = 1; state.mirror = mirror;
            if (exit && state.transitions.Length == 0)
            {
                var transition = state.AddTransition(root.defaultState); transition.hasExitTime = false;
                transition.duration = .08f; transition.hasFixedDuration = true;
                transition.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive");
                transition.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatBlock");
            }
        }
        static CombatMove Attack(string name, HumanBodyBones bone, float speed, float damage, float start, float end, string state = null)
        {
            var move = Asset<CombatMove>(Moves + name + ".asset");
            move.stateName = "Base Layer.Combat." + (state ?? name); move.playbackSpeed = 1;
            move.damage = damage; move.useBodyHitbox = true; move.hitBone = bone;
            move.bodyHitHalfExtents = new Vector3(.24f, .24f, .28f);
            move.hitStart = start; move.hitEnd = end; move.comboStart = Mathf.Max(end, .56f); move.comboEnd = .95f;
            move.knockbackDistance = .15f; move.knockbackDuration = .12f;
            EditorUtility.SetDirty(move); return move;
        }
        static T Asset<T>(string path) where T : ScriptableObject
        {
            Folder(path.Substring(0, path.LastIndexOf('/')));
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
            return asset;
        }
        static BlendTree UnarmedTree(BlendTree original, AnimationClip idle, AnimatorController controller)
        {
            var tree = UnityEngine.Object.Instantiate(original); tree.name = "Unarmed " + original.name;
            AssetDatabase.AddObjectToAsset(tree, controller);
            var children = tree.children;
            for (int i = 0; i < children.Length; i++)
                if (children[i].motion is BlendTree nested) children[i].motion = UnarmedTree(nested, idle, controller);
                else if (children[i].motion && children[i].motion.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0) children[i].motion = idle;
            tree.children = children; return tree;
        }
        [MenuItem("Tools/Tapasya/Integrate Unarmed Animations")]
        public static void Apply()
        { BrawlerAnimationSetup.Apply(); }
        static ShastraCombatController.AttackCombo Combo(string name,string sequence,params CombatMove[] moves) => new ShastraCombatController.AttackCombo { name=name,sequence=sequence,moves=moves };
        static void Assign(ShastraCombatController player,CombatStyle fists,CombatStyle axe,CombatMove sheathe,CombatMove draw)
        { player.unarmedStyle=fists; player.weaponStyle=axe; player.sheathe=sheathe; player.unsheathe=draw; EditorUtility.SetDirty(player); }
    }
}
