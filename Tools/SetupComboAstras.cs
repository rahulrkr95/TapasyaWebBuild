var branch = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.TechTree.TechBranchDefinition>("Assets/Tapasya/UI/TechTree/Data/Astra.asset");
var names = new[] { "Agni", "Hima", "Varunastra", "Vahni Vrishti" };
branch.upgrades = new Tapasya.TechTree.TechUpgrade[4];
for (int i = 0; i < 4; i++)
{
    // Preserve the existing asset GUID and saved upgrade key for replaced slot 2.
    string path = "Assets/Tapasya/UI/TechTree/Data/" + (i == 2 ? "Surya" : names[i]) + ".asset";
    var upgrade = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.TechTree.TechUpgrade>(path);
    if (!upgrade) { upgrade = UnityEngine.ScriptableObject.CreateInstance<Tapasya.TechTree.TechUpgrade>(); UnityEditor.AssetDatabase.CreateAsset(upgrade, path); }
    upgrade.id = "astra-" + names[i].ToLowerInvariant().Replace(" ", "-"); upgrade.displayName = names[i] + " Astra";
    if (i == 2) { upgrade.id = "astra-surya"; upgrade.displayName = "Varunastra"; }
    upgrade.branch = Tapasya.TechTree.TechBranch.Astra;
    upgrade.description = upgrade.shortDescription = "Launch a glowing " + new[] { "orange fire", "blue ice", "gold solar", "violet multi-projectile" }[i] + " sphere. Prototype: 25 damage.";
    if (i == 2) upgrade.description = upgrade.shortDescription = "Release a forward water surge. Deals 25 damage, knocks two-legged enemies down, pushes other enemies back and stops at solid obstacles.";
    branch.upgrades[i] = upgrade; UnityEditor.EditorUtility.SetDirty(upgrade);
}
UnityEditor.EditorUtility.SetDirty(branch);
var resource = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.TechTree.TechBranchDefinition>("Assets/Resources/AstraAbilities.asset");
if (!resource) { resource = UnityEngine.ScriptableObject.CreateInstance<Tapasya.TechTree.TechBranchDefinition>(); UnityEditor.AssetDatabase.CreateAsset(resource, "Assets/Resources/AstraAbilities.asset"); }
resource.branch = branch.branch; resource.displayName = branch.displayName; resource.upgrades = branch.upgrades;
UnityEditor.EditorUtility.SetDirty(resource);
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:CombatStyle"))
{
    var stylePath = UnityEditor.AssetDatabase.GUIDToAssetPath(guid); if (stylePath.Contains("AnimationArchive")) continue;
    var style = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.CombatStyle>(stylePath);
    if (!style.unarmed || style.lightCombo == null || style.lightCombo.Length == 0 || !style.heavy) continue;
    var light = style.lightCombo[0];
    style.attackCombos = new[] {
        new Tapasya.Combat.ShastraCombatController.AttackCombo { name = "Punch to kick", sequence = "LH", moves = new[] { light, style.heavy } },
        new Tapasya.Combat.ShastraCombatController.AttackCombo { name = "Kick to punch", sequence = "HL", moves = new[] { style.heavy, light } },
        new Tapasya.Combat.ShastraCombatController.AttackCombo { name = "Double kick", sequence = "HH", moves = new[] { style.heavy, style.heavy } }
    };
    UnityEditor.EditorUtility.SetDirty(style);
}
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:CombatStyle"))
{
    var stylePath = UnityEditor.AssetDatabase.GUIDToAssetPath(guid); if (stylePath.Contains("AnimationArchive")) continue;
    var style = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.CombatStyle>(stylePath);
    if (style.unarmed || style.lightCombo == null || style.lightCombo.Length < 2 || !style.heavy) continue;
    var combos = new System.Collections.Generic.List<Tapasya.Combat.ShastraCombatController.AttackCombo>(style.attackCombos ?? System.Array.Empty<Tapasya.Combat.ShastraCombatController.AttackCombo>());
    if (!combos.Exists(x => x.sequence == "LHH")) combos.Add(new Tapasya.Combat.ShastraCombatController.AttackCombo { name = "Ground Combo II extended", sequence = "LHH", moves = new[] { style.lightCombo[0], style.heavy, style.heavy } });
    style.attackCombos = combos.ToArray(); UnityEditor.EditorUtility.SetDirty(style);
}
UnityEditor.AssetDatabase.SaveAssets();
return "Created 4 Astra definitions and unarmed combos";
