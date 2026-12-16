"""Download OSM ways for a square centred on verified WGS84 coordinates.
Run with normal Python, outside Unreal. No third-party packages required.
"""
import argparse
import json
import math
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import Request, urlopen

def bounds(lat, lon, size_m):
    if not all(math.isfinite(v) for v in (lat, lon, size_m)):
        raise ValueError("Non-finite input")
    if not (-85 < lat < 85 and -180 < lon < 180 and 0 < size_m <= 4000):
        raise ValueError("Invalid centre or size")
    dlat = math.degrees(size_m / 2 / 6378137)
    dlon = dlat / math.cos(math.radians(lat))
    if abs(lon) + dlon >= 180:
        raise ValueError("Antimeridian not supported")
    return lat-dlat, lon-dlon, lat+dlat, lon+dlon

ENDPOINTS = (
    "https://overpass-api.de/api/interpreter",
    "https://overpass.kumi.systems/api/interpreter",
    "https://overpass.private.coffee/api/interpreter",
)

def download(query, endpoints=ENDPOINTS, opener=urlopen):
    errors = []
    for endpoint in endpoints:
        try:
            req = Request(endpoint, data=urlencode({"data":query}).encode(),
                          headers={"User-Agent":"LeftBehind-MapPrototype/0.2"})
            print("Trying "+endpoint)
            with opener(req, timeout=120) as response:
                raw = response.read(50_000_001)
            if len(raw)>50_000_000:
                raise ValueError("Response exceeds size limit")
            data=json.loads(raw)
            if not isinstance(data,dict) or data.get("remark") or not isinstance(data.get("elements"),list) or not data["elements"]:
                raise ValueError("Incomplete or empty OSM response")
            return data, endpoint
        except (OSError, ValueError) as exc:
            errors.append(f"{endpoint}: {exc}")
            print("Server failed: "+str(exc))
    raise RuntimeError("All Overpass servers failed: "+"; ".join(errors))

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--lat", type=float, required=True)
    p.add_argument("--lon", type=float, required=True)
    p.add_argument("--size-m", type=float, default=1000)
    p.add_argument("--output", type=Path, required=True)
    a = p.parse_args()
    if a.output.exists():
        p.error("Output already exists; choose a new path")
    bbox = ",".join(f"{v:.8f}" for v in bounds(a.lat,a.lon,a.size_m))
    query = f'[out:json][timeout:90];(way["highway"]({bbox});way["building"]({bbox});relation["building"]({bbox}););out geom;'
    data, endpoint = download(query)
    result = {"origin":{"lat":a.lat,"lon":a.lon},"size_m":a.size_m,
              "bbox":bbox,"source_endpoint":endpoint,"attribution":"© OpenStreetMap contributors",
              "license":"https://www.openstreetmap.org/copyright","osm":data}
    with a.output.open("x", encoding="utf-8") as f:
        json.dump(result,f,ensure_ascii=False,indent=2)
    print(f"Saved {len(data['elements'])} OSM elements to {a.output}")

if __name__ == "__main__":
    main()
