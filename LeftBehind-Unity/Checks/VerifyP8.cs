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

public static class VerifyP8
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("P8 Verify failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_p8_" + Guid.NewGuid().ToString("N"));
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var session = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            Check(session != null, "GameSession present");

            session.mapName = "P8_Slot";
            session.overrideSaveDirectory = saveDir;
            session.EnsureInitialized();

            // Verify CalendarRules 30-day season & 120-day year boundary.
            session.Clock.SetTime(31, 12f); // Summer
            Check(SeasonWeatherService.GetSeason(session.Clock.Day) == SeasonKind.Summer, "day 31 is summer");
            Check(CalendarRules.GetYear(121) == 2, "day 121 is year 2");

            // Track food freshness and compare unrefrigerated (outdoor blackout) vs refrigerated (home202 solar power) over 4 daytime hours.
            session.Player.Teleport(new Vec3(0f, 1f, 0f), 0f); // outdoor, no power
            session.Seasons.TrackFood("bag_0", "Vegetables", 1.0f);
            session.StepSimulation(60f * 4f); // 4 game hours (12:00 -> 16:00)
            float hotLoss = 1f - session.Seasons.CaptureFood()[0].freshness;

            // Save snapshot with tracked food.
            Check(session.SaveGame(), "save P8 state");

            // Reject duplicate foodFreshness stackKey atomically.
            var bad = session.CaptureState();
            bad.foodFreshness = new[]
            {
                new FoodFreshnessEntry("bag_0", "Vegetables", 0.5f),
                new FoodFreshnessEntry("bag_0", "Vegetables", 0.2f)
            };
            Check(!session.ApplyValidatedState(bad), "reject duplicate food stackKey");

            // Reload in fresh session & verify freshness persisted.
            float savedFresh = session.Seasons.CaptureFood()[0].freshness;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s2 = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            s2.mapName = "P8_Slot";
            s2.overrideSaveDirectory = saveDir;
            s2.EnsureInitialized();
            Check(s2.LoadGame(out bool bak) && !bak, "reload P8 save");
            Check(s2.Seasons.CaptureFood().Length == 1 &&
                  Mathf.Abs(s2.Seasons.CaptureFood()[0].freshness - savedFresh) < 0.0001f,
                  "food freshness persisted");

            // Power ON (home202 solar daytime) slows spoilage.
            s2.Player.Teleport(new Vec3(0f, 4f, -14f), 0f);
            s2.Clock.SetTime(31, 12f);
            s2.Clock.Weather = WorldWeather.Clear;
            s2.Regions.Tick(1f, false, WorldWeather.Clear);
            float beforeFridge = s2.Seasons.CaptureFood()[0].freshness;
            s2.StepSimulation(60f * 4f); // 4 daytime hours (12:00 -> 16:00) with solar power online
            float fridgeLoss = beforeFridge - s2.Seasons.CaptureFood()[0].freshness;
            Check(fridgeLoss < hotLoss, "powered fridge reduces summer spoilage");

            // Old save compatibility (missing foodFreshness field).
            var oldJson = "{\"version\":2,\"mapName\":\"P8_Old\",\"homeWay\":0,\"inventory\":{\"bag\":[],\"locker\":[]},\"skills\":[],\"cropPlots\":[]}";
            var oldData = JsonUtility.FromJson<SaveGameV2>(oldJson);
            Check(s2.ApplyValidatedState(oldData) && s2.Seasons.CaptureFood().Length == 0,
                "old save without foodFreshness loads cleanly");

            Debug.Log("P8 SEASONS PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
