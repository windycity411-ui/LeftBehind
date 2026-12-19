namespace LeftBehind.Runtime
{
    public sealed class LockerAdapter : InteractableAdapterBase
    {
        public override string InteractionPrompt => "E 창고 열기";

        public override bool TryInteract(string actorId)
        {
            session.ShowInventoryPanel = !session.ShowInventoryPanel;
            return true;
        }
    }
}
