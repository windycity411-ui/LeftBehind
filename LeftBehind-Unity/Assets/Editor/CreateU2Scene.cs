using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Runtime;

public static class CreateU2Scene
{
    public const string ScenePath = "Assets/Scenes/U2_Playtest.unity";

    [MenuItem("LeftBehind/Build U2 Playtest Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        U2SceneBuilder.BuildPlaytestObjects(seedStarterData: false);

        string dir = Path.GetDirectoryName(ScenePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new Exception("Failed to save scene: " + ScenePath);

        AssetDatabase.Refresh();
        Debug.Log("U2 SCENE BUILT " + ScenePath + " " + Application.unityVersion);
    }
}
