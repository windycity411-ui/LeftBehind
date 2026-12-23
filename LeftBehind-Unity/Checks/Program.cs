using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using LeftBehind.Core;

static void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
}

var rows = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "DT_Items.csv")).Skip(1).ToArray();
Check(rows.Length == 19, "catalog size");
foreach (var row in rows)
{
    var columns = row.Split(',');
    Check(ItemRules.MaxStack(columns[0]) == int.Parse(columns[^3]), columns[0]);
}
var save = new SaveV1();
var state = save.inventory;
Check(ItemRules.Valid(state), "empty");
var rice = new ItemStack("RiceSeeds", 50);
state.bag = Enumerable.Repeat(rice, 12).ToArray();
state.locker = Enumerable.Repeat(rice, 24).ToArray();
Check(ItemRules.Valid(state), "capacity");
var options = new JsonSerializerOptions { IncludeFields = true };
var loaded = JsonSerializer.Deserialize<SaveV1>(JsonSerializer.Serialize(save, options), options);
Check(loaded.version == 1 && loaded.inventory.locker[23].count == 50 &&
    loaded.inventory.bag[11].itemId == "RiceSeeds", "field round trip");
state.bag = Enumerable.Repeat(rice, 13).ToArray();
Check(!ItemRules.Valid(state), "bag overflow");
state.bag = Array.Empty<ItemStack>();
state.locker = Enumerable.Repeat(rice, 25).ToArray();
Check(!ItemRules.Valid(state), "locker overflow");
foreach (var item in new[] { default(ItemStack), new ItemStack("unknown", 1),
    new ItemStack("RiceSeeds", 51), new ItemStack("RiceSeeds", 0), new ItemStack("Rice", -1) })
{
    state.locker = new[] { item };
    Check(!ItemRules.Valid(state), "invalid row");
}
state.locker = null;
Check(!ItemRules.Valid(state) && !ItemRules.Valid(null), "missing data");
Console.WriteLine("PASS U0: 19 stack limits, capacities, invalid rows, DTO JSON round trip");
U1InventoryTests.Run();
AllModulesTests.Run();
AppearanceTests.Run();
