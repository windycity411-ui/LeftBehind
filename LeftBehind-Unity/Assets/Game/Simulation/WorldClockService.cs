using System;
using System.Collections.Generic;

namespace LeftBehind.Simulation
{
    public enum WorldWeather
    {
        Clear = 0,
        Cloudy = 1,
        Rain = 2,
        Cold = 3
    }

    [Serializable]
    public struct WorldClockState
    {
        public int day;
        public float hour;
        public WorldWeather weather;
        public string[] flags;

        public WorldClockState(int day, float hour, WorldWeather weather, string[] flags)
        {
            this.day = day;
            this.hour = hour;
            this.weather = weather;
            this.flags = flags ?? Array.Empty<string>();
        }
    }

    public sealed class WorldClockService
    {
        private readonly HashSet<string> _flags = new HashSet<string>(StringComparer.Ordinal);

        public int Day { get; private set; } = 1;
        public float Hour { get; private set; } = 8f;
        public WorldWeather Weather { get; set; } = WorldWeather.Clear;
        public float GameMinutesPerSecond { get; set; } = 1f;

        public bool IsNight => Hour < 6f || Hour >= 19f;

        // Matches LBFirstDay::UntilMorning for residential night window [19,24) or [0,6).
        public static float UntilMorning(float hour)
        {
            return hour >= 19f ? 31f - hour : 7f - hour;
        }

        public void AdvanceHours(float hours)
        {
            if (hours <= 0f)
                return;

            Hour += hours;
            while (Hour >= 24f)
            {
                Hour -= 24f;
                Day++;
            }
        }

        public void AdvanceRealSeconds(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
                return;

            AdvanceHours(deltaSeconds * GameMinutesPerSecond / 60f);
        }

        public void SetTime(int day, float hour)
        {
            Day = day < 1 ? 1 : day;
            Hour = hour;
            while (Hour >= 24f)
            {
                Hour -= 24f;
                Day++;
            }
            while (Hour < 0f)
            {
                Hour += 24f;
                if (Day > 1) Day--;
            }
        }

        public void AddFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag))
                _flags.Add(flag);
        }

        public bool HasFlag(string flag)
        {
            return !string.IsNullOrEmpty(flag) && _flags.Contains(flag);
        }

        public bool RemoveFlag(string flag)
        {
            return !string.IsNullOrEmpty(flag) && _flags.Remove(flag);
        }

        public WorldClockState Capture()
        {
            var list = new string[_flags.Count];
            _flags.CopyTo(list);
            Array.Sort(list, StringComparer.Ordinal);
            return new WorldClockState(Day, Hour, Weather, list);
        }

        public void Restore(WorldClockState state)
        {
            SetTime(state.day, state.hour);
            Weather = state.weather;
            _flags.Clear();
            if (state.flags != null)
            {
                for (int i = 0; i < state.flags.Length; ++i)
                {
                    if (!string.IsNullOrEmpty(state.flags[i]))
                        _flags.Add(state.flags[i]);
                }
            }
        }
    }
}
