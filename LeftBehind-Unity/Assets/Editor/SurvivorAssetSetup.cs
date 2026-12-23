using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using LeftBehind.Runtime;

// Sets up the modular survivor models (Quaternius Universal Base Characters CC0 + outfits built in Blender):
// Humanoid import, shared URP materials (tinted per renderer at runtime), idle/walk animator from the
// Universal Animation Library (CC0, local-only under Assets/ThirdParty), and the SurvivorModelSet asset.
public static class SurvivorAssetSetup
{
    public const string Root = "Assets/Art/Characters/Survivor";
    public const string TexDir = Root + "/Textures";
    public const string MatDir = Root + "/Materials";
    public const string FemaleFbx = Root + "/LB_Survivor_Female.fbx";
    public const string MaleFbx = Root + "/LB_Survivor_Male.fbx";
    public const string ControllerPath = Root + "/LB_Survivor.controller";
    public const string ModelSetPath = "Assets/Art/Characters/LB_SurvivorModelSet.asset";
    public const string UalFbx = "Assets/ThirdParty/Quaternius/UniversalAnimationLibrary/UAL1_Standard.fbx";

    [MenuItem("LeftBehind/Characters/Setup Survivor Assets")]
    public static void SetupMenu()
    {
        var report = Setup();
        Debug.Log("SURVIVOR SETUP " + report);
    }

    public static string Setup()
    {
        EnsureDir(MatDir);
        var skinF = MakeLit("M_LB_Skin_Female", TexDir + "/T_LB_Body_Female_Gray.png");
        var skinM = MakeLit("M_LB_Skin_Male", TexDir + "/T_LB_Body_Male_Gray.png");
        var hair1 = MakeLit("M_LB_Hair_1", TexDir + "/T_LB_Hair_1_Gray.png");
        var hair2 = MakeLit("M_LB_Hair_2", TexDir + "/T_LB_Hair_2_Gray.png");
        var eyes = MakeLit("M_LB_Eyes", TexDir + "/T_Eye_Brown.png", 0.6f);
        var cloth = MakeLit("M_LB_Cloth", null);

        string f = ConfigureModel(FemaleFbx, skinF, hair1, hair2, eyes, cloth);
        string m = ConfigureModel(MaleFbx, skinM, hair1, hair2, eyes, cloth);
        var controller = BuildController(out string anim);

        var set = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(ModelSetPath);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<SurvivorModelSet>();
            AssetDatabase.CreateAsset(set, ModelSetPath);
        }
        set.femaleModel = AssetDatabase.LoadAssetAtPath<GameObject>(FemaleFbx);
        set.maleModel = AssetDatabase.LoadAssetAtPath<GameObject>(MaleFbx);
        set.animator = controller;
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        return $"female={f} male={m} animator={anim} set={(set.femaleModel != null && set.maleModel != null ? "ok" : "MISSING MODELS")}";
    }

    private static void EnsureDir(string dir)
    {
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
    }

    // Shader.Find can miss URP Lit in editor scripts before the shader is loaded; fall back to the package asset.
    public static Shader LitShader()
    {
        return Shader.Find("Universal Render Pipeline/Lit")
            ?? AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader")
            ?? Shader.Find("Standard");
    }

    public static Material MakeLit(string name, string texPath, float smoothness = 0.15f)
    {
        string path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = LitShader();
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        var tex = texPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(texPath) : null;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static string ConfigureModel(string path, Material skin, Material hair1, Material hair2, Material eyes, Material cloth)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return "missing " + path;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.importBlendShapes = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.SaveAndReimport();

        // Remap every embedded FBX material by name prefix to our shared materials.
        var names = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Select(x => x.name).Distinct().ToList();
        int mapped = 0;
        foreach (var n in names)
        {
            Material target = null;
            if (n.StartsWith("MI_Superhero")) target = skin;
            else if (n.StartsWith("MI_Hair_1")) target = hair1;
            else if (n.StartsWith("MI_Hair_2")) target = hair2;
            else if (n.StartsWith("MI_Eyes")) target = eyes;
            else if (n.StartsWith("MI_Cloth") || n.StartsWith("MI_Shoes")) target = cloth;
            if (target == null) continue;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), target);
            mapped++;
        }
        importer.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        return $"{Path.GetFileNameWithoutExtension(path)}(mats {mapped}/{names.Count}, avatar {(avatar != null && avatar.isHuman && avatar.isValid ? "human" : "INVALID")})";
    }

    // UAL clips are named like "Armature|Idle_Loop"; match on the part after '|' so "Swim_Idle_Loop" etc. don't win.
    private static AnimationClip PickClip(List<AnimationClip> clips, string preferred, string fallback)
    {
        string Short(AnimationClip c) { var n = c.name.ToLowerInvariant(); int i = n.LastIndexOf('|'); return i >= 0 ? n.Substring(i + 1) : n; }
        return clips.FirstOrDefault(c => Short(c) == preferred)
            ?? clips.FirstOrDefault(c => Short(c).StartsWith(fallback))
            ?? clips.FirstOrDefault(c => Short(c).Contains(fallback));
    }

    private static AnimatorController BuildController(out string report)
    {
        var clips = new List<AnimationClip>();
        var ual = AssetImporter.GetAtPath(UalFbx) as ModelImporter;
        if (ual != null)
        {
            ual.animationType = ModelImporterAnimationType.Human;
            ual.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            var defs = ual.defaultClipAnimations;
            foreach (var c in defs)
            {
                string n = c.name.ToLowerInvariant();
                c.loopTime = n.Contains("idle") || n.Contains("walk") || n.Contains("run") || n.Contains("loop");
            }
            ual.clipAnimations = defs;
            ual.SaveAndReimport();
            clips = AssetDatabase.LoadAllAssetsAtPath(UalFbx).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToList();
        }
        AnimationClip idle = PickClip(clips, "idle_loop", "idle");
        AnimationClip walk = PickClip(clips, "walk_loop", "walk");

        AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle");
        sIdle.motion = idle;
        sm.defaultState = sIdle;
        if (walk != null)
        {
            var sWalk = sm.AddState("Walk");
            sWalk.motion = walk;
            var t1 = sIdle.AddTransition(sWalk); t1.hasExitTime = false; t1.duration = 0.15f;
            t1.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            var t2 = sWalk.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0.15f;
            t2.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        }
        AssetDatabase.SaveAssets();
        report = ual == null
            ? "no UAL (" + UalFbx + " missing, models stay in bind pose)"
            : $"clips {clips.Count}, idle={(idle != null ? idle.name : "none")}, walk={(walk != null ? walk.name : "none")}";
        return ctrl;
    }
}
