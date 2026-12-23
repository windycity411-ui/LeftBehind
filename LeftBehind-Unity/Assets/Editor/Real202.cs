using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;

public static class Real202 {
 const string dir="Assets/Art/202_";
 static void Pipeline(){
 var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ProjectPipelineSetup.RendererPath);
 var ao=renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
 if(!ao){
 ao=ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();ao.name="202 Ambient Occlusion";
 AssetDatabase.AddObjectToAsset(ao,renderer);renderer.rendererFeatures.Add(ao);}
 var opts=new SerializedObject(ao);var s=opts.FindProperty("m_Settings");
 s.FindPropertyRelative("Intensity").floatValue=2.2f;s.FindPropertyRelative("Radius").floatValue=.19f;
 s.FindPropertyRelative("Downsample").boolValue=true;s.FindPropertyRelative("DirectLightingStrength").floatValue=.32f;
 s.FindPropertyRelative("AOMethod").intValue=1;
 opts.ApplyModifiedPropertiesWithoutUndo();ao.SetActive(true);
 var ro=new SerializedObject(renderer);
 ro.FindProperty("postProcessData").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Object>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
 ro.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(renderer);EditorUtility.SetDirty(ao);AssetDatabase.SaveAssets();
 }
 static Texture2D Save(Texture2D t,string path,bool normal){
 File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
 var importer=(TextureImporter)AssetImporter.GetAtPath(path);
 if(normal)importer.textureType=TextureImporterType.NormalMap;
 importer.sRGBTexture=false;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.anisoLevel=4;importer.SaveAndReimport();
 return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
 static void Surface(string kind,float smooth,float power){
 int n=512;
 var src=new Texture2D(2,2);src.LoadImage(File.ReadAllBytes(dir+kind+".png"));var px=src.GetPixels32();
 var nm=new Texture2D(n,n,TextureFormat.RGBA32,false,true);var mask=new Texture2D(n,n,TextureFormat.RGBA32,false,true);
 var heights=new float[n*n];bool oak=kind=="oak";
 for(int y=0;y<n;y++)for(int x=0;x<n;x++){
 int i=x+y*n;float u=x/512f,v=y/512f;
 heights[i]=px[i].r/255f+.13f*Mathf.PerlinNoise(u*(oak?7:97),v*139)+.048f*Mathf.PerlinNoise(u*211,v*224);}
 for(int y=0;y<n;y++)for(int x=0;x<n;x++){
 int i=x+y*n;
 float dx=heights[y*n+(x+511)%n]-heights[y*n+(x+1)%n];
 float dy=heights[((y+511)%n)*n+x]-heights[((y+1)%n)*n+x];
 Vector3 a=new Vector3(dx*power,dy*power,1).normalized;
 nm.SetPixel(x,y,new Color(.5f+a.x*.5f,.5f+a.y*.5f,.5f+a.z*.5f,1));
 float h=px[i].r/255f;
 mask.SetPixel(x,y,new Color(kind=="metal"?.23f:0,Mathf.Lerp(.65f,1,h),0,Mathf.Clamp01(smooth+(h-.85f)*.58f+.09f*Mathf.PerlinNoise(x*.045f,y*.045f))));}
 Object.DestroyImmediate(src);nm.Apply();mask.Apply();
 var normal=Save(nm,dir+kind+"_N.png",true);var packed=Save(mask,dir+kind+"_M.png",false);
 var diffuse=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+kind+".png");
 var materials=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Select(r=>r.sharedMaterial).Where(m=>m&&m.mainTexture==diffuse).Distinct().ToArray();
 foreach(var m in materials){
 m.SetTexture("_BumpMap",normal);m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",1);
 m.SetTexture("_MetallicGlossMap",packed);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",1);
 m.SetTexture("_OcclusionMap",packed);m.EnableKeyword("_OCCLUSIONMAP");
 }
 Debug.Log("SURFACE "+kind+" "+materials.Length);}
 static void Windows(Transform root){
 var rear=root.Find("Floor_2F/Wall_North");
 var mat=rear.GetComponent<Renderer>().sharedMaterial;rear.GetComponent<Renderer>().enabled=false;
 var interior=root.GetComponent<Facade202>().glass.transform;
 void Part(Transform parent,string name,Vector3 p,Vector3 size,Material m){
 var g=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(g.GetComponent<Collider>());g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;}
 void Back(float x,float y,float w,float h){Part(interior,"Plaster reveal",new Vector3(x,y,4),new Vector3(w,h,.25f),mat);}
 Back(-3,1.5f,2,3);Back(5.85f,1.5f,6.7f,3);Back(.25f,.48f,4.5f,.96f);Back(.25f,2.88f,4.5f,.24f);
 var glass=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="202 insulating glass",color=new Color(.34f,.51f,.57f,.19f)};
 glass.SetFloat("_Surface",1);glass.SetFloat("_Blend",1);glass.SetFloat("_Smoothness",.81f);glass.SetFloat("_SrcBlend",1);glass.SetFloat("_DstBlend",10);glass.SetFloat("_ZWrite",0);
 glass.SetOverrideTag("RenderType","Transparent");glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");glass.renderQueue=3000;glass.SetShaderPassEnabled("ShadowCaster",false);
 foreach(var r in interior.GetComponentsInChildren<MeshRenderer>()){
 if(r.name=="Sky")r.enabled=false;
 if(r.name=="Window casing"){
 var p=r.transform.localPosition;r.enabled=false;
 for(int i=-1;i<=1;i++)Part(interior,"Mullion",p+Vector3.right*i*1.066f,new Vector3(.067f,1.83f,.16f),r.sharedMaterial);
 for(int i=-1;i<=1;i+=2)Part(interior,"Lintel",p+Vector3.up*.86f*i,new Vector3(2.2f,.085f,.16f),r.sharedMaterial);}
 if(r.name=="Pane"){r.sharedMaterial=glass;r.shadowCastingMode=ShadowCastingMode.Off;}}
 var south=root.GetComponent<Facade202>().panels[1].transform;
 var inf=south.Find("Infill").GetComponent<Renderer>();inf.enabled=false;
 void Front(float x,float y,float w,float h){Part(south,"Balcony reveal",new Vector3(x,y,-4),new Vector3(w,h,.18f),inf.sharedMaterial);}
 Front(-3.79f,5.2f,.5f,2);Front(-.08f,5.2f,.95f,2);Front(6.3f,5.2f,5.8f,2);Front(0,5.97f,7.9f,.5f);
 foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
 if(r.name=="Side glass"||r.name=="Glass"||r.name=="Door glass"){r.sharedMaterial.SetFloat("_Smoothness",.89f);r.sharedMaterial.SetFloat("_Metallic",.42f);}
 if(r.transform.parent!=south||r.transform.localPosition.x>4)continue;
 if(r.name=="Glass"){r.sharedMaterial=glass;r.shadowCastingMode=ShadowCastingMode.Off;}
 if(r.name=="Reveal"||r.name=="Reflection")r.enabled=false;
 if(r.name=="Reveal")for(int j=0;j<=3;j++)Part(south,"Window jamb",r.transform.localPosition+Vector3.right*(j-1.5f)*(r.transform.localScale.x-.16f)/3,new Vector3(.062f,1.67f,.17f),r.sharedMaterial);
 }
 }
 public static void Dress(){
 Pipeline();
 var root=GameObject.Find("Building_202_Prototype").transform;
 Surface("plaster",.18f,1.95f);Surface("interior",.12f,1.25f);Surface("oak",.25f,1.33f);Surface("metal",.42f,1.4f);Surface("cloth",.06f,1.7f);
 Windows(root); Detail202.Build(root);
 var paving=new Dictionary<Material,Material>();
 foreach(var mr in root.GetComponentsInChildren<MeshRenderer>()){
 if(mr.name=="Paver"||mr.name=="Curb"){
 if(!paving.TryGetValue(mr.sharedMaterial,out var stone)){
 stone=new Material(mr.sharedMaterial);stone.name="Honed stone";stone.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"interior.png");
 stone.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"plaster_N.png"));stone.EnableKeyword("_NORMALMAP");stone.SetFloat("_BumpScale",.37f);stone.SetFloat("_Smoothness",.21f);
 paving[mr.sharedMaterial]=stone;}mr.sharedMaterial=stone;}
 if(mr.name=="Shade"||mr.name=="Lamp"){
 var en=new Material(mr.sharedMaterial);en.EnableKeyword("_EMISSION");en.SetColor("_EmissionColor",new Color(.64f,.31f,.083f));mr.sharedMaterial=en;}
 }
 foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Art/Characters/Survivor/Materials"})){
 var skin=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
 if(skin&&skin.shader.name=="LeftBehind/Toon"){skin.SetFloat("_ShadeSoftness",.24f);skin.SetFloat("_AmbientStrength",.57f);skin.SetFloat("_OutlineWidth",.0022f);skin.SetFloat("_RimStrength",.08f);EditorUtility.SetDirty(skin);}}
 
 var g=new GameObject("V3 Lighting");g.transform.position=root.position;
 var vol=g.AddComponent<Volume>();vol.isGlobal=true;vol.priority=10;
 const string path="Assets/Settings/V3Day.asset";
 var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
 if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
 T Grade<T>() where T:VolumeComponent {if(profile.TryGet<T>(out var present))return present;var c=profile.Add<T>();AssetDatabase.AddObjectToAsset(c,profile);return c;}
 var tone=Grade<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);
 var color=Grade<ColorAdjustments>();color.postExposure.Override(.58f);color.saturation.Override(-9);color.contrast.Override(3);
 EditorUtility.SetDirty(tone);EditorUtility.SetDirty(color);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();vol.sharedProfile=profile;
 var data=Camera.main.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
 var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.intensity=1.32f;sun.color=new Color(1,.927f,.817f);sun.shadowStrength=.87f;sun.shadowBias=.3f;sun.shadowNormalBias=.27f;
 RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.63f,.73f,.85f);RenderSettings.ambientEquatorColor=new Color(.46f,.5f,.56f);RenderSettings.ambientGroundColor=new Color(.34f,.29f,.24f);
 void Bounce(string label,Vector3 offset,Color tint,float intensity,float range){
 var light=new GameObject(label).AddComponent<Light>();light.transform.SetParent(g.transform,false);light.transform.localPosition=offset;light.type=LightType.Point;light.color=tint;light.intensity=intensity;light.range=range;}
 Bounce("North skylight",new Vector3(-1.48f,5.69f,1.86f),new Color(.78f,.88f,1),1.25f,5.5f);
 Bounce("Oak bounce",new Vector3(-1,5.85f,-1.5f),new Color(1,.84f,.67f),1.8f,6.2f);
 GameObject.Find("Reading light").GetComponent<Light>().intensity=.46f;
 Bounce("Canopy light",new Vector3(.2f,1.94f,-5.22f),new Color(1,.8f,.53f),1.32f,3.37f);
 var probe=g.AddComponent<ReflectionProbe>();probe.center=new Vector3(1,4,-1);probe.size=new Vector3(22,18,24);probe.mode=ReflectionProbeMode.Custom;probe.boxProjection=true;
 var capture=new GameObject("Courtyard capture").AddComponent<Camera>();capture.enabled=false;capture.transform.position=root.position+new Vector3(1,5,-6);capture.farClipPlane=85;capture.backgroundColor=new Color(.53f,.7f,.88f);capture.clearFlags=CameraClearFlags.SolidColor;
 var cube=new Cubemap(128,TextureFormat.RGBA32,true);
 capture.RenderToCubemap(cube);cube.Apply(true);Object.DestroyImmediate(capture.gameObject);
 const string cp="Assets/Settings/202Courtyard.asset";var old=AssetDatabase.LoadAssetAtPath<Cubemap>(cp);
 if(old){EditorUtility.CopySerialized(cube,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(cube);cube=old;}else AssetDatabase.CreateAsset(cube,cp);
 probe.customBakedTexture=cube;probe.intensity=.58f;AssetDatabase.SaveAssets();
 Debug.Log("V3 READY");}
}

