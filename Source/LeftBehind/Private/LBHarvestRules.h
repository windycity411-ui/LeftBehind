#pragma once

namespace LBHarvest
{
    constexpr int Yield(bool Rice, bool Success)
    {
        return Rice ? (Success ? 4 : 2) : (Success ? 9 : 6);
    }
    constexpr bool ReturnSeed(float Roll) { return Roll < 0.5f; }
    constexpr int Stage(float Growth)
    {
        return Growth >= 1.f ? 3 : Growth >= .66f ? 2 : Growth >= .33f ? 1 : 0;
    }
    constexpr int Refill(int Held) { return Held >= 3 ? 0 : 3 - Held; }
    constexpr int Missing(int Held, int Required) { return Held >= Required ? 0 : Required - Held; }

    inline void Advance(float& Growth, float& Moisture, float Hours, float Duration, bool Rain, bool Cold)
    {
        if (Hours <= 0.f || Growth >= 1.f) return;
        const float Wet = Rain || Hours < Moisture * 12.f ? Hours : Moisture * 12.f;
        Growth += Wet * (Cold ? .25f : 1.f) / (Duration > 1.f ? Duration : 1.f);
        // Float save fields accumulate minute-step error over multiple watering cycles.
        if (Wet > 0.f && Growth >= .9999f) Growth = 1.f;
        Moisture = Rain ? 1.f : Moisture - Hours / 12.f;
        if (Moisture < .000001f) Moisture = 0.f;
    }
}
