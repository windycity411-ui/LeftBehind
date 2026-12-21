using LeftBehind.Core;

namespace LeftBehind.Runtime
{
    // P7/P14: Interactive circuit breaker / power switch that restores regional grid power
    // and resolves active Blackout crises for that region.
    public sealed class PowerSwitchAdapter : InteractableAdapterBase
    {
        public bool inspectOnly;
        public override bool CanInteract(string actorId) => !inspectOnly && base.CanInteract(actorId);
        public string regionId = "lobby";

        public override string InteractionPrompt =>
            session != null && session.Regions.TryGetRegion(regionId, out var r) && r.gridPowerOn
                ? $"{ItemDisplayNames.GetRegion(regionId)} 한전 전력 정상"
                : $"E {ItemDisplayNames.GetRegion(regionId)} 배전반 전력 복구";

        public override bool TryInteract(string actorId)
        {
            if (session == null)
                return false;

            bool ok = session.RestoreRegionGridPower(regionId);
            string rName = ItemDisplayNames.GetRegion(regionId);
            session.LastMessage = ok ? $"{rName} 한전 전력 복구 완료" : $"{rName} 배전반 조작 실패";
            return ok;
        }
    }
}
