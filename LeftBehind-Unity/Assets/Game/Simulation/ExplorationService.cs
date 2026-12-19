using System;
using System.Collections.Generic;
using LeftBehind.Core;

namespace LeftBehind.Simulation
{
    public enum TransportKind { Walk = 0, Bicycle = 1, Motorbike = 2, Car = 3 }

    [Serializable]
    public struct RegionDiscoveryEntry
    {
        public string regionId;
        public bool discovered;
        public float distanceKm;

        public RegionDiscoveryEntry(string regionId, bool discovered, float distanceKm)
        {
            this.regionId = regionId;
            this.discovered = discovered;
            this.distanceKm = distanceKm;
        }
    }

    public sealed class ExplorationService
    {
        private readonly Dictionary<string, RegionDiscoveryEntry> _regions =
            new Dictionary<string, RegionDiscoveryEntry>(StringComparer.Ordinal);
        public TransportKind ActiveTransport { get; set; } = TransportKind.Walk;

        public static float GetSpeedMultiplier(TransportKind kind)
        {
            switch (kind)
            {
                case TransportKind.Bicycle: return 2.2f;
                case TransportKind.Motorbike: return 4.0f;
                case TransportKind.Car: return 5.5f;
                default: return 1.0f;
            }
        }

        public static int GetFuelCost(TransportKind kind, float distanceKm)
        {
            if (distanceKm <= 0f || kind == TransportKind.Walk || kind == TransportKind.Bicycle)
                return 0;
            return Math.Max(1, (int)Math.Ceiling(distanceKm * (kind == TransportKind.Car ? 0.5f : 0.25f)));
        }

        public void RegisterRegion(string regionId, float distanceKm, bool discovered = false)
        {
            if (string.IsNullOrWhiteSpace(regionId) || distanceKm < 0f) return;
            _regions[regionId] = new RegionDiscoveryEntry(regionId, discovered, distanceKm);
        }

        public bool TryTravel(string regionId, IInventory inventory, out float travelHours, Action<float> onElapsedHours = null)
        {
            travelHours = 0f;
            if (inventory == null || regionId == null || !_regions.TryGetValue(regionId, out var r))
                return false;
            int fuel = GetFuelCost(ActiveTransport, r.distanceKm);
            if (fuel > 0 && !inventory.TryRemove(Container.Bag, "Gasoline", fuel))
                return false;

            float speedKmh = 4.5f * GetSpeedMultiplier(ActiveTransport);
            travelHours = r.distanceKm / speedKmh;
            r.discovered = true;
            _regions[regionId] = r;
            onElapsedHours?.Invoke(travelHours);
            return true;
        }

        public RegionDiscoveryEntry[] Capture()
        {
            var keys = new List<string>(_regions.Keys);
            keys.Sort(StringComparer.Ordinal);
            var arr = new RegionDiscoveryEntry[keys.Count];
            for (int i = 0; i < keys.Count; ++i) arr[i] = _regions[keys[i]];
            return arr;
        }

        public static bool IsValidSnapshot(RegionDiscoveryEntry[] snapshot)
        {
            if (snapshot == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                if (string.IsNullOrWhiteSpace(snapshot[i].regionId) || !seen.Add(snapshot[i].regionId) ||
                    snapshot[i].distanceKm < 0f)
                    return false;
            }
            return true;
        }

        public bool TryRestore(RegionDiscoveryEntry[] snapshot)
        {
            if (!IsValidSnapshot(snapshot)) return false;
            _regions.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _regions[snapshot[i].regionId] = snapshot[i];
            return true;
        }
    }
}
