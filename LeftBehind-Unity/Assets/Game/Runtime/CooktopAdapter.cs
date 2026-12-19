namespace LeftBehind.Runtime
{
    public sealed class CooktopAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 조리대 요리";

        public override bool TryInteract(string actorId)
        {
            session.ShowCraftPanel = false;
            session.ShowCookPanel = !session.ShowCookPanel;
            session.LastMessage = session.ShowCookPanel ? "조리대 요리 메뉴 열림" : "조리대 요리 메뉴 닫힘";
            return true;
        }
    }
}
