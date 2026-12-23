using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Runtime;

// Debug: samples the shared jog clip on the 1-B heroine and the female survivor and renders front/side shots
// to <project>/Temp/heroine1b_pose.png, so model/animation facing can be compared without play mode.
public static class Heroine1BPoseShot
{
    [MenuItem("LeftBehind/Characters/Debug/Heroine 1B Pose Shot")]
    public static void Shot()
    {
        var set = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);
        var clips = AssetDatabase.LoadAllAssetsAtPath(SurvivorAssetSetup.UalFbx).OfType<AnimationClip>().ToList();
        var clip = clips.FirstOrDefault(c => c.name.EndsWith("|Jog_Fwd_Loop")) ?? clips.FirstOrDefault(c => c.name.EndsWith("|Walk_Loop"));
        if (set == null || set.protagonistModel == null || clip == null) { Debug.LogError("[PoseShot] missing set/model/clip"); return; }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var light = new GameObject("Sun").AddComponent<Light>(); light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(40, 150, 0);
        RenderSettings.ambientLight = Color.gray;

        var a = (GameObject)Object.Instantiate(set.protagonistModel); a.transform.position = new Vector3(-0.6f, 0, 0);
        var b = (GameObject)Object.Instantiate(set.femaleModel); b.transform.position = new Vector3(0.6f, 0, 0);
        var sbPos = new System.Text.StringBuilder();
        void LogBones(string tag)
        {
            foreach (var go in new[] { a, b })
            {
                var an = go.GetComponent<Animator>();
                if (an == null || !an.isHuman) { sbPos.AppendLine($"{tag} {go.name} no human animator"); continue; }
                string P(HumanBodyBones hb) { var t = an.GetBoneTransform(hb); return t == null ? "null" : (t.position - go.transform.position).ToString("F2"); }
                var smr0 = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.sharedMesh.vertexCount).First();
                var baked = new Mesh(); smr0.BakeMesh(baked, true);
                var vv = baked.vertices; float ymin = vv.Min(q => smr0.transform.TransformPoint(q).y);
                var feet = vv.Select(q => smr0.transform.TransformPoint(q)).Where(q => q.y < ymin + 0.05f).ToList();
                var lf = an.GetBoneTransform(HumanBodyBones.LeftFoot); var lt = an.GetBoneTransform(HumanBodyBones.LeftToes);
                var fwd = (lt.position - lf.position); fwd.y = 0; fwd.Normalize();
                float meshFwd = feet.Average(q => Vector3.Dot(q - (lf.position + an.GetBoneTransform(HumanBodyBones.RightFoot).position) * 0.5f, fwd));
                Object.DestroyImmediate(baked);
                sbPos.AppendLine($"{tag} {go.name} feet-mesh offset along toe dir {meshFwd:F3} (positive = mesh toes agree with bones)");
                sbPos.AppendLine($"{tag} {go.name} LUpLeg {P(HumanBodyBones.LeftUpperLeg)} LFoot {P(HumanBodyBones.LeftFoot)} LToes {P(HumanBodyBones.LeftToes)} LHand {P(HumanBodyBones.LeftHand)} Head {P(HumanBodyBones.Head)}");
            }
        }
        foreach (var go in new[] { a, b }) { var an0 = go.GetComponent<Animator>() ?? go.AddComponent<Animator>(); an0.Rebind(); }
        LogBones("rest");
        foreach (var go in new[] { a, b })
        {
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.sharedMesh.vertexCount).First();
            var m = smr.sharedMesh; var bp = m.bindposes; var bones = smr.bones;
            sbPos.AppendLine($"smr {go.name}/{smr.name} node rot {smr.transform.localEulerAngles} parent {smr.transform.parent.name} root {(smr.rootBone ? smr.rootBone.name : "null")} bounds {m.bounds.center:F2} {m.bounds.size:F2}");
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null || !(bones[i].name is "pelvis" or "thigh_l" or "ball_l" or "Head")) continue;
                var bindPos = bp[i].inverse.MultiplyPoint(Vector3.zero);
                var actual = smr.transform.InverseTransformPoint(bones[i].position);
                sbPos.AppendLine($"   {bones[i].name} bind(mesh space) {bindPos:F2} actual(mesh space) {actual:F2}");
            }
        }
        RenderPair(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "heroine1b_rest.png")));
        foreach (var go in new[] { a, b })
        {
            var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            anim.applyRootMotion = false;
            clip.SampleAnimation(go, clip.length * 0.25f);
        }
        LogBones("jog");

        RenderPair(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "heroine1b_pose.png")));
        WriteInfo(set, clip, sbPos);
    }

    private static void RenderPair(string path)
    {
        var camGo = new GameObject("Cam"); var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 1.0f; cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.85f, 0.85f, 0.85f);
        var rt = new RenderTexture(800, 600, 24);
        var outTex = new Texture2D(1600, 600, TextureFormat.RGB24, false);
        // left: camera in front (+Z looking -Z); right: from the character's right side (+X looking -X)
        var views = new[] { (new Vector3(0, 0.9f, 5), Quaternion.Euler(0, 180, 0)), (new Vector3(5, 0.9f, 0), Quaternion.Euler(0, -90, 0)) };
        for (int i = 0; i < 2; i++)
        {
            cam.transform.SetPositionAndRotation(views[i].Item1, views[i].Item2);
            cam.orthographicSize = i == 0 ? 1.0f : 1.0f;
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            outTex.ReadPixels(new Rect(0, 0, 800, 600), i * 800, 0);
        }
        outTex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(path, outTex.EncodeToPNG());
        Object.DestroyImmediate(camGo);
    }

    private static void WriteInfo(SurvivorModelSet set, AnimationClip clip, System.Text.StringBuilder sbPos)
    {
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "heroine1b_pose.png"));
        var sb = new System.Text.StringBuilder();
        foreach (var (label, model) in new[] { ("heroine", set.protagonistModel), ("survivor", set.femaleModel) })
        {
            var av = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(model)).OfType<Avatar>().FirstOrDefault();
            sb.AppendLine($"== {label} avatar {(av != null ? av.name : "null")}");
            if (av == null) continue;
            foreach (var h in av.humanDescription.human)
                if (h.humanName is "Hips" or "Spine" or "Chest" or "UpperChest" or "Neck" or "Head" or "LeftUpperLeg" or "RightUpperLeg" or "LeftFoot" or "LeftToes" or "LeftUpperArm" or "RightUpperArm" or "LeftShoulder")
                    sb.AppendLine($"{h.humanName}={h.boneName}");
            foreach (var sk in av.humanDescription.skeleton)
                if (sk.name is "root" or "pelvis" or "thigh_l" or "thigh_r" or "Armature" || sk.name.StartsWith("CH_") || sk.name.StartsWith("LB_"))
                    sb.AppendLine($"  skel {sk.name} pos {sk.position} rot {sk.rotation.eulerAngles}");
        }
        File.WriteAllText(Path.ChangeExtension(path, ".txt"), sbPos.ToString() + sb.ToString());
        Debug.Log("[PoseShot] wrote " + path + " clip " + clip.name);
    }
}
