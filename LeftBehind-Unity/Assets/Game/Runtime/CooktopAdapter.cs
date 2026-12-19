using LeftBehind.Farming;

namespace LeftBehind.Runtime
{
    public sealed class CooktopAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 조리대 요리 · 농업용수 보충";

        public override bool TryInteract(string actorId)
        {
            session.ShowCraftPanel = false;
            session.ShowCookPanel = !session.ShowCookPanel;
            return true;
        }
    }
}
