using System;
using System.Collections.Generic;

namespace LeftBehind.Simulation
{
    public enum QuestStatus { Locked = 0, Active = 1, Completed = 2 }

    [Serializable]
    public struct QuestStateEntry
    {
        public string questId;
        public string title;
        public int step;
        public QuestStatus status;

        public QuestStateEntry(string questId, string title, int step = 0, QuestStatus status = QuestStatus.Locked)
        {
            this.questId = questId;
            this.title = title;
            this.step = step;
            this.status = status;
        }
    }

    public sealed class QuestStoryService
    {
        private readonly Dictionary<string, QuestStateEntry> _quests =
            new Dictionary<string, QuestStateEntry>(StringComparer.Ordinal);
        private readonly List<string> _loreUnlocked = new List<string>();

        public bool RegisterQuest(string questId, string title, QuestStatus initial = QuestStatus.Locked)
        {
            if (string.IsNullOrWhiteSpace(questId) || _quests.ContainsKey(questId)) return false;
            _quests[questId] = new QuestStateEntry(questId, title ?? questId, 0, initial);
            return true;
        }

        public bool Activate(string questId)
        {
            if (questId == null || !_quests.TryGetValue(questId, out var q) || q.status != QuestStatus.Locked)
                return false;
            q.status = QuestStatus.Active;
            _quests[questId] = q;
            return true;
        }

        public bool Advance(string questId, int targetStep, bool complete = false)
        {
            if (questId == null || !_quests.TryGetValue(questId, out var q) || q.status != QuestStatus.Active)
                return false;
            if (targetStep < q.step) return false;
            q.step = targetStep;
            if (complete) q.status = QuestStatus.Completed;
            _quests[questId] = q;
            return true;
        }

        public void UnlockLore(string loreId)
        {
            if (!string.IsNullOrWhiteSpace(loreId) && !_loreUnlocked.Contains(loreId))
                _loreUnlocked.Add(loreId);
        }

        public QuestStateEntry[] CaptureQuests()
        {
            var keys = new List<string>(_quests.Keys);
            keys.Sort(StringComparer.Ordinal);
            var arr = new QuestStateEntry[keys.Count];
            for (int i = 0; i < keys.Count; ++i) arr[i] = _quests[keys[i]];
            return arr;
        }

        public string[] CaptureLore() => _loreUnlocked.ToArray();

        public static bool IsValidSnapshot(QuestStateEntry[] quests, string[] lore)
        {
            if (quests == null || lore == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < quests.Length; ++i)
            {
                if (string.IsNullOrWhiteSpace(quests[i].questId) || !seen.Add(quests[i].questId) || quests[i].step < 0)
                    return false;
            }
            return true;
        }

        public bool TryRestore(QuestStateEntry[] quests, string[] lore)
        {
            if (!IsValidSnapshot(quests, lore)) return false;
            _quests.Clear();
            for (int i = 0; i < quests.Length; ++i) _quests[quests[i].questId] = quests[i];
            _loreUnlocked.Clear();
            for (int i = 0; i < lore.Length; ++i)
            {
                if (!string.IsNullOrWhiteSpace(lore[i]) && !_loreUnlocked.Contains(lore[i]))
                    _loreUnlocked.Add(lore[i]);
            }
            return true;
        }
    }
}
