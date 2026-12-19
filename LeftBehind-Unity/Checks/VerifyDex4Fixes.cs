using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Farming;
using LeftBehind.Runtime;
using LeftBehind.Save;
using LeftBehind.Skills;

public static class VerifyDex4Fixes
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("Dex4 Fix Verify failed: " + msg);
    }

    // Run Checks/MakeImportFixtures.ps1 first in a disposable project copy.
    public static void RunWithImports()
    {
        Run();
        for (int n = 0; n <= 2; n++)
        {
            var path = Path.Combine(Application.dataPath, "..", "ImportChecks",
                $"LeftBehind_Unity_Map_case{n}.json");
            var data = JsonUtility.FromJson<SaveGameV2>(File.ReadAllText(path));
            Check(data.skills.Length == n && data.cropPlots.Length == n && data.indoorStock.Length == n,
                $"import array lengths {n}");
            for (int i = 0; i < n; i++)
                Check(data.skills[i].skillId == (i == 0 ? "Farming" : "Welding") &&
                    data.cropPlots[i].stableId == $"plot{i}" && data.indoorStock[i].supplyId == $"room{i}" &&
                    data.indoorStock[i].remaining == i + 1, $"import row {n}/{i}");
        }
        Debug.Log("IMPORT ARRAYS PASS");
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_dex4_" + Guid.NewGuid().ToString("N"));
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var session = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            var woodPickup = GameObject.Find("Pickup_ScrapWood")?.GetComponent<PickupAdapter>();
            var plotAdapter = GameObject.Find("CropPlot_01")?.GetComponent<CropPlotAdapter>();
            Check(session != null && woodPickup != null && plotAdapter != null, "scene objects ready");

            session.mapName = "Dex4_TestSlot";
            session.overrideSaveDirectory = saveDir;
            session.EnsureInitialized();
            var plot = new CropPlotService(plotAdapter.TargetId);
            session.RegisterPlot(plot);

            // --- Fix 3: Partial pickup remaining count persists across save/reload ---
            session.Inventory.Add(Container.Bag, "ScrapWood", 19); // 1 room left in stack
            session.Inventory.Add(Container.Bag, "HexWrenchSet", 11); // fill remaining 11 slots
            woodPickup.count = 4;
            Check(session.SaveGame(), "before pickup");
            Check(woodPickup.TryInteract("player") && woodPickup.count == 3, "partial pickup");
            Check(session.LoadGame(out _) && woodPickup.count == 4 && woodPickup.gameObject.activeSelf,
                "same-scene rewind partial pickup");
            Check(session.Inventory.TryRemove(Container.Bag, "HexWrenchSet", 1), "make room");
            Check(woodPickup.TryInteract("player") && !woodPickup.gameObject.activeSelf, "full pickup");
            Check(session.LoadGame(out _) && woodPickup.count == 4 && woodPickup.gameObject.activeSelf &&
                session.Inventory.Count(Container.Bag, "ScrapWood") == 19, "same-scene rewind full pickup");
            Check(woodPickup.TryInteract("player"), "partial pickup succeeds");
            Check(woodPickup.count == 3, "3 wood remain after picking up 1");
            Check(!session.Interaction.IsConsumed(woodPickup.TargetId), "not marked consumed");
            Check(session.GetPickupRemaining(woodPickup.TargetId, -1) == 3, "session recorded 3 remaining");
            Check(session.SaveGame(), "save after partial pickup");

            // Reload fresh scene & verify pickup count=3 and active (no reset to 4!).
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s2 = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            var wood2 = GameObject.Find("Pickup_ScrapWood")?.GetComponent<PickupAdapter>();
            var plotAdapter2 = GameObject.Find("CropPlot_01")?.GetComponent<CropPlotAdapter>();
            s2.mapName = "Dex4_TestSlot";
            s2.overrideSaveDirectory = saveDir;
            s2.EnsureInitialized();
            s2.RegisterPlot(new CropPlotService(plotAdapter2.TargetId));
            Check(s2.LoadGame(out bool bak1) && !bak1, "load after partial pickup");
            Check(wood2.count == 3 && wood2.gameObject.activeSelf, "partial pickup restored to 3 (no duplication)");

            // --- Fix 2: Corrupted non-empty JSON falls back to .bak & save never overwrites good .bak ---
            Check(s2.SaveGame(), "save 2 creates valid .bak");
            string primaryPath = s2.SaveStorage.GetSlotPath(s2.mapName);
            string backupPath = s2.SaveStorage.GetBackupPath(s2.mapName);
            string validBackup = File.ReadAllText(backupPath);

            // Write non-empty corrupted JSON to primary.
            File.WriteAllText(primaryPath, "{broken_json");
            Check(s2.LoadGame(out bool usedBak) && usedBak, "non-empty corrupt JSON recovers from .bak");

            // Save while primary is still corrupt -> backup must NOT be overwritten with corrupt JSON!
            File.WriteAllText(primaryPath, "{broken_json");
            Check(s2.SaveGame(), "save over corrupt primary succeeds");
            Check(File.ReadAllText(backupPath) == validBackup, "good .bak preserved when primary was corrupt");

            // --- Fix 4: Incomplete restore (unmatched plot ID / invalid skill) rejects without mutating ---
            var s3Go = new GameObject("AtomicCheckSession");
            var s3 = s3Go.AddComponent<GameSession>();
            s3.mapName = "AtomicSlot";
            s3.overrideSaveDirectory = saveDir;
            s3.EnsureInitialized();
            var real = new CropPlotService("real_plot");
            s3.RegisterPlot(real);
            s3.Inventory.Add(Container.Bag, "Rice", 2);
            s3.Skills.LearnFromRelic("Farming", "농사", 2);

            // Case A: unmatched crop plot ID.
            var badPlotState = s3.CaptureState();
            badPlotState.inventory = new InventoryState { bag = new[] { new ItemStack("ScrapWood", 1) } };
            badPlotState.cropPlots = new[] { new CropPlotState("missing_plot", true, false, 0.5f, 0.5f) };
            Check(!s3.ApplyValidatedState(badPlotState), "reject unmatched crop plot ID");
            Check(s3.Inventory.Count(Container.Bag, "Rice") == 2 && s3.Inventory.Count(Container.Bag, "ScrapWood") == 0,
                "existing inventory untouched on unmatched plot reject");

            // Case B: invalid skill (successes > practice).
            var badSkillState = s3.CaptureState();
            badSkillState.inventory = new InventoryState { bag = new[] { new ItemStack("ScrapWood", 1) } };
            badSkillState.skills = new[] { new SkillProgress("Farming", "농사", 1, 1, 5) };
            Check(!s3.ApplyValidatedState(badSkillState), "reject invalid skill snapshot");
            Check(s3.Inventory.Count(Container.Bag, "Rice") == 2 && s3.Skills.GetStage("Farming") == SkillStage.Studied,
                "existing inventory and skills untouched on invalid skill reject");

            var older = s3.CaptureState();
            var planted = new CropPlotState("real_plot", true, true, 0.5f, 0.8f);
            real.Restore(planted);
            older.cropPlots = new[] { planted, new CropPlotState("real_plot") };
            Check(!s3.ApplyValidatedState(older) && real.State.planted, "reject duplicate plot before mutation");
            older.cropPlots = Array.Empty<CropPlotState>();
            Check(s3.ApplyValidatedState(older) && !real.State.planted && real.State.growth == 0f &&
                real.State.moisture == 0f && real.State.stableId == "real_plot", "absent plot reset");
            s3.RegisterPlot(new CropPlotService("real_plot"));
            Check(!s3.SaveGame(), "duplicate scene plot blocks write");
            UnityEngine.Object.DestroyImmediate(s3Go);
            Debug.Log("DEX4 FIXES PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
