using System;
using System.Collections.Generic;
using LeftBehind.Core;

namespace LeftBehind.Simulation
{
    public enum SeasonKind { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }

    [Serializable]
    public struct FoodFreshnessEntry
    {
        public string stackKey;
        public string itemId;
        public float freshness; // 0 (spoiled) .. 1 (fresh)

        public FoodFreshnessEntry(string stackKey, string itemId, float freshness)
        {
            this.stackKey = stackKey;
            this.itemId = itemId;
            this.freshness = freshness;
        }
    }

    public sealed class SeasonWeatherService
    {
        public static int DaysPerSeason => CalendarRules.DaysPerSeason;
        private readonly Dictionary<string, FoodFreshnessEntry> _food =
            new Dictionary<string, FoodFreshnessEntry>(StringComparer.Ordinal);

        public static SeasonKind GetSeason(int day)
        {
            return (SeasonKind)CalendarRules.GetSeason(day);
        }

        public static float GetAmbientTempOffset(SeasonKind season)
        {
            switch (season)
            {
                case SeasonKind.Summer: return 10f;
                case SeasonKind.Winter: return -12f;
                case SeasonKind.Autumn: return -2f;
                default: return 2f;
            }
        }

        public static float GetCropSeasonMultiplier(SeasonKind season, bool isRice)
        {
            switch (season)
            {
                case SeasonKind.Summer: return isRice ? 1.2f : 1.0f;
                case SeasonKind.Winter: return 0.35f;
                case SeasonKind.Autumn: return 1.1f;
                default: return 1.0f;
            }
        }

        public static float GetSpoilageRatePerHour(SeasonKind season, bool refrigerated)
        {
            float baseRate = season == SeasonKind.Summer ? 0.03f :
                             season == SeasonKind.Winter ? 0.005f : 0.015f;
            return refrigerated ? baseRate * 0.2f : baseRate;
        }

        public void TrackFood(string stackKey, string itemId, float freshness = 1f)
        {
            if (string.IsNullOrWhiteSpace(stackKey) || string.IsNullOrWhiteSpace(itemId))
                return;
            _food[stackKey] = new FoodFreshnessEntry(stackKey, itemId, Clamp01(freshness));
        }

        public void TickSpoilage(float gameHours, SeasonKind season, bool refrigerated)
        {
            if (gameHours <= 0f) return;
            float loss = GetSpoilageRatePerHour(season, refrigerated) * gameHours;
            var keys = new List<string>(_food.Keys);
            for (int i = 0; i < keys.Count; ++i)
            {
                var e = _food[keys[i]];
                e.freshness = Clamp01(e.freshness - loss);
                _food[keys[i]] = e;
            }
        }

        public bool IsSpoiled(string stackKey) =>
            stackKey != null && _food.TryGetValue(stackKey, out var e) && e.freshness <= 0.0001f;

        public FoodFreshnessEntry[] CaptureFood()
        {
            var keys = new List<string>(_food.Keys);
            keys.Sort(StringComparer.Ordinal);
            var arr = new FoodFreshnessEntry[keys.Count];
            for (int i = 0; i < keys.Count; ++i) arr[i] = _food[keys[i]];
            return arr;
        }

        public bool TryRestoreFood(FoodFreshnessEntry[] snapshot)
        {
            if (snapshot == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                var e = snapshot[i];
                if (string.IsNullOrWhiteSpace(e.stackKey) || string.IsNullOrWhiteSpace(e.itemId) ||
                    !seen.Add(e.stackKey) || e.freshness < 0f || e.freshness > 1f)
                    return false;
            }
            _food.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _food[snapshot[i].stackKey] = snapshot[i];
            return true;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
