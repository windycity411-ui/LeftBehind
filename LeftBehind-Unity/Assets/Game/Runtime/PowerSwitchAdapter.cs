using LeftBehind.Runtime;

namespace LeftBehind.Runtime
{
    // P7/P14: Interactive circuit breaker / power switch that restores regional grid power
    // and resolves active Blackout crises for that region.
    public sealed class PowerSwitchAdapter : InteractableAdapterBase
    {
        public string regionId = "lobby";

        public override string InteractionPrompt =>
            session != null && session.Regions.TryGetRegion(regionId, out var r) && r.gridPowerOn
                ? $"{regionId} 한전 전력 정상"
                : $"E {regionId} 배전반 전력 복구";

        public override bool TryInteract(string actorId)
        {
            if (session == null)
                return false;

            bool ok = session.RestoreRegionGridPower(regionId);
            session.LastMessage = ok ? $"{regionId} 한전 전력 복구 완료" : $"{regionId} 배전반 조작 실패";
            return ok;
        }
    }
}
