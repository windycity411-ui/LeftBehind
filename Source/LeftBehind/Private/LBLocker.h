#pragma once

namespace LBLocker
{
    constexpr int Capacity = 24;
    // Single unit transfer. Validate both ends before writing either.
    // No inventory events until the caller has committed both collections.
    template<class List, class Key>
    bool MoveOne(List& From, List& To, Key Id, int Slots, int Stack)
    {
        if (&From == &To || Id.IsNone() || Stack <= 0 || Slots <= 0) return false;
        int Source = From.Num() - 1;
        while (Source >= 0 && !(From[Source].ItemId == Id && From[Source].Count > 0)) --Source;
        if (Source < 0) return false;
        int Target = 0;
        while (Target < To.Num() && !(To[Target].ItemId == Id &&
               To[Target].Count > 0 && To[Target].Count < Stack)) ++Target;
        if (Target == To.Num())
        {
            if (Target >= Slots) return false;
            auto Entry = From[Source];
            Entry.Count = 1;
            To.Add(Entry);
        }
        else ++To[Target].Count;
        if (--From[Source].Count == 0) From.RemoveAt(Source);
        return true;
    }
}
