using UnityEditor;
using UnityEditor.SceneManagement;

// One-click scene openers (also usable from automation that can only reach the menu bar).
public static class SceneShortcuts
{
    [MenuItem("LeftBehind/Scenes/Open 202 Garden Lane")]
    public static void OpenGardenLane() => Open("Assets/Scenes/LB_202_GardenLane.unity");

    [MenuItem("LeftBehind/Scenes/Open Bongdam Blockout (202 V4)")]
    public static void OpenBongdam() => Open("Assets/Scenes/LB_Bongdam_Blockout.unity");

    [MenuItem("LeftBehind/Scenes/Open Character Lineup")]
    public static void OpenLineup() => Open("Assets/Scenes/LB_Character_Lineup.unity");

    private static void Open(string path)
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }
}
