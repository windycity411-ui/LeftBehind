#pragma once
#include "LBVariableClock.h"
#include <algorithm>
#include <map>
#include <vector>

namespace LBLife {
using LBTime::I;
using LBTime::Stop;
enum class Trait { Careful, Bold };
enum class Value { Service, Independence };
enum class Role { Rest, Farm, Gather, Nurse };
enum class Event { Joined, Adult, Aid, Betrayal, Harvest, Illness, Injury, Death, Retirement, Successor };
struct Memory {
    I minute;
    Event type;
    int actor, target;
    I contribution;
};
struct Person {
    I born;
    Trait trait;
    Value value;
    int hp=100, illness=0, wound=0, practice=0;
    I contributed=0;
    bool retired=false;
    Role role=Role::Rest;
    int Age(I now) const { return int((now-born)/LBTime::YearMinutes); }
    int Capacity(I now) const {
        const int age=Age(now);
        const int base=age<20 ? 20+age*4 : std::max(30,100-2*std::max(0,age-40));
        return base*hp/100;
    }
};

class Community {
    I now=480, food=0, water=0;
    int leader=0;
    bool healthNotice=false, conflict=false;
    std::map<int,Person> people;
    std::map<std::pair<int,int>,int> trust;
    std::vector<Memory> history;

    bool Alive(int id) const {
        auto it=people.find(id);
        return it!=people.end() && it->second.hp>0;
    }
    void Log(Event type,int id,int target=0) {
        history.push_back({now,type,id,target,people.at(id).contributed});
    }
    void Damage(int id,int amount) {
        auto& p=people.at(id);
        p.hp=std::max(0,p.hp-amount);
        if (!p.hp) {
            p.role=Role::Rest;
            Log(Event::Death,id);
            healthNotice=true;
        }
    }
    void Assign(int id,Person& p) {
        p.role=Role::Rest;
        if (id==leader || p.retired || p.Age(now)<16 || p.Capacity(now)<35 ||
            p.illness || p.wound) return;
        if (p.value==Value::Service) {
            for (auto& entry:people) {
                auto& patient=entry.second;
                if (patient.hp && (patient.illness || patient.wound) &&
                    Trust(id,entry.first)>=0) {
                    p.role=Role::Nurse;
                    patient.illness=std::max(0,patient.illness-1);
                    patient.wound=std::max(0,patient.wound-1);
                    ++p.contributed;
                    Interact(id,entry.first,true);
                    return;
                }
            }
        }
        if (p.value==Value::Independence && Trust(id,leader)<-20) return;
        p.role=(p.trait==Trait::Bold || water<food) ? Role::Gather : Role::Farm;
        const int yield=1+p.Capacity(now)/40+p.practice/50;
        Supply(p.role==Role::Farm ? yield : 1,p.role==Role::Gather ? yield : 1);
        p.contributed+=yield+1;
        if (++p.practice==1) Log(Event::Harvest,id);
        p.practice=std::min(100,p.practice);
    }
public:
    const Person* Find(int id) const {
        auto it=people.find(id);
        return it==people.end()?nullptr:&it->second;
    }
    const std::vector<Memory>& Chronicle() const { return history; }
    int Player() const { return leader; }
    I Food() const { return food; }
    I Water() const { return water; }
    void Supply(int meals,int drinks) {
        food=std::min<I>(1000000000,food+std::max(0,meals));
        water=std::min<I>(1000000000,water+std::max(0,drinks));
    }
    bool Join(int id,int age,Trait trait,Value value,int daysSinceBirthday=0) {
        if (id<=0 || age<0 || age>120 || daysSinceBirthday<0 ||
            daysSinceBirthday>=120 || people.count(id) || (!leader && age<18)) return false;
        people.emplace(id,Person{now-now%1440+480-(now%1440<480?1440:0)-age*LBTime::YearMinutes-daysSinceBirthday*1440LL,trait,value});
        if (!leader) leader=id;
        Log(Event::Joined,id);
        return true;
    }
    int Trust(int from,int to) const {
        auto it=trust.find({from,to});
        return it==trust.end()?0:it->second;
    }
    bool Interact(int actor,int receiver,bool help) {
        if (actor==receiver || !Alive(actor) || !Alive(receiver)) return false;
        auto& score=trust[{receiver,actor}];
        score=std::clamp(score+(help?10:-30),-100,100);
        if (!help && score<=-30) conflict=true;
        Log(help?Event::Aid:Event::Betrayal,actor,receiver);
        return true;
    }
    bool Hurt(int id,int severity,bool disease=false) {
        if (!Alive(id) || severity<1 || severity>100) return false;
        auto& p=people.at(id);
        int& days=disease?p.illness:p.wound;
        days=std::max(days,1+severity/10);
        Log(disease?Event::Illness:Event::Injury,id);
        Damage(id,severity);
        healthNotice=true;
        return true;
    }
    bool Succeed(int next) {
        if (!leader || next==leader || !Alive(next)) return false;
        auto& heir=people.at(next);
        if (heir.retired || heir.Age(now)<18) return false;
        if (Alive(leader)) {
            people.at(leader).retired=true;
            Log(Event::Retirement,leader);
        }
        Log(Event::Successor,next,leader);
        leader=next;
        heir.role=Role::Rest;
        return true;
    }
    void Acknowledge() { healthNotice=conflict=false; }
    Stop Check() const {
        if (!Alive(leader)) return Stop::Decision;
        if (healthNotice) return Stop::Health;
        if (conflict) return Stop::Conflict;
        return food && water ? Stop::Clear : Stop::Supplies;
    }
    void CommitMinute(I time) {
        now=time;
        if (now%1440!=480) return;
        for (auto& entry:people) {
            auto& p=entry.second;
            if (!p.hp) continue;
            if (now-p.born==18*LBTime::YearMinutes) Log(Event::Adult,entry.first);
            const int damage=(!food?12:0)+(!water?20:0)+(p.illness?4:0)+(p.wound?2:0);
            if (food) --food;
            if (water) --water;
            if (p.illness) --p.illness;
            if (p.wound) --p.wound;
            if (damage) Damage(entry.first,damage);
            else p.hp=std::min(100,p.hp+3);
        }
        for (auto& entry:people)
            if (entry.second.hp) Assign(entry.first,entry.second);
    }
};
}
