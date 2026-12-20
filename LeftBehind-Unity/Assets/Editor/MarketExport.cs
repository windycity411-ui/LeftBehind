using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using LeftBehind.Runtime;
using System.Linq;
public static class MarketExport {
 public static void Build(){
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 var host=new GameObject("LeftBehind City");
 var session=host.AddComponent<GameSession>();session.mapName="Market_Study_01";session.seedStarterDataOnNewGame=false;
 var go=GameObject.CreatePrimitive(PrimitiveType.Capsule);go.name="Player";
 go.transform.position=new Vector3(-13.1836f,0,-30.7617f);
 var pc=go.AddComponent<PlayerAdapter>();pc.session=session;
 var cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.transform.SetParent(go.transform,false);
 cam.nearClipPlane=.07f;cam.farClipPlane=1100;cam.fieldOfView=54;
 if(!StarterCharacterUtility.AttachIfAvailable(go,true))throw new System.Exception("Armature");
 var city=host.AddComponent<MarketStudy>();city.plan=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/footprints.txt");city.player=pc;city.cam=cam;
 foreach(var guid in AssetDatabase.FindAssets("t:Model",new[]{"Assets/Market"})){if(AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is ModelImporter imp && !imp.isReadable){imp.isReadable=true;imp.SaveAndReimport();}} city.parts=AssetDatabase.FindAssets("t:Model",new[]{"Assets/Market"}).Select(id=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
 city.tex=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Market"}).Select(id=>AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
 city.map=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/World/village_map_ground.jpg");
 city.lit=Shader.Find("Universal Render Pipeline/Lit");city.flat=Shader.Find("Unlit/Texture");
 var path="Assets/Scenes/MarketStudy.unity";EditorSceneManager.SaveScene(scene,path);
 PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{UnityEngine.Rendering.GraphicsDeviceType.Direct3D11});PlayerSettings.companyName="LBStudio";PlayerSettings.productName="LeftBehind City";PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;
 PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
 var rep=BuildPipeline.BuildPlayer(new[]{path},"../Preview/LeftBehindCity.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
 Debug.Log("MARKET BUILD "+rep.summary.result);if(rep.summary.result!=BuildResult.Succeeded)throw new System.Exception("build failed");
 }
}


