#pragma once
namespace LBScene {
struct Params {
    bool powered;
    int season;
    float sky, fog, humidity, kelvin, temperature;
};
inline Params Evaluate(int day,float hour,bool clouds,bool rain,bool cold,
                       bool outage,bool generator,bool repaired) {
    const int season=(((day>0?day-1:0)%120+100)%120)/30;
    const float base[]={15,27,14,-3};
    const bool night=hour<6 || hour>=18;
    return {!outage || generator || repaired,season,
        (night?0.22f:1.f)*(rain?0.55f:clouds?0.8f:1.f),
        rain?0.06f:cold?0.04f:0.01f,rain?0.95f:clouds?0.7f:0.45f,
        night?3200.f:rain?4800.f:5400.f,
        base[season]-(night?5.f:0.f)-(cold?8.f:rain?3.f:0.f)};
}
}
