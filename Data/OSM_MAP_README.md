# Bongdam map prototype

1. Verify the Urban Center Plaza centre latitude and longitude in WGS84.
2. From Data, run `py fetch_osm.py --lat LAT --lon LON --size-m 1000 --output bongdam_osm.json` (replace LAT/LON).
3. Save any open Unreal level manually before running the script. Enable Python Editor Script Plugin and Editor Scripting Utilities.
4. In Unreal Cmd: `py "C:/UnrealProjects/LeftBehind/Data/build_osm_level.py"`.
5. Inspect the new /Game/Maps/LB_Bongdam_Blockout level and save manually. Existing target levels are not overwritten. If a run fails midway, inspect the partial level before retrying.

## Limitations
Flat ground only, not real elevation or Unreal Landscape. Building blocks use axis-aligned bounding boxes, not exact footprints. Building relations are skipped; roads are overlapping straight segments. Ways crossing the bounding box may extend beyond the ground. Heights and widths use fallback estimates when absent. No lighting, player start, materials, gameplay actors or navmesh are generated. UE runtime/editor API compatibility is untested. OSM data acquisition is not yet verified. Keep the original gameplay level intact.

## Attribution
© OpenStreetMap contributors — https://www.openstreetmap.org/copyright (ODbL). Retain attribution and review applicable database redistribution obligations before distributing derived data.
