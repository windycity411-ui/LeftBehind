#pragma once
#include <cstdint>

namespace LBMastery
{
    constexpr float Chance(int Knowledge, int Practice, int Difficulty)
    {
        if (Knowledge <= 0) return 0.f;
        const float Value = .35f + .10f * Knowledge + .04f * Practice - .10f * Difficulty;
        return Value < .05f ? .05f : Value > .95f ? .95f : Value;
    }

    constexpr int Stage(int Knowledge, int Practice, int Wins, int Familiar, int Proficient)
    {
        if (Knowledge <= 0) return 0;
        if (Practice <= 0) return 1;
        if (Wins <= 0 || Practice < Familiar) return 2;
        return Practice >= Proficient ? 4 : 3;
    }

    // Only a completed pickup earns search practice. No repeated partial-stack gains.
    constexpr int Extra(int Cleared) { return Cleared >= 5 ? 2 : Cleared >= 2 ? 1 : 0; }

    // Prefer residences and food shops for domestic books. If a map lacks
    // suitable rooms, the first free room still beats an unreachable record.
    template<typename Rooms>
    int RoomIndex(const Rooms& Order, int Size, bool Domestic)
    {
        for (int I=0; I<Size; ++I)
        {
            const int Way = Order[I];
            const bool HomeOrMarket = Way==1230233406 || Way==1230235028 || Way==1230235032;
            if (HomeOrMarket==Domestic) return I;
        }
        return Size > 0 ? 0 : -1;
    }

    struct Stream
    {
        std::uint32_t State;
        unsigned Pick(unsigned Limit)
        {
            State ^= State << 13;
            State ^= State >> 17;
            State ^= State << 5;
            return Limit ? State % Limit : 0;
        }
        template<typename Array>
        void Shuffle(Array& Values, int Size)
        {
            while (Size > 1)
            {
                const int Index = static_cast<int>(Pick(Size));
                --Size;
                auto Temp = Values[Index];
                Values[Index] = Values[Size];
                Values[Size] = Temp;
            }
        }
    };
}
