using LeftBehind.Farming;

namespace LeftBehind.Runtime
{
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
}
