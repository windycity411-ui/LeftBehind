using System;
using System.Collections.Generic;
using LeftBehind.Core;

namespace LeftBehind.Simulation
{
    public enum NpcRole { Resident = 0, Farmer = 1, Cook = 2, Mechanic = 3, Medic = 4, Guard = 5 }
    public enum NpcActivity { Sleep = 0, Work = 1, Eat = 2, Rest = 3, Patrol = 4 }

    [Serializable]
    public struct NpcState
    {
        public string npcId;
        public string displayName;
        public NpcRole role;
        public float hunger;
        public float energy;
        public float health;
        public bool alive;
        public NpcActivity activity;

        public NpcState(string npcId, string displayName, NpcRole role,
            float hunger = 85f, float energy = 85f, float health = 100f, bool alive = true,
            NpcActivity activity = NpcActivity.Rest)
        {
            this.npcId = npcId;
            this.displayName = displayName;
            this.role = role;
            this.hunger = hunger;
            this.energy = energy;
            this.health = health;
            this.alive = alive;
            this.activity = activity;
        }
    }

    public sealed class NpcScheduleService
    {
        private readonly Dictionary<string, NpcState> _npcs = new Dictionary<string, NpcState>(StringComparer.Ordinal);

        public static NpcActivity GetScheduledActivity(NpcRole role, float hour)
        {
            if (hour < 6f || hour >= 22f) return NpcActivity.Sleep;
            if ((hour >= 7f && hour < 8f) || (hour >= 12f && hour < 13f) || (hour >= 18f && hour < 19f))
                return NpcActivity.Eat;
            if (hour >= 9f && hour < 17f)
                return role == NpcRole.Guard ? NpcActivity.Patrol : NpcActivity.Work;
            return NpcActivity.Rest;
        }

        public bool Register(NpcState npc)
        {
            if (string.IsNullOrWhiteSpace(npc.npcId) || _npcs.ContainsKey(npc.npcId))
                return false;
            _npcs[npc.npcId] = npc;
            return true;
        }

        public bool AssignRole(string npcId, NpcRole role)
        {
            if (npcId == null || !_npcs.TryGetValue(npcId, out var npc) || !npc.alive) return false;
            npc.role = role;
            _npcs[npcId] = npc;
            return true;
        }

        public void Tick(float gameHours, float currentHour, IInventory sharedStorage = null, string foodItemId = "CookedRice")
        {
            if (gameHours <= 0f) return;

            // Step in at most 1-hour slices so long time skips honor hourly schedules.
            float remaining = gameHours;
            float hour = currentHour;
            var keys = new List<string>(_npcs.Keys);
            while (remaining > 0f)
            {
                float step = remaining > 1f ? 1f : remaining;
                for (int i = 0; i < keys.Count; ++i)
                {
                    var n = _npcs[keys[i]];
                    if (!n.alive) continue;
                    n.activity = GetScheduledActivity(n.role, hour);
                    n.hunger = Clamp0100(n.hunger - 2.5f * step);
                    n.energy = n.activity == NpcActivity.Sleep
                        ? Clamp0100(n.energy + 12f * step)
                        : Clamp0100(n.energy - 2.0f * step);
                    if (n.activity == NpcActivity.Eat && sharedStorage != null &&
                        !string.IsNullOrEmpty(foodItemId) &&
                        sharedStorage.TryRemove(Container.Locker, foodItemId, 1))
                    {
                        n.hunger = Clamp0100(n.hunger + 35f);
                    }
                    if (n.hunger <= 0f) n.health = Clamp0100(n.health - 2f * step);
                    if (n.health <= 0f) n.alive = false;
                    _npcs[keys[i]] = n;
                }
                hour = (hour + step) % 24f;
                remaining -= step;
            }
        }

        public bool TryGet(string npcId, out NpcState npc)
        {
            if (npcId != null && _npcs.TryGetValue(npcId, out npc)) return true;
            npc = default; return false;
        }

        public NpcState[] Capture()
        {
            var keys = new List<string>(_npcs.Keys);
            keys.Sort(StringComparer.Ordinal);
            var arr = new NpcState[keys.Count];
            for (int i = 0; i < keys.Count; ++i) arr[i] = _npcs[keys[i]];
            return arr;
        }

        public bool TryRestore(NpcState[] snapshot)
        {
            if (snapshot == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                if (string.IsNullOrWhiteSpace(snapshot[i].npcId) || !seen.Add(snapshot[i].npcId)) return false;
            }
            _npcs.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _npcs[snapshot[i].npcId] = snapshot[i];
            return true;
        }

        private static float Clamp0100(float v) => v < 0f ? 0f : (v > 100f ? 100f : v);
    }
}
