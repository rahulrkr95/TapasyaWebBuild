var root = "Assets/Kevin Iglesias/Human Animations/";
var spellRoot = root + "Unity Demo Scenes/Human Spellcasting Animations/";
var library = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.AstraVisualLibrary>("Assets/Resources/AstraVisuals.asset");
if (!library) { library = UnityEngine.ScriptableObject.CreateInstance<Tapasya.Combat.AstraVisualLibrary>(); UnityEditor.AssetDatabase.CreateAsset(library,"Assets/Resources/AstraVisuals.asset"); }
library.projectiles = new[] { "Human_Spell_Fireball", "Human_Spell_Ice", "Human_Spell_Fireball_Large" }.Select(n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(spellRoot+"Prefabs/Spells/"+n+".prefab")).ToArray();
if (library.projectiles.Any(x => !x)) throw new System.Exception("Missing spell effect prefab");
UnityEditor.EditorUtility.SetDirty(library);
var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
var machine = controller.layers[0].stateMachine.stateMachines.First(x=>x.stateMachine.name=="Combat").stateMachine;
var clips = new[] { "Directional/HumanM@MagicAttackDirect1H01_R", "Directional/HumanM@MagicAttackDirect1H01_L", "Omnidirectional/HumanM@MagicAttackOmni01", "Directional/HumanM@MagicAttackDirect2H01" };
var report = new System.Collections.Generic.List<string>();
for (int i=0;i<4;i++) {
 var path = clips[i].StartsWith("Directional/")
     ? "Assets/Animations/Player/Combat/Astras/" + System.IO.Path.GetFileName(clips[i]) + ".fbx"
     : root + "Animations/Male/Combat/Spellcasting/MagicAttacks/" + clips[i] + ".fbx";
 var clip=UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path).OfType<UnityEngine.AnimationClip>().FirstOrDefault(x=>!x.name.StartsWith("__"));
 if(!clip)throw new System.Exception("Missing animation "+path);
 var state=machine.states.First(x=>x.state.name=="Astra"+i).state;state.motion=clip;
 var move=UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.CombatMove>("Assets/Resources/AstraInvocations/Astra"+i+".asset");
 move.playbackSpeed=1;move.damage=0;UnityEditor.EditorUtility.SetDirty(move);report.Add(state.name+" = "+clip.name);
}
UnityEditor.EditorUtility.SetDirty(controller);
foreach(var guid in UnityEditor.AssetDatabase.FindAssets("t:Material",new[]{spellRoot,root+"Materials"})) {
 var path=UnityEditor.AssetDatabase.GUIDToAssetPath(guid);var mat=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
 if(!mat.shader || mat.shader.name=="Standard" || mat.shader.name.StartsWith("Legacy Shaders/")) {
 var color=mat.HasProperty("_Color")?mat.GetColor("_Color"):UnityEngine.Color.white;
 var texture=mat.HasProperty("_MainTex")?mat.GetTexture("_MainTex"):null;
 mat.shader=UnityEngine.Shader.Find("Universal Render Pipeline/Lit");mat.SetColor("_BaseColor",color);mat.SetTexture("_BaseMap",texture);UnityEditor.EditorUtility.SetDirty(mat);report.Add("Converted "+path);
 }
}
UnityEditor.AssetDatabase.SaveAssets();return report;
