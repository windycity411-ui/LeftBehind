using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using LeftBehind.Runtime;

// Also upgrade the in-memory copy used for Play and builds. Never save over a hand-edited scene.
public sealed class FirstDayScene : IProcessSceneWithReport
{
    public int callbackOrder => 0;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (scene.path != BuildBongdamScene.ScenePath) return;
        T Find<T>(string id=null) where T:Component
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var item in root.GetComponentsInChildren<T>(true))
                    if (id == null || item.name == id) return item;
            throw new BuildFailedException("Missing Bongdam object: " + (id ?? typeof(T).Name));
        }
        var session=Find<GameSession>();
        if (session.TryGetComponent<FirstDayQuest>(out var first))
        {
            if (!session.GetComponent<GardenQuest>()) BuildBongdamScene.InstallGarden(first,
                Find<CropPlotAdapter>("CropPlot_01"), Find<PickupAdapter>("Pickup_ScrapWood"));
            return;
        }
        var market=Find<Transform>("Building_UrbanCenterPlaza").position;
        market.y=0;
        BuildBongdamScene.InstallFirstDay(session,Find<Transform>("Building_202_Prototype").position,
            market,Find<PlayerAdapter>(),Find<QuestItemAdapter>("MomsDiary"));
    }
}

public static partial class BuildBongdamScene
{
    public static void InstallGarden(FirstDayQuest first,CropPlotAdapter original,PickupAdapter wood)
    {
        var session=first.GetComponent<GameSession>();
        var garden=session.gameObject.AddComponent<GardenQuest>();
        garden.first=first;
        garden.wood=wood;
        var center=original.transform.position;
        var timber=CreateMat("GardenTimber",new Color(.56f,.32f,.14f));
        var frame=new GameObject("GardenFrame");
        frame.transform.SetParent(first.transform,false);
        garden.edging=frame;
        garden.beds=new CropPlotAdapter[3];
        garden.beds[0]=original;
        for (int i=0;i<3;i++)
        {
            var pos=center+Vector3.right*(i==0?0:i==1?-1.75f:1.75f);
            if (i!=0)
            {
                var bed=CreateProp<CropPlotAdapter>(session,"yard_bed_0"+(i+1),pos,original.transform.localScale,
                    new Color(.35f,.22f,.1f));
                bed.transform.SetParent(first.transform,true);
                garden.beds[i]=bed;
                bed.locked=true;
            }
            foreach (int side in new[]{-1,1})
            {
                MakeBox(frame.transform,"Edge",pos+new Vector3(0,.04f,side*.76f),new Vector3(1.6f,.36f,.08f),timber);
                MakeBox(frame.transform,"Edge",pos+new Vector3(side*.76f,.04f,0),new Vector3(.08f,.36f,1.48f),timber);
            }
        }
        var sign=new GameObject("insp_garden");
        sign.transform.SetParent(first.transform,false);
        sign.transform.position=center+new Vector3(0,.65f,1.35f);
        var a=sign.AddComponent<InspectableAdapter>();
        garden.sign=a;
        a.session=session;
        a.targetId=sign.name;
        a.displayName="텃밭 팻말";
        a.allowInteract=false;
        MakeBox(sign.transform,"Post",Vector3.down*.4f,new Vector3(.1f,.8f,.1f),timber);
        var board=MakeBox(sign.transform,"hs_garden",Vector3.zero,new Vector3(.9f,.48f,.1f),timber);
        var hit=board.AddComponent<InspectHotspot>();
        hit.hotspotId="hs_garden";
        a.hotspots=new[]{hit};
        var cam=new GameObject("InspectCam").transform;
        cam.SetParent(sign.transform,false);
        cam.localPosition=new Vector3(0,.45f,1.2f);
        cam.LookAt(sign.transform.position);
        a.inspectCameraPoint=cam;
    }

