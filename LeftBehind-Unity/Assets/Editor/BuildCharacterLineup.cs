using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Runtime;
using LeftBehind.Simulation;

// Review scene for the art director: Minji plus 11 generated survivors in two rows, so outfits/colours can be judged
// at gameplay distance. Also runs the appearance checks used in the #48 report.
public static class BuildCharacterLineup
{
    public const string ScenePath = "Assets/Scenes/LB_Character_Lineup.unity";

    [MenuItem("LeftBehind/Characters/Build Character Lineup Scene")]
    public static void Build()
    {
        var set = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);
        if (set == null)
        {
            SurvivorAssetSetup.Setup();
            set = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // NewScene(Single) unloads unused assets, so (re)load the model set afterwards.
        set = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(3f, 1f, 2f);
        var gm = SurvivorAssetSetup.MakeLit("M_LB_LineupGround", null, 0.1f);
        gm.SetColor("_BaseColor", new Color32(0x9A, 0x9E, 0x9C, 255));
        AssetDatabase.SaveAssets();
        ground.GetComponent<Renderer>().sharedMaterial = gm;

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color32(0xFF, 0xF1, 0xD6, 255);
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color32(0x60, 0x79, 0x89, 255);

        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(4.4f, 1.9f, -5.6f);
        cam.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
        cam.fieldOfView = 50f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0xBF, 0xD6, 0xE2, 255);

        var root = new GameObject("Lineup").transform;
        var looks = new List<KeyValuePair<string, CharacterAppearanceState>>();
        var npcLooks = new NpcAppearanceService();
        looks.Add(new KeyValuePair<string, CharacterAppearanceState>("npc_minji", npcLooks.Get("npc_minji", NpcRole.Farmer)));
        var roles = new[] { NpcRole.Resident, NpcRole.Farmer, NpcRole.Cook, NpcRole.Mechanic, NpcRole.Medic, NpcRole.Guard };
        for (int i = 1; i < 12; ++i)
        {
            string id = "survivor_" + i.ToString("00");
            looks.Add(new KeyValuePair<string, CharacterAppearanceState>(id, NpcAppearanceService.Generate(id, roles[i % roles.Length])));
        }
        int spawned = 0;
        for (int i = 0; i < looks.Count; ++i)
        {
            int row = i / 6, col = i % 6;
            var pos = new Vector3(col * 1.75f, 0f, row * 2.2f);
            var view = set != null ? set.Spawn(looks[i].Value, root, pos, Quaternion.Euler(0f, 180f, 0f), looks[i].Key) : null;
            if (view != null) spawned++;
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log($"CHARACTER LINEUP BUILT {ScenePath} spawned={spawned}/{looks.Count} models={(set != null ? "ok" : "missing")}");
    }

    // Checks that need the real Unity models (the pure logic is covered by Checks/AppearanceTests.cs).
    [MenuItem("LeftBehind/Characters/Verify Character Appearance")]
    public static void Verify()
    {
        var fails = new List<string>();
        var set = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);
        if (set == null || set.femaleModel == null || set.maleModel == null)
        {
            Debug.LogError("VERIFY CHARACTER APPEARANCE FAIL: model set missing, run Setup Survivor Assets first");
            return;
        }
        foreach (var body in AppearanceCatalog.Bodies)
        {
            var model = set.ModelFor(body);
            var names = new HashSet<string>();
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) names.Add(r.gameObject.name);
            foreach (var hair in AppearanceCatalog.HairFor(body))
                if (!names.Contains(hair)) fails.Add($"{body}: hair mesh {hair} missing");
            foreach (var part in new[] { "Body", "Top_Tee", "Top_Jacket", "Bottom_Pants", "Bottom_Shorts", "Shoes_Sneakers" })
                if (!names.Contains(part)) fails.Add($"{body}: mesh {part} missing");
            var anim = model.GetComponent<Animator>();
            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) fails.Add($"{body}: humanoid avatar missing");
            else
            {
                // Unity humanoids must face +Z: toes in front of the ankle, in the model's own space.
                var probe = Object.Instantiate(model);
                var pa = probe.GetComponent<Animator>();
                var foot = pa.GetBoneTransform(HumanBodyBones.LeftFoot);
                var toes = pa.GetBoneTransform(HumanBodyBones.LeftToes);
                if (foot != null && toes != null)
                {
                    float dz = probe.transform.InverseTransformPoint(toes.position).z - probe.transform.InverseTransformPoint(foot.position).z;
                    Debug.Log($"{body}: toe-ankle dz={dz:F3} (positive = faces +Z)");
                    if (dz <= 0f) fails.Add($"{body}: model faces -Z");
                }
                Object.DestroyImmediate(probe);
            }
        }

        var tmp = new GameObject("VerifyAppearanceRoot");
        try
        {
            var look = new CharacterAppearanceState(AppearanceCatalog.Male, "Hair_Buzzed", "tee_shorts", "#A8775A",
                AppearanceCatalog.WaterBlue, AppearanceCatalog.DeepFoliage, "#2B2422");
            var view = set.Spawn(look, tmp.transform, Vector3.zero, Quaternion.identity);
            if (view == null) fails.Add("spawn returned null");
            else
            {
                if (!view.IsPartVisible("Top_Tee") || view.IsPartVisible("Top_Jacket")) fails.Add("tee/jacket switch");
                if (!view.IsPartVisible("Bottom_Shorts") || view.IsPartVisible("Bottom_Pants")) fails.Add("shorts/pants switch");
                if (!view.IsPartVisible("Hair_Buzzed") || view.IsPartVisible("Hair_Long")) fails.Add("hair switch");
                look.outfitId = "jacket_pants"; look.hairStyleId = "Hair_Long";
                view.Apply(look);
                if (!view.IsPartVisible("Top_Jacket") || view.IsPartVisible("Top_Tee")) fails.Add("re-apply outfit");
                if (!view.IsPartVisible("Hair_Long") || view.IsPartVisible("Hair_Buzzed")) fails.Add("re-apply hair");
                var top = view.GetComponentsInChildren<Renderer>(true);
                var block = new MaterialPropertyBlock();
                foreach (var r in top)
                {
                    if (r.gameObject.name != "Top_Jacket") continue;
                    r.GetPropertyBlock(block);
                    var c = block.GetColor("_BaseColor");
                    ColorUtility.TryParseHtmlString(AppearanceCatalog.WaterBlue, out var want);
                    if (Mathf.Abs(c.r - want.r) > 0.01f || Mathf.Abs(c.b - want.b) > 0.01f) fails.Add("top tint");
                }
                // legacy/free-form ids from older saves must still render
                view.Apply(CharacterAppearanceState.Default);
                if (!view.IsPartVisible("Top_Jacket") || !view.IsPartVisible("Hair_SimpleParted")) fails.Add("legacy default look");
            }
        }
        finally
        {
            Object.DestroyImmediate(tmp);
        }

        if (fails.Count == 0) Debug.Log("VERIFY CHARACTER APPEARANCE PASS: 2 bodies x parts present, humanoid avatars, part switching, re-apply, tint, legacy ids");
        else Debug.LogError("VERIFY CHARACTER APPEARANCE FAIL: " + string.Join("; ", fails));
    }
}
