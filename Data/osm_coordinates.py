"""Convert OSM latitude/longitude to local Unreal centimetres (east X, south Y)."""
import math

EARTH_RADIUS_M = 6378137.0

def to_unreal_xy(lat, lon, origin_lat, origin_lon):
    values = (lat, lon, origin_lat, origin_lon)
    if not all(math.isfinite(v) for v in values):
        raise ValueError("Coordinates must be finite")
    if not (-90 < lat < 90 and -90 < origin_lat < 90 and -180 <= lon <= 180 and -180 <= origin_lon <= 180):
        raise ValueError("Invalid geographic coordinates")
    delta_lon = (lon - origin_lon + 180) % 360 - 180
    x = EARTH_RADIUS_M * math.radians(delta_lon) * math.cos(math.radians(origin_lat)) * 100
    y = -EARTH_RADIUS_M * math.radians(lat - origin_lat) * 100
    return x, y

if __name__ == "__main__":
    assert to_unreal_xy(37, 127, 37, 127) == (0, 0)
    x, y = to_unreal_xy(37.001, 127.001, 37, 127)
    assert 8800 < x < 9000 and -11200 < y < -11000
    print("OSM coordinate smoke checks passed")
