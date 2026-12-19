using System;
using LeftBehind.Player;
using LeftBehind.Simulation;
using LeftBehind.Survival;
using LeftBehind.World;

namespace LeftBehind.UI
{
    public sealed class HudSnapshot
    {
        public string TimeText;
        public string ZoneText;
        public string WeatherText;
        public string InteractionPrompt;
        public int Hunger;
        public int Energy;
        public int Warmth;
        public int DifficultyPenalty;
        public bool IsNight;
    }

    public sealed class HudViewModel
    {
        public HudSnapshot Build(WorldClockService clock, SurvivalService survival,
            WorldMapService worldMap, Vec3 playerPosition, string interactionPrompt)
        {
            int day = clock != null ? clock.Day : 1;
            float hour = clock != null ? clock.Hour : 8f;
            int hh = (int)Math.Floor(hour);
            int mm = (int)Math.Floor((hour - hh) * 60f);
            bool night = clock != null && clock.IsNight;
            string weatherText = FormatWeather(clock != null ? clock.Weather : WorldWeather.Clear);

            ZoneDef zone = worldMap != null ? worldMap.GetZoneAt(playerPosition) : null;
            return new HudSnapshot
            {
                TimeText = $"{day}일차 {hh:00}:{mm:00}" + (night ? " (밤)" : " (낮)"),
                ZoneText = zone != null ? zone.DisplayName : "봉담 야외",
                WeatherText = weatherText,
                InteractionPrompt = interactionPrompt ?? string.Empty,
                Hunger = survival != null ? (int)Math.Round(survival.Hunger) : 0,
                Energy = survival != null ? (int)Math.Round(survival.Energy) : 0,
                Warmth = survival != null ? (int)Math.Round(survival.Warmth) : 0,
                DifficultyPenalty = survival != null ? survival.GetDifficultyPenalty() : 0,
                IsNight = night
            };
        }

        private static string FormatWeather(WorldWeather weather)
        {
            switch (weather)
            {
                case WorldWeather.Cloudy: return "흐림";
                case WorldWeather.Rain: return "비";
                case WorldWeather.Cold: return "한파";
                default: return "맑음";
            }
        }
    }

    public readonly struct MinimapPoint
    {
        public readonly float X; // Normalized [0, 1] left -> right
        public readonly float Y; // Normalized [0, 1] south -> north
        public readonly string Label;

        public MinimapPoint(float x, float y, string label)
        {
            X = x;
            Y = y;
            Label = label;
        }
    }

    public sealed class MapViewModel
    {
        public float MinZoomMeters { get; set; } = 40f;
        public float MaxZoomMeters { get; set; } = 400f;
        public float ZoomMeters { get; private set; } = 120f;
        public bool IsFullMapOpen { get; set; }

        public const string Attribution = "© OpenStreetMap contributors";

        public void SetZoom(float meters)
        {
            if (meters < MinZoomMeters) meters = MinZoomMeters;
            if (meters > MaxZoomMeters) meters = MaxZoomMeters;
            ZoomMeters = meters;
        }

        // Projects world XZ position into north-up normalized minimap coordinates [0, 1].
        public MinimapPoint Project(Vec3 center, Vec3 target, string label = null)
        {
            float half = ZoomMeters * 0.5f;
            float nx = 0.5f + (target.x - center.x) / (half * 2f);
            float ny = 0.5f + (target.z - center.z) / (half * 2f);
            return new MinimapPoint(Clamp01(nx), Clamp01(ny), label);
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }
}
