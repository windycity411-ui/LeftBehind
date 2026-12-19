using System;
using System.IO;
using System.Text.Json;
using LeftBehind.Core;
using LeftBehind.Crafting;
using LeftBehind.Farming;
using LeftBehind.Inventory;
using LeftBehind.Player;
using LeftBehind.Save;
using LeftBehind.Simulation;
using LeftBehind.Skills;
using LeftBehind.Survival;
using LeftBehind.UI;
using LeftBehind.World;

internal static class AllModulesTests
{
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("AllModules test failed: " + name);
    }

    public static void Run()
    {
        TestSkillsSurvivalFarmingCrafting();
        TestSimulationPlayerWorldSaveUI();
        TestUeSaveImporter();
        TestRegionalGridP7();
        Console.WriteLine("PASS ALL MODULES: Skills, Survival, Farming, Crafting, Simulation, Player, World, Save, UI, UeSaveImport, P7");
    }

    private static void TestSkillsSurvivalFarmingCrafting()
    {
        var inv = new InventoryService();
        // Deterministic RNG returning 0.1 (always succeeds & returns seed).
        var skills = new SkillService(() => 0.1f);
        Check(skills.GetStage("Farming") == SkillStage.Unknown, "initial unknown skill");
        skills.LearnFromRelic("Farming", "농사", 2);
        skills.LearnFromRelic("Welding", "용접", 2);
        skills.LearnFromRelic("Cooking", "요리", 2);
        Check(skills.GetStage("Farming") == SkillStage.Studied, "studied after relic");

        // Survival: EatBestFood + Sleep + Penalty.
        var survival = new SurvivalService();
        survival.Tick(10f, WeatherKind.Cold, true, false, false, true, false);
        Check(survival.GetDifficultyPenalty() > 0 || survival.Hunger < 85f, "survival ticks down");
        inv.Add(Container.Bag, "CookedRice", 1);
        inv.Add(Container.Bag, "Vegetables", 1);
        Check(survival.EatBestFood(inv, out string eaten) && eaten == "CookedRice", "eats best food");
        survival.Sleep(4f);
        Check(survival.Energy == 100f, "sleep restores energy");

        // Farming: Cold growth rate regression (0.75x of normal) for both vegetable and rice.
        CheckColdGrowthRatio(false, CropPlotService.VegetableGrowthHours, "veg cold 0.75x");
        CheckColdGrowthRatio(true, CropPlotService.RiceGrowthHours, "rice cold 0.75x");

        // Farming: Plant -> Water -> Tick -> Harvest (veg 9 + seed returned).
        var plot = new CropPlotService("plot-1", () => 0.1f);
        inv.Add(Container.Bag, "VegetableSeeds", 1);
        Check(plot.Plant(inv, skills, false), "plant veg");
        Check(CropPlotService.RefillFarmWater(inv) == 3, "refill farm water to 3");
        Check(plot.Water(inv), "water plot");
        plot.Tick(24f, true, false);
        Check(plot.State.growth == 1f, "veg fully grown in 24h");
        Check(plot.Harvest(inv, skills, out string prod, out int qty, out bool seedBack), "harvest veg");
        Check(prod == "Vegetables" && qty == 9 && seedBack, "veg yield 9 + seed returned");

        // Crafting: Workbench CraftPlank + Kitchen NoodleSoup.
        var craft = new CraftingService();
        inv.Add(Container.Bag, "ScrapWood", 2);
        Check(craft.TryCraft("CraftPlank", inv, skills, SkillStage.Studied, out bool cOk, out string cOut, out int cQty), "craft plank");
        Check(cOk && cOut == "WoodPlank" && cQty == 2, "craft plank output 2");
        inv.Add(Container.Bag, "InstantNoodles", 1);
        Check(craft.TryCook("NoodleSoup", inv, skills, out bool kOk, out string kOut, out int kQty), "cook noodle soup");
        Check(kOk && kOut == "NoodleSoup" && kQty == 1, "cook noodle soup output 1");
    }

    private static void CheckColdGrowthRatio(bool isRice, float duration, string label)
    {
        float elapsed = 6f; // Well below growth cap (24h / 36h) and moisture window (12h).
        float normalGrowth = 0f, normalMoisture = 1f;
        float coldGrowth = 0f, coldMoisture = 1f;

        HarvestRules.Advance(ref normalGrowth, ref normalMoisture, elapsed, duration, false, false);
        HarvestRules.Advance(ref coldGrowth, ref coldMoisture, elapsed, duration, false, true);

        Check(normalGrowth > 0f && normalGrowth < 1f && coldGrowth < 1f, label + " within bounds");
        float ratio = coldGrowth / normalGrowth;
        Check(Math.Abs(ratio - 0.75f) < 0.0001f, label + $" expected 0.75 got {ratio}");
        Check(!isRice || Math.Abs(normalGrowth - (elapsed / CropPlotService.RiceGrowthHours)) < 0.0001f, label + " rice duration");
    }

    private static void TestSimulationPlayerWorldSaveUI()
    {
        var inv = new InventoryService();
        var skills = new SkillService(() => 0.1f);
        skills.LearnFromRelic("Electrical", "전기", 2);
        inv.Add(Container.Bag, "Screwdriver", 1);
        inv.Add(Container.Bag, "Gasoline", 1);

        // WorldClock & BaseResourceService
        var clock = new WorldClockService();
        clock.AdvanceHours(12f); // 8 -> 20 (night)
        Check(clock.IsNight, "20:00 is night");
        Check(WorldClockService.UntilMorning(20f) == 11f, "until morning from 20");
        clock.AddFlag("Visited.Home");
        Check(clock.HasFlag("Visited.Home"), "flag added");

        var baseRes = new BaseResourceService();
        baseRes.RegisterGenerator("gen-main");
        Check(!baseRes.HasAnyPower, "no power initially");
        Check(baseRes.TryRepairGenerator("gen-main", inv, skills, out bool repOk) && repOk && baseRes.HasAnyPower, "generator repaired");
        baseRes.SetIndoorStock("locker-a", 5, 99);
        Check(baseRes.GetIndoorStock("locker-a") == 5, "RestoreStock clamps to initial");

        // Player & World
        var player = new PlayerStateService();
        player.MoveLocal(1f, 0f, 1f, false);
        Check(player.IsMoving, "player moved");

        var map = new WorldMapService();
        map.Zones.Add(new ZoneDef("home202", "202동", true, new Vec3(-10, -5, -10), new Vec3(10, 5, 10)));
        Check(map.IsSheltered(player.Position), "inside sheltered zone");

        // HUD & Minimap
        var hud = new HudViewModel().Build(clock, new SurvivalService(), map, player.Position, "E 열기");
        Check(hud.ZoneText == "202동" && hud.IsNight, "hud snapshot built");
        var mm = new MapViewModel();
        var pt = mm.Project(new Vec3(0, 0, 0), new Vec3(60, 0, 60), "Target");
        Check(pt.X >= 0.99f && pt.Y >= 0.99f, "minimap projection clamped");

        // SaveStorageService atomic write + read + backup fallback
        string tempDir = Path.Combine(Path.GetTempPath(), "lb_unity_save_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new SaveStorageService(tempDir);
            var save = new SaveGameV2 { mapName = "LB_Bongdam_Blockout", inventory = inv.Capture() };
            var opts = new JsonSerializerOptions { IncludeFields = true };
            string json = JsonSerializer.Serialize(save, opts);
            Check(storage.TryWriteAtomic(save.mapName, json), "atomic save write 1");
            Check(storage.TryWriteAtomic(save.mapName, json), "atomic save write 2 creates backup");
            Check(storage.TryRead(save.mapName, out string readJson, out bool usedBackup) && !usedBackup, "read primary");
            var loaded = JsonSerializer.Deserialize<SaveGameV2>(readJson, opts);
            Check(SaveStorageService.Validate(loaded), "SaveGameV2 validates");

            // Corrupt primary -> verify backup fallback
            File.WriteAllText(storage.GetSlotPath(save.mapName), "   ");
            Check(storage.TryRead(save.mapName, out _, out bool fallbackUsed) && fallbackUsed, "fallback to backup");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    private static void TestUeSaveImporter()
    {
        var dto = new UeSaveExportDto
        {
            Version = 2,
            MapName = "LB_Bongdam_Blockout",
            HomeWay = 2,
            Day = 3,
            Hour = 14.5f,
            Weather = 3,
            Hunger = 120f, // should clamp to 100
            Energy = -5f,  // should clamp to 0
            Warmth = 55f,
            Inventory = new[] { new ItemStack("Rice", 5) },
            HomeLocker = new[] { new ItemStack("ScrapWood", 10) },
            CropPlots = new[] { new CropPlotState("plot-1", true, false, 1.5f, -0.2f) },
            IndoorRemaining = new[] { new IndoorStockEntry("supply-1", -3) },
            Flags = new[] { "Visited.Home", "" }
        };

        Check(UeSaveImporter.TryConvert(dto, out var v2, out var err) && err == null, "valid UE save converts");
        Check(SaveStorageService.Validate(v2), "converted SaveGameV2 valid");
        Check(v2.survival.hunger == 100f && v2.survival.energy == 0f && v2.survival.warmth == 55f, "survival clamped");
        Check(v2.cropPlots[0].growth == 1f && v2.cropPlots[0].moisture == 0f, "crop clamped");
        Check(v2.indoorStock[0].remaining == 0, "indoor stock clamped");
        Check(v2.clock.flags.Length == 1 && v2.clock.flags[0] == "Visited.Home", "empty flags stripped");

        var bad = new UeSaveExportDto { Inventory = new[] { new ItemStack("NotARealItem", 1) } };
        Check(!UeSaveImporter.TryConvert(bad, out _, out _), "unknown item rejected");
    }

    private static void TestRegionalGridP7()
    {
        var grid = new RegionalGridService();
        grid.RegisterRegion("home202", gridPowerOn: false, gridWaterOn: false, solarCapacityKw: 2f, batteryCapacityKwh: 4f);
        grid.RegisterRegion("lobby", gridPowerOn: false, gridWaterOn: false, solarCapacityKw: 0f, batteryCapacityKwh: 0f);

        Check(!grid.HasPower("home202") && !grid.HasWater("home202"), "initial blackout & water outage");

        // Daytime Clear solar generates 2kW and charges battery 2kWh/h (capped at 4kWh).
        grid.Tick(3f, isNight: false, WorldWeather.Clear);
        Check(grid.HasPower("home202") && grid.HasWater("home202"), "solar powers home202 + water pump");
        Check(grid.TryGetRegion("home202", out var charged) && Math.Abs(charged.batteryChargeKwh - 4f) < 0.001f, "battery capped at 4kWh");

        // Night drops solar to 0 and drains battery while keeping power online.
        grid.Tick(2f, isNight: true, WorldWeather.Clear);
        Check(grid.TryGetRegion("home202", out var drained) && Math.Abs(drained.batteryChargeKwh - 3f) < 0.001f, "night drains battery 0.5kW/h");
        Check(grid.HasPower("home202"), "battery sustains night power");

        // Rain daytime reduces solar to 20%.
        grid.Tick(1f, isNight: false, WorldWeather.Rain);
        Check(grid.TryGetRegion("home202", out var rainy) && Math.Abs(rainy.lastSolarOutputKw - 0.4f) < 0.001f, "rain solar factor 0.2");

        // Backup generator powers lobby during blackout.
        grid.SetBackupGenerator("lobby", true);
        Check(grid.HasPower("lobby") && grid.HasWater("lobby"), "generator restores lobby power/water");

        // Strict snapshot validation: reject duplicate regionId & battery overflow without mutating.
        var dup = new[] { new RegionUtilityState("lobby"), new RegionUtilityState("lobby") };
        Check(!grid.TryRestore(dup) && grid.HasPower("lobby"), "duplicate region rejected atomically");
        var overflow = new[] { new RegionUtilityState("home202", false, false, false, 1f, 2f, 5f, 0f) };
        Check(!grid.TryRestore(overflow), "battery overflow rejected");

        // Rewind to empty snapshot resets omitted registered regions back to default (blackout/outage).
        Check(grid.TryRestore(Array.Empty<RegionUtilityState>()), "empty restore succeeds");
        Check(!grid.HasPower("lobby") && !grid.HasPower("home202"), "omitted regions reset to defaults on rewind");
    }
}
