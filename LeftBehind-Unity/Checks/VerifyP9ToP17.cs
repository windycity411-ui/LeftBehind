using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Runtime;
using LeftBehind.Save;
using LeftBehind.Simulation;

public static class VerifyP9ToP17
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("P9-P17 Verify failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_p9_p17_" + Guid.NewGuid().ToString("N"));
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            Check(s != null, "GameSession present");

            s.mapName = "P9_P17_Slot";
            s.overrideSaveDirectory = saveDir;
            s.EnsureInitialized();

            // P9: Building placement + expansion
            s.Inventory.Add(Container.Bag, "WoodPlank", 14);
            Check(s.Building.TryPlace(new PlacedBuildEntry("wall_1", "home202", BuildKind.Wall, "WoodPlank", 1, 0, 1, 0), s.Inventory), "P9 place wall");
            Check(s.Building.TryExpandBase(s.Inventory, 10) && s.Building.BaseExpansionLevel == 2, "P9 expand base");

            // P10: NPC
            Check(s.Npcs.Register(new NpcState("npc_minji", "민지", NpcRole.Farmer)), "P10 register NPC");
            s.Npcs.Tick(1f, 9f, s.Inventory);

            // P11: Relationship
            s.Relationships.AdjustAffinity("player", "npc_minji", 80);
            Check(s.Relationships.TrySetTier("player", "npc_minji", RelationTier.Dating), "P11 dating");

            // P12: Economy barter
            s.Inventory.Add(Container.Bag, "Rice", 2);
            s.Economy.RegisterOffer(new BarterOffer("offer_1", "Rice", 1, "Vegetables", 2, 3));
            Check(s.Economy.TryExecuteBarter("offer_1", s.Inventory), "P12 execute barter");

            // P13: Exploration travel + fuel + elapsed callback
            s.Exploration.RegisterRegion("station", 4.5f);
            s.Exploration.ActiveTransport = TransportKind.Bicycle;
            float traveled = 0f;
            Check(s.Exploration.TryTravel("station", s.Inventory, out float hrs, h => traveled = h) && traveled > 0f, "P13 travel");

            // P14: Crisis linked to grid
            Check(s.Crises.Trigger(new ActiveCrisisEntry("out_1", CrisisKind.Blackout, 0f, 2, false, "home202"), s.Regions), "P14 trigger blackout");
            Check(!s.Regions.HasPower("home202"), "P14 blackout active");

            // P15: Quests & lore
            Check(s.Quests.RegisterQuest("q_power", "전력 복구"), "P15 register quest");
            Check(s.Quests.Activate("q_power") && s.Quests.Advance("q_power", 1), "P15 advance quest");
            s.Quests.UnlockLore("lore_bongdam_01");

            // P16: Appearance
            Check(s.Appearance.Apply(new CharacterAppearanceState("custom_1", "long_01", "jacket_01", "#D8A988", "#2B5D7A")), "P16 apply appearance");

            // P17: Chronicle
            s.Chronicle.RecordMilestone(1, "첫 거점", "202동 도착", 25);
            Check(s.Chronicle.LegacyPoints == 25, "P17 milestone recorded");

            // Save & reload full P9-P17 state in fresh scene
            Check(s.SaveGame(), "save P9-P17 state");

            // Atomic reject test: duplicate placedBuild ID must NOT mutate existing state
            var bad = s.CaptureState();
            bad.placedBuilds = new[]
            {
                new PlacedBuildEntry("dup", "home202", BuildKind.Wall, "WoodPlank", 0, 0, 0, 0),
                new PlacedBuildEntry("dup", "home202", BuildKind.Wall, "WoodPlank", 1, 0, 0, 0)
            };
            Check(!s.ApplyValidatedState(bad) && s.Building.BaseExpansionLevel == 2, "reject duplicate placedBuild atomically");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s2 = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            s2.mapName = "P9_P17_Slot";
            s2.overrideSaveDirectory = saveDir;
            s2.EnsureInitialized();
            Check(s2.LoadGame(out bool bak) && !bak, "reload P9-P17 state");
            Check(s2.Building.BaseExpansionLevel == 2 && s2.Building.CountByKind(BuildKind.Wall) == 1, "P9 persisted");
            Check(s2.Npcs.Capture().Length == 1, "P10 persisted");
            Check(s2.Relationships.Capture().Length == 1, "P11 persisted");
            Check(s2.Economy.Capture()[0].stock == 2, "P12 persisted");
            bool stationDiscovered = false;
            foreach (var r in s2.Exploration.Capture())
                if (r.regionId == "station" && r.discovered) stationDiscovered = true;
            Check(stationDiscovered && s2.Exploration.ActiveTransport == TransportKind.Bicycle, "P13 persisted");
            Check(s2.Crises.ActiveCount == 1, "P14 persisted");
            bool foundPowerQuest = false;
            foreach (var q in s2.Quests.CaptureQuests())
                if (q.questId == "q_power") foundPowerQuest = true;
            Check(foundPowerQuest && s2.Quests.CaptureLore().Length == 1, "P15 persisted");
            Check(s2.Appearance.Current.presetId == "custom_1", "P16 persisted");
            Check(s2.Chronicle.LegacyPoints == 25, "P17 persisted");

            // Backward compatibility: old save missing all P9-P17 fields loads cleanly
            string oldJson = "{\"version\":2,\"mapName\":\"Old\",\"homeWay\":0,\"inventory\":{\"bag\":[],\"locker\":[]},\"skills\":[],\"cropPlots\":[]}";
            var oldData = JsonUtility.FromJson<SaveGameV2>(oldJson);
            Check(s2.ApplyValidatedState(oldData), "old save missing P9-P17 loads cleanly");
            Check(s2.Building.BaseExpansionLevel == 1 && s2.Npcs.Capture().Length == 1 && s2.Chronicle.LegacyPoints == 0,
                "old save defaults cleanly with migrated starter NPC");

            Debug.Log("P9-P17 INTEGRATED PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
