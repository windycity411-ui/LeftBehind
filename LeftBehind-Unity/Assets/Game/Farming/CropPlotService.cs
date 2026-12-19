using System;
using LeftBehind.Core;
using LeftBehind.Skills;

namespace LeftBehind.Farming
{
    public static class HarvestRules
    {
        public static int Yield(bool isRice, bool success)
        {
            return isRice ? (success ? 4 : 2) : (success ? 9 : 6);
        }

        public static bool ReturnSeed(float roll)
        {
            return roll < 0.5f;
        }

        public static int Stage(float growth)
        {
            return growth >= 1f ? 3 : growth >= 0.66f ? 2 : growth >= 0.33f ? 1 : 0;
        }

        public static int Refill(int held)
        {
            return held >= 3 ? 0 : 3 - held;
        }

        public static int Missing(int held, int required)
        {
            return held >= required ? 0 : required - held;
        }

        public static void Advance(ref float growth, ref float moisture, float hours,
            float duration, bool isRain, bool isCold)
        {
            if (hours <= 0f || growth >= 1f)
                return;

            float wet = isRain || hours < moisture * 12f ? hours : moisture * 12f;
            float safeDuration = duration > 1f ? duration : 1f;
            growth += wet * (isCold ? 0.75f : 1f) / safeDuration;

            if (wet > 0f && growth >= 0.9999f)
                growth = 1f;

            moisture = isRain ? 1f : moisture - hours / 12f;
            if (moisture < 0.000001f)
                moisture = 0f;
        }
    }

    [Serializable]
    public struct CropPlotState
    {
        public string stableId;
        public bool planted;
        public bool isRice;
        public float growth;
        public float moisture;

        public CropPlotState(string stableId, bool planted = false, bool isRice = false, float growth = 0f, float moisture = 0f)
        {
            this.stableId = stableId;
            this.planted = planted;
            this.isRice = isRice;
            this.growth = growth;
            this.moisture = moisture;
        }
    }

    public sealed class CropPlotService
    {
        public const float VegetableGrowthHours = 24f;
        public const float RiceGrowthHours = 36f;

        private readonly Func<float> _random;
        private CropPlotState _state;

        public CropPlotState State => _state;

        public CropPlotService(string stableId, Func<float> random = null)
        {
            _state = new CropPlotState(stableId);
            _random = random ?? (() => (float)new Random().NextDouble());
        }

        public bool Plant(IInventory inventory, SkillService skills, bool isRice)
        {
            if (inventory == null || skills == null || _state.planted)
                return false;
            if (skills.GetStage("Farming") < SkillStage.Studied)
                return false;
            if (isRice && string.IsNullOrEmpty(_state.stableId))
                return false;

            string seedId = isRice ? "RiceSeeds" : "VegetableSeeds";
            if (!inventory.TryRemove(Container.Bag, seedId, 1))
                return false;

            _state.planted = true;
            _state.isRice = isRice;
            _state.growth = 0f;
            _state.moisture = 0f;
            return true;
        }

        public bool Water(IInventory inventory)
        {
            if (inventory == null || !_state.planted || _state.growth >= 1f || _state.moisture >= 1f)
                return false;
            if (!inventory.TryRemove(Container.Bag, "FarmWater", 1))
                return false;

            _state.moisture = 1f;
            return true;
        }

        public void Tick(float elapsedGameHours, bool isRain, bool isCold)
        {
            if (!_state.planted || _state.growth >= 1f)
                return;

            float duration = _state.isRice ? RiceGrowthHours : VegetableGrowthHours;
            HarvestRules.Advance(ref _state.growth, ref _state.moisture, elapsedGameHours, duration, isRain, isCold);
        }

        public bool Harvest(IInventory inventory, SkillService skills, out string harvestedItemId,
            out int harvestedCount, out bool seedReturned)
        {
            harvestedItemId = null;
            harvestedCount = 0;
            seedReturned = false;

            if (inventory == null || skills == null || !_state.planted || _state.growth < 1f)
                return false;
            if (skills.GetStage("Farming") < SkillStage.Studied)
                return false;

            InventoryState invBefore = inventory.Capture();
            SkillProgress[] skillsBefore = skills.Capture();

            bool success = skills.AttemptSkill("Farming", 2, out bool couldTry, out _);
            if (!couldTry)
                return false;

            string product = _state.isRice ? "Rice" : "Vegetables";
            string seed = _state.isRice ? "RiceSeeds" : "VegetableSeeds";
            int yield = HarvestRules.Yield(_state.isRice, success);
            bool returnSeed = HarvestRules.ReturnSeed(_random());

            if (inventory.Add(Container.Bag, product, yield) != yield ||
                (returnSeed && inventory.Add(Container.Bag, seed, 1) != 1))
            {
                inventory.TryRestore(invBefore);
                skills.TryRestore(skillsBefore);
                return false;
            }

            _state.planted = false;
            _state.isRice = false;
            _state.growth = 0f;
            _state.moisture = 0f;

            harvestedItemId = product;
            harvestedCount = yield;
            seedReturned = returnSeed;
            return true;
        }

        public static int RefillFarmWater(IInventory inventory)
        {
            if (inventory == null)
                return 0;

            int need = HarvestRules.Refill(inventory.Count(Container.Bag, "FarmWater"));
            return need > 0 ? inventory.Add(Container.Bag, "FarmWater", need) : 0;
        }

        public CropPlotState Capture()
        {
            return _state;
        }

        public void Restore(CropPlotState state)
        {
            _state = state;
            if (!_state.planted)
            {
                _state.isRice = false;
                _state.growth = 0f;
                _state.moisture = 0f;
            }
            else
            {
                _state.growth = Clamp01(_state.growth);
                _state.moisture = Clamp01(_state.moisture);
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
