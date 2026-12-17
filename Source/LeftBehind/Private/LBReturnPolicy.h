#pragma once

namespace LBReturnPolicy
{
    // Try the center first. Never force a teleport through a blocked entrance.
    template<class Attempt>
    bool TryEntrance(bool Confirmed, bool SamePawn, bool SameHome, bool Mounted, Attempt TrySpot)
    {
        if (!Confirmed || !SamePawn || !SameHome || Mounted) return false;
        return TrySpot(0.) || TrySpot(-85.) || TrySpot(85.);
    }
}
