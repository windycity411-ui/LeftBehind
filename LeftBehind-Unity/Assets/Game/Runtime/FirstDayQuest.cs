using System;
using System.Collections;
using System.IO;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Simulation;

namespace LeftBehind.Runtime
{
    [Serializable] public class FirstDayData
    {
        public string questId, title;
        public string[] pages;
        public Stage[] steps;
        public Inspection[] inspections;
        [Serializable] public class Stage
        {
            public int step, floor;
            public string objectiveText, markerTarget, flag;
            public string[] lines;
        }
        [Serializable] public class Inspection
        {
            public int step;
            public string inspectId, label, enterTextId;
            public float[] camera;
            public Spot[] hotspots;
        }
        [Serializable] public class Spot
        {
            public string id, actionType, target, textId;
            public bool enabledAtStart;
            public string[] enables;
        }
    }

    public sealed class FirstDayQuest : MonoBehaviour
    {
        public TextAsset definition;
        public InspectableAdapter[] stations;
        public Transform player, minji, face, home, marketDoor;
        public RoomDoorAdapter thirdDoor;
        public PowerSwitchAdapter breaker;
        public Light lamp;
        public GameObject water, flame, steam, potLid;
        public int Step { get; private set; }
        public int Flags { get; private set; }
        const int Diary=1, Power=2, Met=4, Rice=8, Meal=16, Filled=32;
        static FirstDayQuest current;
        public static bool InputLocked => current != null && (current.Step == 0 || current.waitingNoise || current.page >= 0 || current.fade > 0);
        GameSession game;
        InspectView view;
        ObjectiveHud hud;
        NarrationBar bar;
        FirstDayData data;
        AudioSource audioFx;
        AudioClip click, thump;
        Texture2D pointer;
        int page = -1;
        bool busy, collecting, restored, waitingNoise;
        float fade, opened;
        Transform cover, lid, mainSwitch;
        Vector3 coverPos, lidPos, switchPos, minjiPos;
        bool Has(int bit) => (Flags & bit) != 0;

        // Each completed stage implies the previous ones. Filling the pot is a durable substep.
        public static bool Valid(int step, int flags)
        {
            if (step < 0 || step > 6) return false;
            int expected = (1 << Math.Max(0, step - 1)) - 1;
            return (step == 2 && flags == (Diary | Power)) || flags == expected || (step == 5 && flags == (expected | Filled));
        }

        void Awake()
        {
            current = this;
            game = GetComponent<GameSession>();
            view = GetComponent<InspectView>();
            bar = GetComponent<NarrationBar>();
            hud = GetComponent<ObjectiveHud>();
            data = JsonUtility.FromJson<FirstDayData>(definition.text);
            audioFx = GetComponent<AudioSource>();
            hud.sfxSource = audioFx;
            hud.objectiveChangeClip = Tone(770, .12f);
            click = Tone(1350,.045f);
            thump = Tone(78,.32f);
            pointer = new Texture2D(24,24,TextureFormat.RGBA32,false);
            for (int y=0;y<24;y++)
                for (int x=0;x<24;x++)
                {
                    float r = Vector2.Distance(new Vector2(x,y),new Vector2(12,12));
                    pointer.SetPixel(x,y,r<2 || (r>8 && r<10) ? Color.yellow : Color.clear);
                }
            pointer.Apply();
            foreach (var station in stations)
                foreach (var spot in station.hotspots)
                {
                    spot.hoverCursor = pointer;
                    spot.cursorHotspot = new Vector2(12,12);
                }
            cover = Spot("hs_breaker_cover").transform;
            lid = Spot("hs_box_lid").transform;
            mainSwitch = Spot("hs_breaker_main").transform;
            coverPos = cover.localPosition;
            lidPos = lid.localPosition;
            switchPos = mainSwitch.localPosition;
            minjiPos = minji.position;
            view.OnInspectEntered += Enter;
            view.OnInspectExited += Exit;
            view.OnHotspotClicked += Click;
        }

        void Start() { if (!restored) Restore(0,0); }

