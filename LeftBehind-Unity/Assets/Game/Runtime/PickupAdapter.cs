using LeftBehind.Core;

namespace LeftBehind.Runtime
{
    public sealed class PickupAdapter : InteractableAdapterBase
    {
        public string itemId = "ScrapWood";
        public int count = 2;
        private int? _placedCount;

        // Scene builders assign count after AddComponent, so capture before the first mutation.
        internal void RestoreCount(int? remaining)
        {
            _placedCount ??= count;
            count = remaining ?? _placedCount.Value;
            gameObject.SetActive(count > 0);
        }

        public override string InteractionPrompt => $"E {ItemDisplayNames.Get(itemId)} x{count} 줍기";

        public override bool TryInteract(string actorId)
        {
            if (session == null || session.Interaction.IsConsumed(TargetId))
                return false;

            _placedCount ??= count;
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
            session.LastMessage = $"{ItemDisplayNames.Get(itemId)} x{added} 획득";
            return true;
        }
    }
}
