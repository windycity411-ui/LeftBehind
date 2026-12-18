#pragma once
#include "LBHarvestRules.h"
#include "LBDataLibrary.h"
#include "InventoryComponent.h"

namespace LBRecipeDetails
{
    inline bool Costs(const FRecipeRow& Recipe, TMap<FName,int32>& Out)
    {
        Out.Reset();
        if (Recipe.Inputs.IsEmpty() || Recipe.OutputItemId.IsNone() || Recipe.OutputCount <= 0) return false;
        for (const auto& I : Recipe.Inputs)
        {
            if (I.ItemId.IsNone() || I.Count <= 0 || I.Count > 10000 || Out.FindRef(I.ItemId) > 10000 - I.Count)
                return false;
            Out.FindOrAdd(I.ItemId) += I.Count;
        }
        return true;
    }

    inline bool Describe(const FRecipeRow& Recipe, const UInventoryComponent& Bag, FString& Detail)
    {
        TMap<FName,int32> Needed;
        if (!Costs(Recipe, Needed)) return false;
        Detail = FString::Printf(TEXT("%s ×%d   난이도 %d"), *Recipe.DisplayName.ToString(), Recipe.OutputCount, Recipe.Difficulty);
        bool Ready = true;
        for (const auto& Pair : Needed)
        {
            const int32 Have = Bag.GetCount(Pair.Key);
            const int32 Shortfall = LBHarvest::Missing(Have, Pair.Value);
            Detail += FString::Printf(TEXT("\n%s   보유 %d / 필요 %d"), *ULBDataLibrary::GetItemName(Pair.Key).ToString(), Have, Pair.Value);
            if (Shortfall)
            {
                Ready = false;
                Detail += FString::Printf(TEXT("   · %d 부족"), Shortfall);
            }
        }
        return Ready;
    }
}
