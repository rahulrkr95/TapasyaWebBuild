var recorder = UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.CombatVerificationVideo>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var player = (Tapasya.Combat.ShastraCombatController)typeof(Tapasya.Combat.CombatVerificationVideo).GetField("player", flags).GetValue(recorder);
var enemy = (Tapasya.Combat.EnemyAI)typeof(Tapasya.Combat.CombatVerificationVideo).GetField("enemy", flags).GetValue(recorder);
var controls = player.GetComponent<Tapasya.Combat.SimpleCombatControls>();
var style = player.CurrentStyle;
var report = new System.Collections.Generic.List<string>();
float closest = 999;
UnityEngine.Vector3 near = default;
System.Action<UnityEngine.Vector3, UnityEngine.Quaternion, UnityEngine.Vector3> sample = (center, rotation, extents) =>
{
    float distance = UnityEngine.Vector3.Distance(center, enemy.GetComponent<UnityEngine.CharacterController>().ClosestPoint(center));
    if (distance < closest) { closest = distance; near = player.transform.InverseTransformPoint(center); }
};
System.Collections.IEnumerator Probe()
{
    float original = style.lungeReach;
    player.hitbox.DebugSampledVolume += sample;
    foreach (float reach in new[] { .6f, .5f, .46f })
    {
        style.lungeReach = reach;
        yield return (System.Collections.IEnumerator)typeof(Tapasya.Combat.CombatVerificationVideo).GetMethod("Reset", flags).Invoke(recorder, new object[] { false });
        closest = 999; near = default;
        float before = enemy.Health.Current;
        controls.TouchMelee(true); yield return new UnityEngine.WaitForSeconds(.08f); controls.TouchMelee(false);
        yield return new UnityEngine.WaitForSeconds(1.3f);
        report.Add("reach=" + reach + " damage=" + (before - enemy.Health.Current) + " closestHandDistance=" + closest + " localHand=" + near + " rootGap=" + UnityEngine.Vector3.Distance(player.transform.position, enemy.transform.position));
    }
    player.hitbox.DebugSampledVolume -= sample;
    style.lungeReach = original;
    System.IO.File.WriteAllLines("Artifacts/CurrentCombatVideos/chapter-melee-probe.txt", report);
    UnityEngine.Debug.Log(string.Join("\n", report));
}
player.StartCoroutine(Probe());
return "Probing child punch contact at three approach distances.";
