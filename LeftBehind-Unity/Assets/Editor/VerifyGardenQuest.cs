using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Runtime;
using LeftBehind.Save;

public static class VerifyGardenQuest
{
    static void Check(bool pass,string label)
    {
        if (!pass) throw new InvalidOperationException("Garden: "+label);
    }

    [MenuItem("LeftBehind/Verify Garden Quest/Run after first meal")]
    public static void Run()
    {
        var q=UnityEngine.Object.FindFirstObjectByType<GardenQuest>();
        Check(Application.isPlaying && q && q.Step==1 && !InspectView.Instance.IsInspecting,"start after first meal");
        q.StartCoroutine(Test(q));
    }

    static IEnumerator Test(GardenQuest q)
    {
        var game=q.GetComponent<GameSession>();
        var initial=game.CaptureState();
        var view=InspectView.Instance;
        void Drain()
        {
            var bar=NarrationBar.Instance;
            for(int i=0;i<20 && bar.IsShowing;i++) bar.HandleAdvanceInput();
        }
        void RoundTrip(int step)
        {
            var data=JsonUtility.FromJson<SaveGameV2>(JsonUtility.ToJson(game.CaptureState()));
            Check(game.ApplyValidatedState(data) && q.Step==step && !view.IsInspecting,"restore "+step);
            Check(q.beds[1].locked==(step<4) && q.beds[2].locked==(step<4),"locks");
        }
        IEnumerator Inspect()
        {
            Check(q.sign.TryInteract("player"),"sign");
            yield return new WaitForSecondsRealtime(.8f);
            Drain();
            Check(view.DispatchHotspot(q.sign.hotspots[0]),"hotspot");
            Drain();
            yield return new WaitForSecondsRealtime(.8f);
        }
        try
        {
            Check(!GardenQuest.Valid(5,1,0) && !GardenQuest.Valid(6,4,3),"reject corrupt data");
            RoundTrip(1);
            int have=game.Inventory.Count(Container.Bag,"ScrapWood");
            if(have<3) Check(game.Inventory.Add(Container.Bag,"ScrapWood",3-have)==3-have,"test bag");
            have=game.Inventory.Count(Container.Bag,"ScrapWood");
            yield return Inspect();
            RoundTrip(3);
            bool preplanted=q.beds[0].Plot.State.planted;
            yield return Inspect();
            Check(game.Inventory.Count(Container.Bag,"ScrapWood")==have-3,"wood debit");
            if(!preplanted)
            {
                RoundTrip(4);
                if(game.Inventory.Count(Container.Bag,"VegetableSeeds")==0)
                    game.Inventory.Add(Container.Bag,"VegetableSeeds",1);
                Check(q.beds[1].Plot.Plant(game.Inventory,game.Skills,false),"plant");
                yield return null;
            }
            RoundTrip(5);
            Check(q.beds[preplanted?0:1].Plot.State.planted,"planted after restore");
            Debug.Log("VerifyGardenQuest passed through return-to-Minji objective");
        }
        finally { game.ApplyValidatedState(initial); }
    }
}
