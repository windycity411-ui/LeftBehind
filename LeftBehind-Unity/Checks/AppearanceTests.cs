using System;
#if !MONO_CHECK
using System.Text.Json;
#endif
using LeftBehind.Save;
using LeftBehind.Simulation;

// Character customisation (modular survivors): catalog resolution, legacy ids, deterministic NPC looks,
// overrides, snapshot validation and old-save compatibility of the additive fields.
internal static class AppearanceTests
{
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("Appearance test failed: " + name);
    }

    public static void Run()
    {
        // Catalog: known ids resolve to mesh parts, unknown/legacy ids fall back instead of breaking.
        var r = AppearanceCatalog.Resolve(new CharacterAppearanceState("male", "Hair_Buzzed", "tee_shorts",
            "#A8775A", "#5B829E", "#4A6644", "#2B2422"));
        Check(r.bodyId == "male" && r.hairPart == "Hair_Buzzed" && r.topPart == "Top_Tee" &&
              r.bottomPart == "Bottom_Shorts" && r.shoesPart == "Shoes_Sneakers", "resolve known");
        Check(r.topHex == "#5B829E" && r.bottomHex == "#4A6644" && r.hairHex == "#2B2422", "resolve colours");
        var legacy = AppearanceCatalog.Resolve(CharacterAppearanceState.Default);
        Check(legacy.bodyId == "female" && legacy.hairPart == "Hair_SimpleParted" && legacy.topPart == "Top_Jacket" &&
              legacy.bottomHex == AppearanceCatalog.DefaultBottomColor && legacy.hairHex == AppearanceCatalog.DefaultHairColor,
            "legacy default resolves");
        var odd = AppearanceCatalog.Resolve(new CharacterAppearanceState("custom_1", "long_01", "jacket_01", "#D8A988", "#2B5D7A"));
        Check(odd.hairPart == "Hair_Long" && odd.topPart == "Top_Jacket", "P16 free-form ids");
        Check(AppearanceCatalog.ResolveHair("female", "Hair_Beard") == "Hair_Long", "beard not offered on female body");

        // Validation: new colour fields optional, but must be #RRGGBB when present.
        Check(AppearanceService.IsValid(CharacterAppearanceState.Default), "default valid (no new fields)");
        var bad = CharacterAppearanceState.Default; bad.hairColorHex = "brown";
        Check(!AppearanceService.IsValid(bad), "bad hair colour rejected");

        // Deterministic NPC generation: same id -> same look, looks vary across ids, all valid & resolvable.
        var a1 = NpcAppearanceService.Generate("npc_test_a", NpcRole.Resident);
        var a2 = NpcAppearanceService.Generate("npc_test_a", NpcRole.Resident);
        Check(a1.presetId == a2.presetId && a1.hairStyleId == a2.hairStyleId && a1.outfitId == a2.outfitId &&
              a1.accentColorHex == a2.accentColorHex && a1.hairColorHex == a2.hairColorHex, "generation deterministic");
        int female = 0, male = 0;
        var outfits = new System.Collections.Generic.HashSet<string>();
        var tops = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < 60; ++i)
        {
            var g = NpcAppearanceService.Generate("survivor_" + i, NpcRole.Resident);
            Check(AppearanceService.IsValid(g), "generated valid " + i);
            Check(AppearanceCatalog.IsKnownOutfit(g.outfitId), "generated outfit known " + i);
            Check(AppearanceCatalog.ResolveHair(g.presetId, g.hairStyleId) == g.hairStyleId, "generated hair allowed " + i);
            if (g.presetId == "female") female++; else male++;
            outfits.Add(g.outfitId); tops.Add(g.accentColorHex);
        }
        Check(female > 10 && male > 10 && outfits.Count == 4 && tops.Count >= 5, "generation variety");
        var farmer = NpcAppearanceService.Generate("farmer_x", NpcRole.Farmer);
        Check(farmer.accentColorHex == AppearanceCatalog.LeafOlive || farmer.accentColorHex == AppearanceCatalog.DeepFoliage,
            "farmer wears green");

        // Named + override + cycle.
        var svc = new NpcAppearanceService();
        var minji = svc.Get("npc_minji", NpcRole.Farmer);
        Check(minji.presetId == "female" && minji.hairStyleId == "Hair_Long" && svc.OverrideCount == 0, "minji named look");
        int v0 = svc.Version;
        var cycled = svc.CycleOutfit("npc_minji", NpcRole.Farmer);
        Check(svc.OverrideCount == 1 && svc.Version > v0 && cycled.outfitId != minji.outfitId, "cycle stores override");
        Check(svc.Get("npc_minji", NpcRole.Farmer).outfitId == cycled.outfitId, "override wins");
        Check(!svc.SetOverride("npc_minji", bad), "invalid override rejected");
        Check(!svc.SetOverride(" ", minji), "blank id rejected");

        // HUD cycling helpers (player + NPC) stay inside the catalog and keep hair valid across body switches.
        var p0 = new CharacterAppearanceState("female", "Hair_Buns", "tee_pants", "#E0B99A", AppearanceCatalog.JacketOchre);
        var p1 = AppearanceCatalog.NextOutfit(p0);
        Check(p1.outfitId == "tee_shorts" && AppearanceCatalog.NextOutfit(AppearanceCatalog.NextOutfit(AppearanceCatalog.NextOutfit(p1))).outfitId == "tee_pants", "outfit cycle wraps");
        Check(AppearanceCatalog.NextHair(p0).hairStyleId == "Hair_SimpleParted", "hair cycle");
        var switched = AppearanceCatalog.NextBody(new CharacterAppearanceState("female", "Hair_BuzzedFemale", "tee_pants", "#E0B99A", "#E4AC46"));
        Check(switched.presetId == "male" && switched.hairStyleId == "Hair_SimpleParted", "body switch keeps a valid hair");
        Check(AppearanceCatalog.NextTopColor(p0).accentColorHex == AppearanceCatalog.LeafOlive, "top colour cycle");
        Check(AppearanceCatalog.SameLook(p0, p0) && !AppearanceCatalog.SameLook(p0, p1), "same look");
        var player = new AppearanceService();
        int pv = player.Version;
        Check(player.Apply(p1) && player.Version == pv + 1 && !player.Apply(bad) && player.Version == pv + 1, "player version bumps only on accepted change");
        Check(AppearanceCatalog.Resolve(CharacterAppearanceState.Default).topHex == AppearanceCatalog.JacketOchre, "new game protagonist wears ochre");

        // Snapshot validation and atomic restore.
        var snap = svc.Capture();
        Check(snap.Length == 1 && NpcAppearanceService.IsValidSnapshot(snap), "capture");
        var dup = new[] { snap[0], snap[0] };
        Check(!NpcAppearanceService.IsValidSnapshot(dup), "duplicate rejected");
        var svc2 = new NpcAppearanceService();
        Check(!svc2.TryRestore(dup) && svc2.OverrideCount == 0, "bad restore leaves state untouched");
        Check(svc2.TryRestore(snap) && svc2.Get("npc_minji", NpcRole.Farmer).outfitId == cycled.outfitId, "restore");
        Check(svc2.TryRestore(null) && svc2.OverrideCount == 0, "null snapshot = no overrides");

