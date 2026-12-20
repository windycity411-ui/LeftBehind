using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Runtime;
using LeftBehind.Simulation;

public static class VerifyMealsAndAtomic
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("VerifyMealsAndAtomic failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_meals_atomic_" + Guid.NewGuid().ToString("N"));
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            Check(s != null, "GameSession present");
            s.mapName = "MealsAtomic_Slot";
            s.overrideSaveDirectory = saveDir;
            s.EnsureInitialized();

            // 1. Seed known state (use canonical starter NPC id npc_minji so migration doesn't duplicate)
            s.Inventory.Add(Container.Locker, "CookedRice", 10);
            s.Npcs.Register(new NpcState("npc_minji", "민지", NpcRole.Farmer, hunger: 70f));
            s.Inventory.Add(Container.Bag, "WoodPlank", 10);
            Check(s.Building.TryPlace(new PlacedBuildEntry("w1", "home202", BuildKind.Wall, "WoodPlank", 0, 0, 0, 0), s.Inventory), "place wall");
            s.Chronicle.RecordMilestone(1, "Start", "Init", 15);

            // 2. Tick 24h in 1/60-hour slices (1440 calls) -> exactly 3 meals consumed (7 left)
            for (int i = 0; i < 24 * 60; ++i)
                s.Npcs.Tick(1f / 60f, (i / 60f) % 24f, s.Inventory, "CookedRice", 1);
            Check(s.Inventory.Count(Container.Locker, "CookedRice") == 7, "1/60h 24h consumes exactly 3 meals");

            // Save & verify lastMealSlot persists across reload
            Check(s.SaveGame(), "save state");
            int savedSlot = s.Npcs.Capture()[0].lastMealSlot;
            Check(savedSlot == 12, "lastMealSlot=12 (day1 dinner)");

            // 3. Atomic pre-validation tests: invalid Relationship / Crisis / Quest / Exploration
            //    must NOT mutate Building, Npcs, Inventory, or Chronicle.
            var badRel = s.CaptureState();
            badRel.legacyPoints = 999;
            badRel.relationships = new[] { new RelationshipEntry("p", "npc_minji", 150, RelationTier.Friend) };
            Check(!s.ApplyValidatedState(badRel) && s.Chronicle.LegacyPoints == 15 && s.Building.CountByKind(BuildKind.Wall) == 1,
                "invalid relationship leaves all services intact");

            var badCrisis = s.CaptureState();
            badCrisis.legacyPoints = 999;
            badCrisis.activeCrises = new[] { new ActiveCrisisEntry("c1", CrisisKind.Illness, 2f, 5) };
            Check(!s.ApplyValidatedState(badCrisis) && s.Chronicle.LegacyPoints == 15,
                "invalid crisis severity leaves all services intact");

            var badQuest = s.CaptureState();
            badQuest.legacyPoints = 999;
            badQuest.quests = new[] { new QuestStateEntry("q1", "Q", -1, QuestStatus.Active) };
            Check(!s.ApplyValidatedState(badQuest) && s.Chronicle.LegacyPoints == 15,
                "invalid quest step leaves all services intact");

            var badExp = s.CaptureState();
            badExp.legacyPoints = 999;
            badExp.discoveredRegions = new[] { new RegionDiscoveryEntry("r1", true, -5f) };
            Check(!s.ApplyValidatedState(badExp) && s.Chronicle.LegacyPoints == 15,
                "invalid exploration distance leaves all services intact");

            // Reload fresh scene & verify lastMealSlot persisted (re-ticking dinner does not double-consume).
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s2 = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            s2.mapName = "MealsAtomic_Slot";
            s2.overrideSaveDirectory = saveDir;
            s2.EnsureInitialized();
            Check(s2.LoadGame(out bool bak) && !bak, "reload state");
            Check(s2.Npcs.Capture()[0].lastMealSlot == 12, "lastMealSlot persisted");
            s2.Npcs.Tick(1f / 60f, 18.5f, s2.Inventory, "CookedRice", 1);
            Check(s2.Inventory.Count(Container.Locker, "CookedRice") == 7, "no double meal after reload");

            Debug.Log("MEALS AND ATOMIC PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
