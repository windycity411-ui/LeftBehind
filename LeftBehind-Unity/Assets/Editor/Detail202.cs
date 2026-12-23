using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using R=UnityEngine.Random;

public static class Detail202 {
 const string path="Assets/Art/Block202V4";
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
 static void Tree(float x,float z,float h){
 var o=P(x,0,z);var p=o;
 for(int k=0;k<7;k++){
 var next=o+P(.09f*Sin(k),h*(k+1)/7,.12f*Cos(k));
 Rod(p,next,.198f-k*.024f,.174f-k*.024f,k%2==0?"584133":"654935",9);p=next;}
 for(int k=0;k<7;k++)Rod(o+V.up*.54f,o+Rad(k*.9f)*.59f,.126f,.027f,"604433",6);
 float offset=F(0,6);
 for(int k=0;k<16;k++){
 float a=offset+k*2.4f,t=k/16f;V start=o+V.up*h*(.31f+t*.61f);
 V joint=start+Rad(a)*F(.39f,.88f)+V.up*F(.46f,.95f);
 V tip=joint+Rad(a+.21f)*(1.34f-t*.84f)+V.up*F(.4f,.96f);
 Rod(start,joint,.103f-t*.05f,.055f,"584237",7);Rod(joint,tip,.062f,.019f,"6B5140",6);
 for(int j=-1;j<=1;j++){
 var end=tip+Rad(a+j*1.7f)*F(.38f,.86f)+V.up*F(-.19f,.67f);
 Rod(joint+(tip-joint)*.58f,end,.033f,.008f,"59452F",5);
 Spray(end,F(.64f,.99f),108,2+RoundToInt(t*3));}}
 }
 static void Gardens(){
 var court=root.Find("Courtyard");Hide(court,"Crown","Bark","Hedge","Leaf");
 for(int side=0;side<2;side++){
 float x=side==0?-6.7f:11.4f;
 for(int k=0;k<3;k++){Tree(x,-9+k*5.9f,F(4.45f,6.22f));
 for(int n=0;n<pts.Count;n++){var v=pts[n];if(v.z> -5.65f&&v.z<5.65f){if(side==0&&v.x> -5.28f)v.x=-5.28f+(v.x+5.28f)*.15f;if(side==1&&v.x<10.32f)v.x=10.32f+(v.x-10.32f)*.13f;pts[n]=v;}}
 Flush(court,"Zelkova"+side+k);}
 for(int j=0;j<38;j++){float z=-11.7f+j*.396f;
 V p=P(x+(side==0?.87f:-.87f)+F(-.3f,.32f),F(.24f,.59f),z);Spray(p,F(.44f,.67f),63,R.Range(2,5));}
 for(int j=0;j<460;j++){
 V p=P(x+F(-1.25f,1.25f),.01f,F(-14,4));
 for(int k=0;k<5;k++)Blade(p,Rad(k*1.25f)*F(.05f,.24f)+V.up*F(.08f,.42f),.035f,shade[R.Range(2,7)]);}
 float bx=side==0?-4:7.7f;
 for(int j=0;j<36;j++){
 V p=P(bx+F(-.77f,.77f),F(.52f,.75f),F(-7.51f,-4.8f));Spray(p,.34f,31,3);
 if(j%2==0)Flowers(p+V.up*.25f);}
 for(int j=0;j<10;j++)for(int edge=-1;edge<=1;edge+=2)Box(bx+.94f*edge,.407f,-7.74f+j*.35f,.165f,.095f,.34f,"AA9270");
 Box(bx,.457f,-6.16f,1.85f,.018f,3.25f,"51392A");
 for(int j=0;j<32;j++)Spray(P(bx+F(-.71f,.71f),.72f,F(-7.5f,-4.8f)),.29f,22,4);
 for(int j=0;j<4;j++){var a=Rad(.785f+j*PI/2);Tube(P(bx,3.57f,-8.4f)+a*.266f,P(bx,4.18f,-8.4f)+a*.266f,.018f,coal);}
 Rod(P(bx,.04f,-8.4f),P(bx,.53f,-8.4f),.22f,.106f,coal);
 Rod(P(bx,4.21f,-8.4f),P(bx,4.45f,-8.4f),.405f,.06f,pine,8);
 Flush(court,"Planting"+side);}
 for(int k=0;k<4;k++){float x=-.566f+k*.378f;Box(x,.193f,-10.28f,.37f,.316f,.091f,"835331");Box(x,.193f,-8.72f,.37f,.316f,.091f,"835331");}
 for(int d=-1;d<=1;d+=2)Box(.781f*d,.19f,-9.5f,.088f,.32f,1.54f,"94623D");
 for(int k=0;k<4;k++)for(int j=0;j<4;j++){var p=P(-.54f+k*.36f,.313f,-10.02f+j*.351f);for(int t=0;t<6;t++)Blade(p,Rad(t*1.05f)*.14f+V.up*F(.07f,.2f),.05f,shade[R.Range(3,7)]);}
 for(int i=0;i<200;i++){var l=P(F(-4.8f,9.6f),.041f,F(-11.9f,-4.39f));Blade(l,Rad(F(0,6.28f))*.126f,.042f,i%2==0?"AB7031":"907438");}
 for(int i=0;i<7;i++)for(int j=-1;j<=1;j++)Box(.1f+j*.089f,.049f,-5.5f-i,.048f,.017f,.86f,"E2AD4D");
 for(int i=0;i<15;i++)Box(-4.5f+i,.052f,-11.72f,.98f,.036f,.28f,coal);
 for(int j=0;j<220;j++)Box(-4.97f+j*.068f,.076f,-11.72f,.031f,.018f,.27f,"777F76");
 Flush(court,"Drainage");}
 static void Flowers(V p){
 for(int j=0;j<5;j++){
 V q=p+R.insideUnitSphere*.18f;Tube(q-V.up*.27f,q,.008f,"567340",4);
 for(int k=0;k<5;k++)Blade(q,Rad(k*1.256f)*.067f+V.up*.041f,.034f,j%2==0?"E4AB44":"EECC9A");}}
 static void Architecture(){
 var fade=root.GetComponent<Facade202>();
 for(int i=0;i<4;i++){
 var floor=fade.panels[i].transform;float y=3.2f*i;
 for(int j=-1;j<=1;j+=2){
 float x=j<0?-3.96f:9.13f;
 Tube(P(x,y,-4.34f),P(x,y+3.2f,-4.34f),.071f,"829089");
 for(int k=0;k<3;k++)Tube(P(x,y+.31f+k*1.24f,-4.34f),P(x,y+.37f+k*1.24f,-4.34f),.09f,coal);
 for(int k=0;k<7;k++)Box(x,y+.19f+k*.415f,-4.17f,.23f,.401f,.21f,k%2==0?"BFB599":"CBC3AB");}
 if(i>0){
 for(int j=-1;j<=1;j+=2){
 float x=j<0?-2.05f:1.89f;
 for(int k=-1;k<=1;k+=2)Box(x+1.57f*k,y+1.76f,-4.375f,.077f,1.78f,.093f,"EADDBF");
 Box(x,y+2.65f,-4.41f,3.36f,.08f,.41f,pine);
 Box(x,y+.96f,-4.41f,3.13f,.065f,.27f,"B1AD99");
 for(int k=0;k<3;k++)Box(x-.96f+k*.96f,y+.17f,-5.05f,.063f,.15f,.045f,"897D66");}
 Tube(P(-3.82f,y+1.24f,-4.95f),P(3.82f,y+1.24f,-4.95f),.042f,coal);
 Box(0,y+.4f,-4.95f,7.73f,.04f,.05f,coal);
 for(int k=0;k<5;k++)Box(-3.78f+k*1.89f,y+.73f,-4.96f,.076f,1.02f,.071f,coal);
 float u=i==2?-2.74f:2.73f;
 Unit(u,y+.7f,-4.59f);
 Tube(P(u,y+.64f,-4.41f),P(u+.73f,y+.64f,-4.41f),.031f,"B4AB8D");
 Tube(P(u+.73f,y+.64f,-4.41f),P(u+.73f,y+1.61f,-4.41f),.033f,"B4AB8D");
 if(i==1){Hide(floor,"Leaf");for(int k=0;k<8;k++){var p=P(-2.69f+k*.2f,y+.76f,-4.58f);Spray(p,.31f,21,4);if(k%2==0)Flowers(p+V.up*.2f);}}
 if(i==2){Tube(P(.24f,y+2.32f,-4.72f),P(3.48f,y+2.32f,-4.72f),.014f,coal);
 for(int j=0;j<3;j++){float x=.38f+j*.92f;float len=j==0?1.03f:.75f;
 for(int k=0;k<16;k++){
 V A(int n,float h)=>P(x+n*.049f,y+2.32f-h*len,-4.72f+.032f*Sin(n*1.36f)+.05f*h);
 Face(A(k,0),A(k+1,0),A(k+1,1),A(k,1),j==0?"C2AA86":j==1?"82999B":"E3D4B6",true);}
 for(int k=0;k<2;k++)Box(x+.07f+k*.64f,y+2.32f,-4.75f,.038f,.1f,.06f,oak);}}
 }
 for(int j=0;j<9;j++)Box(5.37f+j*.36f,y+.23f,-4.37f,.27f,.03f,.05f,"6E9780");
 for(int k=0;k<2;k++){
 float x=k==0?-4.37f:9.57f;
 for(int j=-1;j<=1;j++){
 float z=j*2.54f;
 Box(x,y+2.47f,z,.56f,.08f,2.07f,pine);Box(x,y+2.01f,z,.07f,.05f,1.86f,ivory);
 for(int t=-1;t<=1;t+=2)Box(x,y+1.62f,z+t*.93f,.09f,1.67f,.067f,ivory);}}
 Flush(floor,"Elevation"+i);}
 var entry=root.Find("Entry");
 for(int i=0;i<2;i++){float z=i==0?-4.23f:4.23f;
 Box(2.6f,13.35f,z,13.68f,.54f,.17f,"BFB89F");Box(2.6f,13.65f,z,13.82f,.09f,.32f,pine);}
 for(int j=-1;j<=1;j+=2){float x=2.6f+j*6.76f;
 Box(x,13.35f,0,.17f,.54f,8.5f,"BFB89F");Box(x,13.65f,0,.31f,.09f,8.52f,pine);}
 Box(6.62f,13.93f,.82f,3.64f,1.64f,3.15f,"B7AC92");Box(6.62f,14.81f,.82f,3.95f,.15f,3.41f,pine);
 for(int j=0;j<7;j++)Box(6.62f,13.69f+j*.102f,-.806f,1.53f,.065f,.12f,coal);
 Tube(P(7.7f,14.8f,1),P(7.7f,16.72f,1),.032f,coal);
 for(int i=0;i<4;i++)Tube(P(7.03f,15.45f+i*.34f,1),P(8.37f,15.45f+i*.34f,1),.018f,coal);
 for(int i=0;i<15;i++)Box(-1.66f+i*.25f,2.409f,-5.03f,.201f,.047f,1.8f,"92643F");
 for(int j=-1;j<=1;j+=2){
 float x=.1f+j*1.7f;
 Tube(P(x,1.83f,-5.65f),P(x,2.42f,-5.03f),.048f,pine);
 Box(.1f+j*.96f,1.14f,-4.17f,.113f,2.28f,.16f,coal);
 for(int k=0;k<8;k++)Box(x,.59f+k*.21f,-5.756f,.196f,.016f,.019f,bronze);}
 Box(.1f,2.24f,-4.16f,2.03f,.11f,.19f,coal);
 Box(-1.19f,1.36f,-4.2f,.295f,.49f,.15f,coal);
 Box(-1.19f,1.47f,-4.286f,.23f,.13f,.025f,"618A86");
 for(int i=0;i<12;i++)Box(-1.25f+i%3*.062f,1.33f-i/3*.048f,-4.29f,.036f,.027f,.013f,ivory);
 for(int i=0;i<6;i++){float x=2.2f+i%3*.47f,y=.62f+i/3*.34f;
 Box(x-.065f,y-.04f,-4.562f,.189f,.078f,.012f,ivory);
 Tube(P(x+.122f,y-.045f,-4.56f),P(x+.122f,y-.045f,-4.586f),.027f,bronze);}
 Box(2.67f,1.17f,-4.4f,1.58f,.08f,.56f,pine);
 for(int i=0;i<10;i++)Box(.1f,.085f,-4.38f-i*.084f,1.78f,.018f,.028f,"58665A");
 Flush(entry,"Entrance");
 var courtyard=root.Find("Courtyard");
 Ring(P(3.8f,.47f,-7.925f),.204f,.019f,coal,true);
 for(int j=0;j<9;j++){float a=j*PI*2/9;Tube(P(3.8f,.47f,-7.941f),P(3.8f+.2f*Cos(a),.47f+.2f*Sin(a),-7.941f),.008f,coal,5);}
 Tube(P(3.8f,.47f,-7.9f),P(3.8f,.47f,-7.98f),.06f,bronze);
 for(int i=0;i<2;i++){float x=4.17f+i*.15f;Tube(P(x,.47f,-7.92f),P(x,.47f,-7.99f),.049f,i==0?red:ivory);}
 for(int j=0;j<2;j++){float x=3.48f+j*1.04f;
 Tube(P(x,.14f,-7.98f),P(x,1.09f,-7.98f),.042f,coal);
 Tube(P(x,1.09f,-7.98f),P(x,1.09f,-7.04f),.042f,coal);}
 Flush(courtyard,"Power");}
 static void Unit(float x,float y,float z){
 Box(x,y,z,1.19f,.79f,.49f,"CECCB9");
 Tube(P(x-.147f,y,z-.23f),P(x-.147f,y,z-.26f),.327f,"46524E",24);
 for(int i=1;i<=5;i++)Ring(P(x-.147f,y,z-.278f),i*.064f,.009f,"ADAF9D",true);
 for(int i=0;i<8;i++){float a=PI*i/4;Tube(P(x-.147f,y,z-.28f),P(x-.147f+.318f*Cos(a),y+.318f*Sin(a),z-.28f),.01f,ivory,5);}
 for(int j=0;j<6;j++)Box(x+.37f,y-.23f+j*.05f,z-.256f,.23f,.024f,.02f,"6E7570");
 Box(x+.366f,y+.214f,z-.258f,.242f,.102f,.025f,"496875");}
 static void Rounded(Transform t,float radius,string id){
 var half=t.localScale*.5f;var r=Min(radius,Min(half.x,Min(half.y,half.z))*.93f);
 var inner=half-V.one*r;
 var v=new List<V>();var ns=new List<V>();var tri=new List<int>();var uv0=new List<Vector2>();
 float D(int i,float h)=>i<4?-h+i*r/3:h-(7-i)*r/3;
 void Grid(V a,V b,V c){
 int first=v.Count;
 for(int y=0;y<8;y++)for(int x=0;x<8;x++){
 float u=D(x,Abs(V.Dot(half,a))),w=D(y,Abs(V.Dot(half,b)));
 var s=a*u+b*w+c*Abs(V.Dot(half,c));var p=P(Clamp(s.x,-inner.x,inner.x),Clamp(s.y,-inner.y,inner.y),Clamp(s.z,-inner.z,inner.z));
 var n=(s-p).normalized;
 v.Add(p+n*r);ns.Add(n);uv0.Add(new Vector2(.5f+u/Abs(V.Dot(half,a))*.5f,.5f+w/Abs(V.Dot(half,b))*.5f));
 if(x<7&&y<7){int i=first+y*8+x;tri.AddRange(new[]{i,i+1,i+9,i,i+9,i+8});}
 }}
 Grid(V.right,V.up,V.forward);Grid(V.left,V.up,V.back);Grid(V.forward,V.up,V.left);Grid(V.back,V.up,V.right);Grid(V.right,V.back,V.up);Grid(V.right,V.forward,V.down);
 var m=new Mesh();m.SetVertices(v);m.SetNormals(ns);m.SetUVs(0,uv0);m.SetTriangles(tri,0);m.RecalculateTangents();m.RecalculateBounds();
 string file=path+"/Round"+id+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(file);
 if(old){EditorUtility.CopySerialized(m,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(m);m=old;}else AssetDatabase.CreateAsset(m,file);
 t.localScale=V.one;t.GetComponent<MeshFilter>().sharedMesh=m;}
 static void Room(){
 var home=root.Find("Home");var curtains=root.GetComponent<Facade202>().glass.transform;
 Hide(home,"Shade","Stem","Lamp base","Pillow","Quilt","Back");
 Hide(root.Find("Patina"),"Faded stripe");Hide(curtains,"Curtain","Leaf");
 foreach(string key in new[]{"Desk","Bedding","Chair","Cot","Panel","Worktop","Pinboard","Pot"}){var t=home.Find(key);if(t&&key!="Pot")Rounded(t,key=="Bedding"?.09f:.03f,key);}
 for(int k=0;k<2;k++){
 float x=-1.92f+k*3.64f;
 V Pleat(int j,int h){float f=h/15f;return P(x+j*.015f+.05f*f+.058f*Sin(f*PI*1.36f)*(k==1?1:-1),2.91f-f*2.01f+.022f*Sin(j*.44f)*f,3.4f+.082f*Sin(j*.659f+f*.55f));}
 for(int j=0;j<54;j++)for(int i=0;i<15;i++)Face(Pleat(j,i),Pleat(j+1,i),Pleat(j+1,i+1),Pleat(j,i+1),i==13?"9E6843":"C79865",true);
 for(int j=0;j<6;j++)Ring(P(x+.07f+j*.14f,2.918f,3.4f),.053f,.009f,bronze,true);}
 Tube(P(-2.08f,2.95f,3.4f),P(2.61f,2.95f,3.4f),.03f,coal);
 for(int i=0;i<18;i++){var p=P(-1.03f,1.28f,3.53f);var v=Rad(i*2.4f)*F(.08f,.26f)+V.up*F(.11f,.51f);Tube(p,p+v,.006f,pine,5);Blade(p+v*.5f,v*.67f,.067f,shade[i%6]);}
 Flush(curtains,"Drapery");
 for(int k=0;k<2;k++){
 float x=-.68f+k*.16f,z=2.77f+k*.53f;
 var a=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(a.GetComponent<Collider>());a.name="Cushion";a.transform.SetParent(home,false);a.transform.localPosition=P(x,.727f,z);a.transform.localScale=P(.61f,.233f,.65f);a.transform.localRotation=Quaternion.Euler(0,k*12-6,-8);
 a.GetComponent<Renderer>().sharedMaterial=home.Find("Bedding").GetComponent<Renderer>().sharedMaterial;Rounded(a.transform,.115f,"Pillow"+k);}
 V Cloth(int i,int j){float x=-.196f+i*.035f,t=j/40f;float z=3.65f-Min(1.36f,t*1.78f);float drop=Max(0,t*1.78f-1.36f);
 float fold=.012f*Sin(18*x+t*3)+.015f*Cos(9*x-8*t)+.012f*Sin(43*x+t)+.009f*Sin(j*.7f);
 return P(x,.724f+fold-drop+.018f*Cos(i*PI/5),z+drop*.088f+fold*.64f);}
 for(int i=0;i<49;i++)for(int j=0;j<40;j++){
 string c=i==2||i==5||j==37?"B3AE82":i<2||j>37?"22564F":(i/5+j/5)%2==0?"356961":"396E64";
 Face(Cloth(i,j),Cloth(i+1,j),Cloth(i+1,j+1),Cloth(i,j+1),c,true);}

 for(int k=0;k<3;k++){Box(-.57f+k*.778f,.219f,2.295f,.73f,.287f,.062f,"845032");Box(-.57f+k*.778f,.224f,2.25f,.204f,.033f,.051f,bronze);}
 for(int k=0;k<3;k++){
 float y=.146f+k*.211f;
 Box(-3.2f,y,2.485f,.59f,.205f,1.02f,"784330");Box(-3.2f,y,1.961f,.55f,.168f,.038f,"A4663E");
 Tube(P(-3.28f,y,1.915f),P(-3.12f,y,1.915f),.018f,bronze);}
 for(int k=0;k<5;k++)Tube(P(-2.714f+k*.117f,.51f,1.11f),P(-2.714f+k*.117f,.931f,1.065f),.025f,oak);
 Box(-2.48f,.951f,1.066f,.69f,.123f,.085f,"9A5D3A");
 for(int k=0;k<2;k++)Tube(P(-2.77f+k*.58f,.24f,1.11f),P(-2.77f+k*.58f,.24f,1.61f),.021f,coal);
 Tube(P(-1.88f,.828f,2.66f),P(-1.88f,.875f,2.66f),.167f,pine,28);
 Ring(P(-1.88f,.877f,2.66f),.137f,.009f,bronze);
 V baseP=P(-1.88f,.88f,2.66f),hinge=P(-1.73f,1.296f,2.7f),head=P(-2.06f,1.617f,2.48f);
 for(int j=-1;j<=1;j+=2){var offset=V.forward*j*.034f;Tube(baseP+offset,hinge+offset,.016f,coal);Tube(hinge+offset,head+offset,.016f,pine);}
 foreach(var pivot in new[]{hinge,head,baseP})Tube(pivot-V.forward*.06f,pivot+V.forward*.06f,.041f,bronze,16);
 Rod(head-V.up*.203f,head-V.up*.054f,.211f,.083f,pine,28);Ring(head-V.up*.205f,.211f,.014f,bronze);Tube(head-V.up*.208f,head-V.up*.203f,.197f,"FFE4A6",28);
 Tube(head-V.up*.079f,head,.079f,coal,24);
 for(int j=0;j<5;j++){
 float x=-3.4f+j*.11f;float y=1.04f+.22f-j*.0165f;
 Box(x,y+.003f,2.679f,.081f,.008f,.245f,ivory);
 Box(x,.964f,2.529f,.058f,.073f,.006f,"E4C689");}
 var mug=P(-3.34f,.825f,2.16f);
 Rod(mug,mug+V.up*.16f,.073f,.089f,"D3DEC9",24);Ring(mug+V.up*.163f,.088f,.009f,"6A8A78");
 Tube(mug+V.up*.161f,mug+V.up*.166f,.079f,"503227",24);
 Ring(mug+P(.099f,.088f,0),.049f,.012f,"D3DEC9",true);
 for(int k=0;k<3;k++){
 V a=P(-2.147f,.835f,2.055f+k*.044f),b=a+P(.253f,.001f,.082f-k*.018f);
 Tube(a,b,.012f,k==0?red:k==1?pine:bronze);Rod(a,a-P(.041f,0,.012f),.012f,.001f,pale);}
 for(int i=0;i<4;i++){float x=-3.24f+i*.46f;
 Box(x,1.834f+i%2*.17f,3.696f,.111f,.046f,.016f,"CCA569",i*6-9);}
 for(int k=0;k<2;k++){
 float x=2.8f+(k==0?-.37f:.37f);
 Box(x,.75f,2.363f,.024f,1.46f,.035f,"344657");
 for(int j=0;j<2;j++)Tube(P(x,.21f+j*.94f,2.337f),P(x,.32f+j*.94f,2.337f),.022f,"879492");}
 Box(2.8f,.969f,2.361f,.259f,.117f,.035f,coal);Box(2.8f,.969f,2.339f,.216f,.081f,.016f,ivory);
 for(int i=0;i<6;i++)Box(2.723f+i*.031f,.97f,2.327f,.017f,.049f,.01f,i%2==0?oak:pine);
 for(int j=-1;j<=1;j+=2)for(int i=0;i<50;i++){
 float x=-1.89f+i*.066f;Tube(P(x,.023f,.34f+j*1.49f),P(x+F(-.021f,.021f),.022f,.34f+j*F(1.54f,1.603f)),.008f,"CEAC82",4);}
 for(int j=0;j<3;j++){
 Box(-2.8f,.18f+j*.29f,-.91f,1.22f,.24f,.054f,oak);Box(-2.8f,.19f+j*.29f,-.975f,.45f,.036f,.076f,coal);
 Box(-2.076f,.18f+j*.29f,-.5f,.05f,.24f,.67f,"805134");}
 Box(-2.8f,1.17f,-.48f,.57f,.18f,.38f,"A64226");Box(-2.8f,1.279f,-.48f,.609f,.058f,.398f,coal);
 Tube(P(-2.94f,1.38f,-.48f),P(-2.66f,1.38f,-.48f),.027f,coal);
 for(int i=-1;i<=1;i+=2)Tube(P(-2.8f+i*.14f,1.3f,-.48f),P(-2.8f+i*.14f,1.38f,-.48f),.025f,coal);
 Flush(home,"Furnishings");
 var book=GameObject.Find("MomsDiary").transform;
 Box(.038f,.01f,-.501f,.891f,.692f,.017f,"F3DCAF");
 Box(.504f,.01f,0,.014f,.693f,.979f,"EDD6AC");
 for(int j=0;j<5;j++)Box(.045f,-.22f+j*.115f,-.513f,.85f,.024f,.013f,"C79D61");
 Box(.338f,.518f,0,.038f,.053f,1.026f,"794433");
 for(int k=-1;k<=1;k+=2){
 Box(.026f,.517f,.423f*k,.746f,.041f,.016f,"F9DA77");
 Box(.026f+k*.37f,.517f,0,.012f,.041f,.861f,"F9DA77");}
 Flush(book,"Binding");}
 public static void Build(Transform origin){
 var saved=R.state;R.InitState(20204);root=origin;
 if(!AssetDatabase.IsValidFolder(path))AssetDatabase.CreateFolder("Assets/Art","Block202V4");
 swatches.Clear();pts.Clear();normals.Clear();uv.Clear();ix.Clear();
 colors=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"/Palette.asset");
 if(!colors){colors=new Texture2D(32,32,TextureFormat.RGBA32,false);colors.filterMode=FilterMode.Point;AssetDatabase.CreateAsset(colors,path+"/Palette.asset");}
 mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="202 | modeled details",mainTexture=colors};mat.SetFloat("_Smoothness",.19f);
 try{Gardens();Architecture();Room();colors.Apply();EditorUtility.SetDirty(colors);AssetDatabase.SaveAssets();Debug.Log("V4 DETAILS "+swatches.Count);}
 finally{R.state=saved;}}
}
