using UnityEditor;
using LeftBehind.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using R=UnityEngine.Random;

public static class Lane202 {
 const string path="Assets/Art/Lane202";
 const string coal="293736", bronze="BA894C", ivory="EBDCB7", pine="27574D", red="AC4930", ink="202C2D", oak="925533", pale="CCA16A";
 static Transform root;
 static List<V> pts=new List<V>(), normals=new List<V>();
 static List<Vector2> uv=new List<Vector2>();
 static List<int> ix=new List<int>();
 static Dictionary<string,Vector2> swatches=new Dictionary<string,Vector2>();
 static Texture2D colors;static Material mat;
 static float F(float a,float b)=>R.Range(a,b);
 static V P(float x,float y,float z)=>new V(x,y,z);
 static V Rad(float a)=>P(Cos(a),0,Sin(a));
 static Vector2 ColorUV(string c){
 if(swatches.TryGetValue(c,out var u))return u;
 int i=swatches.Count;ColorUtility.TryParseHtmlString("#"+c,out var col);
 colors.SetPixel(i%32,i/32,col);return swatches[c]=new Vector2((i%32+.5f)/32,(i/32+.5f)/32);}
 static void Face(V a,V b,V c,V d,string color,bool both=false){
 int i=pts.Count;var normal=V.Cross(b-a,c-a).normalized;var tex=ColorUV(color);
 pts.Add(a);pts.Add(b);pts.Add(c);pts.Add(d);
 for(int k=0;k<4;k++){normals.Add(normal);uv.Add(tex);}
 ix.Add(i);ix.Add(i+1);ix.Add(i+2);ix.Add(i+2);ix.Add(i+3);ix.Add(i);
 if(both)Face(d,c,b,a,color);}
 static void Flush(Transform owner,string id){
 var mesh=new Mesh{name=id,indexFormat=IndexFormat.UInt32};mesh.SetVertices(pts);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);mesh.RecalculateBounds();
 string file=path+"/"+id+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(file);
 if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(old);}else AssetDatabase.CreateAsset(mesh,file);
 var g=new GameObject(id);g.transform.SetParent(owner,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
 pts.Clear();normals.Clear();uv.Clear();ix.Clear();}
 static void Box(float x,float y,float z,float w,float h,float d,string c,float angle=0){
 var q=Quaternion.Euler(0,0,angle);V p=P(x,y,z),u=q*V.right*w*.5f,v=q*V.up*h*.5f,f=V.forward*d*.5f;
 void Side(V a,V b,V t){Face(p+t-a-b,p+t+a-b,p+t+a+b,p+t-a+b,c);Face(p-t+a-b,p-t-a-b,p-t-a+b,p-t+a+b,c);}
 Side(u,v,f);Side(v,f,u);Side(f,u,v);}
 static void Rod(V a,V b,float r,float s,string c,int n=10){
 V dir=(b-a).normalized,u=V.Cross(dir,Abs(dir.y)<.95f?V.up:V.forward).normalized,v=V.Cross(dir,u);
 V x=u;
 for(int i=1;i<=n;i++){float t=2*PI*i/n;V y=u*Cos(t)+v*Sin(t);
 Face(a+x*r,a+y*r,b+y*s,b+x*s,c);
 if(s>0)Face(b,b+x*s,b+y*s,b,c);
 Face(a,a+y*r,a+x*r,a,c);x=y;}}
 static void Tube(V a,V b,float r,string c,int n=10)=>Rod(a,b,r,r,c,n);
 static void Ring(V p,float r,float thick,string c,bool vertical=false){
 V A(float a)=>p+(vertical?P(Cos(a),Sin(a),0):Rad(a))*r;
 for(int j=0;j<24;j++)Tube(A(j*PI/12),A((j+1)*PI/12),thick,c,5);}
 static void Hide(Transform t,params string[] names){var set=new HashSet<string>(names);foreach(var r in t.GetComponentsInChildren<MeshRenderer>())if(set.Contains(r.name))r.enabled=false;}
 static void Blade(V p,V line,float width,string c){
 V side=V.Cross(line,V.up).normalized*width;V mid=p+line*.48f+V.up*width*.53f;
 Face(p,mid+side,p+line,mid-side,c,true);}
 static string[] shade={"243F30","354F30","415D35","52713D","688640","799648","97AC56","A3B760"};
 static void Spray(V center,float radius,int count,int tone){
 for(int k=0;k<count;k++){
 V l=R.insideUnitSphere;var p=center+V.Scale(l,P(1,.69f,1))*radius;
 float a=F(0,6.28f),sz=radius*F(.25f,.53f);
 Blade(p,(Rad(a)+V.up*F(-.86f,1.35f))*sz,sz*F(.26f,.42f),shade[Clamp(tone+RoundToInt(l.y*2+F(-1.3f,1.3f)),0,7)]);}}
 static void Flowers(V p){
 for(int j=0;j<5;j++){
 V q=p+R.insideUnitSphere*.18f;Tube(q-V.up*.27f,q,.008f,"567340",4);
 for(int k=0;k<5;k++)Blade(q,Rad(k*1.256f)*.067f+V.up*.041f,.034f,j%2==0?"E4AB44":"EECC9A");}}

 static Transform park;
 static void Ground(string id,float x,float y,float z,float w,float d,string color,float grit){
 var g=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(g.GetComponent<Collider>());g.name=id;g.transform.SetParent(park,false);g.transform.localPosition=P(x,y-.045f,z);g.transform.localScale=P(w,.09f,d);
 ColorUtility.TryParseHtmlString("#"+color,out var c);
 var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=c,name=id};
 var tex=new Texture2D(512,512,TextureFormat.RGB24,false);var px=new Color32[512*512];
 for(int i=0;i<px.Length;i++){
 float u=i%512/512f,v=i/512/512f;
 float a=F(-.45f,.45f)+.5f*Mathf.PerlinNoise(u*77,v*77)+.78f*Mathf.PerlinNoise(u*5,v*5);
 var val=(byte)Clamp(183+grit*(a-.5f),52,255);px[i]=new Color32(val,val,val,255);}
 tex.SetPixels32(px);tex.Apply();var file=path+"/"+id+".png";System.IO.File.WriteAllBytes(file,tex.EncodeToPNG());AssetDatabase.ImportAsset(file);Object.DestroyImmediate(tex);m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(file);
 m.mainTextureScale=new Vector2(w/5,d/5);m.SetFloat("_Smoothness",.14f);m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/202_plaster_N.png"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.46f);g.GetComponent<Renderer>().sharedMaterial=m;}
 static void CloneTree(float x,float z,float scale,int index){
 int a=index%2,b=(index/2)%3;var original=root.Find("Courtyard/Zelkova"+a+b);
 var p=new GameObject("Street zelkova").transform;p.SetParent(park,false);p.localPosition=P(x,.12f,z);
 p.localRotation=Quaternion.Euler(0,F(0,360),0);p.localScale=P(scale,scale*F(.94f,1.2f),scale);
 var t=Object.Instantiate(original,p,false);t.localPosition=P(a==0?6.7f:-11.4f,0,9-b*5.9f);
 p.gameObject.AddComponent<HomeSolid202>();var col=p.gameObject.AddComponent<CapsuleCollider>();col.center=V.up*1.42f;col.height=2.84f;col.radius=.185f;}
 static void StreetLamp(float x,float z,int side){
 Rod(P(x,.1f,z),P(x,5.95f,z),.108f,.058f,"3C4945",12);
 Rod(P(x,.1f,z),P(x,.69f,z),.23f,.158f,coal);
 for(int j=0;j<4;j++)Tube(P(x,.9f+j*.22f,z),P(x,1.01f+j*.22f,z),.116f,j%2==0?"DFAC45":coal);
 Tube(P(x,5.66f,z),P(x,6.08f,z-side*1.14f),.055f,coal);
 Tube(P(x,6.08f,z-side*1.14f),P(x,6.08f,z-side*1.92f),.051f,coal);
 Box(x,6.07f,z-side*1.94f,.44f,.189f,.96f,pine);
 Box(x,5.96f,z-side*1.94f,.373f,.051f,.89f,"F7DFAB");
 Box(x,3.56f,z,.28f,.37f,.262f,"75837D");}
 static void Bench(float x,float z){
 for(int j=0;j<5;j++)Box(x,.592f,z+j*.111f,2.04f,.067f,.098f,j%2==0?"975536":"A46738");
 for(int j=0;j<3;j++)Box(x,.731f+j*.142f,z+.47f,2.04f,.118f,.071f,"985C39");
 for(int k=-1;k<=1;k+=2){
 Box(x+.76f*k,.372f,z+.2f,.083f,.41f,.42f,coal);
 Box(x+.76f*k,.785f,z+.51f,.058f,.72f,.08f,coal);
 Tube(P(x+.92f*k,.59f,z),P(x+.92f*k,.801f,z),.033f,coal);Tube(P(x+.92f*k,.8f,z),P(x+.92f*k,.8f,z+.45f),.036f,coal);}}
 static void Roads(){
 Ground("Grass verge",1,-.004f,-21,58,27,"8C9D62",95);
 Ground("Asphalt",4.27f,.061f,-21,59,7.6f,"585E61",104);
 Ground("West turn",-22,.059f,-5.02f,7.01f,24.56f,"575D61",104);
 for(int k=0;k<2;k++){
 int side=k==0?1:-1;float z=-21+side*3.87f;
 Box(2.5f,.077f,z+side*1.92f,55,.063f,3.86f,"827F70");
 for(int j=0;j<55;j++){
 float x=-24.5f+j;if(x< -18&&k==0)continue;
 bool cross=Abs(x)<2;
 Box(x,cross?.089f:.131f,z,.982f,cross?.048f:.14f,.238f,"C2BDAC");
 for(int h=0;h<7;h++){
 float pz=z+side*(.397f+.526f*h);
 var col=R.Range(0,5);
 Box(x,.133f,pz,.986f,.046f,.513f,col==0?"B9AA95":col==1?"B1AB9A":col==2?"AA9985":"BBB1A1");}
 Box(x,.16f,z+side*2.21f,.99f,.022f,.32f,"C99846");
 for(int h=-1;h<=1;h++)Box(x,.181f,z+side*2.21f+h*.084f,.942f,.027f,.035f,"E0B253");
 if(j%5==0&&!cross){Box(x,.071f,z-side*.319f,.79f,.011f,.331f,ink);
 for(int h=0;h<13;h++)Box(x-.355f+h*.059f,.082f,z-side*.32f,.025f,.02f,.32f,"71756B");}}
 for(int i=0;i<4;i++)for(int j=0;j<6;j++)Box(i-1.5f,.174f,z+side*(.21f+j*.319f),.98f,.023f,.299f,"DEAD54");
 for(int j=-1;j<=1;j+=2){
 float x=2.19f*j;Tube(P(x,.16f,z+side*.61f),P(x,1.02f,z+side*.61f),.076f,coal);
 Tube(P(x,.84f,z+side*.61f),P(x,.932f,z+side*.61f),.078f,"F9BE43");}
 for(int j=0;j<8;j++){
 float x=new float[]{-15,-9,-4.7f,5.1f,11.6f,17.8f,23.9f,28.9f}[j];
 float zz=z+side*.996f;
 CloneTree(x,zz,F(.84f,1.08f),j+k*3);Box(x,.169f,zz,1.65f,.065f,1.32f,"67513C");
 for(int t=0;t<28;t++){V p=P(x+F(-.8f,.8f),.207f,zz+F(-.61f,.61f));for(int h=0;h<5;h++)Blade(p,Rad(h*1.28f)*F(.053f,.177f)+V.up*F(.092f,.31f),.038f,shade[R.Range(2,7)]);}
 if(j%2==0)StreetLamp(x+1.62f,zz-.28f*side,side);}
 for(int j=-17;j<30;j++){if(Abs(j)<3)continue;
 Box(j,.071f,z-side*.51f,.995f,.009f,.104f,"DEDAC9");}
 for(int j=0;j<7;j++){float x=-13+j*6;if(Abs(x)<4)continue;
 for(int a=0;a<6;a++)Spray(P(x+a*.57f,.37f,z+side*3.52f),.46f,28,R.Range(2,5));}
 Flush(park,"Footway"+k);}
 for(int j=0;j<11;j++)Box(.05f,.074f,-24.24f+j*.65f,3.38f,.015f,.379f,j==2?"D4D0BB":"EAE4CE");
 for(int k=-1;k<=1;k+=2){
 Box(k*2.86f,.074f,-21+k*1.8f,.42f,.017f,3.27f,"E7E3D3");
 float x=k*3.02f;
 Box(x+k*(k==1?13.26f:7.49f),.071f,-21,k==1?26.47f:14.97f,.012f,.162f,"E2A93D");}
 for(int j=0;j<19;j++){V p=P(F(-16,29),.073f,F(-24.51f,-17.48f));for(int i=0;i<9;i++){V q=p+P(F(.07f,.21f),0,F(-.092f,.105f));Face(p,q,q+V.forward*.015f,p+V.forward*.015f,"343938",true);p=q;}}
 for(int j=0;j<380;j++){float x=F(-17,29),z=j%2==0?F(-17.81f,-17.31f):F(-24.71f,-24.29f);
 Blade(P(x,.078f,z),Rad(F(0,6.28f))*.12f,.047f,j%3==0?"BD8838":"8C753B");}
 for(int j=0;j<5;j++){
 float x=j*9-13.7f;var p=P(x,.075f,-22.41f);
 Tube(p,p+V.up*.01f,.323f,coal,24);Ring(p+V.up*.016f,.26f,.012f,"75827C");
 for(int h=-2;h<=2;h++)Box(x,.094f,p.z+h*.073f,.364f,.012f,.026f,"4D5655");}
 Bench(-8.3f,-14.56f);Bench(7.2f,-14.58f);
 for(int k=0;k<2;k++){
 float x=k==0?-2.83f:2.83f,z=k==0?-16.57f:-25.49f;
 Tube(P(x,.1f,z),P(x,3.24f,z),.049f,"7C867F");
 Box(x,2.81f,z,.755f,.755f,.07f,ivory);
 for(int d=-1;d<=1;d+=2){float b=z+d*.041f;Box(x,2.81f,b,.69f,.69f,.015f,"256093");
 for(int j=0;j<5;j++)Box(x-.237f+j*.119f,2.565f,b+d*.013f,.072f,.06f,.012f,ivory);
 Tube(P(x+.034f,3.017f,b+d*.012f),P(x+.034f,3.017f,b+d*.03f),.055f,ivory,14);
 foreach(int arm in new[]{-1,1}){Tube(P(x,2.803f,b+d*.025f),P(x+.126f*arm,2.629f,b+d*.025f),.026f,ivory);Tube(P(x+.015f,2.913f,b+d*.025f),P(x+.145f*arm,2.817f,b+d*.025f),.022f,ivory);}
 Tube(P(x,2.793f,b+d*.025f),P(x+.024f,2.947f,b+d*.025f),.039f,ivory);}}
 Flush(park,"Crosswalk");}
 static void Fruit(V p,float r,string c){
 for(int j=0;j<5;j++){
 float a=j*.6283f-PI/2,b=a+.6283f;
 V Q(float t,int i)=>p+(Rad(i*.62832f)*Cos(t)+V.up*Sin(t))*r;
 for(int k=0;k<10;k++)Face(Q(a,k),Q(b,k),Q(b,k+1),Q(a,k+1),c);}}
 static void Cabbage(V p,int variant){
 for(int k=0;k<18;k++){
 float a=k*2.4f+variant,b=k/18f;
 V u=Rad(a),v=Rad(a+1.57f);
 var color=new[]{"3A682E","50823A","699644","8BAA4D","9DB95D","B0C96F"}[k/3];
 V start=p+u*.015f,mid=p+u*(.136f-.075f*b)+V.up*(.08f+.1f*b),tip=p+u*(.237f-.208f*b)+V.up*(.128f+.217f*b);
 for(int side=-1;side<=1;side+=2){
 var sideA=mid+v*.105f*side+V.up*.028f;var sideB=tip+v*.068f*side-u*.035f+V.up*.012f;
 Face(start,mid,sideA,start,color,true);Face(mid,tip,sideB,sideA,color,true);}
 Tube(start+V.up*.005f,mid+V.up*.005f,.007f,"B7C776",4);}
 }
 static void Vine(V p,int j,bool fruit){
 V prev=p;
 for(int k=0;k<9;k++){
 float a=k*2.35f+j;
 V q=p+Rad(a)*.062f+V.up*(.173f*(k+1));
 if(!fruit){Tube(prev,q,.018f,"4F7035",5);var tip=q+Rad(a)*.32f+V.up*.087f;Tube(q,tip,.011f,"597F39",5);
 for(int i=0;i<6;i++){V v=Rad(a+(i%2==0?.96f:-.96f));Blade(V.Lerp(q,tip,i/6f),v*.172f+V.up*F(-.08f,.13f),.069f,shade[R.Range(2,6)]);}
 }if(fruit&&k%3==1)for(int i=0;i<3;i++){
 V t=q+Rad(a+i*.83f)*.154f-V.up*(.139f+i*.057f);
 Tube(q,t,.008f,"608438",4);Fruit(t,.075f-i*.006f,k==7?"9FA841":i==2?"E1832F":"CD3E22");}
 prev=q;}}
 static void Solid(string label,float x,float z,float width,float depth,float height,float bottom=0,bool walk=false){
 var go=new GameObject(label);
 go.transform.SetParent(park,false);go.transform.localPosition=P(x,bottom+height*.5f,z);
 var box=go.AddComponent<BoxCollider>();box.size=P(width,height,depth);
 if(!walk)go.AddComponent<HomeSolid202>();
 }
 static void Collision(){
 Solid("Asphalt",4.27f,-21,59,7.62f,.061f,0,true);
 Solid("West street",-22,-5.02f,7,24.56f,.059f,0,true);
 Solid("Garden path",19,-7.32f,12.27f,12.73f,.082f,0,true);
 for(int side=-1;side<=1;side+=2){
 float edge=-21+side*3.87f;
 Solid("Sidewalk",side==1?6:2.5f,edge+side*1.92f,side==1?48:55,3.99f,.156f,0,true);
 for(int d=-1;d<=1;d+=2)Solid("Bollard",2.19f*d,edge+side*.61f,.165f,.165f,1.04f);
 foreach(float x in new[]{-15f,-4.7f,11.6f,23.9f})Solid("Street light",x+1.62f,edge+side*.716f,.334f,.334f,5.96f);
 Solid("Crossing sign",-2.83f*side,side==1?-16.57f:-25.49f,.12f,.12f,3.27f);
 }
 foreach(float x in new[]{-8.3f,7.2f})Solid("Bench",x,-14.34f,2.04f,.61f,1.13f);
 foreach(float x in new[]{13f,25f})Solid("Side fence",x,-7.31f,.112f,12.36f,1.29f);
 Solid("North fence",19,-1.16f,12,.106f,1.29f);
 Solid("Gate west",15,-13.46f,4.1f,.11f,1.29f);
 Solid("Gate east",23,-13.46f,4.1f,.11f,1.29f);
 foreach(float x in new[]{18.48f,19.52f})Solid("Water tank",x,-2.15f,.85f,.85f,1.31f);
 }
 static GameObject Visual(Transform owner,string kind){
 var parent=new GameObject(kind);parent.transform.SetParent(owner,false);
 var old=park.Find("Template"+kind);
 if(!old){Flush(park,"Template"+kind);old=park.Find("Template"+kind);old.gameObject.SetActive(false);}
 else {pts.Clear();normals.Clear();uv.Clear();ix.Clear();}
 parent.AddComponent<MeshFilter>().sharedMesh=old.GetComponent<MeshFilter>().sharedMesh;
 parent.AddComponent<MeshRenderer>().sharedMaterial=mat;parent.SetActive(false);return parent;
 }
 static void AddPlot(int number,float x,float z,bool tomato){
 Solid("Bed wall "+number,x,z,1.61f,3.94f,.44f);
 var g=new GameObject("GardenPlot_"+number.ToString("00"));
 g.transform.SetParent(park,false);g.transform.localPosition=P(x,.397f,z);
 var a=g.AddComponent<CropPlotAdapter>();a.targetId=g.name;a.session=Object.FindAnyObjectByType<GameSession>();
 var view=g.AddComponent<GardenBed202>();view.adapter=a;a.bed=view;view.lane=park;view.number=number;
 if(tomato){
 for(int k=0;k<7;k++)for(int d=-1;d<=1;d+=2)Tube(P(d*.326f,0,-1.62f+k*.539f),P(d*.326f,1.83f,-1.62f+k*.539f),.025f,"B19358",7);
 for(int d=-1;d<=1;d+=2)Tube(P(d*.326f,1.785f,-1.78f),P(d*.326f,1.785f,1.78f),.029f,pale);
 view.poles=Visual(g.transform,"Poles");
 for(int k=0;k<7;k++)for(int d=-1;d<=1;d+=2)Vine(P(d*.326f,0,-1.62f+k*.539f),k+d,true);
 view.fruit=Visual(g.transform,"RipeTomatoes");
 for(int k=0;k<7;k++)for(int d=-1;d<=1;d+=2)Vine(P(d*.326f,0,-1.62f+k*.539f),k+d,false);
 }else for(int k=0;k<7;k++)for(int h=-1;h<=1;h++)Cabbage(P(h*.478f,0,-1.61f+k*.53f),k+h);
 view.vegetable=Visual(g.transform,tomato?"TomatoLeaves":"Cabbages");
 for(int j=0;j<56;j++){
 var p=P(-.56f+j%4*.374f,0,-1.72f+j/4*.26f);
 for(int n=0;n<8;n++)Blade(p,Rad(n*.785f)*F(.096f,.231f)+V.up*F(.29f,.7f),.027f,shade[R.Range(2,7)]);}
 view.rice=Visual(g.transform,"Rice");
 for(int j=0;j<56;j++){
 var p=P(-.56f+j%4*.374f,0,-1.72f+j/4*.26f);
 Tube(p,p+V.up*.75f,.009f,"BFA047",4);
 Rod(p+V.up*.75f,p+P(.14f,.66f,0),.033f,.012f,"EABE50",6);}
 view.ripeGrain=Visual(g.transform,"Mature");
 foreach(int d in new[]{-1,1}){Box(.77f*d,.059f,0,.053f,.049f,3.96f,"FFD452");Box(0,.059f,1.96f*d,1.55f,.049f,.048f,"FFD452");}
 view.selection=Visual(g.transform,"Marker");
 }
 static void Garden(){
 Ground("Garden path",19,.082f,-7.32f,12.27f,12.73f,"C2A981",121);
 for(int j=0;j<2;j++){
 float z=j==0?-13.46f:-1.16f;
 for(int k=0;k<13;k++){
 float x=13+k;if(j==0&&x>=18&&x<=20)continue;
 Box(x,.65f,z,.096f,1.26f,.096f,oak);
 if(k<12&&(j!=0||x!=17))for(int h=0;h<2;h++)Box(x+.5f,.51f+h*.49f,z,1.03f,.106f,.083f,"B18154");}}
 for(int i=0;i<13;i++){float z=-13.42f+i;
 for(int d=-1;d<=1;d+=2){Box(19+d*6,.64f,z,.106f,1.23f,.106f,oak);
 if(i<12)for(int h=0;h<2;h++)Box(19+d*6,.51f+h*.49f,z+.5f,.081f,.105f,1.02f,"B18154");}
 if(i<8)Box(19,.102f,z,.97f,.074f,.61f,"C7BAA0");}
 for(int r=0;r<2;r++)for(int c=0;c<4;c++){
 float x=14.65f+c*2.4f+(c>=2?1.5f:0),z=-10.38f+5.31f*r;
 Box(x,.213f,z,1.52f,.29f,3.86f,"543526");
 for(int s=-1;s<=1;s+=2){
 for(int m=0;m<2;m++){
 Box(x+s*.76f,.18f+m*.165f,z,.069f,.157f,3.94f,m==0?"7B4C2E":"A77442");
 Box(x,.18f+m*.165f,z+s*1.952f,1.571f,.157f,.062f,m==0?"784932":"AF8052");}
 for(int j=-1;j<=1;j++)Box(x+s*.807f,.254f,z+j*1.854f,.09f,.449f,.117f,"71402A");
 for(int j=0;j<20;j++)Box(x+s*.336f,.359f,z-1.812f+j*.19f,.68f,F(.036f,.077f),.204f,j%2==0?"60432D":"674431");}
 for(int j=0;j<172;j++){var p=P(x+F(-.72f,.72f),.4f,z+F(-1.9f,1.9f));Blade(p,Rad(F(0,6.28f))*.114f,.031f,"895737");}
 Box(x-.59f,.61f,z-1.89f,.051f,.58f,.054f,oak);
 Box(x-.59f,.86f,z-1.904f,.39f,.211f,.034f,ivory);
 Box(x-.59f,.86f,z-1.93f,.345f,.172f,.021f,pine);
 for(int j=0;j<=c;j++)Box(x-.68f+j*.064f,.86f,z-1.948f,.029f,.088f,.016f,"F5CE78");
 Flush(park,"Bed"+r+c);
 AddPlot(r*4+c+1,x,z,c==0||c==2&&r==1);}
 for(int k=0;k<40;k++){
 V p=P(F(13,25),.34f,-1.31f);Spray(p,.49f,35,4);Flowers(p+V.up*.329f);}
 for(int k=0;k<9;k++){var p=P(13.4f+k*1.34f,.22f,-13.73f);if(Abs(p.x-19)<1.8f)continue;Spray(p,.44f,38,3);Flowers(p+V.up*.294f);}
 for(int s=-1;s<=1;s+=2){
 var p=P(19+s*.52f,.1f,-2.15f);
 Tube(p,p+V.up*1.14f,.416f,"3A6B76",20);
 for(int j=0;j<4;j++)Ring(p+V.up*(.084f+j*.34f),.415f,.028f,"274A52");
 Tube(p+V.up*1.14f,p+V.up*1.207f,.44f,coal,20);}
 for(int j=0;j<8;j++)Ring(P(18.28f,.153f+j*.043f,-3.16f),.368f,.023f,"2C665B");
 var can=P(18.83f,.138f,-10.47f);
 Rod(can,can+V.up*.365f,.201f,.179f,"547F74",20);Ring(can+V.up*.366f,.181f,.014f,coal);
 Rod(can+P(.109f,.117f,0),can+P(.476f,.381f,0),.049f,.028f,pine);
 Ring(can+P(-.167f,.243f,0),.159f,.022f,coal,true);
 Tube(P(17.88f,.08f,-13.04f),P(17.96f,1.57f,-13.55f),.032f,pale);
 Box(17.89f,.283f,-13.12f,.271f,.312f,.054f,"64726B");Box(17.96f,1.57f,-13.55f,.24f,.073f,.08f,red);
 Flush(park,"GardenTools");}
