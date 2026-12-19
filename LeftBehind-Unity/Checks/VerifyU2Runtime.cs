using System;
using System.IO;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Farming;
using LeftBehind.Player;
using LeftBehind.Runtime;
using LeftBehind.Skills;

public static class VerifyU2Runtime
{
    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("U2 Runtime failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_unity_u2_verify_" + Guid.NewGuid().ToString("N"));
        try
        {
            var go = new GameObject("SessionA");
            var session = go.AddComponent<GameSession>();
            session.mapName = "U2_TestMap";
            session.overrideSaveDirectory = saveDir;
            session.EnsureInitialized();

            // Move player near pickup and collect.
            session.Player.MoveLocal(1f, 0f, 0.5f, false);
            var pickupGo = new GameObject("Pickup_ScrapWood");
            pickupGo.transform.position = new Vector3(session.Player.Position.x, session.Player.Position.y, session.Player.Position.z);
            var pickup = pickupGo.AddComponent<PickupAdapter>();
            pickup.session = session;
            pickup.targetId = "test_wood";
            pickup.itemId = "ScrapWood";
            pickup.count = 4;
            session.Interaction.Register(pickup);
            Check(session.Interaction.TryInteractNearest("player", session.Player.Position, out _), "pickup wood");
            Check(session.Inventory.Count(Container.Bag, "ScrapWood") == 4, "bag has 4 scrap wood");

            // Bag <-> Locker transfer.
            Check(session.Inventory.TryTransfer(Container.Bag, 0, new ItemStack("ScrapWood", 4), TransferMode.Single), "transfer 1 to locker");
            Check(session.Inventory.Count(Container.Bag, "ScrapWood") == 3 && session.Inventory.Count(Container.Locker, "ScrapWood") == 1, "counts after transfer");

            // Skills + CropPlot + cold 0.75x check.
            session.Skills.LearnFromRelic("Farming", "농사", 2);
            session.Skills.LearnFromRelic("Welding", "용접", 3);
            var vegPlot = new CropPlotService("plot_veg", () => 0.1f);
            session.RegisterPlot(vegPlot);
            session.Inventory.Add(Container.Bag, "VegetableSeeds", 2);
            Check(vegPlot.Plant(session.Inventory, session.Skills, false), "plant veg");
            Check(CropPlotService.RefillFarmWater(session.Inventory) == 3, "refill farm water");
            Check(vegPlot.Water(session.Inventory), "water veg");
            vegPlot.Tick(6f, false, true); // 6h cold on 24h crop => 6 * 0.75 / 24 = 0.1875
            Check(Mathf.Abs(vegPlot.State.growth - (6f * 0.75f / 24f)) < 0.0001f, "runtime cold growth 0.75x");

            // Save to disk via Unity JsonUtility + atomic write.
            Check(session.SaveGame(), "save game");

            // Reload into brand new GameSession.
            var go2 = new GameObject("SessionB");
            var loaded = go2.AddComponent<GameSession>();
            loaded.mapName = "U2_TestMap";
            loaded.overrideSaveDirectory = saveDir;
            loaded.EnsureInitialized();
            var vegPlot2 = new CropPlotService("plot_veg", () => 0.1f);
            loaded.RegisterPlot(vegPlot2);

            Check(loaded.LoadGame(out bool usedBackup) && !usedBackup, "load game");
            Check(loaded.Inventory.Count(Container.Bag, "ScrapWood") == 3, "reloaded bag wood");
            Check(loaded.Inventory.Count(Container.Locker, "ScrapWood") == 1, "reloaded locker wood");
            Check(vegPlot2.State.planted && Mathf.Abs(vegPlot2.State.growth - vegPlot.State.growth) < 0.0001f, "reloaded crop growth");
            Check(loaded.Interaction.IsConsumed("test_wood"), "reloaded consumed actor");

            UnityEngine.Object.DestroyImmediate(pickupGo);
            UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(go2);
            Debug.Log("U2 RUNTIME PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
