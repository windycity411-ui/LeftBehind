using System;

namespace LeftBehind.Simulation
{
    // presetId = base body ("female" / "male"); legacy ids such as "default" are resolved by AppearanceCatalog.
    // outfitId = outfit preset (top + bottom + shoes), see AppearanceCatalog.Outfits.
    // accentColorHex = top colour. bottomColorHex / hairColorHex were added later (additive save fields):
    // older saves carry null/empty there and fall back to catalog defaults instead of failing validation.
    [Serializable]
    public struct CharacterAppearanceState
    {
        public string presetId;
        public string hairStyleId;
        public string outfitId;
        public string skinToneHex;
        public string accentColorHex;
        public string bottomColorHex;
        public string hairColorHex;

        public CharacterAppearanceState(string presetId, string hairStyleId, string outfitId,
            string skinToneHex, string accentColorHex)
            : this(presetId, hairStyleId, outfitId, skinToneHex, accentColorHex, null, null)
        {
        }

        public CharacterAppearanceState(string presetId, string hairStyleId, string outfitId,
            string skinToneHex, string accentColorHex, string bottomColorHex, string hairColorHex)
        {
            this.presetId = presetId;
            this.hairStyleId = hairStyleId;
            this.outfitId = outfitId;
            this.skinToneHex = skinToneHex;
            this.accentColorHex = accentColorHex;
            this.bottomColorHex = bottomColorHex;
            this.hairColorHex = hairColorHex;
        }

        // New-game protagonist: ochre survivor jacket (ART_DIRECTION JacketOchre). Saves keep whatever they stored.
        public static CharacterAppearanceState Default =>
            new CharacterAppearanceState("default", "short_01", "survivor_casual", "#E0B99A", "#E4AC46");
    }

    public sealed class AppearanceService
    {
        public CharacterAppearanceState Current { get; private set; } = CharacterAppearanceState.Default;

        // Bumped on every accepted change so views know when to re-apply.
        public int Version { get; private set; }

        public bool Apply(CharacterAppearanceState next)
        {
            if (!IsValid(next)) return false;
            Current = next;
            Version++;
            return true;
        }

        // Ids stay free-form (unknown ids are mapped to fallbacks when rendering), colours must be #RRGGBB.
        // The two later colour fields are optional so saves written before they existed stay valid.
        public static bool IsValid(CharacterAppearanceState state)
        {
            return !string.IsNullOrWhiteSpace(state.presetId) &&
                   !string.IsNullOrWhiteSpace(state.hairStyleId) &&
                   !string.IsNullOrWhiteSpace(state.outfitId) &&
                   IsHexColor(state.skinToneHex) &&
                   IsHexColor(state.accentColorHex) &&
                   IsOptionalHexColor(state.bottomColorHex) &&
                   IsOptionalHexColor(state.hairColorHex);
        }

        public static bool IsOptionalHexColor(string hex)
        {
            return string.IsNullOrEmpty(hex) || IsHexColor(hex);
        }

        public static bool IsHexColor(string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length != 7 || hex[0] != '#')
                return false;
            for (int i = 1; i < 7; ++i)
            {
                char c = hex[i];
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!ok) return false;
            }
            return true;
        }

        public CharacterAppearanceState Capture() => Current;
        public bool TryRestore(CharacterAppearanceState state) => Apply(state);
    }
}
