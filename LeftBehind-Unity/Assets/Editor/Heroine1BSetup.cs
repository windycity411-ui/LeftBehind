using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using LeftBehind.Runtime;

// 1-B heroine (protagonist) import: Hunyuan3D-2mv mesh from the 1-B turnaround, projected texture, Quaternius bones.
// Source pipeline: Tools/Blender/heroine1b/. Run after "Setup Survivor Assets" (needs the shared controller/model set).
public static class Heroine1BSetup
{
    public const string Root = "Assets/Art/Characters/Heroine1B";
    public const string Fbx = Root + "/CH_Heroine1B.fbx";
    public const string Albedo = Root + "/CH_Heroine1B_albedo.png";
    public const string MatPath = Root + "/M_Heroine1B.mat";

    [MenuItem("LeftBehind/Characters/Setup Heroine 1B (Protagonist)")]
    public static void SetupMenu()
    {
        var report = Setup();
        Debug.Log("[Heroine1B] " + report);
        EditorUtility.DisplayDialog("Heroine 1B", report, "OK");
    }

    public static string Setup()
    {
        var tex = AssetImporter.GetAtPath(Albedo) as TextureImporter;
        if (tex != null)
        {
            tex.sRGBTexture = true;
            tex.mipmapEnabled = true;
            tex.maxTextureSize = 2048;
            tex.SaveAndReimport();
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        var toon = Shader.Find("LeftBehind/Toon") ?? AssetDatabase.LoadAssetAtPath<Shader>(SurvivorAssetSetup.ToonShaderPath);
        var shader = toon != null && toon.isSupported ? toon : SurvivorAssetSetup.LitShader();
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MatPath);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", 0.0018f);
        }
        else if (mat.shader != shader && !(toon != null && mat.shader == toon)) mat.shader = shader;
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Albedo);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(mat);

        var importer = AssetImporter.GetAtPath(Fbx) as ModelImporter;
        if (importer == null) return "missing " + Fbx;
        // Drop any stored human description (skeleton/rest pose from an earlier export) so the avatar is rebuilt
        // from the current FBX.
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        importer.humanDescription = new HumanDescription();
        importer.SaveAndReimport();
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.importBlendShapes = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.SaveAndReimport();
        foreach (var n in AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Material>().Select(m => m.name).Distinct())
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), mat);
        importer.SaveAndReimport();

        // Unity's auto-mapper picks the floor-level "root" bone as Hips on this rig, which turns the upper body
        // around in every clip. Copy the survivor's bone mapping (same Quaternius names, Hips = pelvis) instead.
        string mapNote = "auto map";
        var survImporter = AssetImporter.GetAtPath(SurvivorAssetSetup.FemaleFbx) as ModelImporter;
        if (survImporter != null && survImporter.humanDescription.human != null && survImporter.humanDescription.human.Length > 0)
        {
            var hd = importer.humanDescription;
            var names = (hd.skeleton ?? new SkeletonBone[0]).Select(sb => sb.name).ToHashSet();
            if (names.Count == 0) names = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx).GetComponentsInChildren<Transform>(true).Select(t => t.name).ToHashSet();
            hd.human = survImporter.humanDescription.human.Where(h => names.Contains(h.boneName)).ToArray();
            importer.humanDescription = hd;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            var hips = importer.humanDescription.human.FirstOrDefault(h => h.humanName == "Hips").boneName;
            mapNote = $"survivor map ({hd.human.Length} bones, Hips={hips})";
        }

        var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
        bool human = avatar != null && avatar.isHuman && avatar.isValid;

        var set = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);
        string setNote;
        if (set != null)
        {
            set.protagonistModel = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            EditorUtility.SetDirty(set);
            setNote = "model set: protagonist assigned";
        }
        else setNote = "model set missing (run Setup Survivor Assets first)";
        AssetDatabase.SaveAssets();
        return $"avatar {(human ? "human" : "INVALID")}, {mapNote}, shader {mat.shader.name}, {setNote}, facing {CheckFacing()}";
    }

    // Unity humanoids must face +Z: toes should be in front of the ankles.
    public static string CheckFacing()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        if (prefab == null) return "no model";
        var go = Object.Instantiate(prefab);
        try
        {
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman) return "no humanoid";
            string footName = null, toeName = null;
            foreach (var hb in avatar.humanDescription.human)
            {
                if (hb.humanName == "LeftFoot") footName = hb.boneName;
                if (hb.humanName == "LeftToes") toeName = hb.boneName;
            }
            var all = go.GetComponentsInChildren<Transform>();
            var foot = all.FirstOrDefault(t => t.name == footName);
            var toe = toeName != null ? all.FirstOrDefault(t => t.name == toeName) : null;
            if (toe == null && foot != null && foot.childCount > 0) toe = foot.GetChild(0); // ball_l when Toes is unmapped
            if (foot == null || toe == null) return $"no foot bones ({footName}/{toeName})";
            float dz = toe.position.z - foot.position.z;
            return dz > 0 ? $"+Z ok (dz {dz:0.000})" : $"WRONG (dz {dz:0.000})";
        }
        finally { Object.DestroyImmediate(go); }
    }
}
