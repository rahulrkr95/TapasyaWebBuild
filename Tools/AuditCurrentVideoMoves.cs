var player=UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.ShastraCombatController>();
if(!player)throw new System.Exception("Arena player missing");
var animator=player.animationBridge.animator;
var controller=animator.runtimeAnimatorController;
var overrides=controller as UnityEngine.AnimatorOverrideController;
var baseController=overrides?overrides.runtimeAnimatorController:controller;
var states=UnityEditor.AssetDatabase.LoadAllAssetsAtPath(UnityEditor.AssetDatabase.GetAssetPath(baseController)).OfType<UnityEditor.Animations.AnimatorState>().ToArray();
var moves=new System.Collections.Generic.List<Tapasya.Combat.CombatMove>();
foreach(var style in new[]{player.weaponStyle,player.unarmedStyle}){moves.AddRange(style.lightCombo);moves.AddRange(style.airLightCombo);moves.Add(style.heavy);moves.Add(style.airHeavy);moves.Add(style.counter);moves.Add(style.counterAlternative);foreach(var combo in style.attackCombos)moves.AddRange(combo.moves);}
foreach(var field in typeof(Tapasya.Combat.ShastraCombatController).GetFields().Where(f=>f.FieldType==typeof(Tapasya.Combat.CombatMove)))moves.Add((Tapasya.Combat.CombatMove)field.GetValue(player));
for(int i=0;i<Tapasya.Combat.AstraComboInput.Sequences.Length;i++)moves.Add(UnityEngine.Resources.Load<Tapasya.Combat.CombatMove>("AstraInvocations/Astra"+i));
moves.Add(UnityEngine.Resources.Load<Tapasya.Combat.CombatMove>("CombatStyles/AxeCounter"));
var lines=new System.Collections.Generic.List<string>{"# Current assigned moves — 10 November 2026","","Scene: "+player.gameObject.scene.path,"Controller: "+UnityEditor.AssetDatabase.GetAssetPath(controller),"","| Move | State | Effective clip | Clip asset | Damage |","|---|---|---|---|---|"};
foreach(var move in moves.Where(m=>m).Distinct()){
var state=states.FirstOrDefault(s=>s.name==move.stateName.Split('.').Last());var clip=state?state.motion as UnityEngine.AnimationClip:null;if(overrides&&clip)clip=overrides[clip];
lines.Add("| "+move.name+" | "+move.stateName+" | "+(clip?clip.name:"MISSING")+" | "+(clip?UnityEditor.AssetDatabase.GetAssetPath(clip):"")+" | "+move.damage+" |");}
System.IO.Directory.CreateDirectory("Artifacts/AllMovesHitAreas");System.IO.File.WriteAllLines("Artifacts/AllMovesHitAreas/current-move-audit.md",lines);
return new{moves=lines.Count-7,missing=lines.Count(l=>l.Contains("MISSING")),combos=new[]{player.weaponStyle,player.unarmedStyle}.Select(s=>new{style=s.name,sequences=s.attackCombos.Select(c=>c.sequence).ToArray()}).ToArray(),controller=UnityEditor.AssetDatabase.GetAssetPath(controller)};

