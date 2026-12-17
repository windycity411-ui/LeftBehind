"""UE Editor only. After backup, update two existing tables without changing level actors."""
import csv
import os
import unreal

data_dir = unreal.Paths.convert_relative_path_to_full(
    os.path.join(unreal.Paths.project_dir(), "Data")
)
jobs = []
for name, kind in [("DT_Items", "ItemRow"), ("DT_Recipes", "RecipeRow")]:
    path = "/Game/Data/" + name
    table = unreal.load_asset(path)
    if not isinstance(table, unreal.DataTable):
        raise RuntimeError("Expected existing table: " + path)
    filename = os.path.join(data_dir, name + ".csv")
    with open(filename, encoding="utf-8-sig", newline="") as stream:
        source = list(csv.DictReader(stream))
    ids = {row["---"] for row in source}
    old = set(map(str, unreal.DataTableFunctionLibrary.get_data_table_row_names(table)))
    if not ids or len(ids) != len(source) or old - ids:
        raise RuntimeError("Duplicate, empty or local-only rows in " + name + ": " + str(old - ids))
    struct = unreal.load_object(None, "/Script/LeftBehind." + kind)
    if not struct:
        raise RuntimeError("Missing struct " + kind)
    jobs.append((path, table, filename, ids, struct))

for path, table, filename, ids, struct in jobs:
    ok = unreal.DataTableFunctionLibrary.fill_data_table_from_csv_file(table, filename, struct)
    actual = set(map(str, unreal.DataTableFunctionLibrary.get_data_table_row_names(table)))
    if not ok or actual != ids:
        raise RuntimeError("Import mismatch. Do not save. Reload backups for both tables: " + path)
for path, table, _, ids, _kind in jobs:
    if not unreal.EditorAssetLibrary.save_loaded_asset(table, False):
        raise RuntimeError("Could not save " + path + ". Check both tables.")
    unreal.log("[P4] " + path + " rows=" + str(len(ids)))
