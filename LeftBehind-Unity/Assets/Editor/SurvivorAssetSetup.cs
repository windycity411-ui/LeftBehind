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
        var skinF = MakeCharacter("M_LB_Skin_Female", TexDir + "/T_LB_Body_Female_Gray.png");
        var skinM = MakeCharacter("M_LB_Skin_Male", TexDir + "/T_LB_Body_Male_Gray.png");
        var hair1 = MakeCharacter("M_LB_Hair_1", TexDir + "/T_LB_Hair_1_Gray.png");
        var hair2 = MakeCharacter("M_LB_Hair_2", TexDir + "/T_LB_Hair_2_Gray.png");
        var eyes = MakeCharacter("M_LB_Eyes", TexDir + "/T_Eye_Brown.png", outline: 0f);
        var cloth = MakeCharacter("M_LB_Cloth", null);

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
        anim += "; " + LocomotionBlendSetup.Apply();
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

    public const string ToonShaderPath = "Assets/Art/Shaders/LB_Toon.shader";

    // Character materials use the LeftBehind toon shader (falls back to URP Lit if it is missing or fails to compile).
    // Materials that already use the toon shader keep their tuned values (e.g. Dex's 202 V4 tuning); only the
    // texture is re-linked. New or converted materials get the shader defaults plus the given outline width.
    public static Material MakeCharacter(string name, string texPath, float outline = 0.0022f)
    {
        string path = MatDir + "/" + name + ".mat";
        var toon = Shader.Find("LeftBehind/Toon") ?? AssetDatabase.LoadAssetAtPath<Shader>(ToonShaderPath);
        var tex = texPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(texPath) : null;
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null && toon != null && existing.shader == toon)
        {
            existing.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        var mat = MakeLit(name, texPath);
        if (toon != null && toon.isSupported)
        {
            mat.shader = toon;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_OutlineWidth", outline);
            EditorUtility.SetDirty(mat);
        }
        return mat;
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

        AnimationClip run = PickClip(clips, "jog_fwd_loop", "jog") ?? PickClip(clips, "sprint_loop", "run");

        // One 1D blend tree on Speed (PlayerAdapter sends 0 idle / 2 walk / 6 run; NPCs stay at 0).
        AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        // PlayerAdapter also sets these (Starter Assets names); declare them so it doesn't log missing-parameter warnings.
        ctrl.AddParameter("MotionSpeed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("FreeFall", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;
        var locomotion = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        if (idle != null) tree.AddChild(idle, 0f);
        if (walk != null) tree.AddChild(walk, 2f);
        if (run != null) tree.AddChild(run, 6f);
        sm.defaultState = locomotion;
        AssetDatabase.SaveAssets();
        report = ual == null
            ? "no UAL (" + UalFbx + " missing, models stay in bind pose)"
            : $"clips {clips.Count}, idle={(idle != null ? idle.name : "none")}, walk={(walk != null ? walk.name : "none")}, run={(run != null ? run.name : "none")}";
        return ctrl;
    }
}
