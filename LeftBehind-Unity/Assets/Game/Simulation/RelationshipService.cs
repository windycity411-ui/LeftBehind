using System;
using System.Collections.Generic;

namespace LeftBehind.Simulation
{
    public enum RelationTier { Stranger = 0, Acquaintance = 1, Friend = 2, Dating = 3, Married = 4 }

    [Serializable]
    public struct RelationshipEntry
    {
        public string aId;
        public string bId;
        public int affinity; // -100 .. 100
        public RelationTier tier;

        public RelationshipEntry(string aId, string bId, int affinity, RelationTier tier)
        {
            this.aId = aId;
            this.bId = bId;
            this.affinity = affinity;
            this.tier = tier;
        }
    }

    public sealed class RelationshipService
    {
        private readonly Dictionary<string, RelationshipEntry> _edges =
            new Dictionary<string, RelationshipEntry>(StringComparer.Ordinal);

        private static string MakeKey(string a, string b)
        {
            return string.CompareOrdinal(a, b) <= 0 ? $"{a}|{b}" : $"{b}|{a}";
        }

        public bool AdjustAffinity(string a, string b, int delta)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b) || string.Equals(a, b, StringComparison.Ordinal))
                return false;
            string key = MakeKey(a, b);
            _edges.TryGetValue(key, out var e);
            if (string.IsNullOrEmpty(e.aId))
            {
                bool swap = string.CompareOrdinal(a, b) > 0;
                e = new RelationshipEntry(swap ? b : a, swap ? a : b, 0, RelationTier.Stranger);
            }
            e.affinity = Math.Max(-100, Math.Min(100, e.affinity + delta));
            if (e.tier < RelationTier.Dating)
                e.tier = e.affinity >= 60 ? RelationTier.Friend : e.affinity >= 20 ? RelationTier.Acquaintance : RelationTier.Stranger;
            _edges[key] = e;
            return true;
        }

        public bool TrySetTier(string a, string b, RelationTier next)
        {
            string key = MakeKey(a, b);
            if (!_edges.TryGetValue(key, out var e)) return false;
            if (next == RelationTier.Dating && e.affinity < 70) return false;
            if (next == RelationTier.Married && (e.tier != RelationTier.Dating || e.affinity < 90)) return false;
            e.tier = next;
            _edges[key] = e;
            return true;
        }

        public RelationshipEntry[] Capture()
        {
            var keys = new List<string>(_edges.Keys);
            keys.Sort(StringComparer.Ordinal);
            var arr = new RelationshipEntry[keys.Count];
            for (int i = 0; i < keys.Count; ++i) arr[i] = _edges[keys[i]];
            return arr;
        }

        public bool TryRestore(RelationshipEntry[] snapshot)
        {
            if (snapshot == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                var e = snapshot[i];
                if (string.IsNullOrWhiteSpace(e.aId) || string.IsNullOrWhiteSpace(e.bId) || e.aId == e.bId) return false;
                if (!seen.Add(MakeKey(e.aId, e.bId))) return false;
                if (e.affinity < -100 || e.affinity > 100) return false;
            }
            _edges.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _edges[MakeKey(snapshot[i].aId, snapshot[i].bId)] = snapshot[i];
            return true;
        }
    }
}
