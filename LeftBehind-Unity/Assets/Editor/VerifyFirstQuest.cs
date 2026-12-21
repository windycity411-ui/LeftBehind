using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Runtime;
using LeftBehind.Player;
using LeftBehind.Save;

// Run on a fresh Blockout play session. All test files are outside the player's save directory.
public static class VerifyFirstQuest
{
    static string DirectoryName => Path.GetFullPath("Library/VerifyFirstQuest");
    static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException("VerifyFirstQuest failure: " + name);
    }

    [MenuItem("LeftBehind/Verify First Quest/Run in Play Mode")]
    public static void Run()
    {
        var q=UnityEngine.Object.FindFirstObjectByType<FirstDayQuest>();
        Check(Application.isPlaying && q && q.Step <= 1,"Start a fresh Blockout Play session");
        q.GetComponent<GameSession>().StartCoroutine(RunFlow(q));
    }

    static void Drain()
    {
        var bar=NarrationBar.Instance;
        for (int i=0; i<24 && bar.IsShowing; ++i) bar.HandleAdvanceInput();
        Check(!bar.IsShowing,"narration");
    }

    static void Restore(FirstDayQuest quest, int step, int flags)
    {
        var game=quest.GetComponent<GameSession>();
        var storage=new SaveStorageService(DirectoryName);
        Check(storage.TryReadValidated("step"+step+"_"+flags,s=>JsonUtility.FromJson<SaveGameV2>(s),
            d=>game.ValidateRestoreData(d,out _),out SaveGameV2 state,out bool backup) && !backup,"slot read");
        Check(game.ApplyValidatedState(state),"restore "+step);
        Check(quest.Step==step && quest.Flags==flags && !InspectView.Instance.IsInspecting,"stage and camera");
        Check(quest.lamp.enabled==(step>=3) && (quest.minji.position==quest.home.position)==(step==6),"light and NPC");
        Check(game.Inventory.Count(Container.Bag,"MomsDiary")== (step>=2?1:0),"diary");
        foreach (var station in quest.stations)
            foreach (var h in station.hotspots)
            {
                if (h.hotspotId=="hs_diary") Check(h.gameObject.activeSelf==(step<2),"diary visibility");
                if (h.hotspotId=="hs_rice") Check(h.gameObject.activeSelf==(step<5),"rice visibility");
            }
    }

    [MenuItem("LeftBehind/Verify First Quest/Read slots after restart in Play Mode")]
    public static void ReadSlots()
    {
        var q=UnityEngine.Object.FindFirstObjectByType<FirstDayQuest>();
        Check(Application.isPlaying && q,"Blockout Play session");
        for (int i=1;i<=6;i++) Restore(q,i,(1<<(i-1))-1);
        Restore(q,5,47);
        Check(q.water.activeSelf,"pot reload");
        Debug.Log("VerifyFirstQuest: 7 saved states restored");
    }

    static IEnumerator RunFlow(FirstDayQuest q)
    {
        var game=q.GetComponent<GameSession>();
        var view=InspectView.Instance;
        Directory.CreateDirectory(DirectoryName);
        var storage=new SaveStorageService(DirectoryName);
        void Slot(int step, int flags)
        {
            Check(q.Step==step && q.Flags==flags,"stage "+step+" flags "+flags);
            Check(storage.TryWriteAtomic("step"+step+"_"+flags,JsonUtility.ToJson(game.CaptureState())),"slot write");
            Restore(q,step,flags);
        }
        InspectableAdapter Station(string name) => Array.Find(q.stations,a=>a.name==name);
        bool Press(string id) => view.DispatchHotspot(Array.Find(view.CurrentTarget.hotspots,h=>h.hotspotId=="hs_"+id));
        IEnumerator Enter(string name)
        {
            var target=Station("insp_"+name);
            Check(target.TryInteract("player"),"inspect "+name);
            yield return new WaitForSecondsRealtime(.75f);
            Drain();
            Check(view.IsActiveReady,"camera "+name);
            ScreenCapture.CaptureScreenshot(Path.Combine(DirectoryName,name+".png"));
            yield return null;
        }
        yield return new WaitForSecondsRealtime(2);
        Drain();
        Check(!Station("insp_cooktop").CanInteract("player"),"early cooking");
        yield return Enter("mom_desk");
        Slot(1,0);
        yield return Enter("mom_desk");
        Check(Press("diary"),"diary click");
        q.TurnPage();
        Drain();
        yield return new WaitForSecondsRealtime(.75f);
        Slot(2,1);
        yield return Enter("breaker");
        Check(!Press("breaker_main") && Press("breaker_cover"),"cover gate");
        yield return new WaitForSecondsRealtime(.55f);
        Check(Press("breaker_main"),"switch");
        yield return new WaitForSecondsRealtime(.8f);
        Drain();
        yield return new WaitForSecondsRealtime(3);
        Drain();
        Slot(3,3);
        q.thirdDoor.isOpen=true;
        q.thirdDoor.ApplyImmediate();
        var v=q.minji.position+new Vector3(.9f,1,0);
        game.Player.GroundY=v.y;
        game.Player.Teleport(new Vec3(v.x,v.y,v.z),0);
        yield return new WaitForSecondsRealtime(1);
        Drain();
        yield return new WaitForSecondsRealtime(.75f);
        Slot(4,7);
        int before=game.Inventory.Count(Container.Bag,"Rice");
        yield return Enter("rice_box");
        Check(!Press("rice") && Press("box_lid"),"lid gate");
        yield return new WaitForSecondsRealtime(.55f);
        Check(Press("rice"),"rice");
        Drain();
        yield return new WaitForSecondsRealtime(.75f);
        Slot(5,15);
        Check(game.Inventory.Count(Container.Bag,"Rice")==before+1,"rice added");
        yield return Enter("cooktop");
        Check(!Press("burner_knob") && Press("pot"),"pot gate");
        yield return new WaitForSecondsRealtime(.75f);
        Drain();
        Slot(5,47);
        Check(game.Inventory.Count(Container.Bag,"Rice")==before,"one rice consumed");
        yield return Enter("cooktop");
        Check(!Press("pot") && Press("burner_knob"),"no second debit");
        yield return new WaitForSecondsRealtime(2.5f);
        Drain();
        yield return new WaitForSecondsRealtime(1.4f);
        Drain();
        yield return new WaitForSecondsRealtime(.75f);
        Slot(6,31);
        Check(Array.Exists(game.Relationships.Capture(),e=>e.aId=="npc_minji" && e.bId=="player" && e.affinity==15),"affinity");
        Debug.Log("VerifyFirstQuest: flow complete; restart Unity and run Read slots. "+DirectoryName);
    }
}
