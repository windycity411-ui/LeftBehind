namespace LeftBehind.Runtime
{
    public sealed class WorkbenchAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 작업대 제작";

        public override bool TryInteract(string actorId)
        {
            session.ShowCookPanel = false;
            session.ShowCraftPanel = !session.ShowCraftPanel;
            return true;
        }
    }
}
