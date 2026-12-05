// Configure existing-project fire visuals without changing vendor materials.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Stop Play mode first.");
var library = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.AstraVisualLibrary>("Assets/Resources/AstraVisuals.asset");
var spellRoot = "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/";
library.fireExplosion = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(spellRoot + "Prefabs/Spells/Human_Spell_Shockwave_Explosion.prefab");
library.fireBurst = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Vefects/Free Fire VFX URP/Particles/VFX_Fire_01_Big_Simple.prefab");
library.groundFire = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Vefects/Free Fire VFX URP/Particles/VFX_Fire_Floor_01.prefab");
library.boulder = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/Rocks/Forest/Prefabs/UNS_Standard_Rock_01.prefab");
var materialPath="Assets/Resources/AgniFireSprites.mat";
var material=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(materialPath);
if(!material){material=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Particles/Unlit"));UnityEditor.AssetDatabase.CreateAsset(material,materialPath);}
material.SetTexture("_BaseMap",UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(spellRoot+"Textures/Human_Spell_Flame_Texture.tga"));
material.SetColor("_BaseColor",UnityEngine.Color.white);
material.SetFloat("_Surface",1);material.SetFloat("_Blend",2);material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);
material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One);
material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");material.renderQueue=3000;
library.fireSpriteMaterial=material;
library.agniVisualScale=2.2f;library.agniExplosionRadius=3;library.agniDamage=35;
library.groundFireDuration=4;library.groundFireDamagePerSecond=8;
UnityEditor.EditorUtility.SetDirty(material);UnityEditor.EditorUtility.SetDirty(library);
// Bake the four ground pounds from the checked in-place overhead combat motion.
var source = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(
    "Assets/AnimationArchive/Unused/Player/Combat/Parashu/Axe_Heavy_Forward_InPlace.anim");
if (!source || !source.humanMotion) throw new System.Exception("Missing checked humanoid overhead combat clip.");
const int outputRate = 60, quickFrames = 48, finalFrames = 120, blendFrames = 8;
const float sourceContact = 43f / 30;
var sourceStart = new[] { .2f, .2f, .2f, .3f };
var sourceSpeed = new[] { 2f, 2f, 2f, 1f };
var outputStart = new[] { 0, quickFrames, quickFrames * 2, quickFrames * 3 };
int totalFrames = quickFrames * 3 + finalFrames;
float duration = (float)totalFrames / outputRate;
var bindings = UnityEditor.AnimationUtility.GetCurveBindings(source);
var sourceCurves = bindings.ToDictionary(b => b.propertyName, b => UnityEditor.AnimationUtility.GetEditorCurve(source, b));

string MirroredName(string name)
{
    if (name.StartsWith("Left", System.StringComparison.Ordinal)) return "Right" + name.Substring(4);
    if (name.StartsWith("Right", System.StringComparison.Ordinal)) return "Left" + name.Substring(5);
    return name;
}

bool IsArm(string name, string side) => name.StartsWith(side + " Shoulder", System.StringComparison.Ordinal) ||
    name.StartsWith(side + " Arm", System.StringComparison.Ordinal) ||
    name.StartsWith(side + " Forearm", System.StringComparison.Ordinal) ||
    name.StartsWith(side + " Hand", System.StringComparison.Ordinal) ||
    name.StartsWith(side + "Hand.", System.StringComparison.Ordinal);

float Sample(string name, int strike, int frame)
{
    bool mirrored = strike == 1;
    string sourceName = mirrored ? MirroredName(name) : name;
    if (!sourceCurves.TryGetValue(sourceName, out var curve)) curve = sourceCurves[name];
    float time = sourceStart[strike] + (frame - outputStart[strike]) * sourceSpeed[strike] / outputRate;
    float value = curve.Evaluate(time);

    if (strike < 3 && IsArm(name, mirrored ? "Right" : "Left"))
        value = UnityEngine.Mathf.Lerp(value, curve.Evaluate(.18f), .94f);
    if (strike < 3 && name == "RootT.y")
    {
        float standing = curve.Evaluate(0);
        if (value > standing) value = UnityEngine.Mathf.Lerp(standing, value, .45f);
    }
    if (mirrored && (name.EndsWith("Left-Right", System.StringComparison.Ordinal) ||
        name == "RootT.x" || name == "RootQ.y" || name == "RootQ.z" ||
        name.EndsWith("HandT.x", System.StringComparison.Ordinal) ||
        name.EndsWith("FootT.x", System.StringComparison.Ordinal) ||
        name.EndsWith("HandQ.y", System.StringComparison.Ordinal) ||
        name.EndsWith("HandQ.z", System.StringComparison.Ordinal) ||
        name.EndsWith("FootQ.y", System.StringComparison.Ordinal) ||
        name.EndsWith("FootQ.z", System.StringComparison.Ordinal))) value = -value;
    return value;
}

