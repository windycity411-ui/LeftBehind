#include "../../Source/LeftBehind/Public/LBSaveGuard.h"
#include <cassert>
#include <iostream>
#include <string>

int main()
{
    using namespace LBSaveGuard;
    Exit quit;
    assert(!quit.Allow(true,false));
    assert(!quit.Allow(false,false) && quit.failed);
    assert(quit.Allow(true,false));
    assert(quit.Allow(false,true) && !quit.failed);
    assert(!quit.Allow(true,false));
    const auto ok = Slot::Eligible, bad = Slot::Protected, skip = Slot::Skip;
    assert(Inspect(false,false,false,false,0,2)==skip);
    assert(Inspect(true,false,false,true,0,2)==bad);
    assert(Inspect(true,true,false,true,3,2)==skip);
    assert(Inspect(true,true,false,false,2,2)==bad);
    for (int version : {-1,0,1,2,3})
        for (bool legacy : {false,true})
            assert(Inspect(true,true,true,legacy,version,2)==
                ((version==1 || version==2) ? ok : bad));
    for (auto map : {ok,bad,skip})
    for (auto old : {ok,bad,skip})
    for (bool blocked : {false,true})
    {
        std::string log;
        bool result=Reset(blocked,map,old,
            [&](int i){log+=i?'B':'A';return true;},
            [&](int i){log+=i?'b':'a';return true;});
        if (blocked || map==bad || old==bad) assert(!result && log.empty());
        else {
            assert(result);
            assert(log==std::string(map==ok?"A":"")+(old==ok?"Bb":"")+(map==ok?"a":""));
        }
    }
    for (int fail : {0,1}) {
        int deletes=0;
        assert(!Reset(false,ok,ok,[&](int i){return i!=fail;},
            [&](int){++deletes;return true;}));
        assert(!deletes);
    }
    assert(!Reset(false,ok,ok,[](int){return true;},[](int i){assert(i==1);return false;}));
    std::cout<<"PASS quit, version, reset matrix, backup and delete failures\n";
}
