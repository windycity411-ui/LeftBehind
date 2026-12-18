#include "../../Source/LeftBehind/Private/LBWayMatch.h"
#include <cassert>
#include <iostream>
int main() {
    int a=1,b=2;
    LBWay::Match<int> m;
    assert(!m.Resolve());
    m.Add(&a,0,false,true);
    assert(m.Resolve()==&a);
    m.Add(&b,1,true,false);
    assert(m.Resolve()==&b);
    m.Add(&a,1,true,true);
    assert(!m.Resolve());
    m={};
    m.Add(&a,1,false,true);
    assert(!m.Resolve());
    m.Add(&b,2,true,true);
    assert(!m.Resolve());
    m={};
    m.Add(&a,0,false,true);
    m.Add(&b,0,false,true);
    assert(!m.Resolve());
    m.Add(&a,1,true,false);
    assert(m.Resolve()==&a);
    m={};
    m.Add(&b,1,true,false);
    m.Add(&a,0,false,true);
    assert(m.Resolve()==&b);
    std::cout<<"PASS 9 ID checks\n";
}
