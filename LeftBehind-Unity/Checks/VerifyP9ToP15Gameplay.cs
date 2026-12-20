using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Runtime;
using LeftBehind.Simulation;

public static class VerifyP9ToP15Gameplay
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("VerifyP9ToP15Gameplay failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_p9p15_gp_" + Guid.NewGuid().ToString("N"));
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            Check(s != null, "GameSession present");
            s.mapName = "P9P15_GP_Slot";
            s.overrideSaveDirectory = saveDir;
            s.EnsureInitialized();
            s.SeedStarterData();

            // P9: Region check + overlap rejection + rooftop planter linked to CropPlot
            s.Inventory.Add(Container.Bag, "WoodPlank", 10);
            Check(!s.PlaceRooftopPlanter("bad_region", "nowhere", 0, 0, 0, out _), "P9 invalid region rejected");
            Check(s.PlaceRooftopPlanter("roof_plot_1", "home202", 2, 4, 2, out var linkedPlot) && linkedPlot != null, "P9 rooftop planter placed");
            Check(!s.PlaceRooftopPlanter("overlap_plot", "home202", 2.1f, 4, 2.1f, out _), "P9 overlapping placement rejected");
            Check(linkedPlot.Plant(s.Inventory, s.Skills, false), "P9 linked rooftop CropPlot accepts planting");
            Debug.Log("PASS P9 GAMEPLAY");

            // P10: Starter NPC spawned + working Farmer gives 1.2x growth multiplier
            Check(s.Npcs.TryGet("npc_minji", out var minji) && minji.role == NpcRole.Farmer, "P10 starter NPC present");
            s.Npcs.Tick(1f, 10f, s.Inventory, "CookedRice", 1); // 10:00 -> Work
            Check(Mathf.Abs(s.GetFarmerGrowthMultiplier() - 1.2f) < 0.001f, "P10 working farmer boosts crop growth 1.2x");
            Debug.Log("PASS P10 GAMEPLAY");

            // P11: Talk & Gift NPC change affinity (and reject missing NPC / non-gift item)
            Check(!s.TalkToNpc("nobody"), "P11 talk to missing NPC rejected");
            Check(s.TalkToNpc("npc_minji"), "P11 talk +5 affinity");
            Check(s.GiftNpc("npc_minji", "InstantNoodles"), "P11 gift InstantNoodles +12 affinity");
            Check(s.Relationships.Capture()[0].affinity == 17, "P11 total affinity is 17");
            Debug.Log("PASS P11 GAMEPLAY");

            // P12: Default barter offers + daily restock cycle
            s.Inventory.Add(Container.Bag, "Rice", 5);
            Check(s.Economy.TryExecuteBarter("offer_rice_veg", s.Inventory), "P12 execute offer");
            Check(s.Economy.Capture()[0].stock == 2, "P12 stock decremented to 2");
            s.Economy.RestockDaily(1);
            Check(s.Economy.Capture()[0].stock == 3, "P12 daily restock restores to 3");
            s.Economy.TryExecuteBarter("offer_rice_veg", s.Inventory);
            s.Economy.RestockDaily(1); // same day -> no restock
            Check(s.Economy.Capture()[0].stock == 2, "P12 same-day restock skipped");
            Debug.Log("PASS P12 GAMEPLAY");

            // P13: Travel updates Clock + Survival via real callback
            float hourBefore = s.Clock.Hour;
            float hungerBefore = s.Survival.Hunger;
            Check(s.TravelToRegion("station", out float travelHours) && travelHours > 0f, "P13 travel to station");
            Check(s.Clock.Hour > hourBefore && s.Survival.Hunger < hungerBefore, "P13 travel advances Clock & Survival");
            Debug.Log("PASS P13 GAMEPLAY");

            // P14: Scheduled crisis triggers blackout on powered lobby (day 5) & single cold snap on Cold weather
            s.Regions.SetGridPower("lobby", true);
            s.Clock.Weather = WorldWeather.Cold;
            s.Clock.SetTime(5, 10f);
            s.EvaluateScheduledCrises();
            Check(s.Crises.ActiveCount >= 2 && !s.Regions.HasPower("lobby"), "P14 scheduled crises triggered");
            Debug.Log("PASS P14 GAMEPLAY");

            // P15: 4 real starter quests (incl. q_moms_diary) advance & complete from real world state
            var starterQuests = s.Quests.CaptureQuests();
            Check(starterQuests.Length == 4, "P15 4 starter quests present");
            s.Building.TryPlace(new PlacedBuildEntry("wall_q", "home202", BuildKind.Wall, "WoodPlank", 0, 0, 0, 0), s.Inventory);
            s.EvaluateQuestProgress();
            bool hasDiary = false, wallDone = false, stationDone = false;
            foreach (var q in s.Quests.CaptureQuests())
            {
                if (q.questId == "q_moms_diary") hasDiary = true;
                if (q.questId == "q_build_wall" && q.status == QuestStatus.Completed) wallDone = true;
                if (q.questId == "q_discover_station" && q.status == QuestStatus.Completed) stationDone = true;
            }
            Check(hasDiary && wallDone && stationDone, "P15 quests include diary & auto-complete from real state");
            Debug.Log("PASS P15 GAMEPLAY");

            Debug.Log("P9-P15 GAMEPLAY ALL PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
