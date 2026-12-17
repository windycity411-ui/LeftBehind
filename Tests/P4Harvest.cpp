#include "../Source/LeftBehind/Private/LBHarvestRules.h"
#include <algorithm>
#include <cassert>
#include <cmath>
#include <iostream>

int main()
{
    using namespace LBHarvest;
    assert(Yield(false,true)==9 && Yield(false,false)==6);
    assert(Yield(true,true)==4 && Yield(true,false)==2);
    assert(ReturnSeed(0.f) && ReturnSeed(.49999f) && !ReturnSeed(.5f) && !ReturnSeed(1.f));
    assert(Stage(0)==0 && Stage(.33f)==1 && Stage(.66f)==2 && Stage(.999f)==2 && Stage(1)==3);
    assert(Refill(0)==3 && Refill(2)==1 && !Refill(3) && !Refill(6));
    assert(Missing(0,3)==3 && Missing(1,3)==2 && !Missing(5,3));
    int cases=0;
    for (int duration : {24,36})
    for (int water=0; water<=12; ++water)
    for (int hours=0; hours<=96; ++hours)
    for (int weather : {0,1,2})
    {
        float g=0, m=water/12.f;
        Advance(g,m,hours,duration,weather==1,weather==2);
        const int wet=weather==1 || hours<water ? hours : water;
        const double expected=std::min(1.,double(wet)/duration/(weather==2?4.:1.));
        assert(std::abs(g-expected)<.00001);
        assert(std::abs(m-(weather==1 && hours ? 1. : std::max(0.,(water-hours)/12.)))<.00001);
        ++cases;
    }
    for (int duration : {24,36})
    for (int factor : {1,4})
    {
        float g=0, m=0;
        for(int i=0;i<duration*factor/12;++i)
        {
            m=1;
            for(int j=0;j<720;++j) Advance(g,m,1.f/60.f,duration,false,factor==4);
        }
        std::cout << duration*factor << "h growth " << g << std::endl;
        assert(g==1.f);
    }
    std::cout << cases << " weather / moisture cases passed\n";
}
