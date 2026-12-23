using System;
using System.Collections.Generic;

namespace LeftBehind.Simulation
{
    // One outfit preset = which top / bottom / shoes meshes are switched on in the survivor model.
    public struct OutfitParts
    {
        public readonly string top;
        public readonly string bottom;
        public readonly string shoes;

        public OutfitParts(string top, string bottom, string shoes)
        {
            this.top = top;
            this.bottom = bottom;
            this.shoes = shoes;
        }
    }

    // Everything a renderer needs: mesh names to switch on and the colours to tint them with.
    public struct ResolvedAppearance
    {
        public string bodyId;
        public string hairPart;
        public string topPart;
        public string bottomPart;
        public string shoesPart;
        public string skinHex;
        public string hairHex;
        public string topHex;
        public string bottomHex;
        public string shoesHex;
    }

    // Catalog of the modular survivor model (Quaternius Universal Base Characters, CC0, with outfits built in Blender).
    // Part ids are the mesh object names inside LB_Survivor_<Body>.fbx.
    public static class AppearanceCatalog
    {
        public const string Female = "female";
        public const string Male = "male";

        public static readonly string[] Bodies = { Female, Male };

        public static readonly string[] AllMeshParts =
        {
            "Top_Tee", "Top_Jacket", "Bottom_Pants", "Bottom_Shorts", "Shoes_Sneakers",
            "Hair_Long", "Hair_Buns", "Hair_SimpleParted", "Hair_BuzzedFemale", "Hair_Buzzed", "Hair_Beard"
        };

        private static readonly Dictionary<string, string[]> HairByBody = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { Female, new[] { "Hair_Long", "Hair_Buns", "Hair_SimpleParted", "Hair_BuzzedFemale" } },
            { Male, new[] { "Hair_SimpleParted", "Hair_Buzzed", "Hair_Long", "Hair_Beard" } },
        };

        public static readonly string[] OutfitIds = { "tee_pants", "tee_shorts", "jacket_pants", "jacket_shorts" };

        private static readonly Dictionary<string, OutfitParts> Outfits = new Dictionary<string, OutfitParts>(StringComparer.Ordinal)
        {
            { "tee_pants", new OutfitParts("Top_Tee", "Bottom_Pants", "Shoes_Sneakers") },
            { "tee_shorts", new OutfitParts("Top_Tee", "Bottom_Shorts", "Shoes_Sneakers") },
            { "jacket_pants", new OutfitParts("Top_Jacket", "Bottom_Pants", "Shoes_Sneakers") },
            { "jacket_shorts", new OutfitParts("Top_Jacket", "Bottom_Shorts", "Shoes_Sneakers") },
        };

