using System;
using System.Collections.Generic;

namespace LeftBehind.Skills
{
    public enum SkillStage
    {
        Unknown = 0,
        Studied = 1,
        Tried = 2,
        Familiar = 3,
        Proficient = 4
    }

    [Serializable]
    public struct SkillProgress
    {
        public string skillId;
        public string displayName;
        public int knowledge;
        public int practice;
        public int successes;

        public SkillProgress(string id, string name, int knowledge = 0, int practice = 0, int successes = 0)
        {
            skillId = id;
            displayName = name;
            this.knowledge = knowledge;
            this.practice = practice;
            this.successes = successes;
        }
    }

    public static class SkillCatalog
    {
        public sealed class SkillDef
        {
            public readonly string Id;
            public readonly string DisplayName;
            public readonly string Category;

            public SkillDef(string id, string displayName, string category)
            {
                Id = id;
                DisplayName = displayName;
                Category = category;
            }
        }

        // Canonical P6.5 DT_Skills.csv definitions.
        private static readonly Dictionary<string, SkillDef> Defs =
            new Dictionary<string, SkillDef>(StringComparer.Ordinal)
            {
                { "BikeRepair", new SkillDef("BikeRepair", "자전거 수리", "Repair") },
                { "Cooking", new SkillDef("Cooking", "요리", "Cooking") },
                { "Farming", new SkillDef("Farming", "농사", "Farming") },
                { "Welding", new SkillDef("Welding", "용접", "Welding") },
                { "Electrical", new SkillDef("Electrical", "전기", "Electrical") },
                { "FirstAid", new SkillDef("FirstAid", "응급처치", "Medical") }
            };

        public static bool TryGet(string skillId, out SkillDef def)
        {
            if (skillId != null && Defs.TryGetValue(skillId, out def))
                return true;
            def = null;
            return false;
        }

        public static IEnumerable<SkillDef> All => Defs.Values;
    }

    public sealed class SkillService
    {
        private readonly List<SkillProgress> _skills = new List<SkillProgress>();
        private readonly Func<float> _random;

        public int FamiliarPractice { get; set; } = 5;
        public int ProficientPractice { get; set; } = 15;

        public event Action<string, SkillStage> SkillChanged;

        public SkillService(Func<float> random = null)
        {
            _random = random ?? (() => (float)new Random().NextDouble());
        }

        public SkillStage GetStage(string skillId)
        {
            int idx = FindIndex(skillId);
            return idx >= 0 ? ComputeStage(_skills[idx]) : SkillStage.Unknown;
        }

        public float GetSuccessChance(string skillId, int difficulty)
        {
            int idx = FindIndex(skillId);
            if (idx < 0 || _skills[idx].knowledge <= 0)
                return 0f;

            SkillProgress p = _skills[idx];
            float chance = 0.35f + 0.10f * p.knowledge + 0.04f * p.practice - 0.10f * difficulty;
            if (chance < 0.05f) return 0.05f;
            if (chance > 0.95f) return 0.95f;
            return chance;
        }

        public void LearnFromRelic(string skillId, string displayName, int knowledgeAmount)
        {
            if (string.IsNullOrEmpty(skillId))
                return;

            int idx = FindIndex(skillId);
            if (idx < 0)
            {
                string name = displayName;
                if (string.IsNullOrEmpty(name) && SkillCatalog.TryGet(skillId, out var def))
                    name = def.DisplayName;
                _skills.Add(new SkillProgress(skillId, name ?? skillId));
                idx = _skills.Count - 1;
            }

            SkillProgress p = _skills[idx];
            p.knowledge += Math.Max(knowledgeAmount, 0);
            _skills[idx] = p;
            SkillChanged?.Invoke(skillId, ComputeStage(p));
        }

        public bool AttemptSkill(string skillId, int difficulty, out bool couldTry, out float chance)
        {
            int idx = FindIndex(skillId);
            chance = GetSuccessChance(skillId, difficulty);
            couldTry = idx >= 0 && _skills[idx].knowledge > 0;
            if (!couldTry)
                return false;

            SkillProgress p = _skills[idx];
            SkillStage before = ComputeStage(p);
            bool success = _random() < chance;

            p.practice++;
            if (success)
                p.successes++;
            _skills[idx] = p;

            SkillStage after = ComputeStage(p);
            if (after != before)
                SkillChanged?.Invoke(skillId, after);

            return success;
        }

        public SkillProgress[] Capture()
        {
            return _skills.ToArray();
        }

        public static bool IsValidSnapshot(SkillProgress[] snapshot)
        {
            if (snapshot == null)
                return false;

            for (int i = 0; i < snapshot.Length; ++i)
            {
                SkillProgress p = snapshot[i];
                if (string.IsNullOrEmpty(p.skillId))
                    return false;
                if (p.knowledge < 0 || p.practice < 0 || p.successes < 0 || p.successes > p.practice)
                    return false;
            }
            return true;
        }

        public bool TryRestore(SkillProgress[] snapshot)
        {
            if (!IsValidSnapshot(snapshot))
                return false;

            _skills.Clear();
            _skills.AddRange(snapshot);
            return true;
        }

        private SkillStage ComputeStage(SkillProgress p)
        {
            if (p.practice >= ProficientPractice && p.successes > 0) return SkillStage.Proficient;
            if (p.practice >= FamiliarPractice && p.successes > 0) return SkillStage.Familiar;
            if (p.practice > 0) return SkillStage.Tried;
            if (p.knowledge > 0) return SkillStage.Studied;
            return SkillStage.Unknown;
        }

        private int FindIndex(string skillId)
        {
            if (string.IsNullOrEmpty(skillId))
                return -1;

            for (int i = 0; i < _skills.Count; ++i)
            {
                if (string.Equals(_skills[i].skillId, skillId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }
    }
}
