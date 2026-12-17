"""Run from any working directory with Python 3."""
import csv
import re
from pathlib import Path

root = Path(__file__).resolve().parents[1]


def table(name):
    with (root / "Data" / (name + ".csv")).open(encoding="utf-8-sig", newline="") as f:
        rows = list(csv.DictReader(f))
    result = {row["---"]: row for row in rows}
    assert len(rows) == len(result) and all(result)
    assert all(None not in r and None not in r.values() for r in rows)
    return result


items = table("DT_Items")
recipes = table("DT_Recipes")
for item in items.values():
    assert int(item["MaxStack"]) > 0
for name, recipe in recipes.items():
    assert name.startswith("Craft") == (recipe["SkillId"] != "Cooking")
    costs = re.findall(r'ItemId="(\w+)",Count=(\d+)', recipe["Inputs"])
    assert costs and len(costs) == recipe["Inputs"].count("ItemId")
    assert all(item in items and int(count) > 0 for item, count in costs)
    out = items[recipe["OutputItemId"]]
    assert int(recipe["OutputCount"]) > 0
    if recipe["SkillId"] == "Cooking":
        assert int(out["FoodValue"]) > 0
    if recipe["FailItemId"]:
        assert recipe["FailItemId"] in items and int(recipe["FailCount"]) > 0
assert recipes["CraftRiceSeeds"]["OutputItemId"] == "RiceSeeds"
assert recipes["CraftSeeds"]["OutputItemId"] == "VegetableSeeds"
assert 'ItemId="Vegetables",Count=3' in recipes["VeggieStew"]["Inputs"]
assert int(items["FarmWater"]["MaxStack"]) >= 3
assert int(items["Rice"]["FoodValue"]) == 0
print(len(items), "items,", len(recipes), "recipes OK")
