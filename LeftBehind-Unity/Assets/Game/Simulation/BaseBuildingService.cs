using System;
using System.Collections.Generic;
using LeftBehind.Core;

namespace LeftBehind.Simulation
{
    public enum BuildKind { Furniture = 0, Wall = 1, Door = 2, Roof = 3, RooftopPlanter = 4, Storage = 5 }

    [Serializable]
    public struct PlacedBuildEntry
    {
        public string stableId;
        public string regionId;
        public BuildKind kind;
        public string itemId;
        public float x, y, z, yaw;

        public PlacedBuildEntry(string stableId, string regionId, BuildKind kind, string itemId,
            float x, float y, float z, float yaw)
        {
            this.stableId = stableId;
            this.regionId = regionId;
            this.kind = kind;
            this.itemId = itemId;
            this.x = x; this.y = y; this.z = z; this.yaw = yaw;
        }
    }

    public sealed class BaseBuildingService
    {
        public const string PlankItemId = "WoodPlank";
        private readonly Dictionary<string, PlacedBuildEntry> _placed =
            new Dictionary<string, PlacedBuildEntry>(StringComparer.Ordinal);
        public int BaseExpansionLevel { get; private set; } = 1;

        public static int GetBuildCostPlanks(BuildKind kind)
        {
            switch (kind)
            {
                case BuildKind.Wall: return 2;
                case BuildKind.Door: return 2;
                case BuildKind.Roof: return 4;
                case BuildKind.RooftopPlanter: return 3;
                case BuildKind.Storage: return 3;
                default: return 1;
            }
        }

        public bool CanPlaceAt(PlacedBuildEntry entry, float minSpacing = 0.8f, Func<string, bool> isValidRegion = null)
        {
            if (string.IsNullOrWhiteSpace(entry.stableId) || _placed.ContainsKey(entry.stableId))
                return false;
            if (isValidRegion != null && !isValidRegion(entry.regionId))
                return false;

            float minSqr = minSpacing * minSpacing;
            foreach (var existing in _placed.Values)
            {
                if (!string.Equals(existing.regionId, entry.regionId, StringComparison.Ordinal))
                    continue;
                float dx = existing.x - entry.x;
                float dy = existing.y - entry.y;
                float dz = existing.z - entry.z;
                if (dx * dx + dy * dy + dz * dz < minSqr)
                    return false;
            }
            return true;
        }

        public bool TryPlace(PlacedBuildEntry entry, IInventory inventory, float minSpacing = 0.8f, Func<string, bool> isValidRegion = null)
        {
            if (inventory == null || !CanPlaceAt(entry, minSpacing, isValidRegion))
                return false;
            int cost = GetBuildCostPlanks(entry.kind);
            if (!inventory.TryRemove(Container.Bag, PlankItemId, cost))
                return false;
            _placed[entry.stableId] = entry;
            return true;
        }

        public bool TryDemolish(string stableId, IInventory inventory, out int refundedPlanks)
        {
            refundedPlanks = 0;
            if (inventory == null || string.IsNullOrWhiteSpace(stableId) || !_placed.TryGetValue(stableId, out var entry))
                return false;
            int refund = Math.Max(1, GetBuildCostPlanks(entry.kind) / 2);
            InventoryState before = inventory.Capture();
            if (inventory.Add(Container.Bag, PlankItemId, refund) != refund)
            {
                // Atomic rollback prevents partial plank duplication when bag is nearly full.
                inventory.TryRestore(before);
                return false;
            }
            _placed.Remove(stableId);
            refundedPlanks = refund;
            return true;
        }

        public bool TryExpandBase(IInventory inventory, int plankCost = 10)
        {
            if (inventory == null || plankCost <= 0 || !inventory.TryRemove(Container.Bag, PlankItemId, plankCost))
                return false;
            BaseExpansionLevel++;
            return true;
        }

        public int CountByKind(BuildKind kind)
        {
            int c = 0;
            foreach (var p in _placed.Values) if (p.kind == kind) c++;
            return c;
        }

        public PlacedBuildEntry[] Capture()
        {
            var keys = new List<string>(_placed.Keys);
            keys.Sort(StringComparer.Ordinal);
            var arr = new PlacedBuildEntry[keys.Count];
            for (int i = 0; i < keys.Count; ++i) arr[i] = _placed[keys[i]];
            return arr;
        }

        public static bool IsValidSnapshot(PlacedBuildEntry[] snapshot, int expansionLevel)
        {
            if (snapshot == null || expansionLevel < 1) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                if (string.IsNullOrWhiteSpace(snapshot[i].stableId) || !seen.Add(snapshot[i].stableId))
                    return false;
            }
            return true;
        }

        public bool TryRestore(PlacedBuildEntry[] snapshot, int expansionLevel = 1)
        {
            if (!IsValidSnapshot(snapshot, expansionLevel)) return false;
            _placed.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _placed[snapshot[i].stableId] = snapshot[i];
            BaseExpansionLevel = expansionLevel;
            return true;
        }
    }
}
