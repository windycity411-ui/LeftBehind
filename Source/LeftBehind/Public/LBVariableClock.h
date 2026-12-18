#pragma once
#include <cmath>
#include <cstdint>

namespace LBTime {
using I = std::int64_t;
constexpr I MinuteUs = 60000000;
constexpr I DayMinutes = 1440;
constexpr I YearMinutes = 120 * DayMinutes;
constexpr I Limit = 2147483647LL * DayMinutes;
enum class Season { Spring, Summer, Autumn, Winter };
enum class Stop { Clear, Paused, Supplies, Disaster, Health, Visitor, Conflict, Decision, Danger, Invalid };
struct Date {
    int year, month, day, hour, minute;
    Season season;
};
struct Snapshot {
    I minutes = 480; // Day 1, 08:00
    I fractionUs = 0;
};
struct Result {
    I completed;
    Stop reason;
};

// World must expose Check() and CommitMinute(absolute minute just reached).
// CommitMinute updates every actor once before Check evaluates the new state.
class Clock {
    Snapshot state{};
    int rate = 1;
    bool paused = false;

    template<class World>
    Result Run(I count, I tail, World& world, bool normal=false) {
        if (count < 0 || count >= Limit - state.minutes) return {0, Stop::Invalid};
        if (paused) return {0, Stop::Paused};
        auto checkWorld = [&]() {
            const Stop status = world.Check();
            // Ordinary play can continue through hazards while the player responds.
            if (normal && status != Stop::Decision && status != Stop::Paused &&
                status != Stop::Invalid) return Stop::Clear;
            return status;
        };
        Stop reason = checkWorld();
        I done = 0;
        while (reason == Stop::Clear && done < count) {
            state.fractionUs = 0;
            world.CommitMinute(++state.minutes);
            ++done;
            reason = checkWorld();
        }
        if (reason == Stop::Clear) state.fractionUs = tail;
        else rate = 1; // Discard unused accelerated time, never replay it later.
        return {done, reason};
    }
public:
    Snapshot Save() const { return state; }
    bool Restore(Snapshot s) {
        if (s.minutes < 0 || s.minutes >= Limit || s.fractionUs < 0 ||
            s.fractionUs >= MinuteUs) return false;
        state = s;
        rate = 1;
        paused = false;
        return true;
    }
    bool ImportDayHour(int day, double hour) {
        if (day < 1 || !std::isfinite(hour) || hour < 0 || hour >= 24) return false;
        const I us = std::llround(hour * 60 * MinuteUs);
        return Restore({(I(day)-1)*DayMinutes + us/MinuteUs, us%MinuteUs});
    }
    int Day() const { return int(state.minutes/DayMinutes)+1; }
    Date Calendar() const {
        const int d = (Day()-1)%120;
        const int m = d/10+1;
        return {int(state.minutes/YearMinutes)+1, m, d%10+1,
                int(state.minutes/60%24), int(state.minutes%60),
                Season(((m+9)%12)/3)};
    }
    int Speed() const { return rate; }
    bool Speed(int value) {
        if (value != 1 && value != 5 && value != 10 && value != 30) return false;
        rate = value;
        return true;
    }
    void Pause(bool value) { paused = value; }

    template<class World>
    Result Tick(I realUs, World& world) {
        if (realUs < 0 || realUs > (INT64_MAX-state.fractionUs)/(10*rate))
            return {0, Stop::Invalid};
        const I total = state.fractionUs + realUs*10*rate;
        return Run(total/MinuteUs, total%MinuteUs, world, rate==1);
    }
    template<class World>
    Result Work(I minutes, World& world) {
        return Run(minutes, state.fractionUs, world);
    }
    template<class World>
    Result Until(I absoluteMinute, World& world) {
        if (absoluteMinute < state.minutes ||
            (absoluteMinute == state.minutes && state.fractionUs)) return {0, Stop::Invalid};
        return Run(absoluteMinute-state.minutes, 0, world);
    }
};
}
