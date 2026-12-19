using System;
using System.Collections.Generic;
using LeftBehind.Core;
using LeftBehind.Farming;
using LeftBehind.Simulation;
using LeftBehind.Skills;
using LeftBehind.Survival;

namespace LeftBehind.Save
{
    // Intermediate DTO matching exported UE ULBSaveGame JSON fields for U5 conversion.
    [Serializable]
    public sealed class UeSaveExportDto
    {
        public int Version = 2;
        public string MapName = "LB_Bongdam_Blockout";
        public int HomeWay;
        public int Day = 1;
        public float Hour = 8f;
        public int Weather;
        public float Hunger = 85f;
        public float Energy = 90f;
        public float Warmth = 100f;
        public ItemStack[] Inventory = Array.Empty<ItemStack>();
        public ItemStack[] HomeLocker = Array.Empty<ItemStack>();
        public SkillProgress[] Skills = Array.Empty<SkillProgress>();
        public CropPlotState[] CropPlots = Array.Empty<CropPlotState>();
        public string[] Flags = Array.Empty<string>();
        public string[] ConsumedActors = Array.Empty<string>();
        public IndoorStockEntry[] IndoorRemaining = Array.Empty<IndoorStockEntry>();
    }

    public static class UeSaveImporter
    {
        public static bool TryConvert(UeSaveExportDto source, out SaveGameV2 result, out string error)
        {
            result = null;
            error = null;

            if (source == null)
            {
                error = "Source UE save DTO is null.";
                return false;
            }

            var inv = new InventoryState
            {
                bag = CloneArray(source.Inventory),
                locker = CloneArray(source.HomeLocker)
            };

            if (!ItemRules.Valid(inv))
            {
                error = "Inventory or HomeLocker failed ItemRules.Valid check.";
                return false;
            }

            var weather = Enum.IsDefined(typeof(WorldWeather), source.Weather)
                ? (WorldWeather)source.Weather
                : WorldWeather.Clear;

            var flags = FilterNonEmpty(source.Flags);
            var consumed = FilterNonEmpty(source.ConsumedActors);

            var indoor = CloneArray(source.IndoorRemaining);
            for (int i = 0; i < indoor.Length; ++i)
            {
                if (indoor[i].remaining < 0)
                    indoor[i].remaining = 0;
            }

            var plots = CloneArray(source.CropPlots);
            for (int i = 0; i < plots.Length; ++i)
            {
                if (!plots[i].planted)
                {
                    plots[i].isRice = false;
                    plots[i].growth = 0f;
                    plots[i].moisture = 0f;
                }
                else
                {
                    plots[i].growth = Clamp01(plots[i].growth);
                    plots[i].moisture = Clamp01(plots[i].moisture);
                }
            }

            result = new SaveGameV2
            {
                version = 2,
                mapName = string.IsNullOrWhiteSpace(source.MapName) ? "LB_Bongdam_Blockout" : source.MapName,
                homeWay = source.HomeWay,
                clock = new WorldClockState(source.Day < 1 ? 1 : source.Day, source.Hour, weather, flags),
                survival = new SurvivalState(
                    Clamp0100(source.Hunger),
                    Clamp0100(source.Energy),
                    Clamp0100(source.Warmth)),
                inventory = inv,
                skills = CloneArray(source.Skills),
                cropPlots = plots,
                indoorStock = indoor,
                consumedActors = consumed
            };
            return true;
        }

        private static T[] CloneArray<T>(T[] src)
        {
            if (src == null || src.Length == 0)
                return Array.Empty<T>();
            var copy = new T[src.Length];
            Array.Copy(src, copy, src.Length);
            return copy;
        }

        private static string[] FilterNonEmpty(string[] src)
        {
            if (src == null || src.Length == 0)
                return Array.Empty<string>();
            var list = new List<string>(src.Length);
            for (int i = 0; i < src.Length; ++i)
            {
                if (!string.IsNullOrEmpty(src[i]))
                    list.Add(src[i]);
            }
            return list.ToArray();
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        private static float Clamp0100(float v) => v < 0f ? 0f : (v > 100f ? 100f : v);
    }
}
