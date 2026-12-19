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
            if (e.tier == RelationTier.Married && e.affinity < 50)
                e.tier = DemoteByAffinity(e.affinity, allowDating: true);
            else if (e.tier == RelationTier.Dating && e.affinity < 40)
                e.tier = DemoteByAffinity(e.affinity, allowDating: false);
            else if (e.tier < RelationTier.Dating)
                e.tier = DemoteByAffinity(e.affinity, allowDating: false);
            _edges[key] = e;
            return true;
        }

        private static RelationTier DemoteByAffinity(int affinity, bool allowDating)
        {
            if (allowDating && affinity >= 40) return RelationTier.Dating;
            if (affinity >= 60) return RelationTier.Friend;
            if (affinity >= 40) return RelationTier.Friend;
            if (affinity >= 20) return RelationTier.Acquaintance;
            return RelationTier.Stranger;
        }

        private bool IsAlreadyMarried(string personId)
        {
            foreach (var e in _edges.Values)
            {
                if (e.tier == RelationTier.Married &&
                    (string.Equals(e.aId, personId, StringComparison.Ordinal) ||
                     string.Equals(e.bId, personId, StringComparison.Ordinal)))
                {
                    return true;
                }
            }
            return false;
        }

        public bool TrySetTier(string a, string b, RelationTier next)
        {
            string key = MakeKey(a, b);
            if (!_edges.TryGetValue(key, out var e)) return false;
            if (next == RelationTier.Dating && e.affinity < 70) return false;
            if (next == RelationTier.Married)
            {
                if (e.tier != RelationTier.Dating || e.affinity < 90) return false;
                if (IsAlreadyMarried(a) || IsAlreadyMarried(b)) return false;
            }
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

        public static bool IsValidSnapshot(RelationshipEntry[] snapshot)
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
            return true;
        }

        public bool TryRestore(RelationshipEntry[] snapshot)
        {
            if (!IsValidSnapshot(snapshot)) return false;
            _edges.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _edges[MakeKey(snapshot[i].aId, snapshot[i].bId)] = snapshot[i];
            return true;
        }
    }
}
