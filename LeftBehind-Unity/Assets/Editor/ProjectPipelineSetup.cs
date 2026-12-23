using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// ProjectSettings are not in git, so a fresh checkout opens with the built-in pipeline and every URP Lit material
// (all our generated scenes and the survivor characters) renders magenta. This assigns a URP asset if none is set.
public static class ProjectPipelineSetup
{
    public const string Dir = "Assets/Settings";
    public const string RendererPath = Dir + "/LB_URP_Renderer.asset";
    public const string PipelinePath = Dir + "/LB_URP.asset";

    [MenuItem("LeftBehind/Project/Ensure URP Pipeline")]
    public static void EnsureMenu()
    {
        Debug.Log("URP PIPELINE " + Ensure());
    }

    public static string Ensure()
    {
        if (GraphicsSettings.defaultRenderPipeline != null)
            return "already set: " + AssetDatabase.GetAssetPath(GraphicsSettings.defaultRenderPipeline);

        if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();

        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.supportsHDR = true;
            pipeline.shadowDistance = 60f;
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }

        GraphicsSettings.defaultRenderPipeline = pipeline;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; ++i)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = null; // use the default (graphics settings) pipeline
        }
        QualitySettings.SetQualityLevel(current, false);
        AssetDatabase.SaveAssets();
        return "assigned " + PipelinePath;
    }
}
