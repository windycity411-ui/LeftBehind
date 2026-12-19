using System;
using System.Collections.Generic;
using System.Text.Json;
using LeftBehind.Core;
using LeftBehind.Inventory;

internal static class U1InventoryTests
{
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("U1 test failed: " + name);
    }

    public static void Run()
    {
        TestInvalidInputs();
        TestAddAndStackingAndCapacity();
        TestRemoveFromBackAndAllOrNothing();
        TestTransferBidirectionalAndAtomicity();
        TestCaptureDetachedAndRestoreValidation();
        TestSaveV1RoundTrip();
        Console.WriteLine("PASS U1: inventory add/remove/transfer/capture/restore and SaveV1 round trip");
    }

    private static void TestInvalidInputs()
    {
        var inv = new InventoryService();
        int changedCount = 0;
        inv.Changed += () => changedCount++;

        Check(inv.Add(Container.Bag, "unknown", 5) == 0, "add unknown");
        Check(inv.Add(Container.Bag, null, 5) == 0, "add null");
        Check(inv.Add(Container.Bag, "", 5) == 0, "add empty");
        Check(inv.Add(Container.Bag, "Rice", 0) == 0, "add zero");
        Check(inv.Add(Container.Bag, "Rice", -3) == 0, "add negative");
        Check(!inv.TryRemove(Container.Bag, "unknown", 1), "remove unknown");
        Check(!inv.TryRemove(Container.Bag, "Rice", 0), "remove zero");
        Check(!inv.TryRemove(Container.Bag, "Rice", -1), "remove negative");
        Check(inv.Count(Container.Bag, "unknown") == 0, "count unknown");
        Check(inv.Count(Container.Bag, null) == 0, "count null");
        Check(changedCount == 0, "no change event on invalid ops");
    }

    private static void TestAddAndStackingAndCapacity()
    {
        var inv = new InventoryService();

        // Fill existing stack first, then spill to new stacks.
        Check(inv.Add(Container.Bag, "BikeChain", 2) == 2, "add 2 bike chains");
        Check(inv.Add(Container.Bag, "BikeChain", 3) == 3, "add 3 more bike chains");
        var snap = inv.Capture();
        Check(snap.bag.Length == 2, "2 slots used");
        Check(snap.bag[0].count == 3 && snap.bag[1].count == 2, "fill existing first");
        Check(inv.Count(Container.Bag, "BikeChain") == 5, "sum across stacks");

        // Fill remaining 10 bag slots (total 12), partial add on 12th slot overflow.
        int added = inv.Add(Container.Bag, "HexWrenchSet", 15);
        Check(added == 10, "bag partial add stops at 12 slots");
        Check(inv.Capture().bag.Length == ItemRules.BagSlots, "bag at max 12 slots");
        Check(inv.Add(Container.Bag, "HexWrenchSet", 1) == 0, "bag full returns 0");

        // Locker 24 slots.
        int lockerAdded = inv.Add(Container.Locker, "Screwdriver", 30);
        Check(lockerAdded == ItemRules.LockerSlots, "locker partial add stops at 24 slots");
        Check(inv.Capture().locker.Length == ItemRules.LockerSlots, "locker at max 24 slots");
    }

    private static void TestRemoveFromBackAndAllOrNothing()
    {
        var inv = new InventoryService();
        inv.Add(Container.Bag, "Rice", 10);
        inv.Add(Container.Bag, "WoodPlank", 5);
        inv.Add(Container.Bag, "Rice", 4);

        // Insufficient remove must leave everything intact.
        Check(!inv.TryRemove(Container.Bag, "Rice", 15), "remove insufficient");
        Check(inv.Count(Container.Bag, "Rice") == 14, "count unchanged on failed remove");
        Check(inv.Capture().bag.Length == 3, "slots unchanged on failed remove");

        // Remove 6 Rice: takes 4 from back slot (removes it), then 2 from first slot -> 8 left.
        Check(inv.TryRemove(Container.Bag, "Rice", 6), "remove 6 rice");
        var snap = inv.Capture();
        Check(snap.bag.Length == 2, "back rice slot removed");
        Check(snap.bag[0].itemId == "Rice" && snap.bag[0].count == 8, "front rice slot reduced to 8");
        Check(snap.bag[1].itemId == "WoodPlank" && snap.bag[1].count == 5, "middle slot preserved");
    }

    private static void TestTransferBidirectionalAndAtomicity()
    {
        var inv = new InventoryService();
        inv.Add(Container.Bag, "ScrapWood", 20);
        inv.Add(Container.Bag, "ScrapWood", 5);

        // Single transfer from Bag[1] (5 -> 4) to Locker.
        Check(inv.TryTransfer(Container.Bag, 1, new ItemStack("ScrapWood", 5), TransferMode.Single), "bag->locker single");
        Check(inv.Count(Container.Bag, "ScrapWood") == 24, "bag count 24");
        Check(inv.Count(Container.Locker, "ScrapWood") == 1, "locker count 1");

        // Stale index / id / count checks.
        Check(!inv.TryTransfer(Container.Bag, -1, new ItemStack("ScrapWood", 4), TransferMode.Single), "negative index");
        Check(!inv.TryTransfer(Container.Bag, 2, new ItemStack("ScrapWood", 4), TransferMode.Single), "oob index");
        Check(!inv.TryTransfer(Container.Bag, 1, new ItemStack("ScrapWood", 5), TransferMode.Single), "stale count");
        Check(!inv.TryTransfer(Container.Bag, 1, new ItemStack("WoodPlank", 4), TransferMode.Single), "stale id");
        Check(!inv.TryTransfer(Container.Bag, 1, new ItemStack("unknown", 4), TransferMode.Single), "unknown id");

        // Stack transfer from Bag[1] (4) to Locker -> merges into Locker[0] (1 + 4 = 5) and removes Bag[1].
        Check(inv.TryTransfer(Container.Bag, 1, new ItemStack("ScrapWood", 4), TransferMode.Stack), "bag->locker stack merge");
        var snap = inv.Capture();
        Check(snap.bag.Length == 1 && snap.bag[0].count == 20, "bag slot removed after stack transfer");
        Check(snap.locker.Length == 1 && snap.locker[0].count == 5, "locker merged to 5");

        // Transfer back Locker -> Bag (Single on count > 1, then Stack).
        Check(inv.TryTransfer(Container.Locker, 0, new ItemStack("ScrapWood", 5), TransferMode.Single), "locker->bag single");
        Check(inv.Count(Container.Locker, "ScrapWood") == 4, "locker 4");
        Check(inv.Count(Container.Bag, "ScrapWood") == 21, "bag 21 (20 + 1)");

        // Fill all 12 Bag slots; Bag[0]=20, Bag[1]=1 (ScrapWood), Bag[2..11]=HexWrenchSet.
        inv.Add(Container.Bag, "HexWrenchSet", 10);
        Check(inv.Capture().bag.Length == ItemRules.BagSlots, "bag full 12 slots");

        // Locker[0] has 4 ScrapWood. Bag[1] has 1/20 ScrapWood, so all 4 fit into existing partial stack!
        Check(inv.TryTransfer(Container.Locker, 0, new ItemStack("ScrapWood", 4), TransferMode.Stack), "locker->bag fits partial stack");
        Check(inv.Count(Container.Locker, "ScrapWood") == 0, "locker empty");
        Check(inv.Count(Container.Bag, "ScrapWood") == 25, "bag has 25");

        // Now Bag is full (12 slots) and has no partial Rice slot. Transferring Rice from Locker must fail atomically.
        inv.Add(Container.Locker, "Rice", 3);
        var before = inv.Capture();
        Check(!inv.TryTransfer(Container.Locker, 0, new ItemStack("Rice", 3), TransferMode.Stack), "locker->bag full rejects stack");
        Check(!inv.TryTransfer(Container.Locker, 0, new ItemStack("Rice", 3), TransferMode.Single), "locker->bag full rejects single");
        var after = inv.Capture();
        Check(after.bag.Length == before.bag.Length && after.locker.Length == before.locker.Length, "both containers unchanged on failed transfer");
        Check(inv.Count(Container.Locker, "Rice") == 3 && inv.Count(Container.Bag, "Rice") == 0, "counts unchanged on failed transfer");
    }

    private static void TestCaptureDetachedAndRestoreValidation()
    {
        var inv = new InventoryService();
        inv.Add(Container.Bag, "Bandage", 4);
        inv.Add(Container.Locker, "FarmWater", 2);

        var snap = inv.Capture();
        snap.bag[0] = new ItemStack("Bandage", 1);
        snap.locker[0] = new ItemStack("FarmWater", 1);
        Check(inv.Count(Container.Bag, "Bandage") == 4, "capture bag is detached");
        Check(inv.Count(Container.Locker, "FarmWater") == 2, "capture locker is detached");

        // Invalid restore must preserve existing contents.
        var badState = new InventoryState
        {
            bag = new[] { new ItemStack("Bandage", 99) },
            locker = new[] { new ItemStack("FarmWater", 1) }
        };
        Check(!inv.TryRestore(null), "reject null state");
        Check(!inv.TryRestore(badState), "reject invalid stack count");
        Check(inv.Count(Container.Bag, "Bandage") == 4 && inv.Count(Container.Locker, "FarmWater") == 2,
            "existing inventory preserved after failed restore");

        // Valid restore detaches from input state arrays.
        var goodState = new InventoryState
        {
            bag = new[] { new ItemStack("CookedRice", 3) },
            locker = new[] { new ItemStack("RiceSeeds", 25) }
        };
        Check(inv.TryRestore(goodState), "valid restore succeeds");
        goodState.bag[0] = new ItemStack("CookedRice", 1);
        Check(inv.Count(Container.Bag, "CookedRice") == 3, "restored bag detached from input");
        Check(inv.Count(Container.Locker, "RiceSeeds") == 25, "restored locker has 25");
        Check(inv.Count(Container.Bag, "Bandage") == 0, "old bag cleared on valid restore");
    }

    private static void TestSaveV1RoundTrip()
    {
        var inv = new InventoryService();
        inv.Add(Container.Bag, "Vegetables", 7);
        inv.Add(Container.Locker, "WoodPlank", 12);

        var save = new SaveV1 { inventory = inv.Capture() };
        var options = new JsonSerializerOptions { IncludeFields = true };
        var loaded = JsonSerializer.Deserialize<SaveV1>(JsonSerializer.Serialize(save, options), options);

        var restored = new InventoryService();
        Check(restored.TryRestore(loaded.inventory), "restore from SaveV1 JSON");
        Check(restored.Count(Container.Bag, "Vegetables") == 7, "restored bag count");
        Check(restored.Count(Container.Locker, "WoodPlank") == 12, "restored locker count");
    }
}
