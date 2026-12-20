using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Runtime;
using LeftBehind.Save;
using LeftBehind.Simulation;

public static class VerifyChloe3Fixes
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("Chloe3 Verify failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_chloe3_" + Guid.NewGuid().ToString("N"));
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            s.mapName = "Chloe3_Slot";
            s.overrideSaveDirectory = saveDir;
            s.EnsureInitialized();
            s.SeedStarterData();

            // 1. Rooftop planter saved & reloaded into a brand-new GameSession preserves plot & growth.
            s.Inventory.Add(Container.Bag, "WoodPlank", 10);
            Check(s.PlaceRooftopPlanter("roof_p1", "home202", 2, 4, 2, out var plot), "place rooftop planter");
            Check(plot.Plant(s.Inventory, s.Skills, false), "plant in rooftop planter");
            plot.Tick(6f, true, false);
            float expectedGrowth = plot.State.growth;
            Check(s.SaveGame(), "save with rooftop planter");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sFresh = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            sFresh.mapName = "Chloe3_Slot";
            sFresh.overrideSaveDirectory = saveDir;
            sFresh.EnsureInitialized();
            Check(sFresh.LoadGame(out bool bak) && !bak, "fresh session loads save with rooftop planter");
            var savedBack = sFresh.CaptureState();
            bool foundPlanterPlot = false;
            foreach (var cp in savedBack.cropPlots)
            {
                if (cp.stableId == "roof_p1" && cp.planted && Mathf.Abs(cp.growth - expectedGrowth) < 0.0001f)
                    foundPlanterPlot = true;
            }
            Check(foundPlanterPlot, "rooftop planter plot & growth preserved in fresh session");
            Debug.Log("PASS CHLOE3 #1 PLANTER RELOAD");

            // 2. Old empty save auto-migrates default NPC/offers/regions/quests without overwriting.
            string oldJson = "{\"version\":2,\"mapName\":\"Old\",\"homeWay\":0,\"inventory\":{\"bag\":[],\"locker\":[]},\"skills\":[],\"cropPlots\":[]}";
            var oldData = JsonUtility.FromJson<SaveGameV2>(oldJson);
            Check(sFresh.ApplyValidatedState(oldData), "old save applied");
            Check(sFresh.Npcs.TryGet("npc_minji", out _), "old save got npc_minji");
            var migratedQuests = sFresh.Quests.CaptureQuests();
            Check(migratedQuests.Length == 4, "old save got 4 quests (incl. q_moms_diary)");
            bool hasDiary = false;
            foreach (var mq in migratedQuests) if (mq.questId == "q_moms_diary") hasDiary = true;
            Check(hasDiary, "old save migrated q_moms_diary");
            Check(sFresh.Economy.Capture().Length == 2, "old save got 2 barter offers");
            Check(sFresh.Exploration.Capture().Length == 2, "old save got 2 explorable regions");
            Debug.Log("PASS CHLOE3 #2 OLD SAVE MIGRATION");

            // 3. ColdSnap does not stack across days; Blackout targets powered region & resolves cleanly.
            sFresh.Clock.Weather = WorldWeather.Cold;
            sFresh.Clock.SetTime(1, 10f);
            sFresh.EvaluateScheduledCrises();
            sFresh.Clock.SetTime(2, 10f);
            sFresh.EvaluateScheduledCrises();
            Check(sFresh.Crises.ActiveCount == 1, "cold snap did not duplicate across days");

            sFresh.Regions.SetGridPower("lobby", true);
            sFresh.Clock.SetTime(5, 10f);
            sFresh.EvaluateScheduledCrises();
            Check(!sFresh.Regions.HasPower("lobby"), "blackout_d5 cut lobby grid power");
            var powerSwitch = GameObject.Find("PowerSwitch_Lobby")?.GetComponent<PowerSwitchAdapter>();
            Check(powerSwitch != null && powerSwitch.TryInteract("player") && sFresh.Regions.HasPower("lobby"),
                "PowerSwitchAdapter restores lobby grid power");
            Check(sFresh.Crises.ActiveCount == 1, "blackout resolved (only cold snap remains)");

            // Verify ColdSnap can re-trigger on a later cold day after resolving.
            sFresh.Crises.Tick(10f);
            Check(sFresh.Crises.ActiveCount == 0, "cold snap resolved after duration");
            sFresh.Clock.SetTime(6, 10f);
            sFresh.EvaluateScheduledCrises();
            Check(sFresh.Crises.ActiveCount == 1, "cold snap re-triggered on day 6");
            Debug.Log("PASS CHLOE3 #3 CRISIS DEDUP & RESOLVE");

            // 4. EconomyService._lastRestockDay persists across save/reload (no infinite same-day restock).
            sFresh.Inventory.Add(Container.Bag, "Rice", 5);
            sFresh.Clock.SetTime(3, 10f);
            sFresh.Economy.RestockDaily(3);
            Check(sFresh.Economy.TryExecuteBarter("offer_rice_veg", sFresh.Inventory), "trade on day 3");
            Check(sFresh.Economy.Capture()[0].stock == 2, "stock decremented to 2");
            Check(sFresh.SaveGame(), "save day 3 economy");
            Check(sFresh.LoadGame(out _), "reload day 3 economy");
            sFresh.Economy.RestockDaily(3);
            Check(sFresh.Economy.Capture()[0].stock == 2, "no restock after same-day reload");
            Debug.Log("PASS CHLOE3 #4 RESTOCK DAY PERSISTENCE");

            // 5. TalkToNpc limited to once per day.
            sFresh.Clock.SetTime(4, 10f);
            Check(sFresh.TalkToNpc("npc_minji"), "talk 1 on day 4 succeeds");
            Check(!sFresh.TalkToNpc("npc_minji"), "talk 2 on day 4 rejected");
            int affAfterDay4 = sFresh.Relationships.Capture()[0].affinity;
            sFresh.Clock.SetTime(5, 10f);
            Check(sFresh.TalkToNpc("npc_minji"), "talk on day 5 succeeds");
            Check(sFresh.Relationships.Capture()[0].affinity == affAfterDay4 + 5, "affinity +5 on day 5");
            Debug.Log("PASS CHLOE3 #5 TALK DAILY LIMIT");

            // 6. GiftNpc rejects non-gift items (ScrapWood) without consuming; gives tiered affinity for foods.
            sFresh.Inventory.Add(Container.Bag, "ScrapWood", 2);
            sFresh.Inventory.Add(Container.Bag, "CookedRice", 1);
            int beforeGift = sFresh.Relationships.Capture()[0].affinity;
            Check(!sFresh.GiftNpc("npc_minji", "ScrapWood"), "non-gift ScrapWood rejected");
            Check(sFresh.Inventory.Count(Container.Bag, "ScrapWood") == 2, "ScrapWood not consumed");
            Check(sFresh.GiftNpc("npc_minji", "CookedRice"), "CookedRice gift accepted");
            Check(sFresh.Relationships.Capture()[0].affinity == beforeGift + 20, "CookedRice gives +20 affinity");
            Debug.Log("PASS CHLOE3 #6 GIFT TABLE");

            Debug.Log("CHLOE3 ALL 6 FIXES PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
