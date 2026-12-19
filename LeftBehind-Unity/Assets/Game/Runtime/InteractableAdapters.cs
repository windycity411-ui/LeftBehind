using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Farming;
using LeftBehind.Player;

namespace LeftBehind.Runtime
{
    public abstract class InteractableAdapterBase : MonoBehaviour, IInteractableTarget
    {
        public GameSession session;
        public string targetId;

        public virtual string TargetId => string.IsNullOrEmpty(targetId) ? gameObject.name : targetId;
        public abstract string InteractionPrompt { get; }
        public Vec3 Position
        {
            get
            {
                Vector3 p = transform.position;
                return new Vec3(p.x, p.y, p.z);
            }
        }

        protected virtual void Start()
        {
            if (session != null)
            {
                session.EnsureInitialized();
                session.Interaction.Register(this);
            }
        }

        protected virtual void OnDestroy()
        {
            if (session != null && session.Interaction != null)
                session.Interaction.Unregister(this);
        }

        public virtual bool CanInteract(string actorId) => session != null;
        public abstract bool TryInteract(string actorId);
    }

    public sealed class PickupAdapter : InteractableAdapterBase
    {
        public string itemId = "ScrapWood";
        public int count = 2;

        public override string InteractionPrompt => $"E {itemId} x{count} 줍기";

        public override bool TryInteract(string actorId)
        {
            if (session == null || session.Interaction.IsConsumed(TargetId))
                return false;

            int added = session.Inventory.Add(Container.Bag, itemId, count);
            if (added <= 0)
            {
                session.LastMessage = "가방 공간이 부족합니다.";
                return false;
            }
            if (added >= count)
            {
                session.Interaction.MarkConsumed(TargetId);
                gameObject.SetActive(false);
            }
            else
            {
                count -= added;
            }
            session.LastMessage = $"{itemId} x{added} 획득";
            return true;
        }
    }

    public sealed class LockerAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 창고 열기";

        public override bool TryInteract(string actorId)
        {
            session.ShowInventoryPanel = !session.ShowInventoryPanel;
            return true;
        }
    }

    public sealed class CropPlotAdapter : InteractableAdapterBase
    {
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

        public override string InteractionPrompt
        {
            get
            {
                if (Plot == null || !Plot.State.planted)
                    return "E 채소 심기 · Shift+E 볍씨 심기";
                if (Plot.State.growth >= 1f)
                    return Plot.State.isRice ? "E 밭벼 수확" : "E 채소 수확";
                int pct = Mathf.FloorToInt(Plot.State.growth * 100f);
                int wet = Mathf.RoundToInt(Plot.State.moisture * 100f);
                return $"성장 {pct}% · 수분 {wet}% (E 급수)";
            }
        }

        public override bool TryInteract(string actorId)
        {
            if (Plot == null)
                return false;

            if (!Plot.State.planted)
            {
                bool isRice = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                bool ok = Plot.Plant(session.Inventory, session.Skills, isRice);
                session.LastMessage = ok ? (isRice ? "밭벼를 심었습니다." : "채소를 심었습니다.") : "씨앗 또는 농사 지식이 부족합니다.";
                return ok;
            }
            if (Plot.State.growth >= 1f)
            {
                bool ok = Plot.Harvest(session.Inventory, session.Skills, out string prod, out int qty, out bool seedBack);
                session.LastMessage = ok ? $"{prod} {qty}개 수확" + (seedBack ? " · 씨앗 회수" : "") : "수확 실패(공간 부족 확인)";
                return ok;
            }

            bool watered = Plot.Water(session.Inventory);
            session.LastMessage = watered ? "급수 완료" : "농업용수가 부족하거나 이미 촉촉합니다.";
            return watered;
        }
    }

    public sealed class WorkbenchAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 작업대 제작";

        public override bool TryInteract(string actorId)
        {
            session.ShowCraftPanel = !session.ShowCraftPanel;
            return true;
        }
    }

    public sealed class CooktopAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 조리대 요리 · 농업용수 보충";

        public override bool TryInteract(string actorId)
        {
            int refilled = CropPlotService.RefillFarmWater(session.Inventory);
            if (refilled > 0)
            {
                session.LastMessage = $"농업용수 {refilled}개 보충";
                return true;
            }
            session.ShowCraftPanel = !session.ShowCraftPanel;
            return true;
        }
    }

    public sealed class GeneratorAdapter : InteractableAdapterBase
    {
        protected override void Start()
        {
            if (session != null)
            {
                session.EnsureInitialized();
                session.BaseResources.RegisterGenerator(TargetId);
            }
            base.Start();
        }

        public override string InteractionPrompt =>
            session != null && session.BaseResources.IsGeneratorRepaired(TargetId) ? "가동 중인 발전기" : "E 발전기 수리";

        public override bool TryInteract(string actorId)
        {
            bool attempted = session.BaseResources.TryRepairGenerator(TargetId, session.Inventory, session.Skills, out bool ok);
            session.LastMessage = attempted && ok ? "발전기 가동 시작" : "수리 조건(드라이버/휘발유/전기 지식) 부족 또는 실패";
            return attempted && ok;
        }
    }
}
