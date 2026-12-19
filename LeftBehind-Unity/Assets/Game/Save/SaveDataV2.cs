using System;
using LeftBehind.Core;
using LeftBehind.Farming;
using LeftBehind.Player;
using LeftBehind.Simulation;
using LeftBehind.Skills;
using LeftBehind.Survival;

namespace LeftBehind.Save
{
    [Serializable]
    public struct BuiltStructureState
    {
        public string stableId;
        public string structureType;
        public Vec3 position;
        public float yawDegrees;

        public BuiltStructureState(string stableId, string structureType, Vec3 position, float yawDegrees)
        {
            this.stableId = stableId;
            this.structureType = structureType;
            this.position = position;
            this.yawDegrees = yawDegrees;
        }
    }

    // Unity Save schema v2 (extends U0 SaveV1 fields without altering Core.SaveV1).
    [Serializable]
    public sealed class SaveGameV2
    {
        public int version = 2;
        public string mapName = "LB_Bongdam_Blockout";
        public int homeWay;
        public PlayerTransformState player;
        public WorldClockState clock = new WorldClockState(1, 8f, WorldWeather.Clear, Array.Empty<string>());
        public SurvivalState survival = new SurvivalState(85f, 90f, 100f);
        public InventoryState inventory = new InventoryState();
        public SkillProgress[] skills = Array.Empty<SkillProgress>();
        public CropPlotState[] cropPlots = Array.Empty<CropPlotState>();
        public GeneratorState[] generators = Array.Empty<GeneratorState>();
        public RegionUtilityState[] regions = Array.Empty<RegionUtilityState>();
        public FoodFreshnessEntry[] foodFreshness = Array.Empty<FoodFreshnessEntry>();
        public IndoorStockEntry[] indoorStock = Array.Empty<IndoorStockEntry>();
        public IndoorStockEntry[] pickupRemaining = Array.Empty<IndoorStockEntry>();
        public BuiltStructureState[] builtStructures = Array.Empty<BuiltStructureState>();
        public string[] consumedActors = Array.Empty<string>();
    }
}
