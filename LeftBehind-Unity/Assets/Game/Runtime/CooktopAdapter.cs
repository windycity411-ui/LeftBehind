using LeftBehind.Farming;

namespace LeftBehind.Runtime
{
    public sealed class CooktopAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 조리대 요리 · 농업용수 보충";

        public override bool TryInteract(string actorId)
        {
            string regionId = session.GetCurrentRegionId();
            if (!session.Regions.HasWater(regionId))
            {
                session.LastMessage = "단수 상태 — 전력 또는 수도 복구 필요";
            }
            else
            {
                int refilled = CropPlotService.RefillFarmWater(session.Inventory);
                if (refilled > 0)
                {
                    session.LastMessage = $"농업용수 {refilled}개 보충";
                    return true;
                }
            }
            session.ShowCraftPanel = !session.ShowCraftPanel;
            return true;
        }
    }
}
