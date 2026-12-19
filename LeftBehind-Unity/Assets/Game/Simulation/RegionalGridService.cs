using System;
using System.Collections.Generic;

namespace LeftBehind.Simulation
{
    [Serializable]
    public struct RegionUtilityState
    {
        public string regionId;
        public bool gridPowerOn;
        public bool gridWaterOn;
        public bool pumpPowerOn;
        public bool backupGeneratorOn;
        public float solarCapacityKw;
        public float batteryCapacityKwh;
        public float batteryChargeKwh;
        public float lastSolarOutputKw;

        public RegionUtilityState(
            string regionId,
            bool gridPowerOn = true,
            bool gridWaterOn = true,
            bool backupGeneratorOn = false,
            float solarCapacityKw = 0f,
            float batteryCapacityKwh = 0f,
            float batteryChargeKwh = 0f,
            float lastSolarOutputKw = 0f,
            bool pumpPowerOn = false)
        {
            this.regionId = regionId;
            this.gridPowerOn = gridPowerOn;
            this.gridWaterOn = gridWaterOn;
            this.pumpPowerOn = pumpPowerOn;
            this.backupGeneratorOn = backupGeneratorOn;
            this.solarCapacityKw = solarCapacityKw;
            this.batteryCapacityKwh = batteryCapacityKwh;
            this.batteryChargeKwh = batteryChargeKwh;
            this.lastSolarOutputKw = lastSolarOutputKw;
        }
    }

    public sealed class RegionalGridService
    {
        public const float DefaultSolarPowerThresholdKw = 0.5f;
        public const float DefaultBatteryDrainKw = 0.5f;

        private readonly Dictionary<string, RegionUtilityState> _defaults =
            new Dictionary<string, RegionUtilityState>(StringComparer.Ordinal);
        private readonly Dictionary<string, RegionUtilityState> _regions =
            new Dictionary<string, RegionUtilityState>(StringComparer.Ordinal);

        public void RegisterRegion(
            string regionId,
            bool gridPowerOn = false,
            bool gridWaterOn = false,
            float solarCapacityKw = 0f,
            float batteryCapacityKwh = 0f)
        {
            if (string.IsNullOrWhiteSpace(regionId))
                return;

            var initial = new RegionUtilityState(
                regionId,
                gridPowerOn,
                gridWaterOn,
                false,
                Math.Max(0f, solarCapacityKw),
                Math.Max(0f, batteryCapacityKwh),
                0f,
                0f);

            _defaults[regionId] = initial;
            if (!_regions.ContainsKey(regionId))
                _regions[regionId] = initial;
        }

        public bool TryGetRegion(string regionId, out RegionUtilityState state)
        {
            if (regionId != null && _regions.TryGetValue(regionId, out state))
                return true;
            state = default;
            return false;
        }

        public bool HasPower(string regionId)
        {
            if (!TryGetRegion(regionId, out var r))
                return false;
            return r.gridPowerOn || r.backupGeneratorOn ||
                   r.lastSolarOutputKw >= DefaultSolarPowerThresholdKw ||
                   r.batteryChargeKwh > 0.01f;
        }

        // P7 Rule (independent recovery): water does NOT automatically turn on with electricity.
        // Only gridWaterOn or an explicit pumpPowerOn supply restores water.
        public bool HasWater(string regionId)
        {
            if (!TryGetRegion(regionId, out var r))
                return false;
            return r.gridWaterOn || r.pumpPowerOn;
        }

        public bool SetPumpPower(string regionId, bool on)
        {
            if (!TryGetRegion(regionId, out var r))
                return false;
            r.pumpPowerOn = on;
            _regions[regionId] = r;
            return true;
        }

        public string GetPowerSourceLabel(string regionId)
        {
            if (!TryGetRegion(regionId, out var r))
                return "정전";
            if (r.gridPowerOn) return "한전 전력";
            if (r.backupGeneratorOn) return "발전기";
            if (r.lastSolarOutputKw >= DefaultSolarPowerThresholdKw) return $"태양광 {r.lastSolarOutputKw:0.0}kW";
            if (r.batteryChargeKwh > 0.01f) return $"배터리 {r.batteryChargeKwh:0.0}kWh";
            return "정전";
        }

