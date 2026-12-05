using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class BrawlerAnimationSetup
    {
        const string Root = "Assets/Animations";
        const string Pack = "Assets/Brawler Animations Sample/Animations/";
        const string Archive = "Assets/Animations/RPG/DoubleL";
        static void Folder(string p)
        { if (AssetDatabase.IsValidFolder(p)) return; int i=p.LastIndexOf('/'); Folder(p.Substring(0,i)); AssetDatabase.CreateFolder(p.Substring(0,i),p.Substring(i+1)); }
        static void Move(string from,string to,List<string> map)
        {
            if(from==to || !AssetDatabase.LoadMainAssetAtPath(from))return;
            Folder(Path.GetDirectoryName(to).Replace('\\','/'));
            if(AssetDatabase.LoadMainAssetAtPath(to))throw new Exception("Destination exists: "+to);
            string guid=AssetDatabase.AssetPathToGUID(from),error=AssetDatabase.MoveAsset(from,to);
            if(!string.IsNullOrEmpty(error)||AssetDatabase.AssetPathToGUID(to)!=guid)throw new Exception("Asset move failed: "+from+" "+error);
            // Update earlier moves too, so setup scripts resolve directly to the current path.
            for(int i=0;i<map.Count;i++){var c=map[i].Split('\t');if(c.Length==3 && c[1]==from)map[i]=c[0]+"\t"+to+"\t"+guid;}
            map.Add(from+"\t"+to+"\t"+guid);
        }
        static AnimationClip Clip(string name,List<string> map,bool loop=false)
        {
            string path=Root+"/Player/Combat/Unarmed/Brawler/"+name+".fbx";
            Move(Pack+name+".fbx",path,map);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            if(!importer || importer.animationType!=ModelImporterAnimationType.Human)throw new Exception("Humanoid clip required: "+path);
            importer.importCameras=importer.importLights=false;
            var settings=importer.clipAnimations.Length>0?importer.clipAnimations:importer.defaultClipAnimations;
            foreach(var c in settings){c.loopTime=loop;c.loopPose=loop;c.lockRootRotation=true;c.lockRootPositionXZ=true;c.lockRootHeightY=true;}
            importer.clipAnimations=settings;importer.SaveAndReimport();
            return ShastraAnimationSetup.Clip(path);
        }
        static AnimatorState State(AnimatorStateMachine combat,string name,AnimationClip clip,float speed=1,bool mirror=false)
        {var s=combat.states.First(p=>p.state.name==name).state;s.motion=clip;s.speed=1;s.mirror=mirror;EditorUtility.SetDirty(s);return s;}
        static void ReplaceTree(BlendTree tree,AnimationClip idle,AnimationClip forward,AnimationClip backward)
        {
            var children=tree.children;
            for(int i=0;i<children.Length;i++)
            {
                if(children[i].motion is BlendTree nested)ReplaceTree(nested,idle,forward,backward);
                else if(children[i].motion is AnimationClip c)
                {
                    children[i].timeScale=1;
                    string n=c.name.ToLowerInvariant();
                    if(n.Contains("idle"))children[i].motion=idle;
                    else if(n.Contains("back")||n.EndsWith("_b"))children[i].motion=backward;
                    else if(n.Contains("walk")&&!n.Contains("land")&&!n.Contains("strafe"))children[i].motion=forward;
                }
            }
            tree.children=children;EditorUtility.SetDirty(tree);
        }
        static void MoveSettings(string name,HumanBodyBones bone,float speed)
        {
            var m=AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Combat/Unarmed/"+name+".asset");
            m.playbackSpeed=1;m.hitBone=bone;m.hitStart=.25f;m.hitEnd=.65f;m.comboStart=.65f;m.comboEnd=.95f;
            EditorUtility.SetDirty(m);
        }
        [MenuItem("Tools/Tapasya/Use Brawler Animations And Archive RPG Pack")]
        public static string Apply()
        {
            if(Application.isPlaying)throw new Exception("Exit Play mode first");
            var map=File.Exists(AnimationAssetPaths.MapPath)?File.ReadAllLines(AnimationAssetPaths.MapPath).ToList():new List<string>();
            var punch1=Clip("Atk_P_1",map);var punch2=Clip("Atk_P_2",map);
            var kick1=Clip("Atk_K_1",map);var kick2=Clip("Atk_K_2",map);
            var guard=Clip("Guard_Idle",map,true);var idle=Clip("Fight_Idle",map,true);
            var hit=Clip("Hit_F",map);var stagger=Clip("Hit_B",map);
            var forward=Clip("Walk_F",map,true);var backward=Clip("Walk_B",map,true);
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var combat=controller.layers[0].stateMachine.stateMachines.First(s=>s.stateMachine.name=="Combat").stateMachine;
            State(combat,"FistHook",punch1);State(combat,"FistHookReturn",punch2,1,true);
            State(combat,"FistKnee",kick1);State(combat,"FistRoundhouse",kick2);State(combat,"FistRoundhouseReturn",kick2,1,true);
            State(combat,"FistBlock",guard);State(combat,"LightHit",hit,hit.length/.3f);State(combat,"Stagger",stagger,stagger.length/.8f);
            foreach(var tree in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)).OfType<BlendTree>().Where(t=>t.name.StartsWith("Unarmed ")))
                ReplaceTree(tree,idle,forward,backward);
            MoveSettings("FistHook",HumanBodyBones.LeftHand,1.1f);MoveSettings("FistHookReturn",HumanBodyBones.RightHand,1.5f);
            MoveSettings("FistKnee",HumanBodyBones.RightFoot,1.5f);MoveSettings("FistRoundhouse",HumanBodyBones.RightFoot,1.25f);MoveSettings("FistRoundhouseReturn",HumanBodyBones.LeftFoot,1.25f);
            var brawler=AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>("Assets/Tapasya/Enemies/BareFistBrawler.overrideController");
            // The enemy uses the HumanM dummy avatar. Keep its matching forward-facing
            // punch and idle instead of the player avatar's Brawler stance.
            brawler["Axe_Light_01"]=ShastraAnimationSetup.Clip("Assets/AnimationArchive/Unused/Enemies/HumanM@AttackPunch01_R.fbx");
            brawler["Idle"]=ShastraAnimationSetup.Clip("Assets/AnimationArchive/Unused/Enemies/HumanM@CombatIdle01.fbx");
            EditorUtility.SetDirty(brawler);
            EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            // Preserve the entire RPG package, including its avatar and demonstration assets.
            Move("Assets/DoubleL",Archive,map);
            Move(Root+"/Player/Combat/Reactions/Hit_B_5_InPlace.fbx",Archive+"/FBX Unity/Hit/InPlace/Hit_B_5_InPlace.fbx",map);
            var live=AssetDatabase.FindAssets("t:RuntimeAnimatorController",new[]{"Assets/Tapasya",Root})
                .Select(AssetDatabase.GUIDToAssetPath).Where(p=>!p.StartsWith(Root+"/RPG/"))
                .Select(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>).Where(c=>c).ToArray();
            var used=new HashSet<string>(live.SelectMany(c=>c.animationClips).Where(c=>c).Select(AssetDatabase.GetAssetPath));
            foreach(string p in Directory.GetFiles(Root,"*.fbx",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')).ToArray())
            {
                if(p.StartsWith(Root+"/RPG/")||used.Contains(p))continue;
                Move(p,"Assets/AnimationArchive/Unused/"+p.Substring(Root.Length+1),map);
            }
            File.WriteAllLines(AnimationAssetPaths.MapPath,map.Distinct());
            AssetDatabase.SaveAssets();
            WriteIndex(controller,used);
            // A removable RPG archive must not be in gameplay's dependency chain.
            foreach(var c in live)
                if(AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(c),true).Any(p=>p.StartsWith(Root+"/RPG/")))
                    throw new Exception("Gameplay still depends on RPG archive: "+c.name);
            AssetDatabase.Refresh();
            Selection.activeObject=AssetDatabase.LoadMainAssetAtPath(Root);EditorGUIUtility.PingObject(Selection.activeObject);
            SharedPlayerAvatarSetup.Apply();
            return "Brawler integration complete; RPG package archived; no gameplay controller depends on RPG assets. Used files: "+used.Count;
        }
        static void WriteIndex(AnimatorController controller,HashSet<string> used)
        {
            var lines=new List<string>{"# Animation review","","Brawler supplies unarmed punches, kicks, guard, combat idle, forward/backward walking, and hit reactions. Axe-specific animations remain unchanged.","","RPG/DoubleL contains the complete unused RPG package. Gameplay controllers have no dependencies on this archive. Unused former combat clips live outside this folder in Assets/AnimationArchive/Unused.","","## Used animation files",""};
            lines.AddRange(used.Where(p=>p.EndsWith(".fbx")).OrderBy(p=>p).Select(p=>"- "+p));
            File.WriteAllLines(Root+"/README.md",lines);
        }
    }
}
