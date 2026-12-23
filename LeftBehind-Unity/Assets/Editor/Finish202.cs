using UnityEditor;
using UnityEngine;
using LeftBehind.Runtime;
using System.IO;
using System.Collections.Generic;
public static class Finish202 {
 static readonly Dictionary<string,Material> finishes=new Dictionary<string,Material>();
 static Texture2D Grain(string kind){
  string path="Assets/Art/202_"+kind+".png";
  const int n=512;var tex=new Texture2D(n,n,TextureFormat.RGB24,false);
  var px=new Color32[n*n];var rand=new System.Random(202);
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   float u=x/511f,v=y/511f;
   float noise=Mathf.PerlinNoise(u*12+5,v*11+3),fine=Mathf.PerlinNoise(u*127,v*95);
   float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
   float value=.93f+.09f*(noise-.5f)+.06f*(fine-.5f)+.041f*((float)rand.NextDouble()-.5f);
   if(kind=="interior"){value=.97f+(value-.93f)*.58f-.055f*Mathf.Pow(1-v,6);}else if(kind=="plaster"){
    float streak=Mathf.PerlinNoise(u*79,v*3);
    value-=.18f*Mathf.Pow(1-v,5)+.22f*Mathf.Pow(v,4)*streak;
    value-=Mathf.Max(0,streak-.56f)*.54f*Mathf.Pow(v,2);
    value-=Mathf.Max(0,.31f-noise)*.24f;
   }else if(kind=="oak"){
    float grain=Mathf.PerlinNoise(u*5,v*85+noise*3);
    value-=.23f*(1-grain)+.05f*Mathf.Sin(v*140+grain*6);
    if(edge<.009f+.02f*fine)value+=.14f;
    for(int j=0;j<4;j++)if(Mathf.Abs(v-.19f*j-.14f-.04f*u)<.0025f && Mathf.Abs(u-.2f*j-.1f)<.08f)value=1;
   }else if(kind=="cloth"){
    value-=.046f*((x/3+y/3)%2)+.09f*Mathf.Pow(Mathf.Sin(24*u+noise*2),6);
   }else{
    if(edge<.018f*noise+.02f*fine)value-=.21f*fine;
    if(edge<.012f&&fine>.58f)value=.63f;
    value-=Mathf.Max(0,.4f-fine)*.24f;
   }
   byte b=(byte)Mathf.Clamp(value*255,0,255);
   px[y*n+x]=new Color32(b,b,(byte)Mathf.Max(0,b-3),255);
  }
  tex.SetPixels32(px);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
  AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
  return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 static void Solid(GameObject g){
  if(!g.GetComponent<Collider>())g.AddComponent<BoxCollider>();
  if(!g.GetComponent<HomeSolid202>())g.AddComponent<HomeSolid202>();
 }
 static void Box(Transform root,string name,Vector3 p,Vector3 size){
  var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.localPosition=p;g.AddComponent<BoxCollider>().size=size;Solid(g);
 }
 public static void Apply(Transform root){
  finishes.Clear();
  var maps=new Dictionary<string,Texture2D>();
  foreach(var k in new[]{"interior","plaster","oak","cloth","metal"})maps[k]=Grain(k);
  GameObject.Find("Player").AddComponent<HomeMotion202>().home=root;
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
   string n=r.name;
   bool wall=n.StartsWith("Wall_")||n.StartsWith("Parapet_");
   bool door=n.EndsWith("_Panel");
   if(wall||door||n=="Post box"||n=="Pillar"||n=="Raised bed"||n=="Lamp post"||n=="Bark"||n=="Unfinished fence"||n=="Timber stack")Solid(r.gameObject);
   string kind=null;
   if(wall||n=="Infill"||n=="Stair tower"||n=="Belt"||n=="Sill"||n=="Pillar"||n=="Raised bed"||n=="Lintel")kind="plaster";
   if(n=="Wall_North"||n=="Wall_West"||n.StartsWith("Wall_Room"))kind="interior";
   if(door||n=="Downpipe"||n=="Post box"||n=="Tank"||n=="Canopy"||n=="Kick plate"||n=="Pegboard")kind="metal";
   if(n=="Desk"||n=="Panel"||n=="Back"||n=="Cot"||n=="Pinboard"||n=="Chair"||n=="Timber stack"||n=="Worktop"||n=="RoomSlab"||n=="Baseboard")kind="oak";
   if(n=="Quilt"||n=="Rug"||n=="Curtain"||n=="Bedding")kind="cloth";
   if(kind==null)continue;
   string key=r.sharedMaterial.name+kind+(n=="RoomSlab"?"Floor":"");
   if(!finishes.TryGetValue(key,out var mat)){
    mat=new Material(r.sharedMaterial){name=key,mainTexture=maps[kind]};
    if(n=="RoomSlab")mat.mainTextureScale=new Vector2(3,8);
    finishes[key]=mat;
   }
   r.sharedMaterial=mat;
  }
  foreach(string id in new[]{"Generator_Main","Workbench","Cooktop","HomeLocker","CropPlot_01","PowerSwitch_Lobby","Pickup_ScrapWood","Pickup_Rice"}){
   var obj=GameObject.Find(id);Solid(obj);
   if(id=="Generator_Main"){
    obj.transform.position=root.position+new Vector3(4,.45f,-7.5f);
    obj.GetComponent<BoxCollider>().size=new Vector3(1.19f,1.2f,1.26f);
   }
   if(id=="Pickup_ScrapWood")obj.GetComponent<BoxCollider>().size=new Vector3(2.12f,1,.96f);
   var mat=obj.GetComponent<Renderer>().sharedMaterial;
   mat.mainTexture=maps[id=="Workbench"?"oak":"metal"];
  }
  Box(root,"Writing desk",new Vector3(-2.6f,3.62f,2.42f),new Vector3(2.16f,.84f,1.06f));
  Box(root,"Seat",new Vector3(-2.48f,3.67f,1.36f),new Vector3(.71f,.94f,.62f));
  Box(root,"Bed",new Vector3(.21f,3.58f,3),new Vector3(2.52f,.76f,1.34f));
  Box(root,"Stair rail",new Vector3(6.6f,5,.25f),new Vector3(.54f,10,3.55f));
  Box(root,"Top guard",new Vector3(7.94f,10.2f,-1.5f),new Vector3(2.57f,1.2f,.09f));
  Box(root,"Bottom guard",new Vector3(5.3f,.6f,-1.5f),new Vector3(2.57f,1.2f,.09f));
 }
}
