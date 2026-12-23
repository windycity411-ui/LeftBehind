using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static class Bongdam202 {
 static Transform root,group;
 static Dictionary<string,Material> mats=new Dictionary<string,Material>();
 const string cream="E3D9BD", green="39665D", trim="F4EACF", iron="34454A", blue="527783", wood="A96B40", oak="D49758", gold="F3B53B", dark="253439";
 static Material M(string hex){
 if(mats.TryGetValue(hex,out var mat)&&mat)return mat;
 ColorUtility.TryParseHtmlString("#"+hex,out var c);
 mat=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")){color=c,name="202_"+hex,enableInstancing=true};
 mat.SetFloat("_Smoothness",.12f); mats[hex]=mat;return mat;}
 static Transform B(string n,float x,float y,float z,float w,float h,float d,string c,PrimitiveType type=PrimitiveType.Cube){
 var g=GameObject.CreatePrimitive(type);g.name=n;Object.DestroyImmediate(g.GetComponent<Collider>());
 var t=g.transform;t.SetParent(group,false);t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(w,h,d);
 g.GetComponent<Renderer>().sharedMaterial=M(c);return t;}
 static Transform G(string n){var t=new GameObject(n).transform;t.SetParent(root,false);return group=t;}
 static void Digits(float x,float y,float z,float s,string text,string c){
 foreach(char a in text){
 string mask=a=='2'?"1101101":a=='0'?"1111110":"0110000";
 for(int i=0;i<7;i++)if(mask[i]=='1'){
 bool horiz=i==0||i==3||i==6;
 float dx=horiz?0:i<=2?.28f:-.28f;
 float dy=i==0?.6f:i==3?-.6f:i==6?0:i==1||i==5?.3f:-.3f;
 B("Enamel",x+dx*s,y+dy*s,z,(horiz?.61f:.12f)*s,(horiz?.12f:.61f)*s,.04f,c);}
 x+=.82f*s;}}
 static void Window(float x,float y,float z,float w,bool lit){
 B("Reveal",x,y,z,w+.16f,1.69f,.12f,iron);
 for(int k=-1;k<=1;k++){
 float u=x+k*w/3;
 B("Glass",u,y,z-.07f,w/3-.045f,1.52f,.04f,lit?"F3C77D":k==0?"72949B":"60818D");
 B("Transom",u,y+.48f,z-.105f,w/3,.05f,.05f,trim);
 B("Reflection",u,y+.61f,z-.1f,w/3-.06f,.18f,.03f,lit?"FFE2A0":"A2B7B5");}
 B("Sill",x,y-.87f,z-.07f,w+.38f,.11f,.38f,trim);
 B("Header",x,y+.87f,z-.07f,w+.3f,.1f,.26f,cream);}
 static void Plant(float x,float y,float z,float s){
 for(int j=0;j<7;j++){
 float a=j*2.4f;var t=B("Leaf",x+Mathf.Cos(a)*s*.24f,y+s*.3f,z+Mathf.Sin(a)*s*.24f,.24f*s,.72f*s,.29f*s,j%3==0?"82964D":j%3==1?"426B46":"657D40",PrimitiveType.Sphere);
 t.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,35+j*4);}}
 public static void Dress(){
 mats.Clear();root=GameObject.Find("Building_202_Prototype").transform;
 var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.intensity=.88f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.76f;sun.transform.rotation=Quaternion.Euler(42,31,0);
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.62f,.67f,.73f);
 foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
 var n=r.name;
 r.sharedMaterial=M(n.StartsWith("Wall")||n.Contains("Parapet")?cream:n.Contains("Door")?green:n.Contains("Tread")?"B3AD9D":n.Contains("Slab")?"CBA679":"9C9E91");}
 var fade=root.gameObject.AddComponent<Facade202>();
 fade.actor=GameObject.Find("Player").transform;
 fade.panels=new GameObject[4];
 for(int i=0;i<4;i++){
 float y=i*3.2f;
 fade.panels[i]=G("Street elevation "+(i+1)).gameObject;
 if(i>0)B("Infill",2.6f,y+2,-4,13.2f,2,.18f,cream);
 else B("Lintel",.1f,2.6f,-4,2,.8f,.25f,cream);
 B("Belt",2.6f,y+3.08f,-4.11f,13.6f,.24f,.34f,trim);
 B("Shadow line",2.6f,y+2.91f,-4.1f,13.5f,.09f,.21f,green);
 B("Stair tower",6.65f,y+1.6f,-4.16f,4.64f,3.2f,.35f,green);
 for(int j=0;j<4;j++)B("Tower groove",4.58f+j*.125f,y+1.6f,-4.36f,.045f,3.2f,.06f,"71978A");
 if(i==3)Digits(5.78f,y+1.6f,-4.38f,1.22f,"202",trim);
 else Window(6.79f,y+1.6f,-4.39f,2.3f,i==1);
 if(i==0){Window(-2.52f,1.62f,-4.19f,1.84f,false);Window(2.8f,1.62f,-4.19f,1.86f,false);}
 else{
 Window(-2.05f,y+1.76f,-4.18f,3.04f,i==1);Window(1.89f,y+1.76f,-4.18f,3.05f,i==2);
 B("Balcony",-.03f,y+.16f,-4.49f,7.82f,.22f,1.08f,cream);
 for(int j=0;j<24;j++)B("Baluster",-3.8f+j*.33f,y+.7f,-4.95f,.035f,.94f,.04f,iron);
 B("Rail",0,y+1.19f,-4.95f,7.74f,.075f,.09f,iron);
 for(int j=-1;j<=1;j++)B("Return",j*3.8f,y+1.19f,-4.57f,.07f,.08f,.8f,iron);
 if(i==1){B("Terracotta",-2,y+.45f,-4.56f,1.64f,.35f,.48f,"A55336");for(int j=0;j<4;j++)Plant(-2.6f+j*.4f,y+.6f,-4.56f,.68f);}}
 B("Downpipe",4.06f,y+1.6f,-4.4f,.12f,3.2f,.12f,"89968A");
 for(int j=0;j<5;j++)B("Rain mark",3.22f+j*.085f,y+.8f-j*.02f,-4.133f,.075f,.35f+j*.043f,.015f,"C9C2AA");
 for(int k=0;k<2;k++){
 float x=k==0?-4.155f:9.355f,sign=k==0?-1:1;
 B("Side cornice",x,y+3.05f,0,.31f,.27f,8.3f,trim);
 for(int j=-1;j<=1;j++){
 float z=j*2.54f; B("Side frame",x,y+1.6f,z,.13f,1.66f,1.84f,iron);
 for(int a=-1;a<=1;a+=2)B("Side glass",x+sign*.09f,y+1.6f,z+a*.424f,.06f,1.5f,.79f,blue);
 B("Side sill",x,y+.75f,z,.46f,.1f,2,trim);}}
 if(i<3){G("Stair rails "+i);
 for(int k=0;k<2;k++){
 float x=k==0?6.88f:6.32f;
 for(int j=0;j<=4;j++)B("Post",x,y+.45f+(k==0?j:8-j)*.4f,-1.75f+j,.048f,.9f,.048f,iron);
 B("Handrail",x,y+(k==0?1.7f:3.3f),.25f,.1f,.1f,4.31f,wood).localRotation=Quaternion.Euler(k==0?-21.8f:21.8f,0,0);}}
 }
 G("Entry");
 B("Roof trim",2.6f,13.06f,0,13.9f,.2f,8.67f,green);
 B("Canopy",.1f,2.54f,-4.93f,3.84f,.22f,2,green);
 B("Canopy edge",.1f,2.43f,-5.95f,3.85f,.06f,.06f,gold);
 B("Plate",.1f,2.76f,-5.82f,1.38f,.54f,.14f,iron);Digits(-.17f,2.76f,-5.91f,.34f,"202",trim);
 for(int j=-1;j<=1;j+=2){B("Pillar",.1f+j*1.7f,1.23f,-5.65f,.19f,2.47f,.19f,green);B("Foot",.1f+j*1.7f,.24f,-5.65f,.34f,.48f,.34f,"89887B");}
 B("Doormat",.1f,.055f,-4.72f,1.87f,.05f,1.02f,iron);
 group=root.Find("Floor_1F/FrontDoor_1F");
 // single leaf after the 2026-12-23 door-width halving (0.9 m door)
 B("Door inset",.47f,1.44f,-.082f,.75f,1.18f,.035f,iron);
 B("Door glass",.47f,1.44f,-.11f,.67f,1.1f,.03f,blue);
 B("Pull",.72f,1.09f,-.18f,.06f,.58f,.08f,gold);
 B("Kick plate",.45f,.19f,-.09f,.85f,.28f,.04f,iron);
 G("Mailbox");
 for(int j=0;j<6;j++){float x=2.2f+j%3*.47f,y=.62f+j/3*.34f;B("Post box",x,y,-4.46f,.45f,.32f,.17f,green);B("Slot",x,y+.07f,-4.56f,.31f,.035f,.02f,dark);}
 Yard();Room();
 G("Guard rails");
 for(int i=0;i<2;i++){
 float x=i==0?5.3f:7.94f,y=i*9.6f;
 B("End rail",x,y+1,-1.5f,2.54f,.085f,.085f,green);
 for(int j=0;j<8;j++)B("End post",x-1.18f+j*.33f,y+.5f,-1.5f,.05f,1,.05f,iron);}
 G("Patina");
 for(int i=0;i<8;i++){
 B("Rubbed oak",-3.51f+i*.25f,4.002f,1.884f,.045f+(i%3)*.047f,.015f,.014f,"DCA86B");
 B("Locker scuff",2.48f+(i%3)*.048f,3.36f+i*.074f,2.394f,.056f,.013f,.014f,"928673").localRotation=Quaternion.Euler(0,0,13);}
 for(int j=0;j<4;j++){
 B("Faded stripe",-.08f+j*.38f,3.96f,3,.023f,.009f,1.34f,"789383");
 B("Book band",-3.4f+j*.11f,4.17f,2.524f,.091f,.02f,.02f,"D1B887");}
 for(int j=0;j<5;j++)B("Tape",-3.24f+(j%4)*.46f,5.03f+(j%2)*.17f,3.717f,.14f,.064f,.014f,"D3B981").localRotation=Quaternion.Euler(0,0,11-j*6);
 Finish202.Apply(root);
 }
 static void Yard(){
 G("Courtyard");
 B("Grass",2,-.05f,-4,22,.11f,22,"758452");
 for(int k=0;k<2;k++){
 float x=k==0?-6.7f:11.4f;
 for(int i=0;i<3;i++){
 float z=-9+i*5.9f;
 B("Bark",x,1.37f,z,.32f,2.9f,.31f,"664936");
 for(int a=0;a<5;a++){
 float ang=a*2.33f;
 B("Crown",x+Mathf.Cos(ang)*.82f,3.2f+a*.36f,z+Mathf.Sin(ang)*.8f,2.4f,2.55f,2.27f,a<2?"436344":a<4?"698642":"849548",PrimitiveType.Sphere);}
 }
 for(int i=0;i<12;i++)B("Hedge",x+(k==0?.86f:-.86f),.35f,-11+i*1.22f,1.34f,.87f,1.62f,i%3==0?"627939":"547047",PrimitiveType.Sphere);
 }
 for(int i=0;i<15;i++)B("Curb",i-4.5f,.066f,-12.08f,.99f,.13f,.19f,"8D8B80");
 B("Footpath",.1f,.021f,-13.61f,2.34f,.04f,3.05f,"BAAF99");
 for(int i=-5;i<10;i++)for(int j=0;j<8;j++)B("Paver",i+.5f,.006f,-4.5f-j,.983f,.04f,.983f,(i+2*j)%4==0?"AEA994":"C3BDA8");
 for(int i=0;i<7;i++)B("Guide",.1f,.035f,-5.5f-i,.34f,.015f,.94f,"DBA34C");
 for(int k=0;k<2;k++){
 float x=k==0?-4:7.7f;
 B("Raised bed",x,.19f,-6.16f,2,.38f,3.5f,"998F79");
 B("Earth",x,.4f,-6.16f,1.86f,.06f,3.36f,"594337");
 for(int j=0;j<8;j++)Plant(x+(j%2-.5f)*.86f,.44f,-4.99f-j/2*.8f,1.06f);
 B("Lamp post",x,1.94f,-8.4f,.12f,3.88f,.12f,iron);
 B("Lamp",x,3.88f,-8.4f,.38f,.52f,.38f,"FFE3A0");B("Cap",x,4.18f,-8.4f,.57f,.1f,.57f,iron);}
 for(int i=0;i<3;i++)B("Timber stack",5.95f,.14f+i*.19f,-9.1f,2.26f,.17f,.53f,i==1?oak:wood);
 for(int i=0;i<4;i++)B("Unfinished fence",5.1f+i*.44f,.72f,-9.67f,.42f,1.35f+i*.06f,.12f,wood);
 B("Brace",5.8f,.78f,-9.76f,1.92f,.16f,.08f,oak).localRotation=Quaternion.Euler(0,0,28);
 var pl=GameObject.Find("Pickup_ScrapWood");pl.GetComponent<Renderer>().enabled=false;var courtyard=group;group=pl.transform;
 for(int i=0;i<4;i++)B("Plank",0,-.36f+i*.24f,0,2.12f,.21f,.92f,i%2==0?wood:oak);
 for(int j=-1;j<=1;j+=2)B("Strap",j*.65f,0,0,.11f,1,.96f,iron);
 group=GameObject.Find("Pickup_Rice").transform;
 B("Lid",0,.49f,0,1.12f,.12f,1.12f,green);B("Rice tag",0,0,-.51f,.52f,.32f,.04f,"A84A31");
 group=courtyard;
 var gen=GameObject.Find("Generator_Main");gen.GetComponent<Renderer>().sharedMaterial=M(green);
 for(int j=-1;j<=1;j+=2){
 B("Steel frame",4+j*.54f,.55f,-7.5f,.075f,1,.85f,iron);
 B("Rubber foot",4+j*.39f,.13f,-7.5f,.22f,.19f,.92f,dark);}
 B("Tank",4,.96f,-7.5f,1.2f,.2f,.88f,"CF6331");B("Cap",4.29f,1.1f,-7.5f,.2f,.07f,.2f,dark);
 for(int j=0;j<6;j++)B("Vent",3.8f,.27f+j*.082f,-7.87f,.43f,.04f,.045f,dark);
 B("Control",4.25f,.59f,-7.88f,.33f,.36f,.07f,iron);B("Meter",4.25f,.66f,-7.93f,.21f,.1f,.04f,gold);
 }
 static void Room(){
 G("Home");group.localPosition=Vector3.up*3.2f;
 for(int i=0;i<16;i++)B("Oak seam",0,.004f,-3.75f+i*.5f,7.76f,.006f,.011f,wood);
 B("Rug",-.28f,.014f,.34f,3.3f,.02f,3,"99533F");
 for(int i=-1;i<=1;i+=2){B("Rug border",-.28f+i*1.5f,.028f,.34f,.053f,.012f,2.8f,cream);B("Rug border",-.28f,.028f,.34f+i*1.34f,3,.012f,.053f,cream);}
 B("Desk",-2.6f,.76f,2.42f,2.16f,.12f,1.06f,wood);
 for(int j=-1;j<=1;j+=2)B("Panel",-2.6f+j*.93f,.38f,2.42f,.12f,.76f,.96f,"754736");
 var diary=GameObject.Find("MomsDiary").transform;diary.position=root.position+new Vector3(-2.59f,4.07f,2.21f);diary.localScale=new Vector3(.48f,.09f,.36f);diary.rotation=Quaternion.Euler(0,-14,0);
 diary.GetComponent<Renderer>().sharedMaterial=M(gold);
 var old=group;group=diary;
 B("Spine",-.44f,.02f,0,.15f,1.07f,1.04f,"AE4227");B("Label",.07f,.52f,.12f,.48f,.09f,.31f,trim);
 B("Seal",.07f,.59f,.12f,.19f,.05f,.11f,"AA4525");B("Ribbon",.32f,.25f,-.52f,.08f,.12f,.27f,"AE4227");group=old;
 for(int j=0;j<5;j++)B("Books",-3.4f+j*.11f,1.04f,2.68f,.1f,.44f-j*.033f,.29f,j%2==0?green:"A94932");
 B("Lamp base",-1.88f,.87f,2.66f,.33f,.08f,.32f,iron);B("Stem",-1.88f,1.17f,2.66f,.045f,.64f,.045f,iron);
 B("Shade",-1.88f,1.49f,2.66f,.49f,.14f,.49f,"FFD583",PrimitiveType.Cylinder);
 var l=new GameObject("Reading light").AddComponent<Light>();l.transform.SetParent(group,false);l.transform.localPosition=new Vector3(-2.1f,1.31f,2.34f);l.type=LightType.Point;l.color=new Color(1,.72f,.38f);l.intensity=.19f;l.range=3;
 B("Pinboard",-2.56f,1.66f,3.82f,2.1f,1.16f,.09f,wood);
 for(int i=0;i<4;i++){B("Letter",-3.24f+i*.46f,1.6f+i%2*.17f,3.76f,.37f,.52f,.02f,i==2?"DBB567":trim).localRotation=Quaternion.Euler(0,0,8-i*5);B("Pin",-3.24f+i*.46f,1.79f+i%2*.17f,3.74f,.043f,.044f,.04f,"993C24");}
 var interior=group; G("Interior glass"); group.localPosition=Vector3.up*3.2f;root.GetComponent<Facade202>().glass=group.gameObject;
 for(int i=0;i<2;i++){
 float x=-.85f+i*2.18f;
 B("Window casing",x,1.87f,3.81f,2.18f,1.77f,.12f,green);
 for(int j=0;j<2;j++){
 float u=x-.53f+j*1.06f;
 B("Pane",u,1.87f,3.73f,1.01f,1.66f,.06f,"93B5BF");
 B("Sky",u,2.43f,3.69f,1.01f,.49f,.03f,"C9DBD1");
 B("Horizon",u,2.16f,3.66f,1.01f,.045f,.07f,trim);}
 B("Ledge",x,.97f,3.69f,2.22f,.09f,.38f,oak);}
 for(int i=0;i<2;i++)for(int j=0;j<6;j++)B("Curtain",-1.87f+i*3.72f+j*.122f,1.89f,3.48f+(j%2)*.07f,.14f,1.92f,.12f,j%2==0?"C18B4E":"D7A568");
 B("Pot",-1.03f,1.15f,3.53f,.32f,.15f,.32f,"B95636",PrimitiveType.Cylinder);Plant(-1.03f,1.3f,3.53f,.66f);
 group=interior;B("Baseboard",0,.09f,3.83f,7.8f,.18f,.08f,wood);
 B("Chair",-2.48f,.48f,1.36f,.71f,.11f,.62f,wood);
 for(int j=-1;j<=1;j+=2){
 B("Backrest",-2.48f+j*.29f,.5f,1.11f,.07f,1,.07f,iron);
 B("Leg",-2.48f+j*.29f,.24f,1.6f,.07f,.48f,.07f,iron);}
 B("Back",-2.48f,.88f,1.11f,.71f,.27f,.08f,oak);
 for(int i=0;i<4;i++)for(int j=0;j<4;j++)B("Writing",-3.24f+i*.46f,1.65f+i%2*.17f-j*.064f,3.728f,.21f+(j%2)*.05f,.012f,.009f,"927054");
 for(int i=0;i<5;i++)B("Gilt",-3.4f+i*.11f,1.12f,2.527f,.09f,.027f,.019f,gold);
 B("Cot",.21f,.22f,3,2.52f,.4f,1.31f,wood);B("Bedding",.21f,.51f,3,2.51f,.22f,1.34f,trim);
 B("Quilt",.62f,.67f,3,1.67f,.17f,1.36f,green);B("Pillow",-.68f,.7f,3,.54f,.19f,.98f,cream);
 for(int i=0;i<5;i++)B("Locker vent",2.8f,1.12f+i*.054f,2.38f,.46f,.025f,.03f,iron);
 B("Handle",2.53f,.75f,2.36f,.06f,.28f,.08f,trim);
 B("Pegboard",-3.8f,1.69f,-.47f,.09f,1.04f,1.79f,green);
 for(int i=0;i<5;i++){B("Tool",-3.69f,1.65f,-1+i*.26f,.08f,.44f,.075f,oak);B("Head",-3.69f,1.91f,-1+i*.26f,.09f,.11f,.21f,iron);}
 B("Worktop",-2.8f,1.04f,-.5f,1.51f,.1f,.88f,oak);
 for(int j=0;j<2;j++)B("Burner",-3.05f+j*.5f,.83f,-2.5f,.37f,.03f,.37f,dark,PrimitiveType.Cylinder);
 }
}
