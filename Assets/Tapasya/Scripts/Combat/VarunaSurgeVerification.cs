#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Tapasya.Combat;

[InitializeOnLoad]
public sealed class VarunaSurgeVerification : MonoBehaviour
{
    const string Folder = "Artifacts/Varunastra/";
    bool stopAfter;
    static VarunaSurgeVerification()
    {
        EditorApplication.playModeStateChanged += state => {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Varuna.Verify", false)) {
                SessionState.SetBool("Varuna.Verify", false);
                new GameObject("Varunastra verification").AddComponent<VarunaSurgeVerification>().stopAfter = true;
            }
        };
    }
    public static void Begin()
    {
        if (EditorApplication.isPlaying) { new GameObject("Varunastra verification").AddComponent<VarunaSurgeVerification>(); return; }
        SessionState.SetBool("Varuna.Verify", true);
        EditorApplication.isPlaying = true;
    }
    void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        File.AppendAllText(Folder + "result.txt", "PASS: " + message + "\n");
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "result.txt", "Varunastra Play mode verification\n");
        var routine = Verify();
        while (true) {
            object current;
            try { if (!routine.MoveNext()) break; current = routine.Current; }
            catch (Exception ex) { File.AppendAllText(Folder + "result.txt", "FAIL: " + ex + "\n"); Finish(); yield break; }
            yield return current;
        }
        File.AppendAllText(Folder + "result.txt", "VERIFICATION PASSED\n");
        Finish();
    }
    void Finish() { if (stopAfter) EditorApplication.isPlaying = false; else Destroy(gameObject); }
    CombatHealth Target(Vector3 point, bool extraCollider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Varunastra test target";
        go.transform.position = point;
        go.transform.SetParent(transform, true);
        var health = go.AddComponent<CombatHealth>();
        go.AddComponent<EnemyDamageReceiver>();
        if (extraCollider) { var child = new GameObject("Second hurtbox", typeof(BoxCollider)); child.transform.SetParent(go.transform, false); }
        return health;
    }
    EnemyAI Enemy(string name, Vector3 point)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/" + name + ".prefab");
        Check(prefab, name + " prefab exists");
        var go = Instantiate(prefab, point, Quaternion.identity, transform);
        go.SetActive(true);
        var enemy = go.GetComponent<EnemyAI>();
        enemy.enabled = false; // Keep targets stationary; damage still uses their real receiver and Animator.
        enemy.Health.maximum = 100; enemy.Health.RestoreFullHealth();
        return enemy;
    }
    IEnumerator Verify()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
        var go = Instantiate(prefab, new Vector3(0, 1000, 0), Quaternion.identity);
        go.transform.SetParent(transform, true);
        var player = go.GetComponent<ShastraCombatController>();
        var movement = go.GetComponent<StarterAssets.ThirdPersonController>();
        if (movement) { movement.Grounded = true; movement.enabled = false; }
        var animator = go.GetComponentInChildren<Animator>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Update(.02f);
        player.Devotion.Add(100);
        var front = Target(go.transform.position + new Vector3(0, 1.15f, 3), true);
        var blocked = Target(go.transform.position + new Vector3(0, 1.15f, 8));
        var biped = Enemy("Swordsman", go.transform.position + Vector3.forward * 4);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Varunastra test wall";
        wall.transform.SetParent(transform, true);
        wall.transform.position = go.transform.position + new Vector3(0, 1.5f, 6);
        wall.transform.localScale = new Vector3(5, 4, .3f);
        Physics.SyncTransforms();
        Check(SimpleCombatControls.ComboNames[2] == "Varunastra" && SimpleCombatControls.FindRecipe("PPCP") == 2, "Existing PPCP recipe selects Varunastra");
        float devotion = player.Devotion.Current;
        Check(player.RequestRangedCombo(2), "Combat controller accepts Varunastra cast");
        Check(Mathf.Approximately(player.Devotion.Current, devotion - player.Devotion.AstraCost(2)), "Existing Devotion cost charged once");
        var mount = go.GetComponent<HandWeaponMount>();
        Check(!mount.grip.gameObject.activeSelf, "Axe hidden during casting");
        float deadline = Time.realtimeSinceStartup + 8;
        while (!FindFirstObjectByType<VarunaSurge>() && Time.realtimeSinceStartup < deadline) yield return null;
        var surge = FindFirstObjectByType<VarunaSurge>();
        Check(surge, "Water surge released from animation progress");
        Check(FindObjectsByType<VarunaSurge>(FindObjectsSortMode.None).Length == 1 && FindObjectsByType<AstraSphere>(FindObjectsSortMode.None).Length == 0, "One forward water surge; no sideways solar projectiles");
        var clip = animator.GetCurrentAnimatorClipInfo(0).First().clip;
        Check(clip.name == "HumanM@MagicAttackDirect2H01", "Forward two-handed casting clip is active");
        var state = animator.GetCurrentAnimatorStateInfo(0);
        Check(state.normalizedTime >= .5f && state.normalizedTime < .8f, "Release follows observed casting gesture");
        File.AppendAllText(Folder + "result.txt", "Release progress: " + state.normalizedTime + "\n");
        Check(front.Current == 100 && biped.Health.Current == 100, "Casting does no damage before water contact");
        var renderers = surge.GetComponentsInChildren<Renderer>();
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/NamuFX/StylizedWaterEffects/Prefabs/Water_Impact.prefab");
        Check(surge.GetComponentsInChildren<ParticleSystem>(true).Length == source.GetComponentsInChildren<ParticleSystem>(true).Length,
            "Complete Water_Impact hierarchy is present, including every particle system");
        Check(renderers.Length > 0 && renderers.All(r => r.sharedMaterials.All(m => m && m.shader.isSupported)), "Water VFX materials supported by active render pipeline");
        yield return new WaitForSeconds(.65f);
        Capture(go.transform.position);
        var particles = surge.GetComponentInChildren<VarunaParticleContact>().GetComponent<ParticleSystem>();
        foreach (var system in surge.GetComponentsInChildren<ParticleSystem>())
        {
            var emission = system.emission;
            emission.enabled = false;
            system.Clear(false);
        }
        var probe = Target(go.transform.position + new Vector3(-3, 1.15f, 3), true);
        blocked.RestoreFullHealth();
        Physics.SyncTransforms();
        var main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0;
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = false;
        var velocityLimit = particles.limitVelocityOverLifetime;
        velocityLimit.enabled = false;
        var force = particles.forceOverLifetime;
        force.enabled = false;
        var noise = particles.noise;
        noise.enabled = false;
        particles.Play(false);
        var shot = new ParticleSystem.EmitParams
        {
            position = probe.transform.position - Vector3.forward,
            velocity = Vector3.forward * 8,
            startLifetime = 1,
            startSize = .1f,
            applyShapeToPosition = false
        };
        particles.Emit(shot, 2);
        shot.position = blocked.transform.position - Vector3.forward * 3;
        particles.Emit(shot, 1);
        yield return new WaitForSeconds(.25f);
        Check(probe.Current == 75, "Two water particles deal one first hit to a target with two hurtboxes");
        yield return new WaitForSeconds(.25f);
        Check(blocked.Current == 100, "A wall stops a particle from damaging the target behind it");
        shot.position = probe.transform.position - Vector3.forward;
        particles.Emit(shot, 1);
        yield return new WaitForSeconds(.25f);
        Check(probe.Current == 70, "A later particle collision deals follow-up damage");
        deadline = Time.realtimeSinceStartup + 8;
        while (player.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        Check(!player.IsBusy && mount.grip.gameObject.activeSelf, "Cast finishes and restores axe");
        deadline = Time.realtimeSinceStartup + 15;
        while (FindFirstObjectByType<VarunaSurge>() && Time.realtimeSinceStartup < deadline) yield return null;
        Check(!FindFirstObjectByType<VarunaSurge>(), "Water effects clean up after cast");
        player.Devotion.Add(100);
        Check(player.RequestAstra(2), "Repeated invocation accepted");
        player.Interrupt();
        yield return new WaitForSeconds(1.8f);
        Check(!FindFirstObjectByType<VarunaSurge>() && mount.grip.gameObject.activeSelf, "Interrupted cast emits no delayed surge and restores axe");
    }
    static void Capture(Vector3 origin)
    {
        var cameraObject = new GameObject("Varunastra capture", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        camera.transform.position = origin + new Vector3(-5, 3.2f, -3);
        camera.transform.LookAt(origin + new Vector3(0, 1.1f, 2.5f));
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.025f, .04f, .065f);
        camera.farClipPlane = 30;
        var rt = new RenderTexture(1280, 720, 24);
        var previous = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render(); RenderTexture.active = rt;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
        File.WriteAllBytes(Folder + "cast.png", image.EncodeToPNG());
        RenderTexture.active = previous; camera.targetTexture = null;
        Destroy(rt); Destroy(image); Destroy(cameraObject);
    }
}
#endif
