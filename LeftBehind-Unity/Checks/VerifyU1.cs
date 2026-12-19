using System;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Inventory;

public static class VerifyU1
{
    public static void Run()
    {
        var inv = new InventoryService();
        if (inv.Add(Container.Bag, "RiceSeeds", 50) != 50) throw new Exception("U1 add failed");
        if (inv.Add(Container.Bag, "unknown", 1) != 0) throw new Exception("U1 unknown failed");
        if (!inv.TryTransfer(Container.Bag, 0, new ItemStack("RiceSeeds", 50), TransferMode.Single)) throw new Exception("U1 transfer single failed");
        if (inv.Count(Container.Bag, "RiceSeeds") != 49 || inv.Count(Container.Locker, "RiceSeeds") != 1) throw new Exception("U1 counts failed");

        var save = new SaveV1 { inventory = inv.Capture() };
        var loaded = JsonUtility.FromJson<SaveV1>(JsonUtility.ToJson(save));
        var restored = new InventoryService();
        if (!restored.TryRestore(loaded.inventory)) throw new Exception("U1 restore failed");
        if (restored.Count(Container.Bag, "RiceSeeds") != 49 || restored.Count(Container.Locker, "RiceSeeds") != 1) throw new Exception("U1 restored counts failed");

        Debug.Log("U1 UNITY PASS " + Application.unityVersion);
    }
}