[MenuItem("LeftBehind/202/Rebuild garden lane")]
 public static void RunBuild(){
 UnityEditor.SceneManagement.EditorSceneManager.OpenScene(BuildBongdamScene.ScenePath);
 root=GameObject.Find("Building_202_Prototype").transform;
 park=new GameObject("202 | Community lane").transform;park.position=root.position;
 if(!AssetDatabase.IsValidFolder(path))AssetDatabase.CreateFolder("Assets/Art","Lane202");
 R.InitState(20272);swatches.Clear();colors=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"/Palette.asset");
 if(!colors){colors=new Texture2D(32,32,TextureFormat.RGBA32,false);colors.filterMode=FilterMode.Point;AssetDatabase.CreateAsset(colors,path+"/Palette.asset");}
 mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Lane details",mainTexture=colors};mat.SetFloat("_Smoothness",.16f);
 Object.FindAnyObjectByType<GameSession>().mapName="LB_202_GardenLane";
 Object.FindAnyObjectByType<HomeMotion202>().includeLane=true;
 Roads();Garden();Collision();
 for(int j=0;j<13;j++)CloneTree(-21+j*4.1f,-32+F(-.83f,1.1f),F(.98f,1.53f),j);
 for(int j=0;j<9;j++)CloneTree(13+j*2.04f,1.83f+F(-.48f,2),F(.9f,1.31f),j);
 for(int j=0;j<7;j++)CloneTree(-16.2f,-10+j*3.4f,1.16f,j);
 for(int j=0;j<6;j++)CloneTree(38,-34+j*5.51f,1.22f,j);
 for(int j=0;j<5;j++)CloneTree(26.8f,-11.62f+j*3.05f,.95f,j);
 for(int j=0;j<3;j++)CloneTree(-25.9f,-23+j*3.15f,1.25f,j);
 colors.Apply();EditorUtility.SetDirty(colors);AssetDatabase.SaveAssets();
 RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=21;RenderSettings.fogEndDistance=74;RenderSettings.fogColor=new Color(.68f,.791f,.831f);
 UnityEditor.SceneManagement.EditorSceneManager.SaveScene(park.gameObject.scene,"Assets/Scenes/LB_202_GardenLane.unity");
 }
 public static void Run(){RunBuild();Take();}
 public static void Take(){
 UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/LB_202_GardenLane.unity");System.IO.Directory.CreateDirectory("LaneCaptures");
 var root=GameObject.Find("Building_202_Prototype").transform;
 var cam=Camera.main;cam.transform.SetParent(null,true);
 GameObject.Find("Player").SetActive(false);
 cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.69f,.81f,.85f);cam.farClipPlane=80;
 void Shot(string id,Vector3 pos,Vector3 target,float fov){
 cam.transform.position=root.position+pos;cam.transform.LookAt(root.position+target);cam.fieldOfView=fov;
 var rt=new RenderTexture(1920,1200,24);cam.targetTexture=rt;cam.Render();cam.Render();RenderTexture.active=rt;
 var t=new Texture2D(1920,1200,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1200),0,0);t.Apply();System.IO.File.WriteAllBytes("LaneCaptures/"+id+".png",t.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=null;rt.Release();}

 for(int j=0;j<2;j++)Shot("court",P(-12.8f,10.6f,-34),P(5.1f,3.62f,-8),47);
 Shot("road",P(-10.4f,1.64f,-22.87f),P(7.4f,2.43f,-19.47f),53);
 Shot("trees",P(-13.09f,1.61f,-14.48f),P(-1.51f,2.09f,-15.34f),54);
 Shot("garden",P(21.8f,3.29f,-14.98f),P(17.7f,1.03f,-8.02f),49);
 Shot("crops",P(17.91f,1.57f,-12.86f),P(15.57f,1.01f,-9.41f),50);
 Shot("street",P(8.65f,2.08f,-23.98f),P(-1.3f,2.59f,-14),50);
 Shot("overview",P(12,21,-39),P(7.3f,1.4f,-11.8f),46);
 Shot("walk",P(10.53f,1.48f,-14.73f),P(-4.5f,2.44f,-15.95f),57);
 Shot("crossing",P(-5.1f,1.5f,-23.46f),P(2.45f,3.1f,-12.34f),59);
 Shot("harvest",P(18.42f,2.05f,-6.47f),P(20.79f,1.03f,-10.11f),54);
 Shot("plot",P(24.1f,4.16f,-12.93f),P(17.19f,1.38f,-7.32f),52);
 Shot("front",P(.24f,1.44f,-24.33f),P(1.8f,4.41f,-4),48);
 RenderSettings.fogStartDistance=45;RenderSettings.fogEndDistance=83;
 Shot("district",P(11.14f,24.05f,-33.42f),P(10.2f,1.45f,-11.38f),57);
 Shot("lane",P(-9.68f,23.81f,-27.12f),P(5.71f,2.16f,-11.75f),56);
 Shot("farm",P(17.95f,9.13f,-16.62f),P(18.85f,.77f,-7.86f),53);
 Debug.Log("LANE DONE");}}



