#include "../../Source/LeftBehind/Private/LBArtPilot.h"
#include <cassert>
#include <iostream>
int main() {
    using namespace LBArtPilot;
    assert(Fits(Apartment,150,670,20,0,0,0));
    assert(Fits(Apartment,151,669,21,-1,1,0));
    assert(!Fits(1230235028,150,670,20,0,0,0));
    assert(!Fits(Apartment,670,150,20,0,0,0));
    assert(!Fits(Apartment,1.5,6.7,.2,0,0,0));
    assert(!Fits(Apartment,150,670,20,0,0,10));
    assert(!Fits(Apartment,150,670,NAN,0,0,0));
    assert(!Fits(Apartment,150,670,20,INFINITY,0,0));
    std::cout<<"PASS 8 canopy checks\n";
}
