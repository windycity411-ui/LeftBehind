using LeftBehind.Core;

namespace LeftBehind.Runtime
{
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
                count = 0;
                session.Interaction.MarkConsumed(TargetId);
                session.ClearPickupRemaining(TargetId);
                gameObject.SetActive(false);
            }
            else
            {
                count -= added;
                session.SetPickupRemaining(TargetId, count);
            }
            session.LastMessage = $"{itemId} x{added} 획득";
            return true;
        }
    }
}
