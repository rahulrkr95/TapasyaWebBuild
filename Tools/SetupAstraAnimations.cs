var clip = System.Array.Find(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/AnimationArchive/Unused/Player/Interaction/Armature@Throw Object.fbx"), x => x is UnityEngine.AnimationClip && !x.name.StartsWith("__")) as UnityEngine.AnimationClip;
if (!clip) throw new System.Exception("Invocation throw animation missing");
System.IO.Directory.CreateDirectory("Assets/Resources/AstraInvocations"); UnityEditor.AssetDatabase.Refresh();
for (int i = 0; i < 4; i++)
{
    string path = "Assets/Resources/AstraInvocations/Astra" + i + ".asset";
    var move = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.CombatMove>(path);
    if (!move) { move = UnityEngine.ScriptableObject.CreateInstance<Tapasya.Combat.CombatMove>(); UnityEditor.AssetDatabase.CreateAsset(move,path); }
    move.name = new[] { "Invoke Agni", "Invoke Hima", "Invoke Varunastra", "Invoke Vahni Vrishti" }[i];
    move.stateName = "Base Layer.Combat.Astra" + i;
    move.damage = 0; move.inPlace = true; move.useBodyHitbox = true;
    move.allowHitCancels = false; move.playbackSpeed = new[] { 1f, .9f, .75f, 1.2f }[i];
    UnityEditor.EditorUtility.SetDirty(move);
}
int controllers = 0;
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:AnimatorController"))
{
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    if (path != "Assets/Animations/Player/ShastraCombat.controller") continue;
    var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
    if (!controller || controller.layers.Length == 0) continue;
    var machine = controller.layers[0].stateMachine;
    var combat = System.Array.Find(machine.stateMachines, x => x.stateMachine.name == "Combat").stateMachine;
    var idle = System.Array.Find(machine.states, x => x.state.name == "Idle Walk Run Blend").state;
    if (!combat || !idle) continue;
    for (int i=0;i<4;i++)
    {
        if (i == 2) continue; // Configured below with the forward water casting clip.
        string name = "Astra" + i;
        var state = System.Array.Find(combat.states, x => x.state.name == name).state;
        if (!state) state = combat.AddState(name);
        state.motion = clip;
        if (state.transitions.Length == 0) { var exit = state.AddTransition(idle); exit.hasExitTime = true; exit.exitTime = 1; exit.duration = .1f; }
    }
    controllers++; UnityEditor.EditorUtility.SetDirty(controller);
}
var archive = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.CombatStyle>("Assets/AnimationArchive/AxeLegacyCombos.asset");
if (archive) { archive.attackCombos = System.Array.FindAll(archive.attackCombos, x => x.name != "Ground Combo II extended"); UnityEditor.EditorUtility.SetDirty(archive); }
UnityEditor.AssetDatabase.SaveAssets();
Tapasya.Editor.VarunastraSetup.Apply();
return new { controllers, clip = clip.name };
