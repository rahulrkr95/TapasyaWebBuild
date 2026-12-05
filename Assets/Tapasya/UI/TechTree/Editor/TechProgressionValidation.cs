using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tapasya.TechTree.Editor
{
    public static class TechProgressionValidation
    {
        [MenuItem("Tools/Tapasya/Tech Tree/Validate Local Persistence")]
        public static void Run()
        {
            string previous = TechProgression.ActivePlayerId;
            string a = "tech-tree-validation-a-" + Guid.NewGuid().ToString("N");
            string b = "tech-tree-validation-b-" + Guid.NewGuid().ToString("N");
            var upgrade = AssetDatabase.LoadAssetAtPath<TechUpgrade>(TechTreeSetup.Folder + "/Data/Shastra08.asset");
            string before = JsonUtility.ToJson(upgrade);
            try
            {
                Require(TechProgression.LoadUnlockedIds(a).Count == 0, "New profile is empty");
                TechProgression.ActivePlayerId = a;
                Require(TechProgression.RecordUnlocked(upgrade), "First record saved");
                Require(!TechProgression.RecordUnlocked(upgrade), "Duplicate ignored");
                // Load reads the backing store anew; no in-memory cache can satisfy this assertion.
                Require(TechProgression.LoadUnlockedIds(a).SetEquals(new[] { upgrade.id }), "Saved data reloaded");
                TechProgression.ActivePlayerId = b;
                Require(TechProgression.LoadUnlockedIds(b).Count == 0, "Second profile isolated");
                TechProgression.RecordUnlocked(upgrade);
                Require(TechProgression.LoadUnlockedIds(a).Count == 1, "First profile preserved");
                var local = new LocalTechProgressionStorage();
                local.Write(b, "corrupt-save-for-validation");
                bool rejected = false;
                try { TechProgression.RecordUnlocked(upgrade); } catch (InvalidOperationException) { rejected = true; }
                Require(rejected && local.Read(b) == "corrupt-save-for-validation", "Corrupt record is preserved, not overwritten");
                Require(before == JsonUtility.ToJson(upgrade), "Upgrade definition unchanged");
                Directory.CreateDirectory("Artifacts/TechTree");
                File.WriteAllText("Artifacts/TechTree/persistence-validation.txt", "PASS: local save/reload, duplicate records, separate player profiles, corrupt-save preservation, unchanged upgrade definitions.\n" + DateTime.UtcNow.ToString("O"));
                Debug.Log("Tech progression persistence validation passed.");
            }
            finally
            {
                PlayerPrefs.DeleteKey(LocalTechProgressionStorage.KeyFor(a));
                PlayerPrefs.DeleteKey(LocalTechProgressionStorage.KeyFor(b)); PlayerPrefs.Save();
                TechProgression.ActivePlayerId = previous;
            }
        }
        private static void Require(bool value, string message) { if (!value) throw new Exception("Tech progression validation failed: " + message); }
    }
}
