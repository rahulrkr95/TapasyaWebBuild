#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Tapasya.Combat;
using Tapasya.TechTree;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class RpgLightCombatValidationMenu
    {
        static RpgLightCombatValidationMenu()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("RpgCombat.Validate", false)) return;
                SessionState.SetBool("RpgCombat.Validate", false);
                new GameObject("Transient RPG combat validation").AddComponent<RpgLightCombatValidation>();
            };
        }
    }

    [DefaultExecutionOrder(1200)]
    public sealed class RpgLightCombatValidation : MonoBehaviour
    {
        const string LegacyKey = "Tapasya.ComboUnlocks.v1";
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        sealed class MemoryStorage : ITechProgressionStorage
        {
            public string json;
            public string Read(string id) => json;
            public void Write(string id, string value) { json = value; }
        }
        ShastraCombatController player;
        StarterAssets.StarterAssetsInputs input;
        ITechProgressionStorage priorStorage;
        bool hadLegacy, restored;
        int priorLegacy;
        readonly List<string> checks = new List<string>();
        IEnumerator routine;
        GameObject treeObject;
        Vector3 origin;
        Quaternion facing;

        void Start()
        {
            try { routine = Run(); }
            catch (Exception error) { Finish(error); }
        }
        void Update()
        {
            if (routine == null) return;
            try { if (!routine.MoveNext()) Finish(null); }
            catch (Exception error) { Finish(error); }
        }
        IEnumerator Run()
        {
            player = FindFirstObjectByType<ShastraCombatController>();
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
            player.GetComponent<CombatInput>().enabled = false;
            input = player.GetComponent<StarterAssets.StarterAssetsInputs>(); input.MoveInput(Vector2.zero);
            origin = player.transform.position; facing = player.transform.rotation;
            player.Devotion.maximum = 10000;
            player.Devotion.Add(10000);
            typeof(ShastraCombatController).GetMethod("SetWeaponMode", Private).Invoke(player, new object[] { false });
            hadLegacy = PlayerPrefs.HasKey(LegacyKey); priorLegacy = PlayerPrefs.GetInt(LegacyKey, 0); PlayerPrefs.SetInt(LegacyKey, 0);
            priorStorage = (ITechProgressionStorage)typeof(TechProgression).GetField("storage", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            TechProgression.ConfigureStorage(new MemoryStorage());
            yield return null;
            Check(player.UnlockedComboCount == 0, "Combos start locked in an empty player record");
            Check(player.RequestLight(), "Normal light starts while combos are locked");
            Check(!player.RequestHeavy(), "Locked LH continuation is rejected"); player.Interrupt();

            Check(player.RequestLight(), "Armed light chain starts without unlocks");
            for (int stage = 1; stage < 3; stage++)
            {
                Check(player.RequestLight(), "Armed light follow-up queues: " + (stage + 1));
                float chainDeadline = Time.time + 8;
                string expectedSequence = new string('L', stage + 1);
                while (player.AttackSequence != expectedSequence && Time.time < chainDeadline) yield return null;
                Check(player.AttackSequence == expectedSequence, "Armed chain advances to " + expectedSequence);
                Check(player.ActiveMoveName == player.weaponStyle.lightCombo[stage].name, "Correct armed light move: " + (stage + 1));
            }
            Check(!player.RequestLight(), "Armed light chain is capped at three hits");
            Check(!player.RequestHeavy(), "Heavy cannot extend the three-hit light chain");
            player.Interrupt();

            treeObject = Instantiate(Resources.Load<GameObject>("TechTreeOverlay"));
            var tree = treeObject.GetComponent<TechTreeController>(); tree.ShowBranch(2);
            var root = treeObject.GetComponent<UIDocument>().rootVisualElement;
            var nodes = root.Query<UpgradeNode>().ToList();
            Submit(nodes.Find(n => n.Data.id == "shastra-09"));
            Check(!root.Q<Button>("unlockButton").enabledSelf, "Tech Tree enforces combo prerequisites");
            foreach (var node in nodes)
            {
                string id = node.Data.id;
                var current = root.Query<UpgradeNode>().ToList().Find(n => n.Data.id == id);
                Submit(current); Submit(root.Q<Button>("unlockButton"));
                Check(TechProgression.LoadUnlockedIds(TechProgression.ActivePlayerId).Contains(id), "Tech Tree unlock persists " + id);
            }
            Check(player.UnlockedComboCount == 3, "Tech Tree unlocks all three armed combos without the legacy counter");
            Destroy(treeObject); treeObject = null;

            var moves = new[] { player.weaponStyle.lightCombo[0], player.forwardLight, player.backwardLight, player.leftLight, player.rightLight };
            var directions = new[] { Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right };
            for (int i = 0; i < moves.Length; i++)
            {
                ResetPosition(); input.MoveInput(directions[i]); Check(player.RequestLight(), "Light input accepted: " + moves[i].name); input.MoveInput(Vector2.zero);
                Check(player.ActiveMoveName == moves[i].name, "Correct directional light selected: " + moves[i].name);
                float deadline = Time.time + 8;
                while (player.IsBusy && Time.time < deadline) yield return null;
                Check(!player.IsBusy, "Light completes: " + moves[i].name);
            }
            foreach (string sequence in new[] { "LH", "HL", "HH" })
            {
                ResetPosition();
                Check(sequence[0] == 'L' ? player.RequestLight() : player.RequestHeavy(), sequence + " opener accepted");
                float deadline = Time.time + 12;
                while (player.IsBusy && player.ActionProgress < .3f && Time.time < deadline) yield return null;
                Check(sequence[1] == 'L' ? player.RequestLight() : player.RequestHeavy(), sequence + " follow-up queued");
                string expected = sequence == "LH" ? "RisingCleave" : sequence == "HL" ? "RetreatingCleave" : "MountainBreaker";
                bool observed = false; Vector3 finisherStart = Vector3.zero;
                while (player.IsBusy && Time.time < deadline)
                {
                    if (player.ActiveMoveName == expected && !observed) { observed = true; finisherStart = player.transform.position; }
                    yield return null;
                }
                Check(observed && !player.IsBusy, sequence + " reaches and completes " + expected);
                if (sequence == "HH")
                {
                    float travel = Vector3.Dot(player.transform.position - finisherStart, facing * Vector3.forward);
                    Check(travel > 1, "HH motor advances the player: " + travel.ToString("F3") + "m");
                    var end = player.transform.position;
                    for (int frame = 0; frame < 15; frame++) yield return null;
                    var drift = player.transform.position - end; drift.y = 0;
                    Check(drift.magnitude < .05f, "HH finishes without snapping the collision root back");
                }
            }
            PlayerPrefs.SetInt(LegacyKey, 0); TechProgression.ConfigureStorage(new MemoryStorage());
            player.UnlockNextCombo();
            Check(player.UnlockedComboCount == 1 && TechProgression.LoadUnlockedIds(TechProgression.ActivePlayerId).Contains("shastra-10"), "Havan's existing unlock route updates the matching Tech Tree combo record");
        }
        void ResetPosition()
        {
            player.Interrupt(); player.SetBlockHeld(false); input.MoveInput(Vector2.zero);
            var motor = player.GetComponent<CharacterController>(); motor.enabled = false;
            player.transform.SetPositionAndRotation(origin, facing); motor.enabled = true;
        }
        void Check(bool pass, string label) { if (!pass) throw new InvalidOperationException(label); checks.Add("PASS: " + label); }
        static void Submit(Button button) { using (var evt = NavigationSubmitEvent.GetPooled()) { evt.target = button; button.SendEvent(evt); } }
        void Restore()
        {
            if (restored || priorStorage == null) return; restored = true;
            if (hadLegacy) PlayerPrefs.SetInt(LegacyKey, priorLegacy); else PlayerPrefs.DeleteKey(LegacyKey);
            PlayerPrefs.Save(); TechProgression.ConfigureStorage(priorStorage);
        }
        void Finish(Exception error)
        {
            routine = null; Restore(); Directory.CreateDirectory("Artifacts/RpgCombatValidation");
            string result = (error == null ? "PASS" : "FAIL: " + error) + "\n" + string.Join("\n", checks);
            File.WriteAllText("Artifacts/RpgCombatValidation/playmode.txt", result);
            if (error == null) Debug.Log(result); else Debug.LogException(error);
            EditorApplication.isPlaying = false;
        }
        void OnDestroy() { Restore(); }
    }
}
#endif
