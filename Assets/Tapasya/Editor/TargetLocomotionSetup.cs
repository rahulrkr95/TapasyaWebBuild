using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class TargetLocomotionSetup
    {
        [MenuItem("Tools/Tapasya/Integrate Target Movement Animations")]
        public static void Apply()
        {
            string[] files = { "Walk_Backward", "Strafe_Left", "Strafe_Right" };
            string[] names = { "Walk Backward", "Strafe Left", "Strafe Right" };
            var clips = new AnimationClip[3];
            for (int i=0;i<files.Length;i++)
            {
                string path="Assets/Animations/Player/Locomotion/"+files[i]+".fbx";
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                var settings=importer.clipAnimations.Length>0?importer.clipAnimations:importer.defaultClipAnimations;
                foreach(var clip in settings)
                {
                    clip.name=names[i]; clip.loopTime=true; clip.loopPose=true;
                    clip.lockRootRotation=true; clip.keepOriginalOrientation=true;
                    clip.lockRootPositionXZ=true; clip.keepOriginalPositionXZ=true;
                    clip.lockRootHeightY=true; clip.keepOriginalPositionY=true;
                }
                importer.clipAnimations=settings; importer.SaveAndReimport();
                clips[i]=ShastraAnimationSetup.Clip(path);
            }
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            foreach(var parameter in new[]{"TargetLocomotion","TargetMoveX","TargetMoveY"})
                if(!controller.parameters.Any(p=>p.name==parameter)) controller.AddParameter(parameter,AnimatorControllerParameterType.Float);
            var state=controller.layers[0].stateMachine.states.First(s=>s.state.name=="Idle Walk Run Blend").state;
            var original=state.motion as BlendTree;
            if(original.name=="Target Movement Selector") original=original.children[0].motion as BlendTree;
            var idle=original.children.OrderBy(c=>c.threshold).First().motion;
            var walk=original.children.OrderBy(c=>c.threshold).Skip(1).First().motion;
            var directional=AssetDatabase.LoadAllAssetsAtPath(ShastraAnimationSetup.ControllerPath).OfType<BlendTree>().FirstOrDefault(t=>t.name=="Target Directional Movement");
            if(!directional) { directional=new BlendTree { name="Target Directional Movement" }; AssetDatabase.AddObjectToAsset(directional,controller); }
            directional.blendType=BlendTreeType.FreeformCartesian2D; directional.blendParameter="TargetMoveX"; directional.blendParameterY="TargetMoveY";
            directional.children=new ChildMotion[0];
            directional.AddChild(idle,Vector2.zero); directional.AddChild(walk,Vector2.up);
            directional.AddChild(clips[0],Vector2.down); directional.AddChild(clips[1],Vector2.left); directional.AddChild(clips[2],Vector2.right);
            var selector=state.motion as BlendTree;
            if(selector.name!="Target Movement Selector") { selector=new BlendTree { name="Target Movement Selector" }; AssetDatabase.AddObjectToAsset(selector,controller); }
            selector.blendType=BlendTreeType.Simple1D; selector.blendParameter="TargetLocomotion"; selector.useAutomaticThresholds=false;
            selector.children=new ChildMotion[0]; selector.AddChild(original,0); selector.AddChild(directional,1); state.motion=selector;
            foreach(var player in Object.FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None))
            {
                if(!player.GetComponent<TargetLocomotionAnimation>()) Undo.AddComponent<TargetLocomotionAnimation>(player.gameObject);
                player.GetComponent<Animator>().applyRootMotion=false;
                EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            }
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("Target movement installed: Walk Backward, Strafe Left, Strafe Right; looping and root motion baked.");
        }
    }
}
