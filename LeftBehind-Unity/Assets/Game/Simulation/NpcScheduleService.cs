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
        public int lastMealSlot; // day * 10 + slot (0=breakfast, 1=lunch, 2=dinner), -1 if none
        public int lastTalkDay;  // last day player talked to this NPC, -1 if never

        public NpcState(string npcId, string displayName, NpcRole role,
            float hunger = 85f, float energy = 85f, float health = 100f, bool alive = true,
            NpcActivity activity = NpcActivity.Rest, int lastMealSlot = -1, int lastTalkDay = -1)
        {
            this.npcId = npcId;
            this.displayName = displayName;
            this.role = role;
            this.hunger = hunger;
            this.energy = energy;
            this.health = health;
            this.alive = alive;
            this.activity = activity;
            this.lastMealSlot = lastMealSlot;
            this.lastTalkDay = lastTalkDay;
        }
    }

    public sealed class NpcScheduleService
    {
        private readonly Dictionary<string, NpcState> _npcs = new Dictionary<string, NpcState>(StringComparer.Ordinal);

        public static int GetMealSlot(float hour)
        {
            if (hour >= 7f && hour < 8f) return 0;
            if (hour >= 12f && hour < 13f) return 1;
            if (hour >= 18f && hour < 19f) return 2;
            return -1;
        }

        public static NpcActivity GetScheduledActivity(NpcRole role, float hour)
        {
            if (hour < 6f || hour >= 22f) return NpcActivity.Sleep;
            if (GetMealSlot(hour) >= 0) return NpcActivity.Eat;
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

        public bool TryMarkTalkedToday(string npcId, int currentDay)
        {
            if (currentDay < 1 || npcId == null || !_npcs.TryGetValue(npcId, out var npc) || !npc.alive)
                return false;
            if (npc.lastTalkDay == currentDay)
                return false;
            npc.lastTalkDay = currentDay;
            _npcs[npcId] = npc;
            return true;
        }

        public void Tick(float gameHours, float currentHour, IInventory sharedStorage = null,
            string foodItemId = "CookedRice", int currentDay = 1)
        {
            if (gameHours <= 0f) return;

            // Step in at most 1-hour slices so long time skips honor hourly schedules.
            // Track day*10+mealSlot so each NPC consumes at most 1 food per meal window.
            float remaining = gameHours;
            float hour = currentHour;
            int day = currentDay < 1 ? 1 : currentDay;
            var keys = new List<string>(_npcs.Keys);
            while (remaining > 0f)
            {
                float step = remaining > 1f ? 1f : remaining;
                int slot = GetMealSlot(hour);
                int mealKey = slot >= 0 ? (day * 10 + slot) : -1;
                for (int i = 0; i < keys.Count; ++i)
                {
                    var n = _npcs[keys[i]];
                    if (!n.alive) continue;
                    n.activity = GetScheduledActivity(n.role, hour);
                    n.hunger = Clamp0100(n.hunger - 2.5f * step);
                    n.energy = n.activity == NpcActivity.Sleep
                        ? Clamp0100(n.energy + 12f * step)
                        : Clamp0100(n.energy - 2.0f * step);
                    if (mealKey >= 0 && n.lastMealSlot != mealKey && sharedStorage != null &&
                        !string.IsNullOrEmpty(foodItemId) &&
                        sharedStorage.TryRemove(Container.Locker, foodItemId, 1))
                    {
                        n.hunger = Clamp0100(n.hunger + 35f);
                        n.lastMealSlot = mealKey;
                    }
                    if (n.hunger <= 0f) n.health = Clamp0100(n.health - 2f * step);
                    if (n.health <= 0f) n.alive = false;
                    _npcs[keys[i]] = n;
                }
                hour += step;
                while (hour >= 24f)
                {
                    hour -= 24f;
                    day++;
                }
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

        public static bool IsValidSnapshot(NpcState[] snapshot)
        {
            if (snapshot == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                var n = snapshot[i];
                if (string.IsNullOrWhiteSpace(n.npcId) || !seen.Add(n.npcId)) return false;
                if (n.hunger < 0f || n.hunger > 100f || n.energy < 0f || n.energy > 100f || n.health < 0f || n.health > 100f)
                    return false;
            }
            return true;
        }

        public bool TryRestore(NpcState[] snapshot)
        {
            if (!IsValidSnapshot(snapshot)) return false;
            _npcs.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _npcs[snapshot[i].npcId] = snapshot[i];
            return true;
        }

        private static float Clamp0100(float v) => v < 0f ? 0f : (v > 100f ? 100f : v);
    }
}
