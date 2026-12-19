using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Runtime;

public static class CreateU2Scene
{
    public const string ScenePath = "Assets/Scenes/U2_Playtest.unity";
    private const string ArmaturePath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Models/Armature.fbx";
    private const string ControllerPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";

    [MenuItem("LeftBehind/Build U2 Playtest Scene")]
    public static void Build()
    {
        BuildInternal(includeStarterCharacter: false);
    }

    [MenuItem("LeftBehind/Build U2 Playtest Scene (With Starter Assets)")]
    public static void BuildWithStarterAssets()
    {
        BuildInternal(includeStarterCharacter: true);
    }

    private static void BuildInternal(bool includeStarterCharacter)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var session = U2SceneBuilder.BuildPlaytestObjects(seedStarterData: false);

        if (includeStarterCharacter)
            AttachStarterCharacter(session);

        string dir = Path.GetDirectoryName(ScenePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new Exception("Failed to save scene: " + ScenePath);

        AssetDatabase.Refresh();
        Debug.Log("U2 SCENE BUILT " + ScenePath + (includeStarterCharacter ? " [StarterAssets]" : " [Capsule]") + " " + Application.unityVersion);
    }

    private static void AttachStarterCharacter(GameSession session)
    {
        var playerGo = GameObject.Find("Player");
        if (playerGo == null)
            return;

        var armaturePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArmaturePath);
        if (armaturePrefab == null)
            return;

        // Place feet on ground and hide temporary capsule mesh.
        playerGo.transform.position = Vector3.zero;
        var capsuleRenderer = playerGo.GetComponent<MeshRenderer>();
        if (capsuleRenderer != null)
            capsuleRenderer.enabled = false;

        var model = PrefabUtility.InstantiatePrefab(armaturePrefab) as GameObject;
        if (model == null)
            model = UnityEngine.Object.Instantiate(armaturePrefab);

        model.name = "CharacterModel";
        model.transform.SetParent(playerGo.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        var animator = model.GetComponent<Animator>();
        if (animator == null)
            animator = model.AddComponent<Animator>();

        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (controller != null)
            animator.runtimeAnimatorController = controller;

        animator.applyRootMotion = false;

        var adapter = playerGo.GetComponent<PlayerAdapter>();
        if (adapter != null)
            adapter.characterAnimator = animator;

        // Re-frame camera cleanly behind the character.
        var cam = playerGo.GetComponentInChildren<Camera>();
        if (cam != null)
        {
            cam.transform.localPosition = new Vector3(0f, 2.0f, -4.2f);
            cam.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
        }
    }
}
