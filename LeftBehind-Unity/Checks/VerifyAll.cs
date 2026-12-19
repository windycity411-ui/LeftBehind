using System;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Inventory;
using LeftBehind.Skills;
using LeftBehind.Survival;
using LeftBehind.Farming;
using LeftBehind.Crafting;
using LeftBehind.Simulation;
using LeftBehind.Player;
using LeftBehind.World;
using LeftBehind.Save;
using LeftBehind.UI;

public static class VerifyAll
{
    public static void Run()
    {
        var inv = new InventoryService();
        var skills = new SkillService(() => 0.1f);
        skills.LearnFromRelic("Farming", "농사", 1);
        inv.Add(Container.Bag, "VegetableSeeds", 1);

        var plot = new CropPlotService("unity-plot", () => 0.1f);
        if (!plot.Plant(inv, skills, false)) throw new Exception("Plant failed");
        plot.Tick(24f, true, false);
        if (!plot.Harvest(inv, skills, out _, out int qty, out _) || qty != 9) throw new Exception("Harvest failed");

        var save = new SaveGameV2
        {
            inventory = inv.Capture(),
            skills = skills.Capture(),
            cropPlots = new[] { plot.Capture() },
            survival = new SurvivalService().Capture(),
            clock = new WorldClockService().Capture(),
            player = new PlayerStateService().Capture()
        };
        var loaded = JsonUtility.FromJson<SaveGameV2>(JsonUtility.ToJson(save));
        if (!SaveStorageService.Validate(loaded)) throw new Exception("SaveGameV2 invalid");

        var hud = new HudViewModel().Build(new WorldClockService(), new SurvivalService(), new WorldMapService(), default, "");
        if (string.IsNullOrEmpty(hud.TimeText)) throw new Exception("HUD failed");

        VerifyP8.Run();
        VerifyP9ToP17.Run();
        Debug.Log("UNITY ALL PASS " + Application.unityVersion);
    }
}
