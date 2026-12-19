using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Runtime;

public static class StarterCharacterUtility
{
    public const string ArmaturePath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Models/Armature.fbx";
    public const string ControllerPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";

    public static bool AttachIfAvailable(GameObject playerGo, bool preservePosition = false)
    {
        if (playerGo == null)
            return false;

        var armaturePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArmaturePath);
        if (armaturePrefab == null)
            return false;

        // Avoid duplicate character models if already attached.
        var existing = playerGo.transform.Find("CharacterModel");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        if (!preservePosition)
            playerGo.transform.position = Vector3.zero;
        var capsuleRenderer = playerGo.GetComponent<MeshRenderer>();
        if (capsuleRenderer != null)
            capsuleRenderer.enabled = false;

        var model = PrefabUtility.InstantiatePrefab(armaturePrefab) as GameObject;
        if (model == null)
            model = Object.Instantiate(armaturePrefab);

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

        var cam = playerGo.GetComponentInChildren<Camera>();
        if (cam != null)
        {
            cam.transform.localPosition = new Vector3(0f, 2.0f, -4.2f);
            cam.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
        }

        return true;
    }

    [MenuItem("LeftBehind/Attach Starter Character to Current Scene")]
    public static void AttachToCurrentScene()
    {
        var playerGo = GameObject.Find("Player");
        if (playerGo == null)
        {
            Debug.LogWarning("No 'Player' GameObject found in the active scene.");
            return;
        }

        if (AttachIfAvailable(playerGo, preservePosition: true))
        {
            EditorSceneManager.MarkSceneDirty(playerGo.scene);
            Debug.Log("Starter character attached to Player in " + playerGo.scene.path);
        }
        else
        {
            Debug.LogWarning("Starter Assets Armature not found at: " + ArmaturePath);
        }
    }
}
