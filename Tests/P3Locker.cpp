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
    using LBLocker::MoveOne;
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
    std::printf("P3 locker: %d cases and boundary checks passed\n", Cases);
}
