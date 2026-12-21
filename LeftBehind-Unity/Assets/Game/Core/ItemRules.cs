using System;
using System.Collections.Generic;

namespace LeftBehind.Core
{
    public enum Container { Bag, Locker }
    public enum TransferMode { Single, Stack }

    [Serializable]
    public struct ItemStack
    {
        public string itemId;
        public int count;
        public ItemStack(string id, int quantity) { itemId = id; count = quantity; }
    }

    [Serializable]
    public sealed class InventoryState
    {
        public ItemStack[] bag = Array.Empty<ItemStack>();
        public ItemStack[] locker = Array.Empty<ItemStack>();
    }

    public interface IInventory
    {
        // Return a detached snapshot. Invalid restores must leave both containers intact.
        InventoryState Capture();
        bool TryRestore(InventoryState state);
        int Count(Container source, string itemId);
        // Pickup can partially succeed. Removal and transfers are all-or-nothing.
        int Add(Container target, string itemId, int quantity);
        bool TryRemove(Container source, string itemId, int quantity);
        // Destination is the other container. Reject a stale index, id or count.
        bool TryTransfer(Container source, int index, ItemStack expected, TransferMode mode);
    }

    [Serializable]
    public sealed class SaveV1
    {
        public int version = 1;
        public int day = 1;
        public float hour = 8f;
        public int homeWay;
        public float hunger = 85f, energy = 90f, warmth = 100f;
        public InventoryState inventory = new InventoryState();
    }

    public static class ItemRules
    {
        public const int BagSlots = 12, LockerSlots = 24;
        // Generated from P6.5 DT_Items.csv. Persist canonical spelling only.
        private static readonly Dictionary<string,int> Limits =
            new Dictionary<string,int>(StringComparer.Ordinal)
            {
                { "HexWrenchSet", 1 },
                { "Screwdriver", 1 },
                { "BikeChain", 3 },
                { "MachineOil", 5 },
                { "Gasoline", 3 },
                { "MomsDiary", 1 },
                { "Rice", 10 },
                { "Vegetables", 10 },
                { "InstantNoodles", 10 },
                { "CookedRice", 10 },
                { "BurntRice", 10 },
                { "NoodleSoup", 10 },
                { "VeggieSoup", 10 },
                { "VegetableSeeds", 50 },
                { "Bandage", 10 },
                { "WoodPlank", 20 },
                { "ScrapWood", 20 },
                { "FarmWater", 6 },
                { "RiceSeeds", 50 },
                { "VeggieStew", 10 },
            };

        public static int MaxStack(string id) =>
            id != null && Limits.TryGetValue(id, out int max) ? max : 0;

        public static bool Valid(InventoryState state) =>
            state != null && ValidRows(state.bag, BagSlots) && ValidRows(state.locker, LockerSlots);

        private static bool ValidRows(ItemStack[] rows, int capacity)
        {
            if (rows == null || rows.Length > capacity) return false;
            foreach (var row in rows)
                if (row.count <= 0 || row.count > MaxStack(row.itemId)) return false;
            return true;
        }
    }
}
