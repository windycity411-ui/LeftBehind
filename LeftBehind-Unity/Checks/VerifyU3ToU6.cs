using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Farming;
using LeftBehind.Player;
using LeftBehind.Runtime;
using LeftBehind.Save;
using LeftBehind.Simulation;
using LeftBehind.Skills;
using LeftBehind.World;

public static class VerifyU3ToU6
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";
    private const string StarterGuid = "36078ab0369161e49a29d349ae3e0739";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("U3-U6 Verify failed: " + msg);
    }

    public static void Run()
    {
        // U6: Scene integrity check (no Starter Assets GUID, portals present, capsule visible).
        string sceneText = File.ReadAllText(ScenePath);
        Check(!sceneText.Contains(StarterGuid), "no Starter Assets GUID in scene");
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var session = UnityEngine.Object.FindFirstObjectByType<GameSession>();
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerAdapter>();
        var toLobby = GameObject.Find("Portal_ToLobby")?.GetComponent<DoorPortalAdapter>();
        var to202 = GameObject.Find("Portal_To202")?.GetComponent<DoorPortalAdapter>();
        var toOutside = GameObject.Find("Portal_ToOutside")?.GetComponent<DoorPortalAdapter>();
        var gen = GameObject.Find("Generator_Main")?.GetComponent<GeneratorAdapter>();
        Check(session != null && player != null && toLobby != null && to202 != null && toOutside != null && gen != null,
            "U3 portals, generator, session, and player present");

        player.EnsureVisualFallback();
        Check(player.GetComponent<MeshRenderer>().enabled, "capsule visible in clean checkout");

        string saveDir = Path.Combine(Path.GetTempPath(), "lb_u3_u6_verify_" + Guid.NewGuid().ToString("N"));
        try
        {
            session.mapName = "U3U6_Slot";
            session.overrideSaveDirectory = saveDir;
            session.EnsureInitialized();
            session.SeedStarterData();

            // U3: Building entry -> 202 floor -> indoor shelter -> generator repair.
            Check(toLobby.TryInteract("player"), "enter lobby");
            Check(session.WorldMap.CurrentHomeWay == HomeEntrance.Lobby, "homeWay=Lobby");
            Check(session.WorldMap.IsSheltered(session.Player.Position), "lobby is sheltered");

            Check(to202.TryInteract("player"), "enter 202 floor 2");
            Check(session.WorldMap.CurrentHomeWay == HomeEntrance.Home202, "homeWay=Home202");
            Check(session.WorldMap.IsSheltered(session.Player.Position), "202 is sheltered");

            // Generator repair requires Screwdriver + Gasoline + Electrical skill.
            session.BaseResources.RegisterGenerator(gen.TargetId);
            session.Skills.LearnFromRelic("Electrical", "전기", 10);
            int gasBefore = session.Inventory.Count(Container.Bag, "Gasoline");
            bool repaired = session.BaseResources.TryRepairGenerator(gen.TargetId, session.Inventory, session.Skills, out bool repOk);
            Check(repaired && (!repOk || session.Inventory.Count(Container.Bag, "Gasoline") == gasBefore - 1),
                "generator repair consumes gasoline on success");

            // U4: Clock, weather, flags, minimap projection sync.
            session.Clock.Weather = WorldWeather.Cold;
            session.Clock.AdvanceHours(12f); // 8 -> 20 (night)
            session.Clock.AddFlag("Community.CheckIn");
            var hud = session.HudModel.Build(session.Clock, session.Survival, session.WorldMap, session.Player.Position, "");
            Check(hud.IsNight && hud.WeatherText == "한파" && hud.ZoneText == "202동 202호", "U4 HUD reflects clock/weather/zone");
            var pt = session.MapModel.Project(session.Player.Position, new Vec3(0f, 0.15f, 4f), "텃밭");
            Check(pt.X >= 0f && pt.X <= 1f && pt.Y >= 0f && pt.Y <= 1f, "U4 minimap projection valid");

            // Save & reload persistence.
            Check(session.SaveGame(), "save U3U6 state");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var session2 = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            session2.mapName = "U3U6_Slot";
            session2.overrideSaveDirectory = saveDir;
            session2.EnsureInitialized();
            Check(session2.LoadGame(out bool bak) && !bak, "reload U3U6 state");
            Check(session2.WorldMap.CurrentHomeWay == HomeEntrance.Home202, "reloaded homeWay");
            Check(session2.Clock.IsNight && session2.Clock.Weather == WorldWeather.Cold, "reloaded clock/weather");
            Check(session2.Clock.HasFlag("Community.CheckIn"), "reloaded community flag");

            // U5: Copy-only UE save import into a brand-new slot with parity report (original untouched).
            var ueDto = new UeSaveExportDto
            {
                Version = 2,
                MapName = "UE_Migrated_NewSlot",
                HomeWay = 2,
                Day = 4,
                Hour = 10.5f,
                Weather = 2,
                Inventory = new[] { new ItemStack("Rice", 3) },
                HomeLocker = new[] { new ItemStack("WoodPlank", 8) },
                Skills = new[] { new SkillProgress("Farming", "농사", 2, 3, 1) },
                CropPlots = new[] { new CropPlotState("plot_a", true, true, 0.5f, 0.8f) },
                IndoorRemaining = new[] { new IndoorStockEntry("sup_1", 2) },
                Flags = new[] { "Visited.Bongdam" },
                ConsumedActors = new[] { "Relic_01" },
                UnmappedFields = new[] { "BuiltStructures" }
            };
            Check(UeSaveImporter.TryConvertWithReport(ueDto, out var migrated, out var report), "U5 UE import succeeded");
            Check(report.Warnings.Count == 1 && report.Warnings[0].Contains("BuiltStructures"), "U5 unmapped field reported");
            Check(report.BagItems == 1 && report.LockerItems == 1 && report.CropPlots == 1, "U5 parity counts match");
            string migJson = JsonUtility.ToJson(migrated, true);
            Check(session2.SaveStorage.TryWriteAtomic("UE_Migrated_NewSlot", migJson), "U5 wrote new slot");
            Check(File.Exists(session2.SaveStorage.GetSlotPath("U3U6_Slot")), "existing slot untouched");

            // U5 negative: unknown item ID must be explicitly reported and rejected.
            var badDto = new UeSaveExportDto { Inventory = new[] { new ItemStack("GhostItem", 1) } };
            Check(!UeSaveImporter.TryConvertWithReport(badDto, out _, out var badReport) && badReport.UnknownItemIds.Count == 1,
                "U5 unknown item reported and rejected");

            Debug.Log("U3-U6 FULL PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