        void OnDestroy()
        {
            if (current == this) current = null;
            if (view != null)
            {
                view.OnInspectEntered -= Enter;
                view.OnInspectExited -= Exit;
                view.OnHotspotClicked -= Click;
            }
            if (hud != null && hud.objectiveChangeClip != null) Destroy(hud.objectiveChangeClip);
            if (pointer != null) Destroy(pointer);
            if (click != null) Destroy(click);
            if (thump != null) Destroy(thump);
        }

        static AudioClip Tone(float hz, float seconds)
        {
            var samples = new float[(int)(22050 * seconds)];
            for (int i=0; i<samples.Length; i++)
                samples[i] = .25f * Mathf.Sin(i * hz * 2 * Mathf.PI / 22050) * Mathf.Exp(-5f*i/samples.Length);
            var clip = AudioClip.Create("FirstDay",samples.Length,1,22050,false);
            clip.SetData(samples,0);
            return clip;
        }

        InspectHotspot Spot(string id)
        {
            foreach (var station in stations)
                foreach (var h in station.hotspots)
                    if (h.hotspotId == id) return h;
            throw new InvalidOperationException(id);
        }

        public void Restore(int step, int flags)
        {
            restored = true;
            StopAllCoroutines();
            bar.ForceClear();
            busy = collecting = finishCooking = waitingNoise = false;
            page = -1;
            fade = 0;
            Step = step;
            Flags = flags;
            game.EnsureDefaultContent();
            game.Quests.RegisterQuest(data.questId,data.title,QuestStatus.Active);
            Sync(false);
            Log(Step == 0 ? "start" : "resume");
            if (Step == 0) StartCoroutine(Intro());
            if (Step == 2 && Has(Power)) StartCoroutine(Upstairs());
        }

        IEnumerator Intro()
        {
            yield return Animate(1.5f, t => fade = 1-t);
            bar.ShowSequenceByIds(data.steps[0].lines, () => {
                Advance();
                bar.ShowById("t_hint_controls",null,5f);
            });
        }

        void Log(string action)
        {
            try
            {
                File.AppendAllText(Path.Combine(Application.persistentDataPath,"quest_timing.log"),
                    $"{DateTime.UtcNow:O} {data.questId} {Step} {action}\n");
            }
            catch (Exception ex) { Debug.LogWarning(ex.Message); }
        }

        void Advance()
        {
            if (Step >= 6) return;
            Log("complete");
            if (Step == 3 || Step == 5)
                game.Relationships.AdjustAffinity("player","npc_minji",Step == 3 ? 5 : 10);
            if (Step == 1) game.Interaction.MarkConsumed("MomsDiary");
            if (Step == 4) game.Interaction.MarkConsumed("market0_supply_rice");
            Flags = (1 << Step) - 1;
            Step++;
            Sync(true);
            Log(Step == 6 ? "quest_complete" : "start");
        }

        void Sync(bool feedback)
        {
            game.Quests.Advance(data.questId,Step,Step == 6);
            game.Inventory.ReserveRice = Step == 5 && !Has(Filled);
            if (Has(Power)) game.Regions.SetGridPower("home202",true);
            lamp.enabled = Has(Power);
            minji.position = Has(Meal) ? home.position : minjiPos;
            Spot("hs_diary").gameObject.SetActive(!Has(Diary));
            Spot("hs_rice").gameObject.SetActive(!Has(Rice));
            ResetProps();
            var stage = data.steps[Step];
            Vector3? marker = null;
            if (stage.markerTarget == "door_3f_minji") marker = thirdDoor.transform.position;
            if (stage.markerTarget == "door_market_front") marker = marketDoor.position;
            foreach (var station in stations)
            {
                var cfg = Array.Find(data.inspections,x => x.inspectId == station.name);
                station.allowInteract = cfg.step == Step && !(Step == 2 && Has(Power));
                if (stage.markerTarget == station.name) marker = station.transform.position;
            }
            if (Step == 0) hud.ClearObjective();
            else hud.SetObjectiveById(stage.objectiveText, marker, stage.floor, feedback);
        }

