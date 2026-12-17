#pragma once

namespace LBLocker
{
    constexpr int Capacity = 24;
    // Stage a whole drop. Refuse stale rows and partial writes on either side.
    template<class List, class Entry>
    bool Drop(List& From, List& To, int Index, Entry Expected, bool Single, int Slots, int Stack)
    {
        if (&From == &To || Index < 0 || Index >= From.Num() || Expected.ItemId.IsNone() ||
            Expected.Count <= 0 || Expected.Count > Stack || Slots <= 0 ||
            !(From[Index].ItemId == Expected.ItemId) || From[Index].Count != Expected.Count)
            return false;
        List Next = To;
        int Left = Single ? 1 : Expected.Count;
        for (int I = 0; I < Next.Num() && Left > 0; ++I)
        {
            auto& Row = Next[I];
            if (!(Row.ItemId == Expected.ItemId) || Row.Count <= 0 || Row.Count >= Stack) continue;
            const int Space = Stack - Row.Count;
            const int Amount = Left < Space ? Left : Space;
            Row.Count += Amount;
            Left -= Amount;
        }
        if (Left > 0)
        {
            if (Next.Num() >= Slots) return false;
            auto Extra = Expected;
            Extra.Count = Left;
            Next.Add(Extra);
        }
        To = Next;
        if (Single && Expected.Count > 1) --From[Index].Count;
        else From.RemoveAt(Index);
        return true;
    }
}
