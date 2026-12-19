using System;

namespace LeftBehind.Simulation
{
    [Serializable]
    public struct CharacterAppearanceState
    {
        public string presetId;
        public string hairStyleId;
        public string outfitId;
        public string skinToneHex;
        public string accentColorHex;

        public CharacterAppearanceState(string presetId, string hairStyleId, string outfitId,
            string skinToneHex, string accentColorHex)
        {
            this.presetId = presetId;
            this.hairStyleId = hairStyleId;
            this.outfitId = outfitId;
            this.skinToneHex = skinToneHex;
            this.accentColorHex = accentColorHex;
        }

        public static CharacterAppearanceState Default =>
            new CharacterAppearanceState("default", "short_01", "survivor_casual", "#E0B99A", "#4C6B53");
    }

    public sealed class AppearanceService
    {
        public CharacterAppearanceState Current { get; private set; } = CharacterAppearanceState.Default;

        public bool Apply(CharacterAppearanceState next)
        {
            if (!IsValid(next)) return false;
            Current = next;
            return true;
        }

        public static bool IsValid(CharacterAppearanceState state)
        {
            return !string.IsNullOrWhiteSpace(state.presetId) &&
                   !string.IsNullOrWhiteSpace(state.hairStyleId) &&
                   !string.IsNullOrWhiteSpace(state.outfitId) &&
                   IsHexColor(state.skinToneHex) &&
                   IsHexColor(state.accentColorHex);
        }

        private static bool IsHexColor(string hex)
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
