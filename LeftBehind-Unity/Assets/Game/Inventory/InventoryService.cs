using System;
using System.Collections.Generic;
using LeftBehind.Core;

namespace LeftBehind.Inventory
{
    public sealed class InventoryService : IInventory
    {
        private readonly List<ItemStack> _bag = new List<ItemStack>();
        private readonly List<ItemStack> _locker = new List<ItemStack>();

        public event Action Changed;

        public InventoryState Capture()
        {
            return new InventoryState
            {
                bag = _bag.ToArray(),
                locker = _locker.ToArray()
            };
        }

        public bool TryRestore(InventoryState state)
        {
            if (!ItemRules.Valid(state))
                return false;

            _bag.Clear();
            _bag.AddRange(state.bag);
            _locker.Clear();
            _locker.AddRange(state.locker);
            Changed?.Invoke();
            return true;
        }

        public int Count(Container source, string itemId)
        {
            if (ItemRules.MaxStack(itemId) <= 0)
                return 0;

            var list = GetList(source);
            int total = 0;
            for (int i = 0; i < list.Count; ++i)
            {
                if (string.Equals(list[i].itemId, itemId, StringComparison.Ordinal))
                    total += list[i].count;
            }
            return total;
        }

        public int Add(Container target, string itemId, int quantity)
        {
            if (quantity <= 0)
                return 0;

            int maxStack = ItemRules.MaxStack(itemId);
            if (maxStack <= 0)
                return 0;

            var (list, capacity) = GetContainer(target);
            int remaining = quantity;

            for (int i = 0; i < list.Count && remaining > 0; ++i)
            {
                ItemStack slot = list[i];
                if (string.Equals(slot.itemId, itemId, StringComparison.Ordinal) && slot.count < maxStack)
                {
                    int add = Math.Min(maxStack - slot.count, remaining);
                    list[i] = new ItemStack(itemId, slot.count + add);
                    remaining -= add;
                }
            }

            while (remaining > 0 && list.Count < capacity)
            {
                int add = Math.Min(maxStack, remaining);
                list.Add(new ItemStack(itemId, add));
                remaining -= add;
            }

            int added = quantity - remaining;
            if (added > 0)
                Changed?.Invoke();

            return added;
        }

        public bool ReserveRice { get; set; }

        public bool TryRemove(Container source, string itemId, int quantity)
        {
            if (ReserveRice && source == Container.Bag && itemId == "Rice" && Count(source, itemId) <= quantity)
                return false;
            if (quantity <= 0 || ItemRules.MaxStack(itemId) <= 0 || Count(source, itemId) < quantity)
                return false;

            var list = GetList(source);
            int remaining = quantity;
            for (int i = list.Count - 1; i >= 0 && remaining > 0; --i)
            {
                if (string.Equals(list[i].itemId, itemId, StringComparison.Ordinal))
                {
                    int take = Math.Min(list[i].count, remaining);
                    int left = list[i].count - take;
                    remaining -= take;
                    if (left <= 0)
                        list.RemoveAt(i);
                    else
                        list[i] = new ItemStack(itemId, left);
                }
            }

            Changed?.Invoke();
            return true;
        }

        public bool TryTransfer(Container source, int index, ItemStack expected, TransferMode mode)
        {
            if (mode != TransferMode.Single && mode != TransferMode.Stack)
                return false;

            int maxStack = ItemRules.MaxStack(expected.itemId);
            if (maxStack <= 0 || expected.count <= 0 || expected.count > maxStack)
                return false;

            var fromList = GetList(source);
            if (index < 0 || index >= fromList.Count)
                return false;

            ItemStack actual = fromList[index];
            if (!string.Equals(actual.itemId, expected.itemId, StringComparison.Ordinal) ||
                actual.count != expected.count)
            {
                return false;
            }

            if (ReserveRice && source == Container.Bag && actual.itemId == "Rice" &&
                Count(source, actual.itemId) <= (mode == TransferMode.Single ? 1 : actual.count))
                return false;

            Container dest = source == Container.Bag ? Container.Locker : Container.Bag;
            var (toList, toCapacity) = GetContainer(dest);

            var nextTo = new List<ItemStack>(toList);
            int left = mode == TransferMode.Single ? 1 : expected.count;

            for (int i = 0; i < nextTo.Count && left > 0; ++i)
            {
                ItemStack row = nextTo[i];
                if (!string.Equals(row.itemId, expected.itemId, StringComparison.Ordinal) ||
                    row.count <= 0 || row.count >= maxStack)
                {
                    continue;
                }

                int space = maxStack - row.count;
                int amount = Math.Min(left, space);
                nextTo[i] = new ItemStack(expected.itemId, row.count + amount);
                left -= amount;
            }

            if (left > 0)
            {
                if (nextTo.Count >= toCapacity)
                    return false;

                nextTo.Add(new ItemStack(expected.itemId, left));
            }

            toList.Clear();
            toList.AddRange(nextTo);

            if (mode == TransferMode.Single && expected.count > 1)
                fromList[index] = new ItemStack(expected.itemId, expected.count - 1);
            else
                fromList.RemoveAt(index);

            Changed?.Invoke();
            return true;
        }

        private List<ItemStack> GetList(Container container)
        {
            return GetContainer(container).list;
        }

        private (List<ItemStack> list, int capacity) GetContainer(Container container)
        {
            switch (container)
            {
                case Container.Bag:
                    return (_bag, ItemRules.BagSlots);
                case Container.Locker:
                    return (_locker, ItemRules.LockerSlots);
                default:
                    throw new ArgumentOutOfRangeException(nameof(container), container, null);
            }
        }
    }
}
