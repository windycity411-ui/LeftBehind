using System;
using System.Collections.Generic;
using LeftBehind.Core;
using LeftBehind.Skills;

namespace LeftBehind.Simulation
{
    [Serializable]
    public struct GeneratorState
    {
        public string id;
        public bool repaired;

        public GeneratorState(string id, bool repaired)
        {
            this.id = id;
            this.repaired = repaired;
        }
    }

    [Serializable]
    public struct IndoorStockEntry
    {
        public string supplyId;
        public int remaining;

        public IndoorStockEntry(string supplyId, int remaining)
        {
            this.supplyId = supplyId;
            this.remaining = remaining;
        }
    }

    public sealed class BaseResourceService
    {
        public const string GeneratorSkillId = "Electrical";
        public const int GeneratorDifficulty = 3;
        public const string GeneratorToolId = "Screwdriver";
        public const string GeneratorFuelId = "Gasoline";
        public const int GeneratorFuelCost = 1;

        private readonly Dictionary<string, bool> _generators = new Dictionary<string, bool>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _indoorStock = new Dictionary<string, int>(StringComparer.Ordinal);

        // Matches LBFirstDay::RestoreStock.
        public static int RestoreStock(int initial, int? saved)
        {
            if (!saved.HasValue)
                return initial;
            if (saved.Value < 0) return 0;
            return saved.Value > initial ? initial : saved.Value;
        }

        public void RegisterGenerator(string id, bool repaired = false)
        {
            if (string.IsNullOrEmpty(id))
                return;
            if (!_generators.ContainsKey(id))
                _generators[id] = repaired;
        }

        public bool IsGeneratorRepaired(string id)
        {
            return id != null && _generators.TryGetValue(id, out bool repaired) && repaired;
        }

        public bool HasAnyPower
        {
            get
            {
                foreach (var pair in _generators)
                {
                    if (pair.Value)
                        return true;
                }
                return false;
            }
        }

        public bool TryRepairGenerator(string id, IInventory inventory, SkillService skills, out bool repairSuccess)
        {
            repairSuccess = false;
            if (string.IsNullOrEmpty(id) || inventory == null || skills == null)
                return false;
            if (!_generators.TryGetValue(id, out bool alreadyRepaired) || alreadyRepaired)
                return false;
            if (inventory.Count(Container.Bag, GeneratorToolId) < 1)
                return false;
            if (inventory.Count(Container.Bag, GeneratorFuelId) < GeneratorFuelCost)
                return false;

            bool success = skills.AttemptSkill(GeneratorSkillId, GeneratorDifficulty, out bool couldTry, out _);
            if (!couldTry)
                return false;

            repairSuccess = success;
            if (success)
            {
                if (!inventory.TryRemove(Container.Bag, GeneratorFuelId, GeneratorFuelCost))
                    return false;
                _generators[id] = true;
            }
            return true;
        }

        public void SetIndoorStock(string supplyId, int initial, int? saved)
        {
            if (string.IsNullOrEmpty(supplyId))
                return;
            _indoorStock[supplyId] = RestoreStock(initial, saved);
        }

        public int GetIndoorStock(string supplyId)
        {
            return supplyId != null && _indoorStock.TryGetValue(supplyId, out int rem) ? rem : 0;
        }

        public int TakeIndoorStock(string supplyId, int requested)
        {
            if (string.IsNullOrEmpty(supplyId) || requested <= 0)
                return 0;
            if (!_indoorStock.TryGetValue(supplyId, out int rem) || rem <= 0)
                return 0;

            int taken = rem < requested ? rem : requested;
            _indoorStock[supplyId] = rem - taken;
            return taken;
        }

        public GeneratorState[] CaptureGenerators()
        {
            var result = new GeneratorState[_generators.Count];
            int i = 0;
            foreach (var pair in _generators)
                result[i++] = new GeneratorState(pair.Key, pair.Value);
            return result;
        }

        public void RestoreGenerators(GeneratorState[] states)
        {
            _generators.Clear();
            if (states == null)
                return;
            for (int i = 0; i < states.Length; ++i)
            {
                if (!string.IsNullOrEmpty(states[i].id))
                    _generators[states[i].id] = states[i].repaired;
            }
        }

        public IndoorStockEntry[] CaptureIndoorStock()
        {
            var result = new IndoorStockEntry[_indoorStock.Count];
            int i = 0;
            foreach (var pair in _indoorStock)
                result[i++] = new IndoorStockEntry(pair.Key, pair.Value);
            return result;
        }

        public void RestoreIndoorStock(IndoorStockEntry[] entries)
        {
            _indoorStock.Clear();
            if (entries == null)
                return;
            for (int i = 0; i < entries.Length; ++i)
            {
                if (!string.IsNullOrEmpty(entries[i].supplyId))
                    _indoorStock[entries[i].supplyId] = Math.Max(0, entries[i].remaining);
            }
        }
    }
}
