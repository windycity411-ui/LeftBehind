using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using LeftBehind.Runtime;

// Rebuilds the shared locomotion blend tree in place (keeps the controller GUID) as idle / walk / jog / sprint
// with thresholds equal to each clip's own ground speed (humanoid units). PlayerAdapter feeds the real speed
// divided by Animator.humanScale and speeds playback up past the fastest clip, so feet stop sliding ("skating").
public static class LocomotionBlendSetup
{
    [MenuItem("LeftBehind/Characters/Update Locomotion (Sprint + Speed Match)")]
    public static void Menu()
    {
        var report = Apply();
        Debug.Log("[Locomotion] " + report);
        EditorUtility.DisplayDialog("Locomotion", report, "OK");
    }

    // Fallbacks (m/s at human scale 1) for in-place clips that carry no root motion.
    private static readonly Dictionary<string, float> Fallback = new Dictionary<string, float>
    {
        { "walk_loop", 1.4f }, { "jog_fwd_loop", 3.3f }, { "sprint_loop", 5.6f }
    };

    // In-place loops carry no root motion: estimate ground speed from how fast the planted (lowest) foot moves
    // backwards relative to the body, sampled on the female survivor and divided by its human scale.
    public static float MeasureFootSpeed(AnimationClip clip)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SurvivorAssetSetup.FemaleFbx);
        if (prefab == null || clip == null) return 0f;
        var go = Object.Instantiate(prefab);
        try
        {
            var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            an.Rebind();
            if (!an.isHuman) return 0f;
            var lf = an.GetBoneTransform(HumanBodyBones.LeftFoot); var rf = an.GetBoneTransform(HumanBodyBones.RightFoot);
            var hips = an.GetBoneTransform(HumanBodyBones.Hips);
            const int N = 60;
            float sum = 0f; int n = 0;
            Vector3 prevL = Vector3.zero, prevR = Vector3.zero; bool has = false;
            for (int i = 0; i <= N; i++)
            {
                clip.SampleAnimation(go, clip.length * i / N);
                Vector3 l = lf.position - hips.position, r = rf.position - hips.position;
                l.y = lf.position.y; r.y = rf.position.y;
                if (has)
                {
                    float dt = clip.length / N;
                    // planted foot = lower one; its horizontal speed relative to the hips is the ground speed
                    Vector3 d = (l.y < r.y ? l - prevL : r - prevR); d.y = 0f;
                    sum += d.magnitude / dt; n++;
                }
                prevL = l; prevR = r; has = true;
            }
            float scale = Mathf.Max(0.3f, an.humanScale);
            return n > 0 ? (sum / n) / scale : 0f;
        }
        finally { Object.DestroyImmediate(go); }
    }

    public static string Apply()
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(SurvivorAssetSetup.ControllerPath);
        if (ctrl == null) return "missing controller (run Setup Survivor Assets first)";
        var clips = AssetDatabase.LoadAllAssetsAtPath(SurvivorAssetSetup.UalFbx).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToList();
        AnimationClip Pick(string shortName) => clips.FirstOrDefault(c =>
        {
            var n = c.name.ToLowerInvariant(); int i = n.LastIndexOf('|');
            return (i >= 0 ? n.Substring(i + 1) : n) == shortName;
        });
        var idle = Pick("idle_loop");
        var parts = new List<(string key, AnimationClip clip)>
            { ("walk_loop", Pick("walk_loop")), ("jog_fwd_loop", Pick("jog_fwd_loop")), ("sprint_loop", Pick("sprint_loop")) };

        BlendTree tree = null;
        foreach (var st in ctrl.layers[0].stateMachine.states)
            if (st.state.motion is BlendTree bt && bt.blendParameter == "Speed") { tree = bt; break; }
        if (tree == null) return "no Speed blend tree in " + SurvivorAssetSetup.ControllerPath;

        var children = new List<ChildMotion>();
        if (idle != null) children.Add(new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f });
        var log = new List<string>();
        float last = 0f;
        foreach (var (key, clip) in parts)
        {
            if (clip == null) { log.Add(key + " missing"); continue; }
            var avg = clip.averageSpeed;
            float v = new Vector2(avg.x, avg.z).magnitude;
            string src = "clip";
            if (v < 0.2f) { v = MeasureFootSpeed(clip); src = "feet"; }
            if (v < 0.2f) { v = Fallback[key]; src = "fallback"; }
            if (v <= last + 0.1f) v = last + 0.5f; // keep thresholds increasing
            last = v;
            children.Add(new ChildMotion { motion = clip, threshold = v, timeScale = 1f });
            log.Add($"{key} {v:0.00}({src})");
        }
        tree.useAutomaticThresholds = false;
        tree.children = children.ToArray();
        EditorUtility.SetDirty(tree);
        EditorUtility.SetDirty(ctrl);

        var set = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);
        if (set != null) { set.locomotionTopSpeed = last; EditorUtility.SetDirty(set); }
        AssetDatabase.SaveAssets();
        string scaleNote = "";
        if (set != null && set.protagonistModel != null)
        {
            var go = Object.Instantiate(set.protagonistModel);
            var an = go.GetComponent<Animator>(); if (an != null) an.Rebind();
            float hs = an != null && an.isHuman ? an.humanScale : 1f;
            Object.DestroyImmediate(go);
            string Play(float mps) { float p = mps / Mathf.Max(0.3f, hs); return p > last ? $"x{p / last:0.00}" : "x1"; }
            scaleNote = $"; 1-B humanScale {hs:0.00}, run 6.75m/s {Play(6.75f)}, walk 4.5m/s {Play(4.5f)}";
        }
        return $"blend: idle 0, {string.Join(", ", log)}; top {last:0.00}" + (set != null ? " (model set updated)" : " (model set missing)") + scaleNote;
    }
}
