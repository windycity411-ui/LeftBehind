using System;
using System.IO;
using UnityEngine;

namespace LeftBehind.Runtime
{
    // Renders Bongdam OSM roads & buildings from bongdam_blockout.json into a cached north-up Texture2D
    // for both the corner minimap and the full-screen map (M).
    public sealed class BongdamMinimapRenderer
    {
        [Serializable]
        private sealed class BuildingEntry { public float x, z, w, d; public bool isLandmark; }
        [Serializable]
        private sealed class RoadEntry { public float x, z, len, w, yaw; }
        [Serializable]
        private sealed class MapData { public float sizeM; public BuildingEntry[] buildings; public RoadEntry[] roads; }

        private MapData _data;
        private Texture2D _texture;
        private float _halfSpanM = 500f;
        private bool _triedLoad;

        public bool HasData => _texture != null && _data != null;
        public Texture2D Texture => _texture;
        public float HalfSpanM => _halfSpanM;

        public void EnsureLoaded()
        {
            if (_triedLoad)
                return;
            _triedLoad = true;

            string path = Path.Combine(Application.dataPath, "Game", "World", "bongdam_blockout.json");
            if (!File.Exists(path))
                return;

            try
            {
                _data = JsonUtility.FromJson<MapData>(File.ReadAllText(path));
                if (_data == null || _data.buildings == null || _data.roads == null)
                    return;

                _halfSpanM = (_data.sizeM > 10f ? _data.sizeM : 1000f) * 0.5f;
                const int texSize = 512;
                _texture = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };

                var pixels = new Color32[texSize * texSize];
                var bg = new Color32(34, 38, 36, 235);
                var roadCol = new Color32(95, 100, 108, 255);
                var bldgCol = new Color32(158, 162, 168, 255);
                var landmarkCol = new Color32(235, 152, 58, 255);

                for (int i = 0; i < pixels.Length; ++i)
                    pixels[i] = bg;

                // Draw roads
                for (int i = 0; i < _data.roads.Length; ++i)
                {
                    var r = _data.roads[i];
                    float rad = -r.yaw * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(rad);
                    float sin = Mathf.Sin(rad);
                    float halfLen = r.len * 0.5f;
                    int steps = Mathf.Max(2, Mathf.CeilToInt(r.len / 2f));
                    int brush = Mathf.Max(1, Mathf.RoundToInt((r.w / (_halfSpanM * 2f)) * texSize * 0.5f));
                    for (int s = 0; s <= steps; ++s)
                    {
                        float t = ((float)s / steps - 0.5f) * 2f * halfLen;
                        float wx = r.x + cos * t;
                        float wz = r.z + sin * t;
                        DrawDot(pixels, texSize, wx, wz, brush, roadCol);
                    }
                }

                // Draw buildings
                for (int i = 0; i < _data.buildings.Length; ++i)
                {
                    var b = _data.buildings[i];
                    DrawRect(pixels, texSize, b.x - b.w * 0.5f, b.z - b.d * 0.5f, b.x + b.w * 0.5f, b.z + b.d * 0.5f,
                        b.isLandmark ? landmarkCol : bldgCol);
                }

                _texture.SetPixels32(pixels);
                _texture.Apply();
            }
            catch
            {
                _texture = null;
            }
        }

        // Convert world (x, z) to UV [0..1] on the full-map texture (North = +V).
        public Vector2 WorldToUV(float x, float z)
        {
            float u = (x + _halfSpanM) / (_halfSpanM * 2f);
            float v = (z + _halfSpanM) / (_halfSpanM * 2f);
            return new Vector2(u, v);
        }

        private void DrawDot(Color32[] pixels, int size, float wx, float wz, int r, Color32 col)
        {
            var uv = WorldToUV(wx, wz);
            int cx = Mathf.RoundToInt(uv.x * (size - 1));
            int cy = Mathf.RoundToInt(uv.y * (size - 1));
            for (int dy = -r; dy <= r; ++dy)
            {
                int py = cy + dy;
                if (py < 0 || py >= size) continue;
                int row = py * size;
                for (int dx = -r; dx <= r; ++dx)
                {
                    int px = cx + dx;
                    if (px >= 0 && px < size)
                        pixels[row + px] = col;
                }
            }
        }

        private void DrawRect(Color32[] pixels, int size, float minX, float minZ, float maxX, float maxZ, Color32 col)
        {
            var uv0 = WorldToUV(minX, minZ);
            var uv1 = WorldToUV(maxX, maxZ);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(uv0.x * (size - 1)), 0, size - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(uv1.x * (size - 1)), 0, size - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(uv0.y * (size - 1)), 0, size - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(uv1.y * (size - 1)), 0, size - 1);
            for (int y = y0; y <= y1; ++y)
            {
                int row = y * size;
                for (int x = x0; x <= x1; ++x)
                    pixels[row + x] = col;
            }
        }
    }
}
