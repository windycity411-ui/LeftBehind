#include "../Source/LeftBehind/Private/LBMasteryRules.h"
#include "../Source/LeftBehind/Private/LBFirstDay.h"
#include <algorithm>
#include <array>
#include <cassert>
#include <cmath>
#include <iostream>
#include <set>
#include <vector>

int main()
{
    using namespace LBMastery;
    static_assert(Stage(0,0,0,5,15)==0 && Stage(2,0,0,5,15)==1);
    static_assert(Stage(1,17,0,5,15)==2 && Stage(1,5,1,5,15)==3 && Stage(1,15,1,5,15)==4);
    static_assert(Stage(1,2,2,2,5)==3 && Stage(1,5,5,2,5)==4);
    static_assert(Extra(0)==0 && Extra(1)==0 && Extra(2)==1 && Extra(4)==1 && Extra(5)==2);
    int checks = 0;
    for (int k=0;k<=6;++k)
    for (int p=0;p<=50;++p)
    for (int d=1;d<=8;++d)
    {
        const double Expected = k ? std::clamp((35+10*k+4*p-10*d)/100.,.05,.95) : 0.;
        assert(std::abs(Chance(k,p,d)-Expected)<1.e-6);
        assert(Chance(k,p+1,d)>=Chance(k,p,d));
        ++checks;
    }
    std::set<std::array<int,5>> permutations;
    std::set<int> locations;
    for (unsigned seed=1;seed<20000;seed+=2)
    {
        std::array<int,5> rooms={1230233406,1230233407,1230235028,1230235031,1230235032};
        auto copy=rooms;
        Stream rng{seed}, replay{seed};
        rng.Shuffle(rooms,5);
        replay.Shuffle(copy,5);
        assert(rooms==copy);
        permutations.insert(rooms);
        for (int n=0;n<=5;++n)
        {
            std::vector<int> freeRooms(rooms.begin(),rooms.begin()+n);
            std::set<int> used;
            for (int i=0;i<5;++i)
            {
                const int index=RoomIndex(freeRooms,int(freeRooms.size()),i<2);
                if (i>=n) { assert(index==-1); continue; }
                assert(index>=0 && index<int(freeRooms.size()));
                assert(used.insert(freeRooms[index]).second);
                if (n==5 && i==0) locations.insert(freeRooms[index]);
                freeRooms.erase(freeRooms.begin()+index);
            }
            assert(int(used.size())==n);
        }
    }
    assert(permutations.size()==120 && locations.size()==3);
    for (int stock=1;stock<=4;++stock)
    for (int left=-1;left<=6;++left)
        assert(LBFirstDay::RestoreStock(stock,&left)==std::clamp(left,0,stock));
    std::cout<<checks<<" chance checks, 10000 seeds, "<<permutations.size()<<" permutations, 3 recipe locations OK\n";
}
