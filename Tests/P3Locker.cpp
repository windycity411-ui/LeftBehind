// [피티] Standalone tests of the actual transfer routine with a TArray-compatible adapter.
#include "../Source/LeftBehind/Private/LBLocker.h"
#include <cassert>
#include <cstdio>
#include <vector>

struct Key
{
    int Value;
    bool IsNone() const { return Value == 0; }
    bool operator==(Key Other) const { return Value == Other.Value; }
};

struct Entry
{
    Key ItemId;
    int Count;
    bool operator==(Entry Other) const { return ItemId == Other.ItemId && Count == Other.Count; }
};

struct Slots : std::vector<Entry>
{
    using std::vector<Entry>::vector;
    int Num() const { return static_cast<int>(size()); }
    void Add(Entry E) { push_back(E); }
    void RemoveAt(int I) { erase(begin() + I); }
    int Total(Key Id) const
    {
        int N = 0;
        for (auto E : *this) if (E.ItemId == Id) N += E.Count;
        return N;
    }
};

int main()
{
    using LBLocker::Drop;
    auto MoveOne = [](Slots& From, Slots& To, Key Id, int Limit, int Stack)
    {
        for (int I = From.Num() - 1; I >= 0; --I)
            if (From[I].ItemId == Id) return LBLocker::Drop(From, To, I, From[I], true, Limit, Stack);
        return false;
    };
    const Key A{1}, B{2};
    Slots Bag{{A,1}}, Full(LBLocker::Capacity, Entry{B,3});
    assert(!MoveOne(Bag, Bag, A, 12, 3));
    assert(!MoveOne(Bag, Full, A, LBLocker::Capacity, 3));
    assert(!MoveOne(Bag, Full, A, 25, 0));
    assert(!MoveOne(Bag, Full, Key{0}, 25, 3));
    Full[5] = {A,2};
    assert(MoveOne(Bag, Full, A, LBLocker::Capacity, 3));
    assert(Bag.empty() && Full[5].Count == 3);
    int Cases = 0;
    // Exhaust all two-slot states: empty, either item and all stack sizes 1..3.
    std::vector<Slots> States(1);
    for (int Code = 0; Code < 36; ++Code)
    {
        Slots Pair;
        for (int N : {Code / 6, Code % 6}) Pair.Add({Key{N / 3 + 1}, N % 3 + 1});
        States.push_back(Pair);
        if (Code % 6 == 0) States.push_back(Slots{Pair.front()});
    }
    for (const auto& X : States)
    for (const auto& Y : States)
    for (Key Id : {A, B})
    {
        Slots From = X, To = Y;
        bool Fits = Y.Num() < 2;
        for (auto E : Y) if (E.ItemId == Id && E.Count < 3) Fits = true;
        const bool Ok = MoveOne(From, To, Id, 2, 3);
        assert(Ok == (X.Total(Id) > 0 && Fits));
        if (!Ok) assert(From == X && To == Y);
        for (Key K : {A, B})
        {
            const int Delta = Ok && K == Id ? 1 : 0;
            assert(From.Total(K) == X.Total(K) - Delta);
            assert(To.Total(K) == Y.Total(K) + Delta);
        }
        for (auto E : To) assert(E.Count >= 1 && E.Count <= 3);
        if (Ok)
        {
            assert(MoveOne(To, From, Id, 2, 3));
            assert(From.Total(Id) == X.Total(Id) && To.Total(Id) == Y.Total(Id));
        }
        ++Cases;
    }
    int Drags = 0;
    for (const auto& X : States)
    for (const auto& Y : States)
    for (int I = 0; I < X.Num(); ++I)
    for (bool Single : {false, true})
    {
        Slots From = X, To = Y;
        const Entry Selected = X[I];
        const int Amount = Single ? 1 : Selected.Count;
        int Capacity = (2 - Y.Num()) * 3;
        for (auto E : Y) if (E.ItemId == Selected.ItemId) Capacity += 3 - E.Count;
        const bool Ok = Drop(From, To, I, Selected, Single, 2, 3);
        assert(Ok == (Capacity >= Amount));
        if (!Ok) assert(From == X && To == Y);
        else
        {
            Slots Remaining = X;
            Remaining[I].Count -= Amount;
            if (!Remaining[I].Count) Remaining.RemoveAt(I);
            assert(From == Remaining && To.Num() <= 2);
            for (auto E : To) assert(E.Count > 0 && E.Count <= 3);
            for (Key K : {A,B})
                assert(From.Total(K) + To.Total(K) == X.Total(K) + Y.Total(K));
        }
        ++Drags;
    }
    Slots Origin{{A,3},{A,2}}, Target{{A,2},{B,3}};
    const auto Before = Origin, Other = Target;
    assert(!Drop(Origin, Target, -1, Entry{A,3}, false, 2, 3));
    assert(!Drop(Origin, Target, 2, Entry{A,3}, false, 2, 3));
    assert(!Drop(Origin, Target, 1, Entry{B,2}, true, 2, 3));
    assert(!Drop(Origin, Target, 0, Entry{A,1}, true, 2, 3));
    assert(!Drop(Origin, Origin, 0, Origin[0], true, 2, 3));
    assert(!Drop(Origin, Target, 0, Origin[0], false, 2, 3));
    assert(Origin == Before && Target == Other);
    assert(Drop(Origin, Target, 0, Origin[0], true, 2, 3));
    assert(!Drop(Origin, Target, 0, Before[0], true, 2, 3));
    assert(Origin.Total(A) == 4 && Target.Total(A) == 3);
    std::printf("P3 locker: %d single cases, %d drag cases and boundary checks passed\n", Cases, Drags);
}
