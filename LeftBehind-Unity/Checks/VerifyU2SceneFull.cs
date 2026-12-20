using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Farming;
using LeftBehind.Runtime;
using LeftBehind.Skills;

public static class VerifyU2SceneFull
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";
    private const string StarterGuid = "36078ab0369161e49a29d349ae3e0739";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("U2 Scene Full Verify failed: " + msg);
    }

    public static void Run()
    {
        // 1. Verify committed scene YAML has no Starter Assets external prefab GUID.
        string sceneText = File.ReadAllText(ScenePath);
        Check(!sceneText.Contains(StarterGuid), "U2_Playtest.unity must not reference Starter Assets prefab GUID");

        // 2. Open committed scene directly without regenerating it.
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Check(scene.IsValid(), "scene opened");

        var session = UnityEngine.Object.FindFirstObjectByType<GameSession>();
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerAdapter>();
        var woodPickup = GameObject.Find("Pickup_ScrapWood")?.GetComponent<PickupAdapter>();
        var ricePickup = GameObject.Find("Pickup_Rice")?.GetComponent<PickupAdapter>();
        var plotAdapter = GameObject.Find("CropPlot_01")?.GetComponent<CropPlotAdapter>();

        Check(session != null && player != null && woodPickup != null && ricePickup != null && plotAdapter != null,
            "all core scene objects present");

        // 3. Verify capsule fallback renders visibly without Starter Assets.
        player.EnsureVisualFallback();
        var capsuleRenderer = player.GetComponent<MeshRenderer>();
        Check(capsuleRenderer != null && capsuleRenderer.enabled, "player capsule renderer must be enabled");
        Check(player.transform.position.y >= 0.5f, "player capsule stands on ground");

        // 4. Isolated temp save slot for full end-to-end flow.
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_u2_scene_full_" + Guid.NewGuid().ToString("N"));
        try
        {
            session.mapName = "U2_FullSlot";
            session.overrideSaveDirectory = saveDir;
            session.EnsureInitialized();
            session.SeedStarterData();

            // Register scene objects manually (batchmode doesn't invoke Start).
            session.Interaction.Register(woodPickup);
            session.Interaction.Register(ricePickup);
            var plot = new CropPlotService(plotAdapter.TargetId, () => 0.1f);
            session.RegisterPlot(plot);

            // Move & collect pickups.
            session.Player.Teleport(woodPickup.Position, 0f);
            Check(session.Interaction.TryInteractNearest("player", session.Player.Position, out _), "pickup wood");
            session.Player.Teleport(ricePickup.Position, 0f);
            Check(session.Interaction.TryInteractNearest("player", session.Player.Position, out _), "pickup rice");
            Check(session.Inventory.Count(Container.Bag, "ScrapWood") == 6, "collected 6 wood");
            Check(session.Inventory.Count(Container.Bag, "Rice") == 4, "collected 4 rice");
            Check(!woodPickup.gameObject.activeSelf && !ricePickup.gameObject.activeSelf, "pickups disabled after collect");

            // Bag <-> Locker single & stack transfer.
            var snap = session.Inventory.Capture();
            int woodIdx = Array.FindIndex(snap.bag, s => s.itemId == "ScrapWood");
            Check(woodIdx >= 0, "found ScrapWood in bag");
            Check(session.Inventory.TryTransfer(Container.Bag, woodIdx, snap.bag[woodIdx], TransferMode.Single), "bag->locker single");
            Check(session.Inventory.Count(Container.Bag, "ScrapWood") == 5 && session.Inventory.Count(Container.Locker, "ScrapWood") == 1, "after single transfer");

            snap = session.Inventory.Capture();
            int lockerWoodIdx = Array.FindIndex(snap.locker, s => s.itemId == "ScrapWood");
            Check(session.Inventory.TryTransfer(Container.Locker, lockerWoodIdx, snap.locker[lockerWoodIdx], TransferMode.Stack), "locker->bag stack");
            Check(session.Inventory.Count(Container.Bag, "ScrapWood") == 6 && session.Inventory.Count(Container.Locker, "ScrapWood") == 0, "after return transfer");

            // Transfer 2 ScrapWood to locker so both bag and locker hold items on save.
            snap = session.Inventory.Capture();
            woodIdx = Array.FindIndex(snap.bag, s => s.itemId == "ScrapWood");
            Check(session.Inventory.TryTransfer(Container.Bag, woodIdx, snap.bag[woodIdx], TransferMode.Single), "move 1 wood to locker");
            snap = session.Inventory.Capture();
            woodIdx = Array.FindIndex(snap.bag, s => s.itemId == "ScrapWood");
            Check(session.Inventory.TryTransfer(Container.Bag, woodIdx, snap.bag[woodIdx], TransferMode.Single), "move 2nd wood to locker");

            // Crop plot: plant -> natural growth (water disabled) -> cold grow -> full grow -> harvest.
            Check(plot.Plant(session.Inventory, session.Skills, false), "plant veg");
            Check(!plot.Water(session.Inventory), "water veg disabled (natural growth)");
            plot.Tick(6f, false, true);
            Check(Mathf.Abs(plot.State.growth - (6f * 0.75f / 24f)) < 0.0001f, "cold 0.75x check");
            plot.Tick(30f, false, false);
            Check(plot.Harvest(session.Inventory, session.Skills, out string prod, out int qty, out _), "harvest veg");
            Check(prod == "Vegetables" && (qty == 9 || qty == 6), "veg harvest yield 9 or 6");

            // Craft & Cook: use deterministic RNG only inside this test so real game 95% cap stays unchanged.
            var detSkills = new SkillService(() => 0.1f);
            detSkills.TryRestore(session.Skills.Capture());
            detSkills.LearnFromRelic("Welding", "용접", 10);
            detSkills.LearnFromRelic("Cooking", "요리", 10);
            Check(session.Crafting.TryCraft("CraftPlank", session.Inventory, detSkills, SkillStage.Studied, out bool cOk, out string cOut, out int cQty) && cOk, "craft plank");
            Check(cOut == "WoodPlank" && cQty == 2, "crafted 2 planks");
            Check(session.Crafting.TryCook("NoodleSoup", session.Inventory, detSkills, out bool kOk, out string kOut, out int kQty) && kOk, "cook noodle soup");
            Check(kOut == "NoodleSoup" && kQty == 1, "cooked 1 noodle soup");
            session.Skills.TryRestore(detSkills.Capture());

            // Also verify deterministic failure path on a separate SkillService (leaves session inventory untouched).
            var failSkills = new SkillService(() => 0.99f);
            failSkills.LearnFromRelic("Cooking", "요리", 1);
            var failInv = new LeftBehind.Inventory.InventoryService();
            failInv.Add(Container.Bag, "Rice", 1);
            Check(session.Crafting.TryCook("CookedRice", failInv, failSkills, out bool failOk, out string failOut, out int failQty) && !failOk, "deterministic cook failure executed");
            Check(failOut == "BurntRice" && failQty == 1, "cook failure yields BurntRice");

            // Re-plant a crop so we also verify planted state persists across reload.
            Check(plot.Plant(session.Inventory, session.Skills, false), "replant veg");
            Check(!plot.Water(session.Inventory), "rewater veg disabled (natural growth)");
            plot.Tick(4f, false, false);
            float savedGrowth = plot.State.growth;

            int expectedBagWood = session.Inventory.Count(Container.Bag, "ScrapWood");
            int expectedLockerWood = session.Inventory.Count(Container.Locker, "ScrapWood");
            int expectedPlanks = session.Inventory.Count(Container.Bag, "WoodPlank");
            int expectedSoup = session.Inventory.Count(Container.Bag, "NoodleSoup");

            // Save twice so a valid .bak backup exists.
            Check(session.SaveGame(), "save 1");
            Check(session.SaveGame(), "save 2 (creates backup)");

            // Verify failed write (empty json) preserves valid primary slot.
            string primaryPath = session.SaveStorage.GetSlotPath(session.mapName);
            string beforeFail = File.ReadAllText(primaryPath);
            Check(!session.SaveStorage.TryWriteAtomic(session.mapName, "   "), "empty write rejected");
            Check(File.ReadAllText(primaryPath) == beforeFail, "primary preserved after failed write");

            // Reopen scene fresh & load.
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var session2 = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            var wood2 = GameObject.Find("Pickup_ScrapWood")?.GetComponent<PickupAdapter>();
            var rice2 = GameObject.Find("Pickup_Rice")?.GetComponent<PickupAdapter>();
            var plotAdapter2 = GameObject.Find("CropPlot_01")?.GetComponent<CropPlotAdapter>();
            session2.mapName = "U2_FullSlot";
            session2.overrideSaveDirectory = saveDir;
            session2.EnsureInitialized();
            var plot2 = new CropPlotService(plotAdapter2.TargetId);
            session2.RegisterPlot(plot2);

            Check(session2.LoadGame(out bool usedBackup) && !usedBackup, "reload primary save");
            Check(session2.Inventory.Count(Container.Bag, "ScrapWood") == expectedBagWood, "bag wood persisted");
            Check(session2.Inventory.Count(Container.Locker, "ScrapWood") == expectedLockerWood, "locker wood persisted");
            Check(session2.Inventory.Count(Container.Bag, "WoodPlank") == expectedPlanks, "planks persisted");
            Check(session2.Inventory.Count(Container.Bag, "NoodleSoup") == expectedSoup, "soup persisted");
            Check(plot2.State.planted && Mathf.Abs(plot2.State.growth - savedGrowth) < 0.0001f, "plot growth persisted");
            Check(session2.Interaction.IsConsumed("Pickup_ScrapWood") && !wood2.gameObject.activeSelf, "wood pickup stays hidden");
            Check(session2.Interaction.IsConsumed("Pickup_Rice") && !rice2.gameObject.activeSelf, "rice pickup stays hidden");

            // Verify corrupted primary slot recovers from .bak backup.
            File.WriteAllText(primaryPath, "   ");
            Check(session2.LoadGame(out bool recoveredFromBak) && recoveredFromBak, "recovered from backup");
            Check(session2.Inventory.Count(Container.Bag, "WoodPlank") == expectedPlanks, "backup data intact");

            Debug.Log("U2 SCENE FULL PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
