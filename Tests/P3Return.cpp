#include "../Source/LeftBehind/Private/LBReturnPolicy.h"
#include <cassert>
#include <cstdio>

int main()
{
    const double offsets[] = {0., -85., 85.};
    for (int flags = 0; flags < 16; ++flags)
    for (int clear = 0; clear < 8; ++clear)
    {
        int attempts = 0;
        const bool moved = LBReturnPolicy::TryEntrance(flags & 1, flags & 2, flags & 4, flags & 8,
            [&](double side)
            {
                assert(attempts < 3 && side == offsets[attempts]);
                return (clear & (1 << attempts++)) != 0;
            });
        assert(moved == (flags == 7 && clear != 0));
        assert(attempts == (flags != 7 ? 0 : (clear & 1) ? 1 : (clear & 2) ? 2 : 3));
    }
    std::puts("P3 return: 128 policy and landing cases passed");
}
