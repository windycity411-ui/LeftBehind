// Standalone: g++ -std=c++17 Tests/BongdamFirstDay.cpp -o /tmp/firstday && /tmp/firstday
#include "../Source/LeftBehind/Private/LBFirstDay.h"
#include <cassert>
#include <initializer_list>
#include <cmath>
#include <cstdio>

int main()
{
    using namespace LBFirstDay;
    int checks = 0;
    for (int minute = 0; minute < 1440; ++minute)
    {
        if (minute >= 360 && minute < 1140) continue;
        float hour = minute / 60.f;
        float sleep = UntilMorning(hour);
        assert(sleep > 0.f && sleep <= 12.f);
        assert(std::abs(hour + sleep - (minute >= 1140 ? 31.f : 7.f)) < 0.0001f);
        ++checks;
    }
    for (int initial : {1, 2})
    {
        assert(RestoreStock(initial, nullptr) == initial);
        for (int saved = -1; saved <= 3; ++saved)
        {
            int left = RestoreStock(initial, &saved);
            assert(left >= 0 && left <= initial);
            if (saved >= 0 && saved <= initial) assert(left == saved);
            assert(RestoreStock(initial, &left) == left);
        }
    }
    assert(Effort(true) == 1.f && Effort(false) == 0.8f);
    // Default rates, 11 hours walking, two noodles and a full night.
    float satiety = 85.f - 11.f * 4.f * Effort(true) + 20.f - UntilMorning(19.f)*4.f*0.6f;
    assert(std::abs(satiety - 32.2f) < 0.001f);
    std::printf("%d night minutes, stock and tuning checks passed\n", checks);
}