var result = UnityEngine.Object.Instantiate(source);
result.name = "Bhookamp_Four_Ground_Pounds";
result.ClearCurves();
result.frameRate = outputRate;
var curves = new UnityEngine.AnimationCurve[bindings.Length];
for (int i = 0; i < bindings.Length; i++)
{
    string name = bindings[i].propertyName;
    var keys = new UnityEngine.Keyframe[totalFrames + 1];
    for (int frame = 0; frame <= totalFrames; frame++)
    {
        int strike = UnityEngine.Mathf.Min(3, frame / quickFrames);
        float value = Sample(name, strike, frame);
        int sinceCut = frame - outputStart[strike];
        if (strike > 0 && sinceCut < blendFrames)
        {
            float blend = UnityEngine.Mathf.SmoothStep(0, 1, (float)sinceCut / blendFrames);
            value = UnityEngine.Mathf.Lerp(Sample(name, strike - 1, outputStart[strike]), value, blend);
        }
        keys[frame] = new UnityEngine.Keyframe((float)frame / outputRate, value);
    }
    curves[i] = new UnityEngine.AnimationCurve(keys);
}
UnityEditor.AnimationUtility.SetEditorCurves(result, bindings, curves);
UnityEditor.AnimationUtility.SetAnimationEvents(result, new UnityEngine.AnimationEvent[0]);
var settings = UnityEditor.AnimationUtility.GetAnimationClipSettings(source);
settings.startTime = 0;
settings.stopTime = duration;
settings.loopTime = false;
UnityEditor.AnimationUtility.SetAnimationClipSettings(result, settings);
const string previousPath = "Assets/Animations/Player/Combat/Parvata_Three_Ground_Strikes.anim";
const string resultPath = "Assets/Animations/Player/Combat/Astras/Bhookamp_Four_Ground_Pounds.anim";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(previousPath))
{
    string error = UnityEditor.AssetDatabase.MoveAsset(previousPath, resultPath);
    if (!string.IsNullOrEmpty(error)) throw new System.Exception(error);
}
var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(resultPath);
if (existing)
{
    UnityEditor.EditorUtility.CopySerialized(result, existing);
    UnityEngine.Object.DestroyImmediate(result);
    result = existing;
}
else UnityEditor.AssetDatabase.CreateAsset(result, resultPath);
var controller=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
var machine=controller.layers[0].stateMachine.stateMachines.First(x=>x.stateMachine.name=="Combat").stateMachine;
var state=machine.states.Select(x=>x.state).FirstOrDefault(x=>x.name=="Astra4")??machine.AddState("Astra4");state.motion=result;state.speed=1;state.writeDefaultValues=true;
if(state.transitions.Length==0){foreach(var original in machine.states.First(x=>x.state.name=="Astra0").state.transitions){var transition=original.isExit?state.AddExitTransition():state.AddTransition(original.destinationState);transition.hasExitTime=original.hasExitTime;transition.exitTime=original.exitTime;transition.hasFixedDuration=original.hasFixedDuration;transition.duration=original.duration;transition.conditions=original.conditions;}}
var movePath="Assets/Resources/AstraInvocations/Astra4.asset";
var move=UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.CombatMove>(movePath);
if(!move){move=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.CombatMove>("Assets/Resources/AstraInvocations/Astra0.asset"));UnityEditor.AssetDatabase.CreateAsset(move,movePath);}
move.name="Invoke Bhookamp";move.stateName="Base Layer.Combat.Astra4";move.playbackSpeed=1;move.damage=0;move.inPlace=true;move.useBodyHitbox=true;
move.hitStart=move.hitEnd=.99f;move.comboStart=move.comboEnd=1;move.allowHitCancels=false;move.recoveryStart=move.recoveryEnd=1;move.entryBlendDuration=.08f;move.exitBlendDuration=.12f;
library.groundStrikeTimes = Enumerable.Range(0, 4)
    .Select(i => (outputStart[i] / (float)outputRate + (sourceContact - sourceStart[i]) / sourceSpeed[i]) / duration)
    .ToArray();
UnityEditor.EditorUtility.SetDirty(result);
UnityEditor.EditorUtility.SetDirty(library);UnityEditor.EditorUtility.SetDirty(move);UnityEditor.EditorUtility.SetDirty(controller);
foreach (var asset in new UnityEngine.Object[] { result, library, move, controller }) UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
return new{source=source.name,clip=result.name,duration=result.length,strikes=library.groundStrikeTimes,agniScale=library.agniVisualScale};
