if (!UnityEngine.Application.isPlaying) throw new System.Exception("Run in Play mode.");
const string folder = "Artifacts/FireArrowRestored";
System.IO.Directory.CreateDirectory(folder);
var player = UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.ShastraCombatController>();
var bow = player.Bow;
var controls = player.GetComponent<Tapasya.Combat.SimpleCombatControls>();
var pool = bow.ProjectilePool;
var report = new System.Collections.Generic.List<string>();
UnityEngine.GameObject ignition = null;
UnityEngine.Camera view = null;
var aim = UnityEngine.Camera.main;
var cameraData = aim.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
var oldType = cameraData.renderType;
int oldCapture = UnityEngine.Time.captureFramerate;
void Check(bool pass, string text) { report.Add((pass ? "PASS: " : "FAIL: ") + text); }
System.Collections.IEnumerator Verify()
{
    UnityEngine.Application.runInBackground = true; UnityEngine.Time.captureFramerate = 30;
    foreach (var wave in UnityEngine.Object.FindObjectsByType<Tapasya.Combat.EnemyWaveController>(UnityEngine.FindObjectsSortMode.None)) wave.enabled = false;
    foreach (var enemy in UnityEngine.Object.FindObjectsByType<Tapasya.Combat.EnemyAI>(UnityEngine.FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
    controls.ResetPresses(); player.Interrupt(); player.SetBlockHeld(false);
    foreach (var arrow in pool.arrows) if (arrow.IsFlying) arrow.ReturnToPool();
    foreach (var behaviour in aim.GetComponents<UnityEngine.Behaviour>())
        if (behaviour != aim && behaviour.GetType().Name.Contains("CinemachineBrain")) behaviour.enabled = false;
    aim.transform.position = player.transform.position - player.transform.forward * 4 + UnityEngine.Vector3.up * 1.6f;
    aim.transform.LookAt(player.transform.position + player.transform.forward * 15 + UnityEngine.Vector3.up * 1.4f);
    view = new UnityEngine.GameObject("Transient fire-arrow review camera").AddComponent<UnityEngine.Camera>();
    view.CopyFrom(aim); view.tag = "Untagged"; view.depth = 100;
    var data = view.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
    data.renderPostProcessing = cameraData.renderPostProcessing; data.volumeLayerMask = cameraData.volumeLayerMask;
    cameraData.renderType = UnityEngine.Rendering.Universal.CameraRenderType.Overlay;
    view.transform.position = player.transform.position - player.transform.forward * 1.2f + player.transform.right * 2 + UnityEngine.Vector3.up * 1.6f;
    view.transform.LookAt(player.transform.position + player.transform.forward * .4f + UnityEngine.Vector3.up * 1.25f);
    view.fieldOfView = 42;
    ignition = new UnityEngine.GameObject("Verification ignition fire", typeof(UnityEngine.ParticleSystem));
    ignition.transform.position = player.transform.position + player.transform.right + UnityEngine.Vector3.up;
    var source = ignition.GetComponent<UnityEngine.ParticleSystem>();
    Tapasya.Combat.ArrowProjectile.ConfigureFlame(source, true); source.Play();
    yield return new UnityEngine.WaitForSeconds(.3f);
    controls.TouchBow(true);
    float until = UnityEngine.Time.time + 5;
    while (bow.CurrentPhase != Tapasya.Combat.BowCombat.Phase.Aiming && UnityEngine.Time.time < until) yield return null;
    yield return new UnityEngine.WaitForSeconds(.18f);
    var serialized = new UnityEditor.SerializedObject(bow);
    var nocked = (UnityEngine.GameObject)serialized.FindProperty("nockedFlame").objectReferenceValue;
    var nockedParticles = nocked.GetComponent<UnityEngine.ParticleSystem>();
    Check(bow.FireArrow, "Proximity fire ignition through the real bow controller");
    Check(nocked.activeInHierarchy && nockedParticles.particleCount > 0, "Visible drawn-arrow flame is emitting");
    Check(nockedParticles.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial.mainTexture.name.Contains("Flame"), "Flame sprite assigned instead of tiny ember dots");
    UnityEngine.ScreenCapture.CaptureScreenshot(folder + "/drawn-fire-arrow.png");
    yield return new UnityEngine.WaitForEndOfFrame();
    controls.TouchBow(false);
    until = UnityEngine.Time.time + 5;
    while (pool.ActiveCount == 0 && UnityEngine.Time.time < until) yield return null;
    var flying = pool.arrows.FirstOrDefault(a => a.IsFlying);
    Check(flying, "Real charged fire arrow released from the bow");
    if (flying)
    {
        var flame = flying.GetComponentInChildren<UnityEngine.ParticleSystem>(true);
        Check(flame.gameObject.activeInHierarchy && flame.particleCount >= 6, "Flying arrow starts with an immediate flame burst");
        Check(flame.main.startSize.constantMax >= .11f && flame.emission.rateOverTime.constant >= 80, "Readable flame size and sustained emission");
        view.transform.position = flying.transform.position - flying.transform.forward * 2 + player.transform.right * 1.2f + UnityEngine.Vector3.up * .7f;
        view.transform.LookAt(flying.transform.position + flying.transform.forward * .8f);
        UnityEngine.ScreenCapture.CaptureScreenshot(folder + "/flying-fire-arrow.png");
        yield return new UnityEngine.WaitForEndOfFrame();
    }
    controls.ResetPresses(); bow.Cancel();
    foreach (var arrow in pool.arrows) if (arrow.IsFlying) arrow.ReturnToPool();
    var point = new UnityEngine.Vector3(2000, 2000, 2000);
    for (int i = 0; i < 8; i++)
    {
        bool fire = i % 2 == 0;
        Check(pool.TryLaunch(player.gameObject, point, UnityEngine.Quaternion.identity, 45, 24, fire), "Pooled arrow reuse " + i);
        var arrow = pool.arrows.First(a => a.IsFlying);
        var flame = arrow.GetComponentInChildren<UnityEngine.ParticleSystem>(true);
        Check(fire ? flame.gameObject.activeSelf && flame.particleCount >= 6 : !flame.gameObject.activeSelf && flame.particleCount == 0,
            fire ? "Fire reuse emits immediately" : "Normal arrow has no stale fire");
        arrow.ReturnToPool();
        Check(flame.particleCount == 0, "Pool return clears flame particles");
    }
    report.Add(Tapasya.Editor.ArrowPoolValidation.Run());
    yield return new UnityEngine.WaitForSeconds(.15f);
}
System.Collections.IEnumerator Run()
{
    var verify = Verify();
    while (true)
    {
        object next;
        try { if (!verify.MoveNext()) break; next = verify.Current; }
        catch (System.Exception error) { report.Add("FAIL: " + error); break; }
        yield return next;
    }
    controls.ResetPresses(); bow.Cancel();
    foreach (var arrow in pool.arrows) if (arrow.IsFlying) arrow.ReturnToPool();
    if (ignition) UnityEngine.Object.Destroy(ignition);
    if (view) UnityEngine.Object.Destroy(view.gameObject);
    cameraData.renderType = oldType; UnityEngine.Time.captureFramerate = oldCapture;
    System.IO.File.WriteAllLines(folder + "/verification.txt", report);
    UnityEngine.Debug.Log("Fire arrow verification: " + string.Join("\n", report));
}
player.StartCoroutine(Run());
return "Verifying drawn and flying flames, normal/fire pool reuse and impact damage.";
