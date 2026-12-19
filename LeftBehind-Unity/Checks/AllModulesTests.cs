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
        TestChloeReviewA1ToA7();
        TestSeasonsP8();
        TestMealsAndStaticValidation();
        Console.WriteLine("PASS ALL MODULES: Skills, Survival, Farming, Crafting, Simulation, Player, World, Save, UI, UeSaveImport, P7, A1-A7, P8, MealsAndAtomic");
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
        // A-1: Water is independent of electricity!
        grid.Tick(3f, isNight: false, WorldWeather.Clear);
        Check(grid.HasPower("home202") && !grid.HasWater("home202"), "A-1: power ON + water OFF stays outage");
        grid.SetGridWater("lobby", true);
        Check(!grid.HasPower("lobby") && grid.HasWater("lobby"), "A-1: power OFF + water ON works");
        grid.SetGridWater("lobby", false);
        Check(grid.TryGetRegion("home202", out var charged) && Math.Abs(charged.batteryChargeKwh - 4f) < 0.001f, "battery capped at 4kWh");

        // Night drops solar to 0 and drains battery while keeping power online.
        grid.Tick(2f, isNight: true, WorldWeather.Clear);
        Check(grid.TryGetRegion("home202", out var drained) && Math.Abs(drained.batteryChargeKwh - 3f) < 0.001f, "night drains battery 0.5kW/h");
        Check(grid.HasPower("home202"), "battery sustains night power");

        // Rain daytime reduces solar to 20%.
        grid.Tick(1f, isNight: false, WorldWeather.Rain);
        Check(grid.TryGetRegion("home202", out var rainy) && Math.Abs(rainy.lastSolarOutputKw - 0.4f) < 0.001f, "rain solar factor 0.2");

        // Backup generator powers lobby during blackout (water still independent unless pump/grid water on).
        grid.SetBackupGenerator("lobby", true);
        Check(grid.HasPower("lobby") && !grid.HasWater("lobby"), "generator restores lobby power only");
        grid.SetPumpPower("lobby", true);
        Check(grid.HasWater("lobby"), "explicit pumpPowerOn restores lobby water");

        // Strict snapshot validation: reject duplicate regionId & battery overflow without mutating.
        var dup = new[] { new RegionUtilityState("lobby"), new RegionUtilityState("lobby") };
        Check(!grid.TryRestore(dup) && grid.HasPower("lobby"), "duplicate region rejected atomically");
        var overflow = new[] { new RegionUtilityState("home202", false, false, false, 1f, 2f, 5f, 0f) };
        Check(!grid.TryRestore(overflow), "battery overflow rejected");

        // Rewind to empty snapshot resets omitted registered regions back to default (blackout/outage).
        Check(grid.TryRestore(Array.Empty<RegionUtilityState>()), "empty restore succeeds");
        Check(!grid.HasPower("lobby") && !grid.HasPower("home202"), "omitted regions reset to defaults on rewind");
    }

    private static void TestChloeReviewA1ToA7()
    {
        // A-2: Per-region generator isolation
        var res = new BaseResourceService();
        var skills = new SkillService(() => 0.1f);
        skills.LearnFromRelic("Electrical", "전기", 10);
        var inv = new InventoryService();
        inv.Add(Container.Bag, "Screwdriver", 1);
        inv.Add(Container.Bag, "Gasoline", 1);
        res.RegisterGenerator("gen_202", false, "home202");
        Check(res.TryRepairGenerator("gen_202", inv, skills, out bool repOk) && repOk, "A-2: repair gen_202");
        Check(res.IsRegionGeneratorRepaired("home202"), "A-2: home202 powered");
        Check(!res.IsRegionGeneratorRepaired("outdoor") && !res.IsRegionGeneratorRepaired("lobby"), "A-2: other regions stay off");

        // A-3: Atomic demolish rollback prevents plank duplication on nearly full bag
        var build = new BaseBuildingService();
        var bag = new InventoryService();
        bag.Add(Container.Bag, "WoodPlank", 4);
        Check(build.TryPlace(new PlacedBuildEntry("roof_1", "home202", BuildKind.Roof, "WoodPlank", 0, 0, 0, 0), bag), "A-3: place roof");
        // Fill bag so only 1 plank fits (Roof refund is 2).
        bag.Add(Container.Bag, "WoodPlank", 19);
        bag.Add(Container.Bag, "HexWrenchSet", 11);
        int planksBefore = bag.Count(Container.Bag, "WoodPlank");
        Check(!build.TryDemolish("roof_1", bag, out int refunded) && refunded == 0, "A-3: demolish fails atomically");
        Check(bag.Count(Container.Bag, "WoodPlank") == planksBefore, "A-3: plank count unchanged (no dupe)");
        Check(build.CountByKind(BuildKind.Roof) == 1, "A-3: roof preserved");

        // A-4: Shared CalendarRules boundary checks (1/30/31/120/121)
        Check(CalendarRules.DaysPerMonth == 10 && CalendarRules.DaysPerSeason == 30 && CalendarRules.DaysPerYear == 120, "A-4: constants");
        Check(SeasonWeatherService.GetSeason(1) == SeasonKind.Spring && CalendarRules.GetYear(1) == 1, "A-4: day 1");
        Check(SeasonWeatherService.GetSeason(30) == SeasonKind.Spring, "A-4: day 30");
        Check(SeasonWeatherService.GetSeason(31) == SeasonKind.Summer, "A-4: day 31");
        Check(SeasonWeatherService.GetSeason(120) == SeasonKind.Winter && CalendarRules.GetYear(120) == 1, "A-4: day 120");
        Check(SeasonWeatherService.GetSeason(121) == SeasonKind.Spring && CalendarRules.GetYear(121) == 2, "A-4: day 121");

        // A-5: StartingAge in early 20s
        var legacy = new LegacyChronicleService();
        Check(legacy.StartingAge >= 21 && legacy.StartingAge <= 23, "A-5: starting age early 20s");
        Check(LegacyChronicleService.DaysPerYear == CalendarRules.DaysPerYear, "A-5: chronicle uses CalendarRules");

        // A-6: Relationship demotion & single spouse enforcement
        var rel = new RelationshipService();
        rel.AdjustAffinity("p1", "a", 95);
        Check(rel.TrySetTier("p1", "a", RelationTier.Dating), "A-6: date a");
        Check(rel.TrySetTier("p1", "a", RelationTier.Married), "A-6: marry a");
        rel.AdjustAffinity("p1", "b", 95);
        Check(rel.TrySetTier("p1", "b", RelationTier.Dating), "A-6: date b");
        Check(!rel.TrySetTier("p1", "b", RelationTier.Married), "A-6: reject second spouse");
        rel.AdjustAffinity("p1", "a", -195); // affinity -> -100
        var edges = rel.Capture();
        Check(edges[0].tier == RelationTier.Stranger, "A-6: married demoted on -100 affinity");

        // A-7: NPC eats from shared locker (starves if empty) + 1h stepping
        var npcs = new NpcScheduleService();
        var storage = new InventoryService();
        npcs.Register(new NpcState("npc1", "민지", NpcRole.Farmer, hunger: 50f));
        npcs.Tick(1f, 7f, storage, "CookedRice"); // empty locker -> no food recovery
        Check(npcs.TryGet("npc1", out var hungry) && hungry.hunger < 50f, "A-7: NPC does not heal hunger without food");
        storage.Add(Container.Locker, "CookedRice", 1);
        npcs.Tick(1f, 7f, storage, "CookedRice"); // eats 1 from locker
        Check(storage.Count(Container.Locker, "CookedRice") == 0, "A-7: NPC consumed locker food");
        Check(npcs.TryGet("npc1", out var fed) && fed.hunger > hungry.hunger, "A-7: NPC recovered hunger with food");

        // A-7: Exploration travelHours callback
        var exp = new ExplorationService();
        exp.RegisterRegion("market", 9f);
        float elapsed = 0f;
        Check(exp.TryTravel("market", inv, out float hrs, h => elapsed = h) && Math.Abs(elapsed - hrs) < 0.001f, "A-7: travel callback");

        // A-7: Crisis Blackout links to RegionalGridService & does not auto-resolve with time
        var crisis = new CrisisEventService();
        var cg = new RegionalGridService();
        cg.RegisterRegion("home202", gridPowerOn: true, gridWaterOn: true);
        Check(crisis.Trigger(new ActiveCrisisEntry("blk_1", CrisisKind.Blackout, 2f, 2, false, "home202"), cg), "A-7: trigger blackout");
        Check(!cg.HasPower("home202"), "A-7: blackout cuts grid power");
        crisis.Tick(100f);
        Check(crisis.ActiveCount == 1, "A-7: blackout does not auto-resolve with time");
        Check(crisis.Resolve("blk_1", cg) && cg.HasPower("home202"), "A-7: explicit resolve restores power");
    }

    private static void TestSeasonsP8()
    {
        var seasons = new SeasonWeatherService();
        Check(SeasonWeatherService.GetCropSeasonMultiplier(SeasonKind.Summer, isRice: true) > 1f, "P8: summer boosts rice");
        Check(SeasonWeatherService.GetCropSeasonMultiplier(SeasonKind.Winter, isRice: false) < 0.5f, "P8: winter slows veg");

        seasons.TrackFood("bag_0", "Vegetables", 1.0f);
        seasons.TickSpoilage(10f, SeasonKind.Summer, refrigerated: false);
        float unref = seasons.CaptureFood()[0].freshness;

        var seasonsFridge = new SeasonWeatherService();
        seasonsFridge.TrackFood("bag_0", "Vegetables", 1.0f);
        seasonsFridge.TickSpoilage(10f, SeasonKind.Summer, refrigerated: true);
        float refrig = seasonsFridge.CaptureFood()[0].freshness;
        Check(refrig > unref, "P8: fridge slows spoilage vs room temp");

        // Reject duplicate stackKey atomically.
        var dup = new[]
        {
            new FoodFreshnessEntry("bag_0", "Vegetables", 0.5f),
            new FoodFreshnessEntry("bag_0", "Rice", 0.5f)
        };
        Check(!seasons.TryRestoreFood(dup), "P8: duplicate stackKey rejected");
        Check(Math.Abs(seasons.CaptureFood()[0].freshness - unref) < 0.0001f, "P8: state intact on reject");

        // Old save empty array compat.
        Check(seasons.TryRestoreFood(Array.Empty<FoodFreshnessEntry>()) && seasons.CaptureFood().Length == 0,
            "P8: empty food array loads cleanly");
    }

    private static void TestMealsAndStaticValidation()
    {
        // 1/60-hour stepping over 24 hours: 1 NPC consumes EXACTLY 3 meals (breakfast, lunch, dinner).
        var npcs = new NpcScheduleService();
        var locker = new InventoryService();
        locker.Add(Container.Locker, "CookedRice", 10);
        npcs.Register(new NpcState("npc_a", "민지", NpcRole.Farmer, hunger: 60f));

        float hour = 0f;
        int day = 1;
        for (int i = 0; i < 24 * 60; ++i)
        {
            npcs.Tick(1f / 60f, hour, locker, "CookedRice", day);
            hour += 1f / 60f;
            if (hour >= 24f) { hour -= 24f; day++; }
        }
        Check(locker.Count(Container.Locker, "CookedRice") == 7, "1/60h 24h consumes exactly 3 meals (7 left)");

        // Empty locker over 24h in 1/60h slices -> NPC hunger strictly decreases (no free recovery).
        var hungryNpcs = new NpcScheduleService();
        var emptyLocker = new InventoryService();
        hungryNpcs.Register(new NpcState("npc_b", "철수", NpcRole.Cook, hunger: 80f));
        hour = 0f;
        day = 1;
        for (int i = 0; i < 24 * 60; ++i)
        {
            hungryNpcs.Tick(1f / 60f, hour, emptyLocker, "CookedRice", day);
            hour += 1f / 60f;
            if (hour >= 24f) { hour -= 24f; day++; }
        }
        Check(hungryNpcs.TryGet("npc_b", out var starved) && starved.hunger < 30f, "empty locker starves NPC");

        // Static IsValidSnapshot checks reject out-of-range values.
        Check(!RelationshipService.IsValidSnapshot(new[] { new RelationshipEntry("a", "b", 150, RelationTier.Friend) }), "invalid affinity rejected");
        Check(!CrisisEventService.IsValidSnapshot(new[] { new ActiveCrisisEntry("c1", CrisisKind.Illness, 1f, 9) }), "invalid severity rejected");
        Check(!QuestStoryService.IsValidSnapshot(new[] { new QuestStateEntry("q1", "Q", -1, QuestStatus.Active) }, Array.Empty<string>()), "invalid quest step rejected");
        Check(!ExplorationService.IsValidSnapshot(new[] { new RegionDiscoveryEntry("r1", false, -2f) }), "invalid distance rejected");
        Check(!NpcScheduleService.IsValidSnapshot(new[] { new NpcState("n1", "N", NpcRole.Farmer, hunger: 120f) }), "invalid npc hunger rejected");
    }
}
