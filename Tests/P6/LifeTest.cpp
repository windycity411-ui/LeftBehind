#include "../../Source/LeftBehind/Public/LBCommunity.h"
#include <cassert>
#include <iostream>
using namespace LBLife;
int main() {
    LBTime::Clock c;
    Community w;
    assert(w.Join(1,40,Trait::Careful,Value::Service));
    assert(w.Join(2,17,Trait::Bold,Value::Independence,119));
    assert(w.Join(3,22,Trait::Careful,Value::Service));
    assert(!w.Succeed(2) && !w.Join(2,30,Trait::Bold,Value::Service));
    w.Supply(10000,10000);
    assert(c.Work(1440,w).completed==1440);
    assert(w.Find(2)->Age(c.Save().minutes)==18 && w.Find(2)->role==Role::Gather);
    assert(w.Find(3)->role==Role::Farm && w.Food()==10001 && w.Water()==10001);
    assert(w.Interact(1,2,false) && w.Trust(2,1)==-30 && !w.Trust(1,2));
    assert(c.Work(1440,w).reason==Stop::Conflict);
    w.Acknowledge();
    assert(w.Hurt(1,20,true) && c.Work(1440,w).reason==Stop::Health);
    w.Acknowledge();
    c.Work(1440,w);
    assert(w.Find(2)->role==Role::Rest && w.Find(3)->role==Role::Nurse);
    assert(w.Trust(1,3)==10 && w.Find(1)->illness==1);
    assert(c.Work(LBTime::YearMinutes,w).reason==Stop::Clear);
    assert(w.Find(1)->Capacity(c.Save().minutes)==98 && w.Find(3)->practice==100);
    assert(w.Succeed(3) && !w.Succeed(1) && w.Find(1)->retired);
    assert(w.Hurt(3,100) && !w.Hurt(3,1));
    assert(c.Tick(6000000,w).reason==Stop::Decision);
    assert(w.Succeed(2) && w.Player()==2 && w.Find(2)->practice==1);
    assert(w.Chronicle().back().target==3 && w.Chronicle().front().actor==1);
    w.Acknowledge();
    assert(c.Work(10*LBTime::YearMinutes,w).reason==Stop::Clear);
    assert(w.Find(3)->hp==0 && w.Find(2)->Age(c.Save().minutes)==29);
    Community fresh;
    assert(fresh.Chronicle().empty() && !fresh.Find(1));
    LBTime::Clock late;
    Community group;
    group.Join(1,21,Trait::Bold,Value::Service);
    group.Supply(10,10);
    late.Work(420,group);
    group.Join(2,17,Trait::Careful,Value::Service,119);
    assert(!group.Succeed(2));
    late.Work(1020,group);
    assert(group.Find(2)->Age(late.Save().minutes)==18);
    assert(group.Succeed(2) && group.Hurt(2,100));
    group.Acknowledge();
    assert(group.Check()==Stop::Decision && !group.Succeed(1));
    std::cout<<"PASS P6-1..7\n";
}
