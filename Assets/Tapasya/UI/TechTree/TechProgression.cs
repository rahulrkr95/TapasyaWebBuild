using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Tapasya.TechTree
{
    /// <summary>A future Play Games adapter can store the same versioned JSON per player.</summary>
    public interface ITechProgressionStorage
    {
        string Read(string playerId);
        void Write(string playerId, string json);
    }

    public sealed class LocalTechProgressionStorage : ITechProgressionStorage
    {
        public static string KeyFor(string playerId)
        {
            using (var sha = SHA256.Create())
                return "Tapasya.TechTree.v1." + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(playerId))).Replace("-", "");
        }
        public string Read(string playerId) => PlayerPrefs.GetString(KeyFor(playerId), "");
        public void Write(string playerId, string json)
        {
            PlayerPrefs.SetString(KeyFor(playerId), json);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Persists unlocks and capped rank progression. Gameplay components apply the resulting effects.</summary>
    public static class TechProgression
    {
        [Serializable]
        private sealed class SaveRecord
        {
            public int version;
            public string playerId;
            public List<string> unlockedIds;
        }

        private static string activePlayerId = "local-player";
        private static ITechProgressionStorage storage = new LocalTechProgressionStorage();
        public static event Action Changed;
        public static string ActivePlayerId
        {
            get => activePlayerId;
            set
            {
                if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Player ID must not be empty.");
                if (activePlayerId == value) return;
                activePlayerId = value; Changed?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            activePlayerId = "local-player"; storage = new LocalTechProgressionStorage(); Changed = null;
        }

        public static void ConfigureStorage(ITechProgressionStorage replacement)
        {
            storage = replacement ?? throw new ArgumentNullException(nameof(replacement));
            Changed?.Invoke();
        }

        public static HashSet<string> LoadUnlockedIds(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Player ID must not be empty.");
            string json = storage.Read(playerId);
            if (string.IsNullOrEmpty(json)) return new HashSet<string>(StringComparer.Ordinal);
            SaveRecord record;
            try { record = JsonUtility.FromJson<SaveRecord>(json); }
            catch (Exception error) { throw new InvalidOperationException("Cannot read tech progression. The saved record was preserved.", error); }
            if (record == null || record.version != 1 || record.playerId != playerId || record.unlockedIds == null)
                throw new InvalidOperationException("Invalid or unsupported tech progression record. The saved record was preserved.");
            return new HashSet<string>(record.unlockedIds.Where(id => !string.IsNullOrWhiteSpace(id)), StringComparer.Ordinal);
        }

        public static string RankId(TechUpgrade upgrade, int rank) => rank == 1 ? upgrade.id : upgrade.id + ":rank-" + rank;

        public static int RankOf(TechUpgrade upgrade, HashSet<string> ids)
        {
            int rank = 0;
            while (rank < upgrade.maxRank && ids.Contains(RankId(upgrade, rank + 1))) rank++;
            return rank;
        }

        public static bool RecordNextRank(TechUpgrade upgrade)
        {
            if (!upgrade || string.IsNullOrWhiteSpace(upgrade.id)) throw new ArgumentException("A valid upgrade asset is required.");
            var ids = LoadUnlockedIds(activePlayerId);
            int rank = RankOf(upgrade, ids);
            if (rank >= upgrade.maxRank || !upgrade.prerequisiteIds.All(ids.Contains)) return false;
            ids.Add(RankId(upgrade, rank + 1));
            Save(ids);
            return true;
        }

        private static void Save(HashSet<string> ids)
        {
            var record = new SaveRecord { version = 1, playerId = activePlayerId, unlockedIds = ids.OrderBy(id => id, StringComparer.Ordinal).ToList() };
            storage.Write(activePlayerId, JsonUtility.ToJson(record));
            Changed?.Invoke();
        }

        public static bool RecordUnlocked(TechUpgrade upgrade)
        {
            if (!upgrade || string.IsNullOrWhiteSpace(upgrade.id)) throw new ArgumentException("A valid upgrade asset is required.");
            var ids = LoadUnlockedIds(activePlayerId);
            if (!ids.Add(upgrade.id)) return false;
            Save(ids);
            return true;
        }
    }
}
