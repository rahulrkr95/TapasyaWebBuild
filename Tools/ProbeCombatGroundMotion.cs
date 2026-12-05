var root="Assets/Animations/Player/Combat/Axe/";
var paths=new[]{"Heavy/Axe_Heavy_Neutral.fbx","Combo/Axe_Combo_MountainBreaker.anim","Heavy/Axe_Heavy_Forward_InPlace.anim"};
var reports=new System.Collections.Generic.List<object>();
foreach(var path in paths){
var clip=UnityEditor.AssetDatabase.LoadAllAssetsAtPath(root+path).OfType<UnityEngine.AnimationClip>().First(c=>!c.name.StartsWith("__"));
var original=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
var go=UnityEngine.Object.Instantiate(original);go.hideFlags=UnityEngine.HideFlags.HideAndDontSave;go.SetActive(true);
var anim=go.GetComponentInChildren<UnityEngine.Animator>();anim.applyRootMotion=false;anim.enabled=true;anim.cullingMode=UnityEngine.AnimatorCullingMode.AlwaysAnimate;anim.Rebind();
var graph=UnityEngine.Playables.PlayableGraph.Create("Spell pose sampling");graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
var playable=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);var output=UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"pose",anim);UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output,playable);graph.Play();
var samples=new System.Collections.Generic.List<object>();
for(int i=0;i<=30;i++){UnityEngine.Playables.PlayableExtensions.SetTime(playable,clip.length*i/30f);graph.Evaluate(0);var hand=anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand);var left=anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftHand);samples.Add(new {t=i/30f,rightY=hand.position.y-go.transform.position.y,leftY=left.position.y-go.transform.position.y});}
reports.Add(new {path,length=clip.length,samples});graph.Destroy();UnityEngine.Object.DestroyImmediate(go);}
return reports;

