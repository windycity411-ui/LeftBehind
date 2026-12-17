#pragma once
#include "CoreMinimal.h"
#include "LBRunLayout.generated.h"

// Save the decisions, not just the generator state. Future changes to iteration
// order or the randomization rules cannot reroll a previously visited map.
USTRUCT()
struct FLBRunLayout
{
    GENERATED_BODY()

    UPROPERTY() uint32 Seed = 0; // Zero is the authored P1-P4 layout.
    UPROPERTY() TMap<FName,FName> Books;
    UPROPERTY() TMap<FName,FName> Supplies;
    UPROPERTY() TMap<FName,int32> Stock;
    UPROPERTY() TMap<int32,FName> RoomBooks;
    UPROPERTY() int32 VisitorWay = 0;
    UPROPERTY() int32 Visitor = 0;

    void Generate(UWorld* World);
    void Apply(UWorld* World) const;
};
