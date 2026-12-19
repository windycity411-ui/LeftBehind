using System;
using System.Collections.Generic;

namespace LeftBehind.Core
{
    // Canonical Korean display names from DT_Items.csv. Internal persistence IDs remain English.
    public static class ItemDisplayNames
    {
        private static readonly Dictionary<string, string> Names =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "HexWrenchSet", "육각렌치 세트" },
                { "Screwdriver", "드라이버" },
                { "BikeChain", "자전거 체인" },
                { "MachineOil", "기계 기름" },
                { "Gasoline", "휘발유 한 통" },
                { "Rice", "쌀" },
                { "Vegetables", "시든 채소" },
                { "InstantNoodles", "라면" },
                { "CookedRice", "밥" },
                { "BurntRice", "탄 밥" },
                { "NoodleSoup", "라면국" },
                { "VeggieSoup", "채소국" },
                { "VegetableSeeds", "채소 씨앗" },
                { "Bandage", "붕대" },
                { "WoodPlank", "나무판자" },
                { "ScrapWood", "폐목재" },
                { "FarmWater", "농업용수" },
                { "RiceSeeds", "볍씨" },
                { "VeggieStew", "채소찜" }
            };

        public static string Get(string itemId)
        {
            if (itemId != null && Names.TryGetValue(itemId, out string label))
                return label;
            return itemId ?? string.Empty;
        }

        public static string GetRegion(string regionId)
        {
            switch (regionId)
            {
                case "outdoor": return "봉담 야외";
                case "lobby": return "거점 로비";
                case "home202": return "202동 202호";
                default: return regionId ?? string.Empty;
            }
        }
    }
}
