using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Farming;

namespace LeftBehind.Runtime
{
    public sealed class CropPlotAdapter : InteractableAdapterBase
    {
        public GardenBed202 bed;
        public override bool CanInteract(string actorId) => base.CanInteract(actorId) && (!bed || bed.InReach());
        public CropPlotService Plot { get; private set; }

        protected override void Start()
        {
            if (session != null)
            {
                session.EnsureInitialized();
                Plot = new CropPlotService(TargetId);
                session.RegisterPlot(Plot);
            }
            base.Start();
        }

        protected override void OnDestroy()
        {
            if (session != null && Plot != null)
                session.UnregisterPlot(Plot);
            base.OnDestroy();
        }

        public override string InteractionPrompt => (bed ? bed.Label + " · " : "") + ActionText;

        private string ActionText
        {
            get
            {
                if (Plot == null || !Plot.State.planted)
                    return "E 채소 심기 · Shift+E 볍씨 심기";
                if (Plot.State.growth >= 1f)
                    return Plot.State.isRice ? "E 밭벼 수확" : "E 채소 수확";
                int pct = Mathf.FloorToInt(Plot.State.growth * 100f);
                return (Plot.State.isRice ? "밭벼 " : "채소 ") + $"성장 {pct}%";
            }
        }

        public override bool TryInteract(string actorId) => Use(actorId, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

        public bool Use(string actorId, bool riceRequested)
        {
            if(!CanInteract(actorId) || Plot == null) return false;
            bool success = Perform(riceRequested);
            if (bed)
            {
                bed.Sync();
                var hud = session.GetComponent<BasicHudOverlay>();
                if(hud) hud.ShowOverheadFeedback(bed.Label + " · " + session.LastMessage,success);
            }
            return success;
        }

        private bool Perform(bool isRice)
        {
            if (Plot == null)
                return false;

            if (!Plot.State.planted)
            {
                
                bool ok = Plot.Plant(session.Inventory, session.Skills, isRice);
                session.LastMessage = ok ? (isRice ? "밭벼를 심었습니다." : "채소를 심었습니다.") : "씨앗 또는 농사 지식이 부족합니다.";
                return ok;
            }
            if (Plot.State.growth >= 1f)
            {
                bool ok = Plot.Harvest(session.Inventory, session.Skills, out string prod, out int qty, out bool seedBack);
                session.LastMessage = ok ? $"{ItemDisplayNames.Get(prod)} {qty}개 수확" + (seedBack ? " · 씨앗 회수" : "") : "수확 실패(공간 부족 확인)";
                return ok;
            }

            session.LastMessage = $"성장 {Mathf.FloorToInt(Plot.State.growth * 100f)}%";
            return true;
        }
    }
}

