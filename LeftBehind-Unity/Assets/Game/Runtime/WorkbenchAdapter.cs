namespace LeftBehind.Runtime
{
    public sealed class WorkbenchAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 작업대 제작";

        public override bool TryInteract(string actorId)
        {
            session.ShowCookPanel = false;
            session.ShowCraftPanel = !session.ShowCraftPanel;
            session.LastMessage = session.ShowCraftPanel ? "작업대 제작 메뉴 열림" : "작업대 제작 메뉴 닫힘";
            return true;
        }
    }
}
