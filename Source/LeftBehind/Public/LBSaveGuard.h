#pragma once

namespace LBSaveGuard
{
enum class Slot { Skip, Eligible, Protected };

inline Slot Inspect(bool exists, bool readable, bool matches, bool legacy, int version, int current)
{
    if (!exists) return Slot::Skip;
    if (!readable) return Slot::Protected;
    if (!matches) return legacy ? Slot::Skip : Slot::Protected;
    return version >= 1 && version <= current ? Slot::Eligible : Slot::Protected;
}

template<class Backup, class Erase>
bool Reset(bool blocked, Slot map, Slot legacy, Backup backup, Erase erase)
{
    if (blocked || map == Slot::Protected || legacy == Slot::Protected) return false;
    for (int i=0; i<2; ++i)
        if ((i ? legacy : map) == Slot::Eligible && !backup(i)) return false;
    // Preserve the active map slot if deleting the older copy fails.
    if (legacy == Slot::Eligible && !erase(1)) return false;
    return map != Slot::Eligible || erase(0);
}

struct Exit
{
    bool failed = false;
    bool Allow(bool discard, bool saved)
    {
        if (discard) return failed;
        failed = !saved;
        return saved;
    }
};
}
