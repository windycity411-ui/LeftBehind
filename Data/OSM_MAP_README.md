# Bongdam prototype

Address reference origin: 37.2250815, 126.9469963 (see bongdam_map_config.json). Not a surveyed centre or entrance.

From Data: `py fetch_osm.py --lat 37.2250815 --lon 126.9469963 --size-m 1000 --output bongdam_osm.json`.
Save current level first. Enable Python Editor Script Plugin and Editor Scripting Utilities, compile LeftBehind C++.
Unreal Cmd: `py "C:/UnrealProjects/LeftBehind/Data/build_osm_level.py"`.
For explicit rebuild, open /Game/Maps/LB_Bongdam_Blockout manually, then in Python console import the module from Data and call `build(ROOT / 'bongdam_osm.json', regenerate=True)`. Only actors with both OSM_ label and LB_OSM_GENERATED tag are replaced. Inspect before saving; no automatic save. Back up level first.

Validation: check road orientation, start clearance and actual entrance, NavMesh brush bounds and navigation build, ZoneVolume reflected properties and overlap, repeat generation and preservation of untagged actors. All UE API calls remain untested. Zones are generic exterior building zones, not classified by use. PlayerStart is provisional roadside location. Flat ground, bounding-box buildings, skipped relations, no DEM, no lighting, no interiors. OSM download not verified. Ways can extend beyond ground. Do not merge before review and owner approval.

© OpenStreetMap contributors — https://www.openstreetmap.org/copyright (ODbL). Review redistribution obligations.

## Server fallback and daylight
Downloader tries overpass-api.de, overpass.kumi.systems, then overpass.private.coffee sequentially; records source_endpoint. Live availability untested. Landmark is matched by unique name/address or manually verified `landmark_way_id` passed to build(); ambiguous or absent match stops before level creation. Height fixed at 28 m (8 x provisional 3.5 m); no physical floor interiors. Generated movable sun, sky atmosphere and skylight are tagged for regeneration. Verify reflected UE properties and daylight in editor; no live UE test yet.
