#pragma once

namespace LBFirstDay
{
    // Temporary tuning. Preserve existing component rates while moving.
    constexpr float Effort(bool Moving) { return Moving ? 1.f : 0.8f; }

    // Called only during the residential night window [19,24) or [0,6).
    constexpr float UntilMorning(float Hour)
    {
        return Hour >= 19.f ? 31.f - Hour : 7.f - Hour;
    }
}
