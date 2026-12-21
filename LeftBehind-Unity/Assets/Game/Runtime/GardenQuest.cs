using System;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Simulation;
using LeftBehind.Skills;

namespace LeftBehind.Runtime
{
    // All three plots stay registered, including the two not yet built.
    public sealed class GardenQuest : MonoBehaviour
    {
        public FirstDayQuest first;
        public InspectableAdapter sign;
        public CropPlotAdapter[] beds;
        public PickupAdapter wood;
        public GameObject edging;
        public int Step { get; private set; }
        public int Flags => Step < 2 ? 0 : (1 << (Step-1))-1;
        const string Id = "q_moms_garden";
        GameSession game;
        InspectView view;
        NarrationBar bar;
        ObjectiveHud hud;
        int shown = -1;
        bool hasWood => game.Inventory.Count(Container.Bag,"ScrapWood") >= 3;
        bool needsSeed => game.Inventory.Count(Container.Bag,"VegetableSeeds") == 0;
        bool depleted => game.Interaction.IsConsumed(wood.TargetId) &&
            game.Inventory.Count(Container.Locker,"ScrapWood")==0;
        bool planted => Array.Exists(beds,b => b.Plot != null && b.Plot.State.planted);

        public static bool Valid(int firstStep,int step,int flags) =>
            step >= 0 && step <= 6 && (step == 0 || firstStep == 6) &&
            flags == (step < 2 ? 0 : (1 << (step-1))-1);

        void Awake()
        {
            game=GetComponent<GameSession>();
            view=GetComponent<InspectView>();
            hud=GetComponent<ObjectiveHud>();
            bar=GetComponent<NarrationBar>();
            view.OnHotspotClicked += Use;
            view.OnInspectEntered += Enter;
            view.OnInspectExited += Exit;
            SetBuilt(false);
        }

        void OnDestroy()
        {
            if (!view) return;
            view.OnHotspotClicked -= Use;
            view.OnInspectEntered -= Enter;
            view.OnInspectExited -= Exit;
        }

        void SetBuilt(bool built)
        {
            edging.SetActive(built);
            for (int i=1;i<beds.Length;i++)
            {
                beds[i].locked=!built;
                beds[i].GetComponent<Renderer>().enabled=built;
                beds[i].GetComponent<Collider>().enabled=built;
            }
        }

        public void Restore(int step)
        {
            shown=-1;
            Step=step;
            SetBuilt(step>=4);
            sign.allowInteract=false;
            if (first.Step==6) MoveTo(Math.Max(1,step),false);
        }

        void MoveTo(int next,bool feedback=true)
        {
            Step=next;
            game.Quests.RegisterQuest(Id,"엄마의 작은 텃밭",QuestStatus.Active);
            game.Quests.Advance(Id,Step,Step==6);
            SetBuilt(Step>=4);
            if (Step==4 && game.Skills.GetStage("Farming") < SkillStage.Studied)
                game.Skills.LearnFromRelic("Farming","농사",2);
            shown=-1;
            Refresh(feedback);
        }

        void Refresh(bool feedback)
        {
            int objective=Step;
            if (Step==2 && depleted) objective=7;
            else if (Step==2 && game.Interaction.IsConsumed(wood.TargetId)) objective=9;
            if (Step==4 && needsSeed) objective=game.Inventory.Count(Container.Locker,"VegetableSeeds")>0 ? 10 : 8;
            if (shown==objective) return;
            shown=objective;
            sign.allowInteract=objective==1 || objective==3 || objective==7 || objective==8;
            if (Step==6) { hud.ClearObjective(); return; }
            Transform marker=objective>=9 ? first.home : objective==2 ? wood.transform : objective==4 ? beds[0].transform :
                objective==5 ? first.home : sign.transform;
            hud.SetObjectiveById("o_garden_"+objective,marker.position,Step==5 || objective>=9 ? 2 : 1,feedback);
        }

        void Update()
        {
            if (first.Step!=6) return;
            if (Step==0) MoveTo(1);
            if (Step==2 && hasWood) MoveTo(3);
            if (Step==3 && !hasWood) MoveTo(2);
            if (Step==4 && planted) MoveTo(5);
            Refresh(true);
            if (Step!=5 || view.IsInspecting || bar.IsShowing || game.ShowInventoryPanel ||
                game.ShowFeaturePanel || game.MapModel.IsFullMapOpen || game.ShowCraftPanel || game.ShowCookPanel) return;
            Vector3 offset=first.player.position-first.home.position;
            if (Mathf.Abs(offset.y)<1.6f && offset.sqrMagnitude<=6.25f && view.EnterDialogue(first.face))
                bar.ShowDialogueAndExitInspect(new[]{"g_player","g_minji"},Complete);
        }

        void Complete()
        {
            if (Step!=5) return;
            game.Npcs.AssignRole("npc_minji",NpcRole.Farmer);
            MoveTo(6);
        }

        void Enter(InspectableAdapter target)
        {
            if (target!=sign) return;
            sign.hotspots[0].SetClickable(true);
            bar.ShowById(Step==1?"g_trace":Step==3?"g_frame":"g_spare");
        }

        void Exit(InspectableAdapter target)
        {
            if (target==sign) bar.ForceClear();
        }

        void Use(InspectHotspot spot)
        {
            if (view.CurrentTarget!=sign || spot!=sign.hotspots[0] || bar.IsShowing || !spot.isClickable) return;
            string line;
            if (Step==1)
            {
                MoveTo(hasWood?3:2);
                line="g_found";
            }
            else if (Step==3 && game.Inventory.TryRemove(Container.Bag,"ScrapWood",3))
            {
                MoveTo(4);
                line="g_built";
            }
            else if (Step==2 && depleted && !hasWood || Step==4 && needsSeed && !planted)
            {
                // Old saves can have exhausted every pickup. Apply the missing material directly,
                // never mint transferable resources on repeated visits.
                if (Step==2)
                {
                    int n=game.Inventory.Count(Container.Bag,"ScrapWood");
                    if (n>0 && !game.Inventory.TryRemove(Container.Bag,"ScrapWood",n)) return;
                    MoveTo(4);
                    line="g_built";
                }
                else
                {
                    var spare = new LeftBehind.Inventory.InventoryService();
                    spare.Add(Container.Bag,"VegetableSeeds",1);
                    if (!beds[0].Plot.Plant(spare,game.Skills,false)) return;
                    MoveTo(5);
                    line="g_seed";
                }
            }
            else return;
            spot.SetClickable(false);
            bar.ShowById(line,view.ExitInspect);
        }
    }
}