        void ResetProps()
        {
            cover.localPosition = coverPos + (Has(Power) ? Vector3.forward * 1.05f : Vector3.zero);
            mainSwitch.localPosition = switchPos + (Has(Power) ? Vector3.up * .2f : Vector3.zero);
            lid.localPosition = lidPos + (Has(Rice) ? Vector3.forward : Vector3.zero);
            water.transform.localScale = new Vector3(.46f,.09f,.46f);
            water.SetActive(Has(Filled) || Has(Meal));
            flame.SetActive(false);
            steam.SetActive(false);
            potLid.SetActive(false);
        }

        void Enter(InspectableAdapter station)
        {
            if (Array.IndexOf(stations,station)<0) return;
            bar.ForceClear();
            ResetProps();
            var cfg = Array.Find(data.inspections,x => x.inspectId == station.name);
            foreach (var h in cfg.hotspots)
                Spot(h.id).SetClickable(Has(Filled) ? h.id == "hs_burner_knob" : h.enabledAtStart);
            bar.ShowById(cfg.enterTextId);
        }

        void Exit(InspectableAdapter station)
        {
            if (station == null || Array.IndexOf(stations,station)<0) return;
            StopAllCoroutines();
            busy = collecting = false;
            page = -1;
            fade = 0;
            bar.ForceClear();
            ResetProps();
            if (Step == 2 && Has(Power)) StartCoroutine(Upstairs());
            if (finishCooking)
            {
                finishCooking = false;
                if (Step == 5 && Has(Filled) && view.EnterDialogue(face))
                    bar.ShowDialogueAndExitInspect(data.steps[5].lines, Advance);
            }
        }

        void Update()
        {
            float bob = .012f * Mathf.Sin(Time.time * 2.5f);
            minji.GetChild(0).localScale = new Vector3(.5f,1.2f+bob,.35f);
            if (Step != 3 || busy || view.IsInspecting || bar.IsShowing || !thirdDoor.isOpen ||
                game.ShowInventoryPanel || game.ShowFeaturePanel || game.ShowCookPanel ||
                game.ShowCraftPanel || game.MapModel.IsFullMapOpen) return;
            Vector3 delta = player.position - minjiPos;
            if (player.position.x < thirdDoor.transform.position.x && Mathf.Abs(delta.y)<1.6f &&
                delta.sqrMagnitude <= 9f && view.EnterDialogue(face))
                bar.ShowDialogueAndExitInspect(data.steps[3].lines, () => {
                    Advance();
                    bar.ShowById("t_diary_new_page");
                });
        }

        void Click(InspectHotspot h)
        {
            if (busy || page >= 0 || bar.IsShowing || !view.IsActiveReady || !h.isClickable ||
                view.CurrentTarget == null || !view.CurrentTarget.allowInteract ||
                !h.transform.IsChildOf(view.CurrentTarget.transform)) return;
            var cfg = Array.Find(data.inspections,x => x.step == Step);
            if (cfg == null || view.CurrentTarget.name != cfg.inspectId) return;
            var spec = Array.Find(cfg.hotspots,x => x.id == h.hotspotId);
            if (spec == null) return;
            StartCoroutine(Act(h,spec));
        }

        static IEnumerator Animate(float seconds, Action<float> apply)
        {
            for (float time=0;time<seconds;time+=Time.unscaledDeltaTime)
            {
                apply(Mathf.SmoothStep(0,1,time/seconds));
                yield return null;
            }
            apply(1);
        }