#if !MONO_CHECK
        // Save JSON: round trip of the new array, and an old save without the new fields still loads.
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var save = new SaveGameV2 { npcAppearances = snap };
        var back = JsonSerializer.Deserialize<SaveGameV2>(JsonSerializer.Serialize(save, opts), opts);
        Check(back.npcAppearances.Length == 1 && back.npcAppearances[0].appearance.accentColorHex == cycled.accentColorHex,
            "save round trip");
        string oldJson = "{\"version\":2,\"appearance\":{\"presetId\":\"default\",\"hairStyleId\":\"short_01\"," +
                         "\"outfitId\":\"survivor_casual\",\"skinToneHex\":\"#E0B99A\",\"accentColorHex\":\"#4C6B53\"}}";
        var old = JsonSerializer.Deserialize<SaveGameV2>(oldJson, opts);
        Check(AppearanceService.IsValid(old.appearance) && old.appearance.hairColorHex == null, "old appearance valid");
        Check(old.npcAppearances != null && old.npcAppearances.Length == 0 &&
              NpcAppearanceService.IsValidSnapshot(old.npcAppearances), "old save has empty npcAppearances");

#endif
        Console.WriteLine("PASS APPEARANCE: catalog, legacy ids, validation, deterministic NPC looks, overrides, snapshot, old-save compat");
    }
}
