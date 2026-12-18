#include "../../Source/LeftBehind/Public/LBVariableClock.h"
#include <cassert>
#include <iostream>
using namespace LBTime;
struct Village {
    I food=10000000, water=10000000, player=0, npc=0, event=-1;
    Stop hazard=Stop::Clear;
    Stop Check() const {
        if (food<=0 || water<=0) return Stop::Supplies;
        return player==event ? hazard : Stop::Clear;
    }
    void CommitMinute(I t) {
        assert(t==481+player);
        ++player; ++npc;
        food-=2; water-=2;
    }
};
int main() {
    Clock c;
    for (int d=0;d<1200;++d) {
        assert(c.ImportDayHour(d+1,8));
        auto a=c.Calendar();
        assert(a.year==d/120+1 && a.month==d%120/10+1 && a.day==d%10+1);
        assert(a.season==(a.month<3 || a.month==12 ? Season::Winter :
            a.month<6 ? Season::Spring : a.month<9 ? Season::Summer : Season::Autumn));
    }
    assert(!c.ImportDayHour(1,NAN) && !c.ImportDayHour(0,8) && !c.ImportDayHour(1,24));
    assert(!c.Restore({-1,0}) && !c.Restore({0,MinuteUs}));
    for (int speed : {1,5,10,30}) {
        Village v;
        assert(c.Restore({}) && c.Speed(speed) && !c.Speed(3));
        c.Pause(true);
        assert(c.Tick(MinuteUs,v).reason==Stop::Paused && c.Work(60,v).completed==0);
        c.Pause(false);
        for(int j=0;j<1000;++j) c.Tick(60000,v);
        assert(v.player==10*speed && v.npc==v.player && !c.Save().fractionUs);
    }
    for (Stop s : {Stop::Disaster,Stop::Health,Stop::Visitor,Stop::Conflict,Stop::Decision,Stop::Danger}) {
        Village v;
        v.event=17; v.hazard=s;
        c.Restore({}); c.Speed(30);
        auto r=c.Tick(MinuteUs,v);
        assert(r.reason==s && r.completed==17 && c.Speed()==1);
        assert(c.Work(300,v).completed==0 && v.npc==17);
        v.event=-1;
        assert(c.Tick(6000000,v).completed==1);
    }
    Village work;
    c.Restore({});
    work.event=240; work.hazard=Stop::Danger;
    assert(c.Work(7200,work).completed==240 && work.npc==240);
    assert(c.Tick(6000000,work).completed==1);
    work.event=241; work.hazard=Stop::Decision;
    assert(c.Tick(6000000,work).reason==Stop::Decision && work.player==241);
    Village v;
    c.Restore({}); v.water=20;
    assert(c.Until(1440,v).reason==Stop::Supplies && v.player==10 && v.water==0);
    v.water=10000000;
    c.Tick(12345,v);
    Clock copy;
    assert(copy.Restore(c.Save()) && copy.Save().fractionUs==123450);
    assert(copy.Until(1440,v).completed==950 && !copy.Save().fractionUs);
    assert(copy.Day()==2 && copy.Calendar().hour==0);
    assert(copy.Work(10*YearMinutes,v).completed==10*YearMinutes);
    assert(copy.Calendar().year==11 && v.player==v.npc && v.food==10000000-2*v.npc);
    assert(copy.Tick(INT64_MAX,v).reason==Stop::Invalid && copy.Work(-1,v).reason==Stop::Invalid);
    assert(copy.Restore({Limit-1,0}) && copy.Work(1,v).reason==Stop::Invalid);
    std::cout<<"PASS calendar, speeds, pause, hazards, restore, 10-year simulation\n";
}
