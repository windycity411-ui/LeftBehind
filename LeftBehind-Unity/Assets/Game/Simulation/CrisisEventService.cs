using System;
using System.Collections.Generic;

namespace LeftBehind.Simulation
{
    public enum CrisisKind { Blackout = 0, WaterOutage = 1, Illness = 2, ColdSnap = 3, SupplyShortage = 4 }

    [Serializable]
    public struct ActiveCrisisEntry
    {
        public string eventId;
        public string regionId;
        public CrisisKind kind;
        public float remainingHours;
        public int severity; // 1..3
        public bool resolved;

        public ActiveCrisisEntry(string eventId, CrisisKind kind, float remainingHours, int severity,
            bool resolved = false, string regionId = "")
        {
            this.eventId = eventId;
            this.regionId = regionId ?? string.Empty;
            this.kind = kind;
            this.remainingHours = remainingHours;
            this.severity = severity;
            this.resolved = resolved;
        }
    }

    public sealed class CrisisEventService
    {
        private readonly Dictionary<string, ActiveCrisisEntry> _events =
            new Dictionary<string, ActiveCrisisEntry>(StringComparer.Ordinal);

        public bool Trigger(ActiveCrisisEntry evt, RegionalGridService grid = null)
        {
            if (string.IsNullOrWhiteSpace(evt.eventId) || _events.ContainsKey(evt.eventId))
                return false;
            evt.severity = Math.Max(1, Math.Min(3, evt.severity));
            evt.remainingHours = Math.Max(0f, evt.remainingHours);
            _events[evt.eventId] = evt;

            if (grid != null && !string.IsNullOrEmpty(evt.regionId))
            {
                if (evt.kind == CrisisKind.Blackout) grid.SetGridPower(evt.regionId, false);
                else if (evt.kind == CrisisKind.WaterOutage) grid.SetGridWater(evt.regionId, false);
            }
            return true;
        }

        public bool Resolve(string eventId, RegionalGridService grid = null)
        {
            if (eventId == null || !_events.TryGetValue(eventId, out var evt) || evt.resolved)
                return false;
            evt.resolved = true;
            evt.remainingHours = 0f;
            _events[eventId] = evt;

            if (grid != null && !string.IsNullOrEmpty(evt.regionId))
            {
                if (evt.kind == CrisisKind.Blackout) grid.SetGridPower(evt.regionId, true);
                else if (evt.kind == CrisisKind.WaterOutage) grid.SetGridWater(evt.regionId, true);
            }
            return true;
        }

        public void Tick(float gameHours)
        {
            if (gameHours <= 0f) return;
            var keys = new List<string>(_events.Keys);
            for (int i = 0; i < keys.Count; ++i)
            {
                var evt = _events[keys[i]];
                if (evt.resolved) continue;
                // Infrastructure outages do not auto-resolve with time; they require explicit repair.
                if (evt.kind == CrisisKind.Blackout || evt.kind == CrisisKind.WaterOutage)
                    continue;
                evt.remainingHours = Math.Max(0f, evt.remainingHours - gameHours);
                if (evt.remainingHours <= 0f) evt.resolved = true;
                _events[keys[i]] = evt;
            }
        }

        public int ActiveCount
        {
            get
            {
                int c = 0;
                foreach (var e in _events.Values) if (!e.resolved) c++;
                return c;
            }
        }

        public ActiveCrisisEntry[] Capture()
        {
            var keys = new List<string>(_events.Keys);
            keys.Sort(StringComparer.Ordinal);
            var arr = new ActiveCrisisEntry[keys.Count];
            for (int i = 0; i < keys.Count; ++i) arr[i] = _events[keys[i]];
            return arr;
        }

        public static bool IsValidSnapshot(ActiveCrisisEntry[] snapshot)
        {
            if (snapshot == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                if (string.IsNullOrWhiteSpace(snapshot[i].eventId) || !seen.Add(snapshot[i].eventId) ||
                    snapshot[i].severity < 1 || snapshot[i].severity > 3 || snapshot[i].remainingHours < 0f)
                    return false;
            }
            return true;
        }

        public bool TryRestore(ActiveCrisisEntry[] snapshot)
        {
            if (!IsValidSnapshot(snapshot)) return false;
            _events.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _events[snapshot[i].eventId] = snapshot[i];
            return true;
        }
    }
}
