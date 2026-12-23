using System;
using System.Collections.Generic;

namespace LeftBehind.Simulation
{
    [Serializable]
    public struct NpcAppearanceEntry
    {
        public string npcId;
        public CharacterAppearanceState appearance;

        public NpcAppearanceEntry(string npcId, CharacterAppearanceState appearance)
        {
            this.npcId = npcId;
            this.appearance = appearance;
        }
    }

    // NPC looks: generated deterministically from the NPC id (same id -> same look on every PC and after every load),
    // so nothing has to be saved for ordinary survivors. Only explicit changes (story, player customisation) are
    // stored as overrides in SaveGameV2.npcAppearances.
    public sealed class NpcAppearanceService
    {
        private readonly Dictionary<string, CharacterAppearanceState> _overrides =
            new Dictionary<string, CharacterAppearanceState>(StringComparer.Ordinal);

        // Hand-picked looks for story characters. Minji: gardener, long hair, olive jacket.
        private static readonly Dictionary<string, CharacterAppearanceState> Named =
            new Dictionary<string, CharacterAppearanceState>(StringComparer.Ordinal)
            {
                { "npc_minji", new CharacterAppearanceState(AppearanceCatalog.Female, "Hair_Long", "jacket_pants",
                    "#E0B99A", AppearanceCatalog.LeafOlive, AppearanceCatalog.RustSlate, "#4A3328") },
            };

        public int OverrideCount => _overrides.Count;
        // Bumped on every change so views know when to re-apply.
        public int Version { get; private set; }

        public CharacterAppearanceState Get(string npcId, NpcRole role)
        {
            if (npcId != null && _overrides.TryGetValue(npcId, out var o))
                return o;
            if (npcId != null && Named.TryGetValue(npcId, out var named))
                return named;
            return Generate(npcId ?? string.Empty, role);
        }

        public bool SetOverride(string npcId, CharacterAppearanceState state)
        {
            if (string.IsNullOrWhiteSpace(npcId) || !AppearanceService.IsValid(state))
                return false;
            _overrides[npcId] = state;
            Version++;
            return true;
        }

        public bool ClearOverride(string npcId)
        {
            if (npcId == null || !_overrides.Remove(npcId)) return false;
            Version++;
            return true;
        }

        // Next outfit preset and next top colour, kept as an override (used by the HUD button).
        public CharacterAppearanceState CycleOutfit(string npcId, NpcRole role)
        {
            var cur = Get(npcId, role);
            int o = Array.IndexOf(AppearanceCatalog.OutfitIds, cur.outfitId);
            int c = Array.IndexOf(AppearanceCatalog.TopColors, cur.accentColorHex);
            cur.outfitId = AppearanceCatalog.OutfitIds[(o + 1 + AppearanceCatalog.OutfitIds.Length) % AppearanceCatalog.OutfitIds.Length];
            cur.accentColorHex = AppearanceCatalog.TopColors[(c + 1 + AppearanceCatalog.TopColors.Length) % AppearanceCatalog.TopColors.Length];
            SetOverride(npcId, cur);
            return cur;
        }

        public static CharacterAppearanceState Generate(string npcId, NpcRole role)
        {
            uint h = Fnv1a(npcId);
            string body = AppearanceCatalog.Bodies[Pick(ref h, AppearanceCatalog.Bodies.Length)];
            var hairs = AppearanceCatalog.HairFor(body);
            string hair = hairs[Pick(ref h, hairs.Count)];
            string outfit = AppearanceCatalog.OutfitIds[Pick(ref h, AppearanceCatalog.OutfitIds.Length)];
            string skin = AppearanceCatalog.SkinTones[Pick(ref h, AppearanceCatalog.SkinTones.Length)];
            string hairColor = AppearanceCatalog.HairColors[Pick(ref h, AppearanceCatalog.HairColors.Length)];
            string[] tops = TopColorsFor(role);
            string top = tops[Pick(ref h, tops.Length)];
            string bottom = AppearanceCatalog.BottomColors[Pick(ref h, AppearanceCatalog.BottomColors.Length)];
            return new CharacterAppearanceState(body, hair, outfit, skin, top, bottom, hairColor);
        }

        // Role tints the top so jobs read at a glance (farmers green, cooks orange, medics red ...).
        private static string[] TopColorsFor(NpcRole role)
        {
            switch (role)
            {
                case NpcRole.Farmer: return new[] { AppearanceCatalog.LeafOlive, AppearanceCatalog.DeepFoliage };
                case NpcRole.Cook: return new[] { AppearanceCatalog.TarpOrange, AppearanceCatalog.CreamWall };
                case NpcRole.Mechanic: return new[] { AppearanceCatalog.ShadowSlate, AppearanceCatalog.WaterBlue };
                case NpcRole.Medic: return new[] { AppearanceCatalog.CoralRed, AppearanceCatalog.SignOffWhite };
                case NpcRole.Guard: return new[] { AppearanceCatalog.RustSlate, AppearanceCatalog.DeepFoliage };
                default: return AppearanceCatalog.TopColors;
            }
        }

        private static int Pick(ref uint h, int count)
        {
            // xorshift step so each pick uses fresh bits
            h ^= h << 13; h ^= h >> 17; h ^= h << 5;
            return (int)(h % (uint)count);
        }

        private static uint Fnv1a(string s)
        {
            uint h = 2166136261;
            for (int i = 0; i < s.Length; ++i)
            {
                h ^= s[i];
                h *= 16777619;
            }
            return h == 0 ? 1u : h;
        }

        public NpcAppearanceEntry[] Capture()
        {
            var list = new List<NpcAppearanceEntry>(_overrides.Count);
            foreach (var kv in _overrides)
                list.Add(new NpcAppearanceEntry(kv.Key, kv.Value));
            list.Sort((a, b) => string.CompareOrdinal(a.npcId, b.npcId));
            return list.ToArray();
        }

        public static bool IsValidSnapshot(NpcAppearanceEntry[] entries)
        {
            if (entries == null) return true;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.Length; ++i)
            {
                if (string.IsNullOrWhiteSpace(entries[i].npcId) || !seen.Add(entries[i].npcId))
                    return false;
                if (!AppearanceService.IsValid(entries[i].appearance))
                    return false;
            }
            return true;
        }

        public bool TryRestore(NpcAppearanceEntry[] entries)
        {
            if (!IsValidSnapshot(entries)) return false;
            _overrides.Clear();
            if (entries != null)
                for (int i = 0; i < entries.Length; ++i)
                    _overrides[entries[i].npcId] = entries[i].appearance;
            Version++;
            return true;
        }
    }
}
