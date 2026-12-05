#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Tapasya.Combat
{
    [InitializeOnLoad]
    public sealed class SimpleCombatValidation : MonoBehaviour
    {
        static string Folder => System.Environment.GetEnvironmentVariable("TAPASYA_COMBAT_VALIDATION_OUTPUT") ?? "Artifacts/SimpleCombat";
        static SimpleCombatValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("SimpleCombat.Run", false))
                {
                    SessionState.SetBool("SimpleCombat.Run", false);
                    new GameObject("Transient simplified combat verification").AddComponent<SimpleCombatValidation>();
                }
            };
        }
        public static void Begin()
        {
            Directory.CreateDirectory(Folder);
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first");
            SessionState.SetBool("SimpleCombat.Run", true);
            EditorApplication.isPlaying = true;
        }
        public static void BeginBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use -batchmode for this command.");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
            Begin();
        }
        readonly List<string> results = new List<string>();
        ShastraCombatController player;
        SimpleCombatControls controls;
        EnemyAI enemy;
        Vector3 home;
        float arrowDamage, astraDamage;
        int astraSweeps;
        void Check(bool pass, string text) { results.Add((pass ? "PASS: " : "FAIL: ") + text); }
        IEnumerator Start()
        {
            var routine = Run();
            while (true)
            {
                object next;
                try { if (!routine.MoveNext()) break; next = routine.Current; }
                catch (Exception error) { results.Add("FAIL: " + error); break; }
                yield return next;
            }
            ArrowProjectile.DebugSweep -= Arrow;
            AstraSphere.DebugSweep -= Astra;
            Time.captureFramerate = 0;
            File.WriteAllLines(Folder + "/validation.txt", results);
            Debug.Log("Simplified combat verification: " + string.Join("\n", results));
            if (Application.isBatchMode) EditorApplication.Exit(results.Any(result => result.StartsWith("FAIL:")) ? 1 : 0);
        }
        void Arrow(Vector3 a, Vector3 b, float r, float damage) { arrowDamage = Mathf.Max(arrowDamage, damage); }
        void Astra(Vector3 a, Vector3 b, float r, float damage) { astraSweeps++; astraDamage = Mathf.Max(astraDamage, damage); }
        void ResetPlayer()
        {
            player.GetComponent<CombatInput>().ClearTouch(); player.Interrupt();
            player.Health.RestoreFullHealth();
            var motor = player.GetComponent<CharacterController>(); motor.enabled = false;
            player.transform.position = home; player.transform.rotation = Quaternion.identity; motor.enabled = true;
            player.GetComponent<StarterAssets.StarterAssetsInputs>().MoveInput(Vector2.zero);
            player.GetComponent<StarterAssets.ThirdPersonController>().BeginCombatSlam();
        }
        IEnumerator Settle() { yield return new WaitForSeconds(.7f); }
        IEnumerator TapMelee()
        {
            controls.TouchMelee(true); yield return null; yield return null;
            controls.TouchMelee(false); yield return null;
        }
        IEnumerator VerifyUnarmedGroundChain()
        {
            var style = player.CurrentStyle;
            yield return TapMelee();
            Check(player.ActiveMoveName == style.lightCombo[0].name, "Unarmed tap starts the punch");
            yield return TapMelee();
            Check(player.ActiveMoveName == style.lightCombo[0].name, "Early second tap buffers the opposite jab");
            float deadline = Time.time + 3;
            while (player.ActiveMoveName != "Unarmed Second Jab" && Time.time < deadline) yield return null;
            Check(player.ActiveMoveName == "Unarmed Second Jab", "Buffered opposite jab follows the opening jab");
            yield return TapMelee();
            while (player.ActiveMoveName != style.heavy.name && Time.time < deadline) yield return null;
            Check(player.ActiveMoveName == style.heavy.name, "Quick third tap finishes with a side kick");

            ResetPlayer();
            yield return Settle();
            yield return TapMelee();
            deadline = Time.time + 3;
            yield return TapMelee();
            var jab = Resources.Load<CombatMove>("CombatStyles/UnarmedBodyHook");
            while ((player.ActiveMoveName != jab.name || player.ActionProgress < jab.comboStart) &&
                Time.time < deadline) yield return null;
            yield return TapMelee();
            while (player.ActiveMoveName != style.lightCombo[1].name && Time.time < deadline) yield return null;
            Check(player.ActiveMoveName == style.lightCombo[1].name && style.lightCombo[1].groundImpactRadius > 0,
                "Delayed third tap selects the ground-impact stomp");

            ResetPlayer();
            yield return Settle();
            yield return TapMelee();
            yield return TapMelee();
            deadline = Time.time + 3;
            while (player.ActiveMoveName != "Unarmed Second Jab" && Time.time < deadline) yield return null;
            controls.TouchMelee(true);
            yield return new WaitForSeconds(SimpleCombatControls.HoldThreshold + .05f);
            controls.TouchMelee(false);
            while (player.ActiveMoveName != "Unarmed Driving Strike" && Time.time < deadline) yield return null;
            Check(player.ActiveMoveName == "Unarmed Driving Strike" && !player.IsAirborne,
                "Holding after the second jab selects the grounded driving strike");

            ResetPlayer();
            yield return Settle();
            controls.TouchMelee(true);
            yield return new WaitForSeconds(SimpleCombatControls.HoldThreshold + .05f);
            controls.TouchMelee(false);
            Check(player.ActiveMoveName == "Unarmed Advancing Heavy" && !player.IsAirborne,
                "Neutral hold selects the grounded advancing heavy");
        }
        IEnumerator VerifyParashuGroundChain()
        {
            var style = player.CurrentStyle;
            var opening = style.lightCombo[0];
            var doubleSlash = style.lightCombo[1];
            for (int variant = 0; variant < 3; variant++)
            {
                ResetPlayer();
                yield return Settle();
                yield return TapMelee();
                yield return TapMelee();
                Check(player.ActiveMoveName == opening.name, "Early second tap leaves the opening slash playing");
                float deadline = Time.time + 3;
                while (player.ActiveMoveName != doubleSlash.name && Time.time < deadline) yield return null;
                Check(player.ActiveMoveName == doubleSlash.name, "Buffered second tap starts the double slash");
                if (variant > 0)
                {
                    float threshold = variant == 1 ? doubleSlash.comboStart : doubleSlash.comboEnd;
                    while (player.ActiveMoveName == doubleSlash.name && player.ActionProgress <= threshold &&
                        Time.time < deadline) yield return null;
                }
                yield return TapMelee();
                var expected = variant == 0 ? style.groundChainFinisher : variant == 1 ? style.recallFollowUp : opening;
                deadline = Time.time + 3;
                while (player.ActiveMoveName != expected.name && Time.time < deadline) yield return null;
                Check(player.ActiveMoveName == expected.name, "Parashu third tap phase " + variant + " selects " + expected.name);
                if (variant == 1)
                    Check(!player.IsRecallFollowUp, "Delayed sweep enters through the ground chain");
            }
            Check(style.recallFollowUp.groundImpactRadius == 0 && style.recallFollowUp.slashReleases.Length == 1,
                "Shared sweep is configured for one slash wave and zero ground impact");
        }
        GameObject Dummy(Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Transient projectile damage target"; go.transform.position = position;
            go.AddComponent<CombatHealth>(); go.AddComponent<EnemyDamageReceiver>();
            return go;
        }
        IEnumerator Run()
        {
            Application.runInBackground = true; Time.timeScale = 1; Time.captureFramerate = 0;
            int frame = Time.frameCount;
            yield return new WaitForSeconds(1);
            player = FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None).First(p => p.ArenaUnlocked);
            controls = player.GetComponent<SimpleCombatControls>(); home = player.transform.position;
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            foreach (var e in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) e.gameObject.SetActive(false);
            player.Devotion.SetMaximum(1000); player.Devotion.Add(1000);
            ArrowProjectile.DebugSweep += Arrow; AstraSphere.DebugSweep += Astra;
            Check(Time.frameCount > frame, "Arena frames advance");
            Check(controls && player.GetComponent<CombatInput>().AcceptsTouch, "Simplified input installed and active");
            Time.captureFramerate = 60;
            ResetPlayer(); yield return Settle();
            player.GetComponent<StarterAssets.StarterAssetsInputs>().MoveInput(Vector2.right);
            yield return TapMelee();
            Check(player.IsBusy && player.AttackSequence == "L", "Tap starts neutral light chain even with movement held");
            ResetPlayer(); yield return Settle();
            yield return VerifyParashuGroundChain();
            ResetPlayer(); yield return Settle();
            player.SetParashuAway(true);
            yield return VerifyUnarmedGroundChain();
            player.SetParashuAway(false);
            ResetPlayer(); yield return Settle();
            Check(player.RequestLight() && player.Bow.BeginCharge(cancelAttack: true) && !player.IsBusy && player.Bow.IsCharging,
                "Bow draw replaces melee before contact");
            Check(player.RequestLight() && player.ActionProgress == 0 && !player.Bow.IsActive,
                "Melee replaces a bow draw and clears its charge");
            Check(player.RequestAstra(2, cancelAttack: true) && player.ActionProgress == 0 && player.ActiveMoveName == "Invoke Varunastra",
                "Astra replaces melee before contact");
            Check(player.RequestRangedCombo(3, cancelAttack: true) && !player.IsBusy && player.Bow.IsVolleyAstra,
                "Bow combo immediately replaces an Astra");
            Check(player.RequestAstra(2, cancelAttack: true) && !player.Bow.IsActive && player.ActionProgress == 0,
                "Astra immediately replaces a bow combo");
            Check(player.RequestBasicSpell(cancelAttack: true) && player.ActiveMoveName == "Basic Spell Shot" && player.ActionProgress == 0,
                "Basic spell immediately replaces a committed Astra");
            float savedDevotion = player.Devotion.Current;
            player.Devotion.Spend(savedDevotion);
            Check(!player.RequestRangedCombo(SimpleCombatControls.AgneyastraIndex, cancelAttack: true) && player.ActiveMoveName == "Basic Spell Shot",
                "Unaffordable Astra leaves the current attack active");
            player.Devotion.Add(savedDevotion);
            ResetPlayer(); yield return Settle();
            controls.TouchMelee(true); yield return new WaitForSeconds(.35f);
            Check(player.ActiveMoveName == "Parashu Rising Cleave", "Hold replaces light with rising cleave");
            controls.TouchMelee(false);
            yield return new WaitForSeconds(.15f);
            float missDeadline = Time.time + 3;
            ResetPlayer(); yield return Settle();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Swordsman.prefab");
            enemy = Instantiate(prefab).GetComponent<EnemyAI>();
            enemy.Health.maximum = 2000; enemy.Health.RestoreFullHealth();
            enemy.moveSpeed = 0; enemy.attack = enemy.heavyAttack = null;
            var ec = enemy.GetComponent<CharacterController>(); ec.enabled = false;
            enemy.transform.position = home + Vector3.forward * 1.15f; ec.enabled = true;
            player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
            Check(player.RequestChargedParashu(), "Rising Cleave can start directly for the contact check");
            float end = Time.time + 3;
            while ((!enemy.IsAirborne || !player.IsAirborne) && Time.time < end) yield return null;
            Check(enemy.IsAirborne && player.IsAirborne && enemy.Health.Current < 2000, "Real uppercut contact launches enemy and automatically follows (enemy=" + enemy.IsAirborne + ", player=" + player.IsAirborne + ", health=" + enemy.Health.Current + ")");
            Check(player.ActiveMoveName == "Parashu Rising Cleave", "Contact launches player without cancelling the axe swing's remaining hits");
            yield return new WaitForSeconds(.3f);
            ScreenCapture.CaptureScreenshot(Folder + "/launch.png");
            player.Interrupt();
            player.GetComponent<StarterAssets.ThirdPersonController>().BeginCombatRise(8, null);
            yield return new WaitForSeconds(.15f);
            controls.TouchMelee(true); yield return new WaitForSeconds(.35f);
            Check(player.IsAirborne && !player.RequestChargedParashu(), "Fresh airborne hold cannot start a charged move");
            controls.TouchMelee(false); yield return new WaitForSeconds(1);
            enemy.gameObject.SetActive(false);
            ResetPlayer(); yield return Settle();
            Check(player.RequestJump(), "Ground jump accepted");
            yield return new WaitForSeconds(.2f);
            float y = player.transform.position.y;
            Check(player.RequestJump(), "Airborne platform jump accepted");
            Check(FindFirstObjectByType<JumpPlatform>(), "Temporary platform appears beneath player");
            Check(!player.RequestJump(), "Third jump rejected");
            yield return new WaitForSeconds(.2f);
            Check(player.transform.position.y > y, "Platform jump gains height");
            yield return new WaitForSeconds(.7f);
            Check(!FindFirstObjectByType<JumpPlatform>(), "Platform cleans itself up");
            Time.captureFramerate = 0;
            ResetPlayer(); yield return Settle();
            controls.TouchBow(true); yield return new WaitForSeconds(.08f); controls.TouchBow(false);
            yield return new WaitForSeconds(3);
            float quick = arrowDamage; Check(quick >= player.Bow.damage, "Quick bow tap fires a real pooled arrow");
            ResetPlayer(); yield return Settle(); arrowDamage = 0;
            controls.TouchBow(true); yield return new WaitForSeconds(1.3f);
            Check(player.Bow.IsCharging && arrowDamage == 0, "Bow holds charge without auto firing");
            controls.TouchBow(false); yield return new WaitForSeconds(3);
            Check(arrowDamage > quick * 1.8f, "Charged bow release fires stronger arrow");
            ResetPlayer(); yield return Settle();
            controls.TouchBow(true); yield return new WaitForSeconds(.3f); controls.ResetPresses();
            Check(!player.Bow.IsActive, "Cancelling pending charge restores weapon");
            ResetPlayer(); yield return Settle();
            var airMotor = player.GetComponent<StarterAssets.ThirdPersonController>();
            airMotor.BeginCombatRise(8, null);
            yield return new WaitForSeconds(.12f);
            Check(player.RequestLight(), "Air Light starts");
            float heldY = player.transform.position.y;
            yield return new WaitForSeconds(.1f);
            Check(Mathf.Abs(player.transform.position.y - heldY) < .06f, "Air Light holds height through playback");
            ResetPlayer(); yield return Settle();
            airMotor.BeginCombatRise(8, null);
            yield return new WaitForSeconds(.12f);
            controls.TouchBow(true); yield return new WaitForSeconds(.04f); controls.TouchBow(false);
            heldY = player.transform.position.y;
            yield return new WaitForSeconds(.05f);
            controls.TouchBow(true); yield return new WaitForSeconds(.04f); controls.TouchBow(false);
            yield return null; yield return null;
            Check(player.Bow.IsKalastambhanastra && controls.Feedback == BowArrowImpact.KalastambhanastraName,
                "Air double tap selects Kālastambhanāstra");
            Check(Mathf.Abs(player.transform.position.y - heldY) < .06f, "Air Bow holds height through playback");
            player.Bow.Cancel();
            yield return new WaitForSeconds(.2f);
            Check(player.transform.position.y < heldY - .1f, "Canceling Bow releases the air hold");
            ResetPlayer(); yield return Settle();

            ec.enabled = false;
            enemy.transform.position = home + Vector3.forward * 7f;
            ec.enabled = true;
            enemy.gameObject.SetActive(true);
            enemy.ResetForSpawn();
            player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
            Physics.SyncTransforms();
            float enemyHealth = enemy.Health.Current;
            int lightning = 0;
            void CountBolt(Vector3 point, float radius, float amount) { if (Mathf.Approximately(radius, 1.8f)) lightning++; }
            BowArrowImpact.DebugDamageArea += CountBolt;
            for (int i = 0; i < 3; i++)
            {
                controls.TouchBow(true); yield return new WaitForSeconds(.04f);
                controls.TouchBow(false);
                yield return new WaitForSeconds(i == 1
                    ? (SimpleCombatControls.VajraPauseMin + SimpleCombatControls.VajraPauseMax) * .5f : .04f);
            }
            yield return new WaitForSeconds(3);
            BowArrowImpact.DebugDamageArea -= CountBolt;
            Check(lightning == 5 && enemy.Health.Current < enemyHealth, "Vajra calls down five bolts and hits the aimed enemy");

            var enemyAnimator = enemy.GetComponent<Animator>();
            float normalEnemySpeed = enemyAnimator.speed;
            float beforeStop = enemy.Health.Current;
            var nearbyEnemy = Instantiate(enemy, enemy.transform.position + Vector3.right * 2, enemy.transform.rotation);
            var nearbyAnimator = nearbyEnemy.GetComponent<Animator>();
            float nearbySpeed = nearbyAnimator.speed;
            var nearbyRenderer = nearbyEnemy.GetComponentInChildren<SkinnedMeshRenderer>();
            var originalMaterial = nearbyRenderer ? nearbyRenderer.sharedMaterial : null;
            var stone = Resources.Load<Material>("Archery/Time Stop Stone");
            Physics.SyncTransforms();

            var timeArrow = new GameObject("Transient time stop arrow").AddComponent<ArrowProjectile>();
            timeArrow.transform.SetPositionAndRotation(ec.bounds.center - Vector3.forward * 2f, Quaternion.identity);
            timeArrow.Launch(player.gameObject, 30, 1, false, finisher: BowArrowFinisher.Kalastambhanastra);
            yield return new WaitForSeconds(.2f);
            Check(enemy.Health.Current < beforeStop && enemy.IsFrozen && enemyAnimator.speed == 0,
                "Kālastambhanāstra damages and pauses the direct target");
            Check(!nearbyEnemy.IsFrozen && Mathf.Approximately(nearbyAnimator.speed, nearbySpeed / 3f),
                "Kālastambhanāstra slows nearby targets to one-third speed");
            Check(stone && nearbyRenderer && nearbyRenderer.sharedMaterial == stone,
                "Nearby targets pulse to stone on impact");
            yield return new WaitForSecondsRealtime(.6f);
            Check(nearbyRenderer && nearbyRenderer.sharedMaterial == originalMaterial,
                "Nearby targets pulse back to their original material");
            yield return new WaitForSecondsRealtime(10);
            Check(!enemy.IsFrozen && Mathf.Approximately(enemyAnimator.speed, normalEnemySpeed) &&
                Mathf.Approximately(nearbyAnimator.speed, nearbySpeed), "Kālastambhanāstra expires and restores playback");
            Destroy(nearbyEnemy.gameObject);
            Destroy(timeArrow.gameObject);
            enemy.gameObject.SetActive(false);
            ResetPlayer(); yield return Settle();
            int sweepsBefore = astraSweeps;
            astraDamage = 0;
            controls.TouchAstra(true); yield return new WaitForSeconds(.05f); controls.TouchAstra(false);
            yield return new WaitForSeconds(2);
            Check(astraSweeps > sweepsBefore && astraDamage == 0, "Plain Cast fires a harmless magic shot");
            ResetPlayer(); yield return Settle();
            controls.RecordAttack('B');
            Check(controls.Sequence == "", "Shoot alone does not match a bow combo prefix");
            controls.RecordAttack('P'); controls.PressCast();
            Check(controls.Sequence == "PC", "Intermediate Cast preserves the input sequence");
            ResetPlayer(); yield return Settle();
            controls.PressCast(); controls.RecordAttack('P');
            player.Interrupt();
            player.RequestLight();
            Check(player.IsBusy, "Melee active before combo interruption");
            controls.TouchBow(true); yield return null; yield return null;
            Check(player.Bow.IsAgneyastra && !player.IsBusy && !controls.CastPending,
                "CPB starts the Agneyastra bow animation and interrupts melee immediately");
            controls.TouchBow(false);
            ResetPlayer(); yield return Settle();
            Check(SimpleCombatControls.FindRecipe("CPB") == SimpleCombatControls.AgneyastraIndex &&
                SimpleCombatControls.FindRecipe("PPC") < 0 && !player.RequestAstra(SimpleCombatControls.AgneyastraIndex),
                "Agneyastra uses the new bow recipe exclusively");
            Check(SimpleCombatControls.FindRecipe("PPB") == 3 && SimpleCombatControls.FindRecipe("PCPCPPC") < 0,
                "Bhargavastra uses the bow recipe exclusively");
            Check(SimpleCombatControls.RecipeCategory(SimpleCombatControls.FindRecipe("PPB")) == CombatComboCategory.Bow,
                "PPB is explicitly classified as Bow despite its melee gestures");
            Check(SimpleCombatControls.RecipeCategory(SimpleCombatControls.FindRecipe("CCB")) == CombatComboCategory.Bow &&
                SimpleCombatControls.RecipeCategory(SimpleCombatControls.FindRecipe("PPCP")) == CombatComboCategory.Astra,
                "Astra recipes retain P at the start and in the middle");
            float beforeRejectedAstra = player.Devotion.Current;
            Check(!player.RequestAstra(3) && player.Devotion.Current == beforeRejectedAstra && !player.Bow.IsActive,
                "Astra entry point rejects Bow finishers without charging or starting a shot");
            int bhookamp = SimpleCombatControls.BhookampIndex;
            Check(SimpleCombatControls.RecipeCharge(bhookamp) > SimpleCombatControls.RecipeCharge(3), "Bhookamp retains its stronger damage scaling after recipe swap");
            Check(SimpleCombatControls.FindRecipe("CCPP") == bhookamp && SimpleCombatControls.FindRecipe("CCPPC") < 0,
                "Bhookamp uses the new P-ending recipe exclusively");
            player.SetParashuAway(false, silent: true);
            Check(!player.RequestAstra(bhookamp) && player.Devotion.Current == beforeRejectedAstra,
                "Armed Bhookamp requests are rejected without spending Devotion");
            foreach (char key in "CCPP") controls.RecordAttack(key);
            Check(!controls.CastPending && controls.Feedback == SimpleCombatControls.BhookampRequiresUnarmed,
                "An armed recipe reports the unarmed requirement");
            player.SetParashuAway(true, silent: true);
            foreach (char key in "CCPP") controls.RecordAttack(key);
            Check(controls.CastPending, "An unarmed recipe queues Bhookamp");
            player.SetParashuAway(false, silent: true);
            yield return null;
            Check(!controls.CastPending && player.Devotion.Current == beforeRejectedAstra,
                "Returning to armed mode clears pending Bhookamp without spending Devotion");
            Time.captureFramerate = 60;
            for (int index = 0; index < SimpleCombatControls.ComboRecipes.Length; index++)
            {
                ResetPlayer(); yield return Settle(); astraDamage = arrowDamage = 0;
                player.SetParashuAway(index == bhookamp, silent: true);
                int pounds = AstraGroundEffect.PoundCount;
                int frozen = HimaSnowBurst.FreezeCount;
                int arrowsBefore = player.Bow.ProjectilePool.ActiveCount;
                EnemyAI secondTarget = null;
                if (index == SimpleCombatControls.HimaIndex)
                {
                    enemy.transform.position = home + Vector3.forward * 3.5f;
                    enemy.Health.RestoreFullHealth();
                    enemy.gameObject.SetActive(true);
                    player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
                }
                if (index == NarayanastraCast.Index)
                {
                    enemy.transform.position = home + Vector3.right * 5;
                    enemy.Health.RestoreFullHealth();
                    enemy.gameObject.SetActive(true);
                    secondTarget = Instantiate(enemy, home - Vector3.right * 5, Quaternion.identity);
                    secondTarget.Health.RestoreFullHealth();
                }
                bool nagapasha = index == SimpleCombatControls.NagapashaIndex;
                if (nagapasha)
                {
                    enemy.transform.position = home + Vector3.forward * 4;
                    enemy.Health.RestoreFullHealth();
                    enemy.target = null;
                    enemy.gameObject.SetActive(true);
                    player.Devotion.Add(player.Devotion.maximum);
                }
                string recipe = SimpleCombatControls.ComboRecipes[index];
                float devotionBeforeFinalPress = 0;
                for (int step = 0; step < recipe.Length; step++)
                {
                    char key = recipe[step];
                    bool bhookampFinisher = index == bhookamp && step == recipe.Length - 1;
                    if (bhookampFinisher || (nagapasha && step == recipe.Length - 1)) devotionBeforeFinalPress = player.Devotion.Current;
                    if (key == 'P') controls.TouchMelee(true); else if (key == 'B') controls.TouchBow(true); else controls.TouchAstra(true);
                    yield return new WaitForSeconds(bhookampFinisher ? SimpleCombatControls.HoldThreshold + .05f : .06f);
                    if (key == 'P') controls.TouchMelee(false); else if (key == 'B') controls.TouchBow(false); else controls.TouchAstra(false);
                    yield return new WaitForSeconds(.08f);
                }
                if (index == bhookamp)
                    Check(player.ActiveMoveName == "Invoke Bhookamp" &&
                        Mathf.Approximately(devotionBeforeFinalPress - player.Devotion.Current, 40),
                        "Holding the final P starts Bhookamp and spends 40 Devotion once");
                if (SimpleCombatControls.CanContinueRecipe(SimpleCombatControls.ComboRecipes[index]))
                {
                    Check(controls.ReadyCombo == index && !controls.CastPending, "Shared prefix waits for longer recipe");
                    yield return new WaitForSeconds(SimpleCombatControls.RecipeInputWindow + .1f);
                }
                Check(controls.Feedback == SimpleCombatControls.ComboNames[index],
                    "Full sequence matches " + SimpleCombatControls.ComboNames[index] + " (feedback=" + controls.Feedback + ", sequence=" + controls.Sequence + ")");
                Check(controls.Sequence.Length == 0, "Recipe consumed at its final key: " + SimpleCombatControls.ComboRecipes[index]);
                float untilCast = Time.time + 6;
                bool releasedWater = false;
                bool releasedVolley = false;
                float nagapashaHitAt = -1;
                while (Time.time < untilCast && (controls.CastPending || player.IsBusy || player.Bow.IsActive))
                {
                    if (index == 2 && FindFirstObjectByType<VarunaSurge>()) releasedWater = true;
                    if (nagapasha && nagapashaHitAt < 0 && enemy.IsNagapashaBound) nagapashaHitAt = Time.time;
                    if (index == 3 && player.Bow.ProjectilePool.ActiveCount > arrowsBefore) releasedVolley = true;
                    yield return null;
                }
                if (index == SimpleCombatControls.HimaIndex)
                    while (Time.time < untilCast && HimaSnowBurst.FreezeCount <= frozen) yield return null;
                if (nagapasha)
                    while (Time.time < untilCast && !enemy.IsNagapashaBound) yield return null;
                bool released = nagapasha ? enemy.IsNagapashaBound : index == NarayanastraCast.Index ?
                    enemy.Health.Current < enemy.Health.maximum && secondTarget.Health.Current < secondTarget.Health.maximum &&
                    player.ActionProgress >= 1 && !player.IsAstraProtected :
                    index == bhookamp ? AstraGroundEffect.PoundCount == pounds + 4 : index == 3 ? releasedVolley :
                    index == 2 ? releasedWater :
                    index == SimpleCombatControls.HimaIndex ? HimaSnowBurst.FreezeCount > frozen : astraDamage >= 25;
                Check(released, "Combo releases actual " + SimpleCombatControls.ComboNames[index] + " effect");
                if (nagapasha)
                {
                    Check(Mathf.Approximately(devotionBeforeFinalPress - player.Devotion.Current,
                        player.Devotion.AstraCost(index)), "Nagapasha spends its Devotion exactly once");
                    Check(enemy.Health.Current == enemy.Health.maximum, "Nagapasha deals no direct damage");
                    Vector3 boundPosition = enemy.transform.position;
                    enemy.KnockBack(home, 2, .2f);
                    enemy.Launch(5);
                    if (nagapashaHitAt < 0) nagapashaHitAt = Time.time;
                    yield return new WaitForSeconds(Mathf.Max(0, nagapashaHitAt + 9 - Time.time));
                    Check(enemy.IsNagapashaBound && Vector3.Distance(boundPosition, enemy.transform.position) < .025f,
                        "Nagapasha holds the target in place through enemy reactions");
                    float deadline = nagapashaHitAt + 10.05f;
                    while (enemy.IsNagapashaBound && Time.time < deadline) yield return null;
                    Check(!enemy.IsNagapashaBound, "Nagapasha expires after ten gameplay seconds");
                }
                if (index == 1 || nagapasha) enemy.gameObject.SetActive(false);
                if (secondTarget)
                {
                    Destroy(secondTarget.gameObject);
                    enemy.gameObject.SetActive(false);
                }
            }
            ResetPlayer(); yield return Settle();
            controls.RecordAttack('P'); controls.RecordAttack('P');
            yield return new WaitForSeconds(SimpleCombatControls.ComboTimeout + .1f);
            Check(controls.ReadyAstra == -1 && controls.Sequence.Length == 0, "Inactive Astra recipe expires");
            controls.RecordAttack('P'); controls.RecordAttack('B'); controls.ResetPresses();
            Check(controls.ReadyAstra == -1 && !controls.CastPending, "Cancelling input clears pending invocation");
            ResetPlayer(); yield return Settle();
            var recall = player.GetComponent<ParashuRecall>();
            float normalScale = Time.timeScale;
            Check(!recall.Throw(), "Parashu throw requires guard");
            player.GetComponent<CombatInput>().TouchBlock(true); yield return null;
            player.GetComponent<CombatInput>().TouchBlock(false);
            yield return TapMelee();
            Check(recall.IsAnimating && Mathf.Approximately(Time.timeScale, normalScale), "One guarded attack starts the throw at normal speed");
            yield return new WaitForSeconds(1.8f);
            Check(recall.IsAway, "One guarded attack throws Parashu");
            Check(player.IsUnarmed, "Throw switches to unarmed mode");
            Check(player.GetComponent<CombatInput>().GuardToggled, "Throw preserves the guard toggle");
            yield return TapMelee();
            Check(recall.IsAnimating, "Block plus attack begins recall gesture");
            float recallDeadline = Time.time + 2;
            while (!recall.IsReturning && Time.time < recallDeadline) yield return null;
            Check(recall.IsReturning, "Light while guard is toggled recalls thrown Parashu");
            bool recallMaintainedSpeed = true;
            while (recall.IsReturning && !recall.IsFollowUpWindowOpen && Time.time < recallDeadline)
            {
                recallMaintainedSpeed &= Mathf.Approximately(Time.timeScale, normalScale);
                yield return null;
            }
            Check(recallMaintainedSpeed, "Recall flight preserves gameplay speed");
            Check(recall.IsFollowUpWindowOpen && Mathf.Approximately(Time.timeScale, normalScale), "Catch opens the follow-up window at normal speed");
            controls.TouchAstra(true); yield return null; controls.TouchAstra(false);
            while (!player.IsRecallFollowUp && Time.time < recallDeadline) yield return null;
            Check(player.IsRecallFollowUp && !recall.IsAway, "Cast queues Right heavy sweep after the catch");
            yield return new WaitForSeconds(2);
            Check(player.GetComponent<HandWeaponMount>().WeaponDrawn && player.IsBlocking, "Recall restores the weapon and resumes guard");
            ResetPlayer(); yield return Settle();
            player.SetBlockHeld(true, allowParry: false);
            Check(recall.Throw(), "Guarded throw can start before interruption");
            player.onHit.Invoke();
            Check(!recall.IsAnimating && !recall.IsAway && Mathf.Approximately(Time.timeScale, normalScale),
                "Interrupting the throw before release preserves gameplay speed");
            Vector3 axeOrigin = player.transform.position + Vector3.up * 1.2f;
            var motor = player.GetComponent<StarterAssets.ThirdPersonController>();
            Vector3 axeDirection = Camera.main && (!motor || !motor.FixedViewHeading.HasValue)
                ? Camera.main.transform.forward : player.transform.forward;
            var axeTarget = Dummy(axeOrigin + axeDirection * 2);
            Physics.SyncTransforms();
            player.SetBlockHeld(true, allowParry: false);
            Check(recall.Throw(), "Second guarded throw accepted after recall");
            yield return new WaitForSeconds(.95f);
            float outboundHealth = axeTarget.GetComponent<CombatHealth>().Current;
            Check(outboundHealth == 76, "Outbound Parashu connects once");
            Check(recall.IsEmbedded && recall.EmbeddedTarget == axeTarget.transform, "Thrown Parashu embeds in the enemy");
            axeTarget.transform.position += Vector3.right * .1f;
            yield return new WaitForSeconds(1.2f);
            Check(recall.IsEmbedded && player.IsUnarmed, "Axe remains embedded and player stays unarmed until recall");
            player.SetBlockHeld(false);
            recall.Recall();
            Check(!recall.IsAnimating && !recall.IsReturning, "Parashu recall requires guard");
            player.SetBlockHeld(true, allowParry: false);
            recall.Recall(); yield return new WaitForSeconds(.8f);
            Check(axeTarget.GetComponent<CombatHealth>().Current == 52, "Returning Parashu deals a separate hit");
            Destroy(axeTarget);
            yield return new WaitForSeconds(1);
            Check(player.Bow.BeginCharge(), "Bow can charge after axe return");
            player.Bow.Cancel();
            Check(player.GetComponent<HandWeaponMount>().WeaponDrawn, "Bow restores Parashu after ranged use");
            ResetPlayer(); yield return Settle();
            Vector3 testOrigin = home + Vector3.up * 10;
            var d1 = Dummy(testOrigin + Vector3.forward * 2);
            var d2 = Dummy(testOrigin + Vector3.forward * 3);
            var d3 = Dummy(testOrigin + Vector3.forward * 6);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = testOrigin + Vector3.forward * 4.5f;
            wall.transform.localScale = new Vector3(3, 3, .3f);
            Physics.SyncTransforms();
            var testArrow = new GameObject("Transient piercing arrow").AddComponent<ArrowProjectile>();
            testArrow.transform.position = testOrigin;
            testArrow.Launch(player.gameObject, 120, 10, false, false, true);
            yield return new WaitForSeconds(.3f);
            Check(d1.GetComponent<CombatHealth>().Current == 90 && d2.GetComponent<CombatHealth>().Current == 90, "Piercing arrow damages multiple enemies without collider duplicates");
            Check(d3.GetComponent<CombatHealth>().Current == 100 && !testArrow.IsFlying, "World wall stops charged arrow before target behind it");
            Destroy(d1); Destroy(d2); Destroy(d3); Destroy(wall); Destroy(testArrow.gameObject);
            ResetPlayer(); yield return Settle();
            Check(player.RequestDodge(), "Existing dodge remains available");
            ResetPlayer(); yield return Settle();
            Time.captureFramerate = 60;
            player.GetComponent<CombatInput>().TouchBlock(true); yield return new WaitForSeconds(.12f);
            Check(player.IsBlocking, "Existing guard remains available");
            var outcome = player.ReceiveDamage(new DamageInfo(enemy.gameObject, player.transform.position + player.transform.forward * 2, 5));
            Check(outcome == DamageResult.Parried, "Timed guard still parries incoming contact (" + outcome + ")");
            Time.captureFramerate = 0;
            player.GetComponent<CombatInput>().TouchBlock(false);
            ResetPlayer(); yield return Settle();
            var hud = FindFirstObjectByType<Tapasya.UI.ShastraMobileHUD>();
            var root = hud.GetComponent<UIDocument>().rootVisualElement;
            Check(root.Q("bowButton").resolvedStyle.display == DisplayStyle.None, "Separate bow aim is hidden");
            var switchButton = root.Q("targetButton");
            Check(switchButton.resolvedStyle.display == DisplayStyle.Flex && switchButton.worldBound.center.x > root.worldBound.center.x &&
                root.worldBound.Contains(switchButton.worldBound.min) && root.worldBound.Contains(switchButton.worldBound.max),
                "Switch Target has a visible slot on the right inside the HUD");
            foreach (var button in root.Query<VisualElement>(className: "control-button").ToList())
                if (button != switchButton && button.resolvedStyle.display != DisplayStyle.None)
                    Check(!switchButton.worldBound.Overlaps(button.worldBound), "Switch Target clears " + button.name);
            Check(root.Q<Label>("comboGuide").text.Contains("PARASHU: TAP"), "HUD explains simplified controls");
            Check(root.Q("heavyButton").Q<Label>().text == "CAST" && root.Q("heavyButton").Q<Tapasya.UI.CombatIcon>().Symbol == "cast", "Astra control displays magic icon and CAST label");
            var pi = player.GetComponent<PlayerInput>();
            var devices = pi.devices.ToArray(); string scheme = pi.currentControlScheme;
            var keyboard = InputSystem.AddDevice<Keyboard>(); var mouse = InputSystem.AddDevice<Mouse>();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            pi.SwitchCurrentControlScheme("KeyboardMouse", keyboard, mouse);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(-100, -100) }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            yield return null; yield return null;
            Check(!player.IsBusy, "Mouse click does not trigger melee");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(-100, -100) }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right));
            yield return null; yield return null;
            Check(!player.IsBlocking, "Mouse right click does not trigger guard");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(-100, -100) });
            yield return null; ResetPlayer(); yield return Settle();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J));
            yield return null; yield return null;
            Check(player.IsBusy && player.AttackSequence == "L", "Keyboard J reaches light attack");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; ResetPlayer(); yield return Settle();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
            yield return null; yield return null;
            Check(player.IsBlocking, "Keyboard K holds guard");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; ResetPlayer(); yield return Settle();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return new WaitForSeconds(.1f);
            Check(player.IsBusy && player.ActiveMoveName == "Basic Spell Shot", "Keyboard E press immediately casts basic spell");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; yield return null;
            Check(player.IsBusy, "Releasing keyboard E does not start a heavy attack");
            ResetPlayer(); yield return Settle();
            pi.SwitchCurrentControlScheme("Gamepad", gamepad);
            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.RightShoulder));
            yield return null; yield return null;
            Check(player.IsBusy && player.AttackSequence == "L", "Gamepad RB reaches light attack");
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return null; ResetPlayer(); yield return Settle();
            InputSystem.QueueStateEvent(gamepad, new GamepadState { rightTrigger = 1 });
            yield return new WaitForSeconds(.1f);
            Check(player.IsBusy && player.ActiveMoveName == "Basic Spell Shot", "Gamepad RT press immediately casts basic spell");
            InputSystem.QueueStateEvent(gamepad, new GamepadState()); yield return null; yield return null;
            Check(player.IsBusy, "Releasing gamepad RT keeps single cast");
            pi.SwitchCurrentControlScheme(scheme, devices);
            InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(gamepad);
            ResetPlayer(); yield return Settle();
            var scene = player.gameObject.scene;
            var chapter = UnityEngine.SceneManagement.SceneManager.CreateScene("Chapter1JamadagnisAshram");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(player.transform.root.gameObject, chapter);
            player.SetParashuAway(false);
            Check(player.IsUnarmed && !player.AstrasAvailable && !player.AxeCombatAvailable, "Chapter 1 selects unarmed mode on the same controller");
            Check(!player.RequestAstra(0) && !player.RequestBasicSpell() && !recall.Throw(), "Chapter 1 rejects all magic and Parashu throws");
            Check(player.RequestLight(), "Chapter 1 permits unarmed tap combo");
            Check(player.ActiveMoveName.StartsWith("Fist"), "Chapter 1 uses fist animation moves");
            ResetPlayer(); yield return Settle();
            Check(player.RequestChargedParashu() && player.ActiveMoveName == "Unarmed Advancing Heavy", "Chapter 1 hold uses the grounded advancing heavy");
            ResetPlayer(); yield return Settle();
            var chapterRoot = hud.GetComponent<UIDocument>().rootVisualElement;
            Check(chapterRoot.Q("heavyButton").resolvedStyle.display == DisplayStyle.None, "Chapter 1 hides Cast control");
            Check(chapterRoot.Q("lightButton").resolvedStyle.display != DisplayStyle.None && chapterRoot.Q("lightButton").Q<Tapasya.UI.CombatIcon>().Symbol == "fist", "Chapter 1 shows unarmed attack control");
            Check(player.Bow.BeginCharge(cancelAttack: true) == player.BowCombatAvailable, "Chapter 1 bow charge honors the training unlock");
            player.Bow.Cancel();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(player.transform.root.gameObject, scene);
            UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(chapter);
            player.SetParashuAway(false);
            yield return null;
            ScreenCapture.CaptureScreenshot(Folder + "/controls.png");
        }
    }
}
#endif
