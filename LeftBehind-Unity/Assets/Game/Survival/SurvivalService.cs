using System;
using System.Collections.Generic;
using LeftBehind.Core;

namespace LeftBehind.Survival
{
    public enum WeatherKind
    {
        Clear = 0,
        Cloudy = 1,
        Rain = 2,
        Cold = 3
    }

    public static class FoodCatalog
    {
        public readonly struct FoodInfo
        {
            public readonly string ItemId;
            public readonly string DisplayName;
            public readonly int FoodValue;
            public readonly int WarmthValue;

            public FoodInfo(string itemId, string displayName, int foodValue, int warmthValue)
            {
                ItemId = itemId;
                DisplayName = displayName;
                FoodValue = foodValue;
                WarmthValue = warmthValue;
            }
        }

        // Food/Warmth values from canonical P6.5 DT_Items.csv.
        private static readonly Dictionary<string, FoodInfo> Foods =
            new Dictionary<string, FoodInfo>(StringComparer.Ordinal)
            {
                { "Vegetables", new FoodInfo("Vegetables", "시든 채소", 8, 0) },
                { "InstantNoodles", new FoodInfo("InstantNoodles", "라면", 10, 0) },
                { "CookedRice", new FoodInfo("CookedRice", "밥", 40, 5) },
                { "BurntRice", new FoodInfo("BurntRice", "탄 밥", 15, 0) },
                { "NoodleSoup", new FoodInfo("NoodleSoup", "라면국", 35, 20) },
                { "VeggieSoup", new FoodInfo("VeggieSoup", "채소국", 30, 25) },
                { "VeggieStew", new FoodInfo("VeggieStew", "채소찜", 32, 10) }
            };

        public static bool TryGet(string itemId, out FoodInfo info)
        {
            if (itemId != null && Foods.TryGetValue(itemId, out info))
                return true;
            info = default;
            return false;
        }
    }

    [Serializable]
    public struct SurvivalState
    {
        public float hunger;
        public float energy;
        public float warmth;

        public SurvivalState(float hunger, float energy, float warmth)
        {
            this.hunger = hunger;
            this.energy = energy;
            this.warmth = warmth;
        }
    }

    public sealed class SurvivalService
    {
        public float Hunger { get; private set; } = 85f;
        public float Energy { get; private set; } = 90f;
        public float Warmth { get; private set; } = 100f;

        public float HungerPerHour { get; set; } = 4f;
        public float EnergyPerHour { get; set; } = 3f;

        public void Tick(float gameHours, WeatherKind weather, bool isNight, bool isNearCampfire,
            bool isSheltered, bool isMoving, bool useFirstDayEffort)
        {
            if (gameHours <= 0f)
                return;

            float effort = useFirstDayEffort ? (isMoving ? 1f : 0.8f) : 1f;
            Hunger = Clamp0100(Hunger - HungerPerHour * gameHours * effort);
            Energy = Clamp0100(Energy - EnergyPerHour * gameHours * effort);

            float warmthDelta;
            if (isNearCampfire)
            {
                warmthDelta = 30f;
            }
            else
            {
                float loss = 0f;
                if (isNight) loss += 6f;
                switch (weather)
                {
                    case WeatherKind.Rain: loss += 8f; break;
                    case WeatherKind.Cold: loss += 10f; break;
                    case WeatherKind.Cloudy: loss += 1f; break;
                    default: break;
                }
                if (isSheltered) loss *= 0.3f;
                warmthDelta = loss > 0f ? -loss : 8f;
            }
            Warmth = Clamp0100(Warmth + warmthDelta * gameHours);
        }

        public int GetDifficultyPenalty()
        {
            int penalty = Score(Hunger) + Score(Energy) + Score(Warmth);
            return penalty > 3 ? 3 : penalty;
        }

        public bool EatBestFood(IInventory inventory, out string eatenItemId)
        {
            eatenItemId = null;
            if (inventory == null)
                return false;

            InventoryState snap = inventory.Capture();
            FoodCatalog.FoodInfo best = default;
            bool found = false;

            for (int i = 0; i < snap.bag.Length; ++i)
            {
                ItemStack row = snap.bag[i];
                if (row.count <= 0)
                    continue;
                if (FoodCatalog.TryGet(row.itemId, out var info) && info.FoodValue > best.FoodValue)
                {
                    best = info;
                    found = true;
                }
            }

            if (!found)
                return false;

            if (Hunger >= 100f && (Warmth >= 100f || best.WarmthValue <= 0))
                return false;

            if (!inventory.TryRemove(Container.Bag, best.ItemId, 1))
                return false;

            Hunger = Clamp0100(Hunger + best.FoodValue);
            Warmth = Clamp0100(Warmth + best.WarmthValue);
            eatenItemId = best.ItemId;
            return true;
        }

        public void Sleep(float hours)
        {
            if (hours <= 0f)
                return;
            Energy = 100f;
            Hunger = Clamp0100(Hunger - HungerPerHour * hours * 0.6f);
        }

        public SurvivalState Capture()
        {
            return new SurvivalState(Hunger, Energy, Warmth);
        }

        public void Restore(SurvivalState state)
        {
            Hunger = Clamp0100(state.hunger);
            Energy = Clamp0100(state.energy);
            Warmth = Clamp0100(state.warmth);
        }

        private static int Score(float value)
        {
            return value < 10f ? 2 : (value < 30f ? 1 : 0);
        }

        private static float Clamp0100(float value)
        {
            if (value < 0f) return 0f;
            if (value > 100f) return 100f;
            return value;
        }
    }
}
