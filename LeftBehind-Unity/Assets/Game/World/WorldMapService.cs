using System;
using System.Collections.Generic;
using LeftBehind.Player;

namespace LeftBehind.World
{
    public enum HomeEntrance
    {
        Outside = 0,
        Lobby = 1,
        Home202 = 2
    }

    public sealed class ZoneDef
    {
        public readonly string ZoneId;
        public readonly string DisplayName;
        public readonly bool Sheltered;
        public readonly Vec3 MinBounds;
        public readonly Vec3 MaxBounds;

        public ZoneDef(string zoneId, string displayName, bool sheltered, Vec3 minBounds, Vec3 maxBounds)
        {
            ZoneId = zoneId;
            DisplayName = displayName;
            Sheltered = sheltered;
            MinBounds = minBounds;
            MaxBounds = maxBounds;
        }

        public bool Contains(Vec3 pos)
        {
            return pos.x >= MinBounds.x && pos.x <= MaxBounds.x &&
                   pos.y >= MinBounds.y && pos.y <= MaxBounds.y &&
                   pos.z >= MinBounds.z && pos.z <= MaxBounds.z;
        }
    }

    public sealed class MapLandmark
    {
        public readonly string Id;
        public readonly string Name;
        public readonly Vec3 Position;

        public MapLandmark(string id, string name, Vec3 position)
        {
            Id = id;
            Name = name;
            Position = position;
        }
    }

    public sealed class WorldMapService
    {
        public string ActiveMapName { get; set; } = "LB_Bongdam_Blockout";
        public readonly List<ZoneDef> Zones = new List<ZoneDef>();
        public readonly List<MapLandmark> Landmarks = new List<MapLandmark>();
        public readonly List<Vec3> Campfires = new List<Vec3>();
        public float CampfireRadius { get; set; } = 8.0f; // 8m (UE 800cm equivalent)

        public ZoneDef GetZoneAt(Vec3 position)
        {
            for (int i = 0; i < Zones.Count; ++i)
            {
                if (Zones[i].Contains(position))
                    return Zones[i];
            }
            return null;
        }

        public bool IsSheltered(Vec3 position)
        {
            ZoneDef z = GetZoneAt(position);
            return z != null && z.Sheltered;
        }

        public bool IsNearCampfire(Vec3 position)
        {
            float maxSqr = CampfireRadius * CampfireRadius;
            for (int i = 0; i < Campfires.Count; ++i)
            {
                if (position.SqrDistanceTo(Campfires[i]) <= maxSqr)
                    return true;
            }
            return false;
        }

        public HomeEntrance CurrentHomeWay { get; private set; } = HomeEntrance.Outside;

        public bool TryTravelHome(PlayerStateService player, Vec3 destination, HomeEntrance nextWay)
        {
            if (player == null)
                return false;
            player.Teleport(destination, player.YawDegrees);
            CurrentHomeWay = nextWay;
            return true;
        }

        public void RestoreHomeWay(int homeWay)
        {
            CurrentHomeWay = Enum.IsDefined(typeof(HomeEntrance), homeWay)
                ? (HomeEntrance)homeWay
                : HomeEntrance.Outside;
        }
    }
}
