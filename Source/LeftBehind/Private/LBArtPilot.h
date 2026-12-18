#pragma once
#include <cmath>

namespace LBArtPilot {
constexpr int Apartment = 1230233406;
// UE local centimetres. Keep the original collider and allow 1 cm import error.
inline bool Fits(int way, double x, double y, double z, double cx, double cy, double cz)
{
    return way == Apartment && std::abs(x-150)<=1 && std::abs(y-670)<=1 &&
           std::abs(z-20)<=1 && std::abs(cx)<=1 && std::abs(cy)<=1 && std::abs(cz)<=1;
}
}
