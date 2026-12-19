using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Player;
using LeftBehind.Runtime;
using LeftBehind.Simulation;

public static class VerifyP7
{
    private const string ScenePath = "Assets/Scenes/U2_Playtest.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("P7 Verify failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_p7_" + Guid.NewGuid().ToString("N"));
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var session = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            var cooktop = GameObject.Find("Cooktop")?.GetComponent<CooktopAdapter>();
            Check(session != null && cooktop != null, "scene objects present");

            session.mapName = "P7_Slot";
            session.overrideSaveDirectory = saveDir;
            session.EnsureInitialized();

            // Outdoor starts in blackout & water outage: cooktop must refuse water refill.
            session.Player.Teleport(new Vec3(0f, 1f, 0f), 0f);
            Check(session.GetCurrentRegionId() == "outdoor", "player starts in outdoor region");
            Check(!session.Regions.HasPower("outdoor") && !session.Regions.HasWater("outdoor"), "outdoor outage");
            cooktop.TryInteract("player");
            Check(session.Inventory.Count(Container.Bag, "FarmWater") == 0, "no FarmWater refill during outage");

            // Save initial outage snapshot for same-scene rewind test.
            Check(session.SaveGame(), "save initial outage state");

            // Enter 202 (solar 2kW + battery 4kWh), tick daytime clear -> power & battery saved.
            session.Player.Teleport(new Vec3(0f, 4f, -14f), 0f);
            Check(session.GetCurrentRegionId() == "home202", "inside home202");
            session.Clock.Weather = WorldWeather.Clear;
            session.Clock.SetTime(1, 12f);
            session.Regions.Tick(2f, false, WorldWeather.Clear);
            Check(session.Regions.HasPower("home202"), "home202 solar power online");
            Check(session.Regions.TryGetRegion("home202", out var charged) && charged.batteryChargeKwh > 3.9f, "battery charged");

            // Duplicate region ID rejected atomically before mutating state.
            var badState = session.CaptureState();
            badState.regions = new[]
            {
                new RegionUtilityState("home202", true, true),
                new RegionUtilityState("home202", false, false)
            };
            Check(!session.ApplyValidatedState(badState), "reject duplicate regionId");
            Check(session.Regions.HasPower("home202"), "existing power preserved on reject");

            // Same-scene rewind to initial outage snapshot resets home202 battery/solar back to 0.
            Check(session.LoadGame(out bool bak) && !bak, "rewind to outage save");
            Check(session.Regions.TryGetRegion("home202", out var rewound) && rewound.batteryChargeKwh == 0f, "rewind reset battery");
            Check(!session.Regions.HasPower("home202"), "rewind restored blackout");

            Debug.Log("P7 UTILITIES PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
