var recorder = UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.CombatVerificationVideo>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var type = typeof(Tapasya.Combat.CombatVerificationVideo);
var original = (UnityEngine.Vector3)type.GetField("home", flags).GetValue(recorder);
var forward = (UnityEngine.Vector3)type.GetField("forward", flags).GetValue(recorder);
var right = (UnityEngine.Vector3)type.GetField("right", flags).GetValue(recorder);
bool Clear(UnityEngine.Vector3 feet)
{
    return !UnityEngine.Physics.OverlapCapsule(feet + UnityEngine.Vector3.up * .38f, feet + UnityEngine.Vector3.up * 1.7f, .3f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)
        .Any(c => !c.GetComponentInParent<Tapasya.Combat.CombatHealth>());
}
foreach (float back in new[] { 3f, 5f, 7f, 9f })
foreach (float side in new[] { 0f, -2f, 2f, -4f, 4f })
{
    var candidate = original - forward * back + right * side;
    var hits = UnityEngine.Physics.RaycastAll(candidate + UnityEngine.Vector3.up * 3, UnityEngine.Vector3.down, 6, ~0, UnityEngine.QueryTriggerInteraction.Ignore)
        .Where(h => h.normal.y > .85f && !h.collider.GetComponentInParent<Tapasya.Combat.CombatHealth>() && UnityEngine.Mathf.Abs(h.point.y - original.y) < .5f)
        .OrderBy(h => h.distance).ToArray();
    if (hits.Length == 0) continue;
    candidate.y = hits[0].point.y + .02f;
    if (!Clear(candidate) || !Clear(candidate + forward * .65f)) continue;
    type.GetField("home", flags).SetValue(recorder, candidate);
    return "Clear chapter training ground selected: " + candidate + " (previous " + original + ")";
}
throw new System.Exception("No clear training ground found");