        // Older/free-form ids written before this catalog existed (P16 defaults and tests).
        private static readonly Dictionary<string, string> LegacyHair = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "short_01", "Hair_SimpleParted" },
            { "long_01", "Hair_Long" },
            { "buns_01", "Hair_Buns" },
            { "buzzed_01", "Hair_Buzzed" },
        };

        private static readonly Dictionary<string, string> LegacyOutfit = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "survivor_casual", "jacket_pants" },
            { "jacket_01", "jacket_pants" },
        };

        // Shared 12-colour palette (docs/design/ART_DIRECTION.md, art direction v1).
        public const string CreamWall = "#E4DAC4";
        public const string AgedConcrete = "#9A9E9C";
        public const string ShadowSlate = "#607989";
        public const string RustSlate = "#5C534E";
        public const string LeafOlive = "#77985E";
        public const string DeepFoliage = "#4A6644";
        public const string Terracotta = "#B86B43";
        public const string TarpOrange = "#D97A3E";
        public const string JacketOchre = "#E4AC46";
        public const string WaterBlue = "#5B829E";
        public const string CoralRed = "#C94F44";
        public const string SignOffWhite = "#F2EFE9";

        public static readonly string[] TopColors =
            { JacketOchre, LeafOlive, DeepFoliage, WaterBlue, CoralRed, TarpOrange, ShadowSlate, CreamWall };
        public static readonly string[] BottomColors =
            { ShadowSlate, RustSlate, AgedConcrete, DeepFoliage, Terracotta };
        public static readonly string[] ShoeColors = { SignOffWhite, RustSlate, CoralRed };
        public static readonly string[] SkinTones = { "#F2D3BD", "#E0B99A", "#C99A78", "#A8775A", "#7E5640" };
        public static readonly string[] HairColors = { "#2B2422", "#4A3328", "#6E4A33", "#9A6B43", "#C9A36B", "#8A8580" };

        public const string DefaultHairColor = "#3A2C26";
        public const string DefaultBottomColor = ShadowSlate;

        public static string ResolveBody(string presetId)
        {
            if (string.Equals(presetId, Male, StringComparison.OrdinalIgnoreCase)) return Male;
            return Female;
        }

        public static IReadOnlyList<string> HairFor(string bodyId)
        {
            return HairByBody.TryGetValue(ResolveBody(bodyId), out var list) ? list : HairByBody[Female];
        }

        public static string ResolveHair(string bodyId, string hairStyleId)
        {
            var allowed = HairFor(bodyId);
            string candidate = hairStyleId;
            if (candidate != null && LegacyHair.TryGetValue(candidate, out var mapped))
                candidate = mapped;
            for (int i = 0; i < allowed.Count; ++i)
                if (string.Equals(allowed[i], candidate, StringComparison.Ordinal))
                    return allowed[i];
            return allowed[0];
        }

        public static OutfitParts ResolveOutfit(string outfitId)
        {
            string id = outfitId;
            if (id != null && LegacyOutfit.TryGetValue(id, out var mapped))
                id = mapped;
            return id != null && Outfits.TryGetValue(id, out var parts) ? parts : Outfits["jacket_pants"];
        }

        // Pure "next option" helpers used by the HUD buttons (player and NPCs).
        public static CharacterAppearanceState NextOutfit(CharacterAppearanceState s)
        {
            int i = Array.IndexOf(OutfitIds, s.outfitId);
            s.outfitId = OutfitIds[(i + 1 + OutfitIds.Length) % OutfitIds.Length];
            return s;
        }

        public static CharacterAppearanceState NextHair(CharacterAppearanceState s)
        {
            var hairs = HairFor(s.presetId);
            string current = ResolveHair(s.presetId, s.hairStyleId);
            int i = 0;
            for (; i < hairs.Count; ++i) if (hairs[i] == current) break;
            s.hairStyleId = hairs[(i + 1) % hairs.Count];
            return s;
        }

        public static CharacterAppearanceState NextTopColor(CharacterAppearanceState s)
        {
            int i = Array.IndexOf(TopColors, s.accentColorHex);
            s.accentColorHex = TopColors[(i + 1 + TopColors.Length) % TopColors.Length];
            return s;
        }

        public static CharacterAppearanceState NextBody(CharacterAppearanceState s)
        {
            s.presetId = ResolveBody(s.presetId) == Male ? Female : Male;
            s.hairStyleId = ResolveHair(s.presetId, s.hairStyleId);
            return s;
        }

        public static bool SameLook(CharacterAppearanceState a, CharacterAppearanceState b)
        {
            return a.presetId == b.presetId && a.hairStyleId == b.hairStyleId && a.outfitId == b.outfitId &&
                   a.skinToneHex == b.skinToneHex && a.accentColorHex == b.accentColorHex &&
                   a.bottomColorHex == b.bottomColorHex && a.hairColorHex == b.hairColorHex;
        }

        public static bool IsKnownOutfit(string outfitId) => outfitId != null && Outfits.ContainsKey(outfitId);

        public static ResolvedAppearance Resolve(CharacterAppearanceState state)
        {
            string body = ResolveBody(state.presetId);
            var outfit = ResolveOutfit(state.outfitId);
            return new ResolvedAppearance
            {
                bodyId = body,
                hairPart = ResolveHair(body, state.hairStyleId),
                topPart = outfit.top,
                bottomPart = outfit.bottom,
                shoesPart = outfit.shoes,
                skinHex = ColorOr(state.skinToneHex, SkinTones[1]),
                hairHex = ColorOr(state.hairColorHex, DefaultHairColor),
                topHex = ColorOr(state.accentColorHex, JacketOchre),
                bottomHex = ColorOr(state.bottomColorHex, DefaultBottomColor),
                shoesHex = SignOffWhite,
            };
        }

        private static string ColorOr(string hex, string fallback)
        {
            return AppearanceService.IsHexColor(hex) ? hex : fallback;
        }
    }
}