        IEnumerator Act(InspectHotspot h, FirstDayData.Spot spec)
        {
            busy = true;
            switch (spec.actionType)
            {
                case "playAnim":
                    if (spec.target == "Photo") bar.ShowById(spec.textId);
                    else
                    {
                        var start = h.transform.localPosition;
                        yield return Animate(.3f,t => h.transform.localPosition = start + Vector3.forward*t*1.05f);
                    }
                    break;
                case "takeItem":
                    if (spec.target == "MomsDiary")
                    {
                        collecting = true;
                        OpenBook();
                    }
                    else Take(spec);
                    break;
                case "setFlag":
                    audioFx.PlayOneShot(click);
                    yield return Animate(.15f,t => mainSwitch.localPosition = switchPos + Vector3.up*(t*.2f));
                    yield return new WaitForSecondsRealtime(.3f);
                    if (!view.IsActiveReady || !breaker.TryInteract("player")) break;
                    Flags |= Power;
                    Sync(false);
                    bar.ShowById(spec.textId, () => view.ExitInspect());
                    break;
                case "consumeItem":
                    if (Has(Filled) || !CooktopAdapter.PrepareFirstMeal(game)) { busy=false; yield break; }
                    Flags |= Filled;
                    water.SetActive(true);
                    yield return Animate(.5f,t => water.transform.localScale = new Vector3(.46f,.01f+.08f*t,.46f));
                    bar.ShowById(spec.textId);
                    break;
                case "startDialogue":
                    if (!Has(Filled)) break;
                    flame.SetActive(true);
                    steam.SetActive(true);
                    potLid.SetActive(true);
                    yield return Animate(2f,t => fade = Mathf.Sin(t*Mathf.PI));
                    fade=0;
                    flame.SetActive(false);
                    potLid.SetActive(false);
                    if (view.IsActiveReady) bar.ShowById(spec.textId, () => {
                        finishCooking = true;
                        view.ExitInspect();
                    });
                    break;
            }
            if (spec.enables != null && spec.enables.Length > 0)
            {
                h.SetClickable(false);
                foreach (var id in spec.enables) Spot(id).SetClickable(true);
            }
            busy = false;
        }

        bool finishCooking;

        IEnumerator Upstairs()
        {
            waitingNoise = true;
            yield return new WaitForSecondsRealtime(2);
            audioFx.PlayOneShot(thump);
            bar.ShowSequenceByIds(data.steps[2].lines, () => { waitingNoise = false; Advance(); });
            busy = false;
        }

        void Take(FirstDayData.Spot spec)
        {
            if (game.Inventory.Add(Container.Bag,spec.target,1) != 1)
            {
                game.LastMessage = GetComponent<QuestTextTable>().GetText("ui_bag_full");
                bar.ShowById("ui_bag_full");
                return;
            }
            Advance();
            bar.ShowById(spec.textId, () => view.ExitInspect());
        }

        public void ReadAgain()
        {
            if (!Has(Diary) || view.IsInspecting) return;
            game.ShowInventoryPanel = false;
            collecting = false;
            OpenBook();
        }

        void OpenBook() { page=0; opened=Time.unscaledTime; }

        void OnGUI()
        {
            GUI.depth = -100;
            if (fade > 0)
            {
                var old = GUI.color;
                GUI.color = new Color(0,0,0,fade);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                GUI.color = old;
            }
            if (page < 0) return;
            float t = Mathf.SmoothStep(0,1,(Time.unscaledTime-opened)/.4f);
            float w = Mathf.Min(580,Screen.width*.9f)*(.25f+.75f*t);
            var rect = new Rect((Screen.width-w)/2,Screen.height*(.7f-.2f*t)-130,w,260);
            var color=GUI.color;
            GUI.color=new Color(1,.94f,.79f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=color;
            if (t < 1) return;
            var style=new GUIStyle(GUI.skin.label) { wordWrap=true, fontSize=18, fontStyle=FontStyle.Italic };
            style.normal.textColor=new Color(.2f,.13f,.08f);
            GUI.Label(new Rect(rect.x+24,rect.y+30,w-48,160),GetComponent<QuestTextTable>().GetText(data.pages[page]),style);
            int last=Has(Meal)?2:Has(Met)?1:0;
            if (GUI.Button(new Rect(rect.center.x-48,rect.yMax-48,96,30),page<last?"다음":"닫기"))
            {
                TurnPage();
            }
        }

        public void TurnPage()
        {
                if (page < 0) return;
                int last=Has(Meal)?2:Has(Met)?1:0;
                if (page<last) { page++; return; }
                page=-1;
                if (collecting)
                {
                    collecting=false;
                    Take(Array.Find(data.inspections,x=>x.step==1).hotspots[0]);
                }
        }
    }
}