        public bool SetGridPower(string regionId, bool on)
        {
            if (!TryGetRegion(regionId, out var r))
                return false;
            r.gridPowerOn = on;
            _regions[regionId] = r;
            return true;
        }

        public bool SetGridWater(string regionId, bool on)
        {
            if (!TryGetRegion(regionId, out var r))
                return false;
            r.gridWaterOn = on;
            _regions[regionId] = r;
            return true;
        }

        public bool SetBackupGenerator(string regionId, bool on)
        {
            if (!TryGetRegion(regionId, out var r))
                return false;
            r.backupGeneratorOn = on;
            _regions[regionId] = r;
            return true;
        }

        public bool InstallSolar(string regionId, float addSolarKw, float addBatteryKwh = 0f)
        {
            if (!TryGetRegion(regionId, out var r) || addSolarKw < 0f || addBatteryKwh < 0f)
                return false;
            r.solarCapacityKw += addSolarKw;
            r.batteryCapacityKwh += addBatteryKwh;
            _regions[regionId] = r;
            return true;
        }

        public void Tick(float gameHours, bool isNight, WorldWeather weather, Func<string, bool> isRegionGeneratorOn = null)
        {
            if (gameHours <= 0f)
                return;

            float sunFactor = GetSolarFactor(isNight, weather);
            var keys = new List<string>(_regions.Keys);
            for (int i = 0; i < keys.Count; ++i)
            {
                string id = keys[i];
                RegionUtilityState r = _regions[id];
                if (isRegionGeneratorOn != null)
                    r.backupGeneratorOn = isRegionGeneratorOn(id);

                float solarOut = r.solarCapacityKw * sunFactor;
                r.lastSolarOutputKw = solarOut;

                if (r.batteryCapacityKwh > 0f)
                {
                    if (solarOut > 0f)
                    {
                        float charge = r.batteryChargeKwh + solarOut * gameHours;
                        r.batteryChargeKwh = charge > r.batteryCapacityKwh ? r.batteryCapacityKwh : charge;
                    }
                    else if (!r.gridPowerOn && !r.backupGeneratorOn && r.batteryChargeKwh > 0f)
                    {
                        float drained = r.batteryChargeKwh - DefaultBatteryDrainKw * gameHours;
                        r.batteryChargeKwh = drained < 0f ? 0f : drained;
                    }
                }

                _regions[id] = r;
            }
        }

        public static float GetSolarFactor(bool isNight, WorldWeather weather)
        {
            if (isNight)
                return 0f;
            switch (weather)
            {
                case WorldWeather.Clear: return 1.0f;
                case WorldWeather.Cold: return 0.8f;
                case WorldWeather.Cloudy: return 0.5f;
                case WorldWeather.Rain: return 0.2f;
                default: return 0f;
            }
        }

        public static bool IsValidSnapshot(RegionUtilityState[] snapshot)
        {
            if (snapshot == null)
                return false;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                var r = snapshot[i];
                if (string.IsNullOrWhiteSpace(r.regionId) || !seen.Add(r.regionId))
                    return false;
                if (r.solarCapacityKw < 0f || r.batteryCapacityKwh < 0f || r.batteryChargeKwh < 0f)
                    return false;
                if (r.batteryChargeKwh > r.batteryCapacityKwh + 0.0001f)
                    return false;
                if (r.lastSolarOutputKw < 0f)
                    return false;
            }
            return true;
        }

        public RegionUtilityState[] Capture()
        {
            var keys = new List<string>(_regions.Keys);
            keys.Sort(StringComparer.Ordinal);
            var result = new RegionUtilityState[keys.Count];
            for (int i = 0; i < keys.Count; ++i)
                result[i] = _regions[keys[i]];
            return result;
        }

        // Atomic restore: validate all entries first, and reset omitted registered regions to default
        // so rewinding to an older snapshot never leaks current session state.
        public bool TryRestore(RegionUtilityState[] snapshot)
        {
            if (!IsValidSnapshot(snapshot))
                return false;

            var next = new Dictionary<string, RegionUtilityState>(_defaults, StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
                next[snapshot[i].regionId] = snapshot[i];

            _regions.Clear();
            foreach (var pair in next)
                _regions[pair.Key] = pair.Value;
            return true;
        }
    }
}
