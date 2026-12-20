using UnityEngine;
using LeftBehind.Runtime;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class MarketStudy:MonoBehaviour{
 public PlayerAdapter player; public Camera cam; public GameObject[] parts; public Texture2D[] tex;public Texture2D map;public Shader lit,flat;
 const float S=500f/1024;
 Dictionary<string,Material> mats=new Dictionary<string,Material>();
 Dictionary<string,GameObject> models=new Dictionary<string,GameObject>();
 Font font; bool overview=true;float zoom=1,angle=13;int mode=1;
 Vector3 Point(float x,float y)=>new Vector3((x-512)*S,0,(512-y)*S);
 Material M(string color,string tx="",float scale=1){
 var key=color+tx+scale;
 if(mats.TryGetValue(key,out var old))return old;
 ColorUtility.TryParseHtmlString("#"+color,out var c);
 var m=new Material(lit);m.color=c;m.SetFloat("_Smoothness",.14f);
 if(tx!=""){m.mainTexture=tex.FirstOrDefault(t=>t.name=="T_"+tx+"_BaseColor");m.mainTextureScale=Vector2.one*scale;}
 if(color=="304854"||color=="436069"){m.SetFloat("_Smoothness",.61f);m.SetFloat("_Metallic",.28f);}
 if(color=="FFDA91"||color=="FFEDC7"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*.72f);}
 mats[key]=m;return m;
 }
 GameObject Box(Transform par,Vector3 pos,Vector3 size,Material mat,string id="detail"){
 var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=id;g.transform.SetParent(par,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;
 if(!id.StartsWith("Building_")&&!id.StartsWith("Wall_")&&id!="Ground")g.GetComponent<Collider>().enabled=false;return g;
 }
 Transform Group(Transform par,Vector3 pos,float yaw,string name){
 var t=new GameObject(name).transform;t.SetParent(par,false);t.localPosition=pos;t.localRotation=Quaternion.Euler(0,yaw,0);return t;
 }
 void Piece(Transform parent,string id,Vector3 pos,Vector3 dims,float yaw=0){
 var g=Instantiate(models[id]);var rr=g.GetComponentsInChildren<Renderer>();var bounds=rr[0].bounds;
 foreach(var r in rr){bounds.Encapsulate(r.bounds);r.sharedMaterials=r.sharedMaterials.Select(m=>Surface(m.name)).ToArray();}
 var t=Group(null,Vector3.zero,0,id);g.transform.SetParent(t,true);g.transform.position-=bounds.center;
 t.SetParent(parent,false);t.localPosition=pos;t.localRotation=Quaternion.Euler(0,yaw,0);
 t.localScale=new Vector3(dims.x/bounds.size.x,dims.y/bounds.size.y,dims.z/bounds.size.z);
 }
 void Label(Transform par,string title,Vector3 pos,float size){
 if(font==null)return;
 var t=Group(par,pos,0,"sign");var text=t.gameObject.AddComponent<TextMesh>();text.font=font;text.fontSize=95;text.anchor=TextAnchor.MiddleCenter;text.characterSize=size/9.5f;text.text=title;text.color=new Color(1,.94f,.78f);
 t.GetComponent<MeshRenderer>().sharedMaterial=font.material;
 }
 Material Surface(string id){
 if(id.Contains("Glass"))return M("436069");
 if(id.Contains("Fake")||id.Contains("Dirt"))return M("27353A");
 if(id.Contains("Interior"))return M("B19B7E");
 if(id.Contains("RedBrick"))return M("EAC9AB","RedBrick");
 if(id.Contains("Ornaments"))return M("FFFFFF","Ornaments");
 if(id.Contains("Dark"))return M("4C5052","Trim");
 if(id.Contains("MetalConcrete"))return M("DBD8CF","MetalConcrete");
 return M("E6DCC7","Trim");
 }
 void Face(Transform root,Vector3 at,float yaw,float width,int kind,bool sign){
 var t=Group(root,at,yaw,"front");
 var cream=M("DBCEB2","Concrete");var sill=M("68665D");var iron=M("36413D");
 int n=Mathf.Max(2,Mathf.RoundToInt(width/(kind==0?3.35f:3.15f)));float w=width/n;
 string accent=new[]{"974632","32635C","3D5868","A77339"}[kind];
 string[] names={"중 앙 상 가","새 봄 약 국","달 빛 마 트","골 목 식 당"};
 for(int i=0;i<n;i++){
 float x=-width*.5f+w*(i+.5f);bool door=sign&&(i==n/2||kind==1&&i==n/4);
 void B(float ox,float y,float z,float dx,float dy,float dz,Material m){Box(t,new Vector3(x+ox,y,z),new Vector3(dx,dy,dz),m);}
 if(kind!=3){
 Piece(t,kind==0?"Brick_Window_CurvedDouble":kind==1?"Trim_Window":"Metal_Window",new Vector3(x,5.65f,-.01f),new Vector3(w,3.3f,.32f));
 if(i%5==1)Piece(t,"Prop_ACUnit",new Vector3(x,4.48f,-.39f),new Vector3(.98f,.62f,.43f));
 }
 if(door){
 B(0,1.62f,-.02f,w,3.24f,.17f,iron);
 foreach(int k in new[]{-1,1}){
 Piece(t,"Door_2",new Vector3(x+k*.565f,1.26f,-.16f),new Vector3(1.12f,2.52f,.24f));
 B(k*.14f,1.19f,-.34f,.045f,.68f,.06f,M("D8BE83"));}
 B(0,2.84f,-.15f,2.35f,.4f,.1f,M("FFDA91"));
 B(0,.075f,-.44f,w,.15f,1f,cream);
 }else{
 Piece(t,kind==0?"Metal_FirstFloor_Window":"Trim_FirstFloor_Window_001",new Vector3(x,1.65f,0),new Vector3(w,3.3f,.3f));
 B(0,.18f,-.12f,w,.36f,.22f,sill);
 B(0,2.84f,-.19f,w,.055f,.08f,iron);
 if(i%3==1)B(-w*.22f,1.6f,-.18f,.42f,.59f,.025f,M("EDD9AB"));
 }
 B(w*.5f,1.65f,-.1f,.17f,3.3f,.29f,cream);
 if(sign){
 B(0,3.13f,-.64f,w, .10f,1.28f,M(accent));
 B(0,3.01f,-1.24f,w,.21f,.11f,M(accent));
 B(0,2.92f,-1.24f,w,.035f,.12f,M("FFEDC7"));
 }
 }
 float H=kind==3?4.12f:7.4f;
 Box(t,new Vector3(0,3.62f,-.08f),new Vector3(width,.85f,.26f),sign?M(accent):cream);
 Box(t,new Vector3(0,H-.07f,-.08f),new Vector3(width+.18f,.28f,.44f),cream);
 if(sign){
 float len=Mathf.Min(width-1,10f);
 Box(t,new Vector3(0,3.7f,-.27f),new Vector3(len,1.22f,.24f),M(accent));
 Label(t,names[kind],new Vector3(0,3.72f,-.414f),.82f);
 foreach(float q in new[]{-.4f,.4f}){
 Piece(t,"Prop_Bollard",new Vector3(q*width,.45f,-1.72f),new Vector3(.22f,.90f,.22f));
 Box(t,new Vector3(q*width,3.68f,-.23f),new Vector3(.25f,.25f,.2f),M("FFDA91"));
 }
 }
 }
 void Roof(Transform t,float w,float d,float h){
 float a=w*.5f+.35f,b=d*.5f+.35f,c=b-a,r=Mathf.Min(4.7f,a*.58f);
 Vector3 A=new Vector3(-a,h,-b),B=new Vector3(a,h,-b),C=new Vector3(a,h,b),D=new Vector3(-a,h,b),E=new Vector3(0,h+r,-c),F=new Vector3(0,h+r,c);
 void Panel(Vector3 x,Vector3 y,Vector3 z,Vector3 q){
 var g=Group(t,Vector3.zero,0,"terracotta").gameObject;var m=new Mesh();
 m.vertices=new[]{x,y,z,q};m.triangles=new[]{0,2,1,0,3,2};
 m.uv=new[]{Vector2.zero,new Vector2(6,0),new Vector2(6,4),new Vector2(0,4)};m.RecalculateNormals();
 g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=M(w>22?"C86A3B":"57545B");
 }
 Panel(A,B,E,E);Panel(B,C,F,E);Panel(C,D,F,F);Panel(D,A,E,F);
 void Rib(Vector3 x,Vector3 y,float size,Material mat){
 var o=Box(t,(x+y)/2+Vector3.up*.03f,new Vector3(size,size,(y-x).magnitude),mat);
 o.transform.localRotation=Quaternion.LookRotation(y-x);
 }
 var trim=M(w>22?"F39C60":"88837C");var seam=M(w>22?"AD542F":"49474B");
 Rib(E,F,.28f,trim);Rib(A,E,.19f,trim);Rib(B,E,.19f,trim);Rib(C,F,.19f,trim);Rib(D,F,.19f,trim);
 for(float i=-b+.45f;i<b;i+=.52f){
 float s=Mathf.Min(a,b-Mathf.Abs(i));foreach(int k in new[]{-1,1})Rib(new Vector3(k*a,h,i),new Vector3(k*(a-s),h+s*r/a,i),.055f,seam);
 }
 for(float i=-a+.45f;i<a;i+=.52f){
 float s=a-Mathf.Abs(i);foreach(int k in new[]{-1,1})Rib(new Vector3(i,h,k*b),new Vector3(i,h+s*r/a,k*(b-s)),.055f,seam);
 }
 }
 void House(int kind,float x,float y,float x2,float y2,bool wing=false){
 var t=Group(transform,Point((x+x2)/2,(y+y2)/2),0,"Market "+kind);
 float w=(x2-x)*S,d=(y2-y)*S,h=kind==3?4.12f:7.4f;
 if(kind==0&&!wing){
  BuildEnterableMarket0(t,w,d,h);
 }else{
  Box(t,new Vector3(0,h/2,0),new Vector3(w-.32f,h,d-.32f),M("8F8C80","Concrete",4),"Building_Market"+kind);
 }
 Box(t,new Vector3(0,-.036f,0),new Vector3(w+4,.10f,d+4),M("ABA899","Concrete",5));
 Face(t,new Vector3(0,0,-d/2),0,w,kind,!wing);
 Face(t,new Vector3(0,0,d/2),180,w,kind,false);
 Face(t,new Vector3(-w/2,0,0),90,d,kind,!wing&&(kind==0||kind==2));
 Face(t,new Vector3(w/2,0,0),-90,d,kind,!wing&&kind==1);
 if(kind==0){Roof(t,w,d,h);return;}
 var concrete=M("BBB7A7","Concrete",2);
 Box(t,new Vector3(0,h,0),new Vector3(w,.2f,d),M("777774","Concrete",4));
 foreach(int k in new[]{-1,1}){
 Box(t,new Vector3(0,h+.22f,k*(d/2-.12f)),new Vector3(w,.48f,.24f),concrete);
 Box(t,new Vector3(k*(w/2-.12f),h+.22f,0),new Vector3(.24f,.48f,d),concrete);}
 if(wing)return;
 var top=new Vector3(w*.24f,h+1.2f,d*.27f);
 Box(t,top,new Vector3(4.8f,2.4f,3.7f),concrete);
 Box(t,top+Vector3.up*1.25f,new Vector3(5.1f,.18f,4),M("686D68"));
 for(int i=0;i<(kind==3?2:4);i++)Piece(t,"Prop_ACUnit",new Vector3(-w*.32f,h+.65f,i*1.65f-d*.23f),new Vector3(1.9f,1.1f,1.1f));
 }
 void BuildEnterableMarket0(Transform t,float w,float d,float h){
  const float thick=.32f;const float doorW=3.0f;const float doorH=2.6f;
  // Place doorway on the open west half of the south face so neighboring #57 does not obstruct entry.
  const float doorCenterX=-7.5f;
  var wallMat=M("8F8C80","Concrete",4);
  var floorMat=M("B8B2A4","Concrete",4);
  var doorMat=M("5C3D24");
  var crateMat=M("9E7B47");

  // Interior floor slab (walkable, no horizontal blocking).
  var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Market0_Floor";
  floor.transform.SetParent(t,false);floor.transform.localPosition=new Vector3(0,.02f,0);
  floor.transform.localScale=new Vector3(w-.2f,.04f,d-.2f);floor.GetComponent<Renderer>().sharedMaterial=floorMat;

  // Hollow perimeter walls using Wall_* naming so PlayerAdapter collision & IndoorWallTransparency work automatically.
  Box(t,new Vector3(0,h/2,d/2-thick/2),new Vector3(w-.2f,h,thick),wallMat,"Wall_Market0_Back");
  Box(t,new Vector3(-w/2+thick/2,h/2,0),new Vector3(thick,h,d-.2f),wallMat,"Wall_Market0_Left");
  Box(t,new Vector3(w/2-thick/2,h/2,0),new Vector3(thick,h,d-.2f),wallMat,"Wall_Market0_Right");

  float innerLeft=-w/2+.1f, innerRight=w/2-.1f;
  float gapLeft=doorCenterX-doorW*.5f, gapRight=doorCenterX+doorW*.5f;
  float leftLen=gapLeft-innerLeft, rightLen=innerRight-gapRight;
  float frontZ=-d/2+thick/2;
  if(leftLen>.05f) Box(t,new Vector3(innerLeft+leftLen*.5f,h/2,frontZ),new Vector3(leftLen,h,thick),wallMat,"Wall_Market0_FrontLeft");
  if(rightLen>.05f) Box(t,new Vector3(gapRight+rightLen*.5f,h/2,frontZ),new Vector3(rightLen,h,thick),wallMat,"Wall_Market0_FrontRight");
  float transomH=h-doorH;
  Box(t,new Vector3(doorCenterX,doorH+transomH*.5f,frontZ),new Vector3(doorW,transomH,thick),wallMat,"Wall_Market0_FrontTransom");

  // Interactive front door reusing RoomDoorAdapter (E open/close + closed-pose threshold push-out).
  var pivotGo=new GameObject("RoomDoor_Market0_Front");
  pivotGo.transform.SetParent(t,false);pivotGo.transform.localPosition=new Vector3(gapLeft,.04f,frontZ);
  var panel=GameObject.CreatePrimitive(PrimitiveType.Cube);panel.name="RoomDoor_Market0_Front_Panel";
  panel.transform.SetParent(pivotGo.transform,false);panel.transform.localPosition=new Vector3(doorW*.5f,doorH*.5f,0);
  panel.transform.localScale=new Vector3(doorW-.06f,doorH,.14f);panel.GetComponent<Renderer>().sharedMaterial=doorMat;
  var door=pivotGo.AddComponent<RoomDoorAdapter>();
  door.session=player!=null?player.session:null;door.targetId="RoomDoor_Market0_Front";door.doorLabel="중앙상가 정문";
  door.openAngle=90f;door.pivot=pivotGo.transform;

  // Interior sample supply crate for loot + save/reload verification.
  var supply=GameObject.CreatePrimitive(PrimitiveType.Cube);supply.name="Market0_Supply_Rice";
  supply.transform.SetParent(t,false);supply.transform.localPosition=new Vector3(doorCenterX,.42f,-d*.18f);
  supply.transform.localScale=new Vector3(.9f,.76f,.9f);supply.GetComponent<Renderer>().sharedMaterial=crateMat;
  var pickup=supply.AddComponent<PickupAdapter>();
  pickup.session=player!=null?player.session:null;pickup.targetId="market0_supply_rice";pickup.itemId="Rice";pickup.count=4;

  // Register indoor cutaway transparency when not already attached.
  if(player!=null&&GetComponent<IndoorWallTransparency>()==null){
   var fade=gameObject.AddComponent<IndoorWallTransparency>();
   fade.session=player.session;fade.playerTransform=player.transform;
  }
 }
 public void GenerateForTest(){
  foreach(var m in parts)models[m.name]=m;
  var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);plane.name="Ground";plane.transform.rotation=Quaternion.Euler(0,180,0);plane.transform.localScale=Vector3.one*50;
  Generate();
 }
 void Start(){
 foreach(var m in parts)models[m.name]=m;
 font=Font.CreateDynamicFontFromOSFont("Malgun Gothic",95);
 Application.targetFrameRate=60;
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
 RenderSettings.ambientLight=new Color(.68f,.70f,.79f);
 RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=70;RenderSettings.fogEndDistance=240;RenderSettings.fogColor=new Color(.77f,.8f,.79f);
 cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;
 var sun=new GameObject("Evening").AddComponent<Light>();sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.intensity=1.4f;sun.color=new Color(1,.88f,.74f);sun.transform.rotation=Quaternion.Euler(42,35,0);
 var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);plane.name="Ground";plane.transform.rotation=Quaternion.Euler(0,180,0);plane.transform.localScale=Vector3.one*50;
 var ground=new Material(lit);ground.mainTexture=map;ground.SetFloat("_Smoothness",0);plane.GetComponent<Renderer>().sharedMaterial=ground;
 focus=Point(477,543);qa=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cityQA")>=0;player.session.enabled=false;Generate();StartCoroutine(Shot());}
 public TextAsset plan;
 Mesh cube;
 class Batch {
 public Mesh mesh;public int sub;public Material mat;public List<Matrix4x4> items=new List<Matrix4x4>();
 public void Bake(){
 foreach(var group in items.GroupBy(m=>(Mathf.FloorToInt(m.m03/90),Mathf.FloorToInt(m.m23/90)))){
 var combined=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
 combined.CombineMeshes(group.Select(m=>new CombineInstance{mesh=mesh,subMeshIndex=sub,transform=m}).ToArray(),true,true);
 combined.RecalculateBounds();combined.UploadMeshData(true);
 var g=new GameObject("CityGeometry");g.AddComponent<MeshFilter>().sharedMesh=combined;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
 }
 }
 } Dictionary<(Mesh,int,Material),Batch> batches=new Dictionary<(Mesh,int,Material),Batch>();
 int buildings,blocks,modules;
 void Add(Mesh mesh,int sub,Material mat,Matrix4x4 m){
 var id=(mesh,sub,mat);
 if(!batches.TryGetValue(id,out Batch b)){mat.enableInstancing=true;b=new Batch{mesh=mesh,mat=mat,sub=sub};batches.Add(id,b);}
 b.items.Add(m);
 }
 class Part{public Mesh mesh;public Matrix4x4 matrix;public Material[] surfaces;}
 Dictionary<string,List<Part>> kit=new Dictionary<string,List<Part>>();
 void Prepare(){
 var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);cube=temp.GetComponent<MeshFilter>().sharedMesh;Destroy(temp);
 foreach(var prefab in parts){
 var t=Instantiate(prefab);var rs=t.GetComponentsInChildren<MeshRenderer>();
 var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
 var dims=b.size;
 var mat=Matrix4x4.Scale(new Vector3(1/dims.x,1/dims.y,1/dims.z))*Matrix4x4.Translate(-b.center);
 var list=kit[prefab.name]=new List<Part>();
 foreach(var r in rs){
 var mesh=r.GetComponent<MeshFilter>().sharedMesh;
 list.Add(new Part{mesh=mesh,matrix=mat*r.localToWorldMatrix,surfaces=r.sharedMaterials.Select(m=>Surface(m.name)).ToArray()});
 }
 Destroy(t);
 }
 }
 Matrix4x4 At(float x,float y,float z,float yaw=0)=>Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),Vector3.one);
 void Module(Matrix4x4 t,string id,float x,float y,float z,float w,float h,float d){
 modules++;
 var m=t*At(x,y,z)*Matrix4x4.Scale(new Vector3(w,h,d));
 foreach(var part in kit[id]){
 var tr=m*part.matrix;
 for(int i=0;i<part.mesh.subMeshCount;i++)Add(part.mesh,i,part.surfaces[i],tr);
 }
 }
 void Tile(Matrix4x4 t,float x,float y,float z,float w,float h,float d,Material m){
 Add(cube,0,m,t*At(x,y,z)*Matrix4x4.Scale(new Vector3(w,h,d)));
 }
 string[] colors={"365966","994E38","476960","896744","52536A","426076","983F32"};
 string[] labels={"골목 서점","햇살 약국","작은 식당","다정 제과","별빛 문구","우리 마트","한결 세탁","느티 카페","나무 공방","가온 의원","동네 슈퍼","온기 분식","정원 꽃집","새봄 미용실"};
 void Side(Matrix4x4 t,float len,char k,int floors,bool front,int seed){
 bool shop=k=='c'||k=='s', small=k=='t', depot=k=='w'||small, apt=k=='a';
 var accent=M(colors[seed%colors.Length]);
 var trim=M("D0C5AC","Concrete");var dark=M("454C50");
 int count=Mathf.Max(1,Mathf.RoundToInt(len/(apt?3.2f:3.6f)));float w=len/count;
 float H=3.2f*floors;
 if(len<1.8f){Tile(t,0,H/2,0,len,H,.15f,trim);return;}
 for(int i=0;i<count;i++){
 float x=-len/2+w*(i+.5f);bool door=front&&i==count/2;
 for(int f=0;f<floors;f++){
 float y=f*3.2f;
 if(door&&f==0){
 Tile(t,x,1.6f,0,w,3.2f,.16f,dark);
 if(depot){
 Tile(t,x,1.36f,-.1f,w*.9f,2.72f,.09f,M("7B888B"));
 for(int z=0;z<10;z++)Tile(t,x,.18f+.26f*z,-.17f,w*.88f,.032f,.035f,dark);
 }else{
 Module(t,shop?"Door_2":"Door_3",x,1.26f,-.14f,Mathf.Min(1.65f,w*.82f),2.52f,.24f);
 Tile(t,x,2.7f,-.13f,Mathf.Min(1.65f,w*.82f),.22f,.12f,M("FFDA91"));
 Tile(t,x,.07f,-.25f,w,.14f,.62f,trim);
 }
 }else{
 string id=depot?"Trim_Plain_3":k=='h'?"Brick_Window_Trim":apt?(seed%3==0?"Metal_Window":"Trim_Window"):(f==0?"Metal_FirstFloor_Window":seed%2==0?"Brick_Window_CurvedDouble":"Metal_Window");
 Module(t,id,x,y+1.60f,0,w,3.2f,.29f);
 if(apt&&f>0&&(i+seed)%3!=0){
 Tile(t,x,y+.11f,-.41f,w-.1f,.17f,.86f,trim);
 Tile(t,x,y+.65f,-.77f,w-.12f,.72f,.07f,M("556B72"));
 Tile(t,x,y+1.04f,-.77f,w-.09f,.05f,.1f,dark);
 }
 if(!depot&&f>0&&(seed+i+f)%6==1)Module(t,"Prop_ACUnit",x,y+.52f,-.37f,.97f,.59f,.47f);
 }
 }
 if(!depot)Tile(t,x-w*.5f,H*.5f,-.06f,.14f,H,.26f,trim);
 }
 for(int j=1;j<=floors;j++)Tile(t,0,3.2f*j-.075f,-.075f,len+.08f,.15f,.38f,j==floors?dark:trim);
 if(depot){Tile(t,0,H-.45f,-.11f,len,.45f,.17f,accent);return;}
 if(!front)return;
 float signWidth=Mathf.Min(len-.15f,shop?8:3.2f);
 Tile(t,0,3.03f,-.24f,signWidth,.93f,.28f,accent);
 Tile(t,0,2.63f,-.6f,signWidth,.13f,1.19f,accent);
 Tile(t,0,2.54f,-1.13f,signWidth,.075f,.09f,M("FFEDC7"));
 if(k!='h'){
 var par=Group(transform,t.MultiplyPoint3x4(Vector3.zero),t.rotation.eulerAngles.y,"Shop Sign");
 Label(par,apt?(100+seed).ToString()+" 동":labels[seed%labels.Length],new Vector3(0,3.04f,-.4f),Mathf.Min(.6f,signWidth/7));
 }
 }
 void Block(char k,float angleR,Rect[] rects,int seed){
 int floors=k=='a'?(seed%4==0?3:4):k=='c'||k=='w'?2:1;
 float H=3.2f*floors;
 int index=0;
 foreach(var r in rects){
 blocks++;float w=r.width*S,d=r.height*S;
 var pos=Point(r.center.x,r.center.y);
 var t=Matrix4x4.TRS(pos,Quaternion.Euler(0,angleR,0),Vector3.one);
 var body=Group(transform,pos,angleR,"Building_"+seed+"_"+index);
 var col=body.gameObject.AddComponent<BoxCollider>();col.size=new Vector3(w,H,d);col.center=Vector3.up*H/2;
 var concrete=M("B2AA98","Concrete",2);
 Tile(t,0,H*.5f,0,w-.25f,H,d-.25f,concrete);
 Tile(t,0,.016f,0,w+.65f,.03f,d+.65f,M("949389","Concrete",3));
 Tile(t,0,H-.04f,0,w,.14f,d,k=='w'?M("8799A4"):M(seed%2==0?"87857C":"71716C","Concrete",3));
 int front=k=='a'||k=='h'||k=='w'?0:new[]{0,0,1,3}[seed%4];
 if(index>0)front=-1;
 for(int side=0;side<4;side++){
 bool horiz=side%2==0;float length=horiz?w:d;float depth=horiz?d:w;
 var wall=t*At(0,0,0,90*side)*At(0,0,-depth/2);
 var pieces=new List<float>{-length/2,length/2};
 foreach(var adj in rects){
 if(adj==r)continue;
 float a=horiz?(adj.xMin-r.center.x)*S:(adj.yMin-r.center.y)*S;
 float b=a+(horiz?adj.width:adj.height)*S;
 if(side==1||side==2){float tmp=a;a=-b;b=-tmp;}
 if(a>-length/2&&a<length/2)pieces.Add(a);
 if(b>-length/2&&b<length/2)pieces.Add(b);
 }
 pieces.Sort();
 for(int i=1;i<pieces.Count;i++){
 float len=pieces[i]-pieces[i-1];if(len<.001f)continue;
 float mid=(pieces[i]+pieces[i-1])*.5f;
 Vector3 q=wall.MultiplyPoint3x4(new Vector3(mid,0,-.04f));
 if(rects.Length>1&&rects.Any(z=>z.Contains(new Vector2(512+q.x/S,512-q.z/S))))continue;
 var seg=wall*At(mid,0,0);
 Side(seg,len,k,floors,side==front&&len>3.0f,seed);
 if(k!='h'&&k!='w'&&k!='t')Tile(seg,0,H+.23f,.1f,len+.02f,.5f,.22f,concrete);
 }
 }
 if(k=='h'){
 var roof=Group(body,Vector3.zero,w>d?90:0,"Hip roof");Roof(roof,Mathf.Min(w,d),Mathf.Max(w,d),H);
 }else if(k=='w'||k=='t'){
 for(float x=-w/2;x<w/2;x+=.75f)Tile(t,x,H+.05f,0,.06f,.07f,d,M("677C86"));
 }else if(index==0){
 float rw=Mathf.Min(4.1f,w*.42f),rd=Mathf.Min(4.1f,d*.4f);
 Tile(t,0,H+1,d*.24f,rw,2,rd,concrete);Tile(t,0,H+2,d*.24f,rw+.28f,.14f,rd+.28f,M("C1B39D"));
 if(w>7)Module(t,"Prop_ACUnit",-w*.31f,H+.52f,-d*.24f,1.6f,.96f,1.1f);
 }
 index++;
 }
 }
 void Generate(){
 Prepare();
 foreach(string row in plan.text.Split('\n')){
 if(row.Length<3||row[0]=='#')continue;
 var s=row.Trim().Split(' ');char k=s[0][0];var rects=new List<Rect>();
 for(int i=2;i<s.Length;i+=4)rects.Add(Rect.MinMaxRect(int.Parse(s[i]),int.Parse(s[i+1]),int.Parse(s[i+2]),int.Parse(s[i+3])));
 buildings++;int special="opmr".IndexOf(k);
 if(special>=0){int j=0;foreach(var r in rects){House(special,r.xMin,r.yMin,r.xMax,r.yMax,j++>0);blocks++;}}
 else Block(k,int.Parse(s[1]),rects.ToArray(),buildings);
 }
 for(int i=0;i<4;i++){
 var edge=Box(transform,Quaternion.Euler(0,i*90,0)*new Vector3(0,3,250),new Vector3(505,10,1),M("828476"),"Building_Limit");edge.transform.rotation=Quaternion.Euler(0,i*90,0);edge.GetComponent<Renderer>().enabled=false;
 }
 Physics.SyncTransforms();
 foreach(var b in batches.Values)b.Bake();Debug.Log($"CITY READY {buildings} / {blocks} / {modules} / {batches.Count}");
 }
 Vector3 focus;bool qa;string note="";float noteTime;float avg=.02f;
 IEnumerator Shot(){
 yield return new WaitForSeconds(2);
 if(!qa){yield break;}
 yield return Snap("City");
 mode=2;zoom=1;yield return new WaitForSeconds(.6f);yield return Snap("Map");
 Walk();yield return new WaitForSeconds(.7f);yield return Snap("Street");
 foreach(var c in new[]{new Vector2(684,345),new Vector2(492,923),new Vector2(420,237),new Vector2(707,792)}){
 var f=Point(c.x,c.y); Jump(f);yield return new WaitForSeconds(.5f);
 Debug.Log("CITY CHECK "+c+" pos "+player.transform.position+" fps "+(1/avg));
 }
 yield return Snap("South");Application.Quit();
 }
 IEnumerator Snap(string name){
 yield return new WaitForEndOfFrame();var pic=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);pic.Apply();System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(Application.dataPath+"/../../"+name+".png"),pic.EncodeToPNG());Destroy(pic);
 }
 void Walk(){overview=false;mode=1;player.enabled=true;player.defaultPitchDegrees=15;player.cameraDistance=6.4f;}
 bool Clear(Vector3 pt){
 if(Mathf.Abs(pt.x)>247||Mathf.Abs(pt.z)>247)return false;
 foreach(var c in Physics.OverlapSphere(pt+Vector3.up,1.05f))if(c.name.StartsWith("Building_")||c.name.StartsWith("Wall_"))return false;
 return true;
 }
 void Jump(Vector3 pt){
 pt.y=.04f;
 for(int i=0;i<260;i++){
 float radius=.15f*i;var q=pt+new Vector3(Mathf.Cos(2.4f*i),0,Mathf.Sin(2.4f*i))*radius;
 if(!Clear(q))continue;
 player.session.Player.Teleport(new LeftBehind.Player.Vec3(q.x,q.y,q.z),0);player.session.Player.GroundY=q.y;player.transform.position=q;Walk();return;
 }
 }
 void Update(){
 avg=Mathf.Lerp(avg,Time.unscaledDeltaTime,.05f);
 if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.Alpha1)){
 if(overview)Walk();else{overview=true;mode=1;zoom=.88f;angle=12;focus=player.transform.position;}
 }
 if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.M)){mode=2;overview=true;zoom=1;}
 if(Input.GetKeyDown(KeyCode.Alpha3))Walk();
 if(Input.GetKeyDown(KeyCode.Home))Jump(Point(485,575));
 if(Input.GetKeyDown(KeyCode.Escape))Application.Quit();
 if(overview){
 if(mode==1){
 angle+=(Input.GetKey(KeyCode.E)?1:Input.GetKey(KeyCode.Q)?-1:0)*Time.deltaTime*60;
 var direction=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
 focus+=Quaternion.Euler(0,angle,0)*direction*Time.deltaTime*42*zoom;
 focus.x=Mathf.Clamp(focus.x,-220,220);focus.z=Mathf.Clamp(focus.z,-220,220);
 zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.075f,.28f,2.45f);
 }
 if(Input.GetMouseButtonDown(0)&&Input.mousePosition.y>57){
 var ray=cam.ScreenPointToRay(Input.mousePosition);if(new Plane(Vector3.up,0).Raycast(ray,out float d))Jump(ray.GetPoint(d));
 }
 }else player.cameraDistance=Mathf.Clamp(player.cameraDistance-Input.mouseScrollDelta.y,2.8f,16);
 if(overview){player.enabled=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 }
 void LateUpdate(){
 cam.orthographic=overview&&mode==2;RenderSettings.fog=!cam.orthographic;
 if(overview){
 var rot=Quaternion.Euler(mode==2?90:41,mode==2?0:angle,0);cam.transform.rotation=rot;
 cam.orthographicSize=276;
 cam.transform.position=mode==2?new Vector3(0,500,0):focus+Vector3.up*4-rot*Vector3.forward*108*zoom;
 RenderSettings.fogStartDistance=118*zoom;RenderSettings.fogEndDistance=270*zoom;
 }else{
 RenderSettings.fogStartDistance=75;RenderSettings.fogEndDistance=193;
 var target=player.transform.position+Vector3.up*1.65f;
 Vector3 v=cam.transform.position-target;float range=v.magnitude;
 foreach(var hit in Physics.RaycastAll(target,v.normalized,range))if(hit.collider.name.StartsWith("Building_"))range=Mathf.Min(range,Mathf.Max(.45f,hit.distance-.6f));
 cam.transform.position=target+v.normalized*range;
 }
 
 }
 void OnGUI(){
 GUI.depth=-20;var style=new GUIStyle(GUI.skin.label){font=font,fontSize=15,alignment=TextAnchor.MiddleCenter};
 var rect=new Rect(Screen.width/2-328,Screen.height-51,656,36);
 GUI.color=new Color(.055f,.075f,.09f,.88f);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
 GUI.Label(rect,overview?(mode==2?"지도에서 원하는 길을 클릭해 이동하세요       TAB   돌아가기       HOME   중앙상가":"클릭   길로 이동     WASD   지도 이동     Q / E   회전     휠   확대     M   전체 지도     TAB   걷기"):"WASD   이동      Shift   걷기      마우스 드래그   시점      TAB   조감도      M   지도      ESC   종료",style);
 }
}

