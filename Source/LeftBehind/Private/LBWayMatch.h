#pragma once

namespace LBWay {
template<class Actor>
struct Match {
    Actor* tagged = nullptr;
    Actor* legacy = nullptr;
    int tags = 0;
    int locations = 0;
    void Add(Actor* actor, int idCount, bool matchesId, bool matchesLocation) {
        if (matchesId) {
            ++tags;
            if (idCount == 1) tagged = actor;
        } else if (!idCount && matchesLocation) {
            ++locations;
            legacy = actor;
        }
    }
    Actor* Resolve() const {
        if (tags) return tags == 1 ? tagged : nullptr;
        return locations == 1 ? legacy : nullptr;
    }
};
}
