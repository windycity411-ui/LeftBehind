using System;
using System.Collections.Generic;
using LeftBehind.Core;

namespace LeftBehind.Simulation
{
    [Serializable]
    public struct BarterOffer
    {
        public string offerId;
        public string giveItemId;
        public int giveCount;
        public string receiveItemId;
        public int receiveCount;
        public int stock;

        public BarterOffer(string offerId, string giveItemId, int giveCount,
            string receiveItemId, int receiveCount, int stock)
        {
            this.offerId = offerId;
            this.giveItemId = giveItemId;
            this.giveCount = giveCount;
            this.receiveItemId = receiveItemId;
            this.receiveCount = receiveCount;
            this.stock = stock;
        }
    }

    public sealed class EconomyService
    {
        private readonly Dictionary<string, BarterOffer> _offers =
            new Dictionary<string, BarterOffer>(StringComparer.Ordinal);
        private int _lastRestockDay = -1;

        public int LastRestockDay => _lastRestockDay;

        public void SetLastRestockDay(int day)
        {
            _lastRestockDay = day < -1 ? -1 : day;
        }

        public void RestockDaily(int currentDay, int targetStock = 3)
        {
            if (currentDay <= 0 || currentDay == _lastRestockDay)
                return;
            _lastRestockDay = currentDay;
            var keys = new List<string>(_offers.Keys);
            for (int i = 0; i < keys.Count; ++i)
            {
                var o = _offers[keys[i]];
                if (o.stock < targetStock)
                {
                    o.stock = targetStock;
                    _offers[keys[i]] = o;
                }
            }
        }

        public void RegisterOffer(BarterOffer offer)
        {
            if (string.IsNullOrWhiteSpace(offer.offerId) || offer.giveCount <= 0 || offer.receiveCount <= 0 || offer.stock < 0)
                return;
            _offers[offer.offerId] = offer;
        }

        public bool TryExecuteBarter(string offerId, IInventory inventory)
        {
            if (inventory == null || offerId == null || !_offers.TryGetValue(offerId, out var offer) || offer.stock <= 0)
                return false;
            if (ItemRules.MaxStack(offer.giveItemId) <= 0 || ItemRules.MaxStack(offer.receiveItemId) <= 0)
                return false;
            if (inventory.Count(Container.Bag, offer.giveItemId) < offer.giveCount)
                return false;

            InventoryState before = inventory.Capture();
            if (!inventory.TryRemove(Container.Bag, offer.giveItemId, offer.giveCount))
                return false;
            if (inventory.Add(Container.Bag, offer.receiveItemId, offer.receiveCount) != offer.receiveCount)
            {
                inventory.TryRestore(before);
                return false;
            }

            offer.stock--;
            _offers[offerId] = offer;
            return true;
        }

        public BarterOffer[] Capture()
        {
            var keys = new List<string>(_offers.Keys);
            keys.Sort(StringComparer.Ordinal);
            var arr = new BarterOffer[keys.Count];
            for (int i = 0; i < keys.Count; ++i) arr[i] = _offers[keys[i]];
            return arr;
        }

        public static bool IsValidSnapshot(BarterOffer[] snapshot)
        {
            if (snapshot == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                var o = snapshot[i];
                if (string.IsNullOrWhiteSpace(o.offerId) || !seen.Add(o.offerId) ||
                    o.giveCount <= 0 || o.receiveCount <= 0 || o.stock < 0)
                    return false;
            }
            return true;
        }

        public bool TryRestore(BarterOffer[] snapshot)
        {
            if (!IsValidSnapshot(snapshot)) return false;
            _offers.Clear();
            for (int i = 0; i < snapshot.Length; ++i) _offers[snapshot[i].offerId] = snapshot[i];
            return true;
        }
    }
}