    public static void InstallFirstDay(GameSession session, Vector3 origin, Vector3 market,
        PlayerAdapter player, QuestItemAdapter diary)
    {
        const string path="Assets/Game/Data/Quests/";
        var go=session.gameObject;
        Transform Find(string id)
        {
            foreach (var sceneRoot in go.scene.GetRootGameObjects())
                foreach (var t in sceneRoot.GetComponentsInChildren<Transform>(true))
                    if (t.name==id) return t;
            throw new BuildFailedException("Missing " + id);
        }
        var table=go.AddComponent<QuestTextTable>();
        table.jsonAsset=AssetDatabase.LoadAssetAtPath<TextAsset>(path+"quest_text_ko.json");
        go.AddComponent<NarrationBar>().textTable=table;
        go.AddComponent<ObjectiveHud>().textTable=table;
        go.AddComponent<AudioSource>().playOnAwake=false;
        var view=go.AddComponent<InspectView>();
        view.session=session;
        view.playerAdapter=player;
        view.targetCamera=player.GetComponentInChildren<Camera>(true);
        if (!view.targetCamera.GetComponent<AudioListener>()) view.targetCamera.gameObject.AddComponent<AudioListener>();
        view.indoorWallTransparency=go.GetComponent<IndoorWallTransparency>();
        var q=go.AddComponent<FirstDayQuest>();
        q.player=player.transform;
        q.definition=AssetDatabase.LoadAssetAtPath<TextAsset>(path+"q_first_day.json");
        if (!q.definition || !table.jsonAsset) throw new BuildFailedException("Missing first day JSON");
        var cfg=JsonUtility.FromJson<FirstDayData>(q.definition.text);
        q.stations=new InspectableAdapter[cfg.inspections.Length];
        var root=new GameObject("q_first_day").transform;
        root.SetParent(go.transform,false);
        Transform Point(Transform parent,string id,Vector3 pos)
        {
            var tr=new GameObject(id).transform;
            tr.SetParent(parent,false);
            tr.localPosition=pos;
            return tr;
        }
        var wood=CreateMat("Oak",new Color(.49f,.28f,.14f));
        var metal=CreateMat("Panel",new Color(.45f,.5f,.52f));
        var dark=CreateMat("Ink",new Color(.07f,.09f,.13f));
        var cream=CreateMat("Rice",new Color(.98f,.91f,.73f));
        var red=CreateMat("Lever",new Color(.9f,.2f,.08f));
        var blue=CreateMat("Water",new Color(.24f,.65f,.92f));
        var f2=origin+Vector3.up*FloorHeight;
        var f3=origin+Vector3.up*FloorHeight*2;
        var spawn=Point(root,"spawn_home_2f",f2+new Vector3(.5f,0,-.7f));
        q.player.position=spawn.position+Vector3.up*(q.player.position.y-f2.y);
        q.home=Point(root,"home_202",f2+new Vector3(1.2f,0,1.4f));
        MakeBox(root,"Bed",f2+new Vector3(1.75f,.3f,-.7f),new Vector3(1.2f,.6f,2),cream);
        MakeBox(root,"Nightstand",f2+new Vector3(1.75f,.35f,.65f),new Vector3(.55f,.7f,.55f),wood);
        MakeBox(root,"prop_phone",f2+new Vector3(1.75f,.72f,.65f),new Vector3(.1f,.04f,.2f),dark);
        MakeBox(root,"Wall_Mom",f2+new Vector3(-.5f,1.4f,2.95f),new Vector3(.12f,2.8f,2),cream);
        MakeBox(root,"Wall_Mom_South",f2+new Vector3(-2.25f,1.4f,.6f),new Vector3(3.5f,2.8f,.12f),cream);
        CreateInteractiveDoor(root,session,"RoomDoor_Mom","엄마 방",f2+new Vector3(-.5f,0,1.95f),
            new Vector3(.1f,2.1f,1.35f),new Vector3(0,1.05f,-.675f),90,wood);
        Find("RoomDoor_Mom").GetComponent<RoomDoorAdapter>().isOpen=true;
        q.lamp=Point(root,"HomeLight",f2+Vector3.up*2.6f).gameObject.AddComponent<Light>();
        q.lamp.range=8; q.lamp.intensity=3; q.lamp.enabled=false;
        q.thirdDoor=Find("RoomDoor_3F").GetComponent<RoomDoorAdapter>();
        q.thirdDoor.isOpen=false;
        q.minji=Point(root,"npc_minji",f3+new Vector3(1.7f,0,-1.15f));
        MakeBox(q.minji,"Body",new Vector3(0,.6f,0),new Vector3(.5f,1.2f,.35f),blue);
        MakeBox(q.minji,"Head",new Vector3(0,1.43f,0),Vector3.one*.45f,cream);
        MakeBox(q.minji,"Hair",new Vector3(0,1.66f,0),new Vector3(.49f,.16f,.49f),dark);
        foreach (int side in new[]{-1,1})
            MakeBox(q.minji,"Eye",new Vector3(.23f,1.46f,.09f*side),Vector3.one*.04f,dark);
        q.face=Point(q.minji,"DialogueCam",new Vector3(1.4f,1.5f,0));
        q.face.LookAt(q.minji.position+Vector3.up*1.25f);
        MakeBox(root,"Table",f3+new Vector3(.5f,.4f,-1.1f),new Vector3(1.2f,.8f,1),wood);
        MakeBox(root,"prop_empty_ricecooker",f3+new Vector3(.5f,1,-1.1f),Vector3.one*.4f,cream);

        var shell=Find("Building_UrbanCenterPlaza");
        var extent=shell.localScale*.5f;
        shell.gameObject.SetActive(false);
        var front=market-Vector3.right*extent.x;
        MakeBox(root,"Wall_Market0_E",market+new Vector3(extent.x,1.6f,0),new Vector3(.2f,3.2f,2*extent.z),metal);
        foreach (int side in new[]{-1,1})
        {
            MakeBox(root,"Wall_Market0_End",market+new Vector3(0,1.6f,side*extent.z),new Vector3(2*extent.x,3.2f,.2f),metal);
            MakeBox(root,"Wall_Market0_W",front+new Vector3(0,1.6f,side*(extent.z+1)/2),new Vector3(.2f,3.2f,extent.z-1),metal);
        }
        CreateInteractiveDoor(root,session,"FrontDoor_Market0","중앙상가 정문",front+Vector3.forward,
            new Vector3(.12f,2.2f,2),new Vector3(0,1.1f,-1),-90,wood);
        q.marketDoor=Find("FrontDoor_Market0");
        q.marketDoor.GetComponent<RoomDoorAdapter>().isOpen=true;
        CreatePickup(session,"search_box_01","ScrapWood",2,f2+new Vector3(8.65f,.3f,-3.45f),wood.color);
        CreatePickup(session,"search_box_02","InstantNoodles",1,f3+new Vector3(8.65f,.3f,-3.45f),cream.color);
        CreatePickup(session,"search_box_03","ScrapWood",1,front+new Vector3(3,.3f,-3),wood.color);

        InstallGarden(q,Find("CropPlot_01").GetComponent<CropPlotAdapter>(),
            Find("Pickup_ScrapWood").GetComponent<PickupAdapter>());
        UnityEngine.Object.DestroyImmediate(diary);
        for (int i=0;i<cfg.inspections.Length;i++)
        {
            var spec=cfg.inspections[i];
            Vector3 pos=spec.step switch {
                1 => f2+new Vector3(-2.35f,.85f,2.85f),
                2 => f2+new Vector3(3.8f,1.6f,-.45f),
                4 => front+new Vector3(4,.65f,1),
                5 => f3+new Vector3(-1.9f,.9f,2.7f),
                _ => throw new BuildFailedException(spec.inspectId)
            };
            var tr=Point(root,spec.inspectId,pos);
            var station=tr.gameObject.AddComponent<InspectableAdapter>();
            q.stations[i]=station;
            station.session=session;
            station.targetId=spec.step==4?"market0_supply_rice":spec.inspectId;
            station.displayName=spec.label;
            station.enterTextId=spec.enterTextId;
            station.inspectCameraPoint=Point(tr,"InspectCam",new Vector3(spec.camera[0],spec.camera[1],spec.camera[2]));
            station.inspectCameraPoint.LookAt(pos);
            if (spec.step==1)
            {
                MakeBox(tr,"Desk",new Vector3(0,-.425f,0),new Vector3(1.6f,.85f,.85f),wood);
                MakeBox(tr,"Pen",new Vector3(.1f,.02f,0),new Vector3(.03f,.04f,.3f),dark);
                var book=Find("MomsDiary");
                book.SetParent(tr,false);
                book.name="hs_diary"; book.localPosition=new Vector3(-.28f,.06f,0);
                MakeBox(tr,"hs_photo",new Vector3(.45f,.2f,.2f),new Vector3(.32f,.4f,.06f),cream);
            }
            if (spec.step==2)
            {
                MakeBox(tr,"Panel",Vector3.zero,new Vector3(.08f,.8f,1),metal);
                MakeBox(tr,"hs_breaker_cover",new Vector3(-.2f,0,0),new Vector3(.06f,.8f,1),metal);
                for (int j=0;j<6;j++)
                    MakeBox(tr,j==0?"hs_breaker_main":"Fuse",new Vector3(-.1f,j==0?-.1f:.1f,-.375f+j*.15f),
                        new Vector3(.12f,.24f,.1f),j==0?red:dark);
                q.breaker=tr.gameObject.AddComponent<PowerSwitchAdapter>();
                q.breaker.session=session; q.breaker.regionId="home202";
                q.breaker.targetId="home202_grid"; q.breaker.inspectOnly=true;
            }
            if (spec.step==4)
            {
                MakeBox(tr,"Crate",new Vector3(0,-.45f,0),new Vector3(1,.4f,.85f),wood);
                MakeBox(tr,"hs_box_lid",new Vector3(0,.08f,0),new Vector3(1,.08f,.85f),wood);
                MakeBox(tr,"hs_rice",new Vector3(0,-.11f,0),new Vector3(.6f,.28f,.42f),cream);
            }
            if (spec.step==5)
            {
                MakeBox(tr,"Burner",new Vector3(0,-.45f,0),new Vector3(1,.9f,.8f),metal);
                MakeBox(tr,"hs_pot",new Vector3(0,.17f,0),new Vector3(.55f,.24f,.55f),dark);
                MakeBox(tr,"hs_burner_knob",new Vector3(.32f,-.1f,-.45f),Vector3.one*.15f,red);
                q.water=MakeBox(tr,"RiceWater",new Vector3(0,.3f,0),new Vector3(.46f,.09f,.46f),cream);
                q.flame=MakeBox(tr,"Flame",new Vector3(0,.05f,0),new Vector3(.6f,.09f,.6f),blue);
                q.steam=MakeBox(tr,"Steam",new Vector3(0,.6f,0),new Vector3(.07f,.38f,.07f),cream);
                q.potLid=MakeBox(tr,"PotLid",new Vector3(0,.37f,0),new Vector3(.58f,.06f,.58f),metal);
            }
            station.hotspots=new InspectHotspot[spec.hotspots.Length];
            for (int j=0;j<spec.hotspots.Length;j++)
            {
                var h=spec.hotspots[j];
                var spot=tr.Find(h.id).gameObject.AddComponent<InspectHotspot>();
                spot.hotspotId=h.id; spot.actionType=h.actionType;
                spot.actionTarget=h.target; spot.textId=h.textId;
                spot.isClickable=h.enabledAtStart;
                station.hotspots[j]=spot;
            }
        }
    }
}
