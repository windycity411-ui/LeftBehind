#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "LBInterior.generated.h"

// Runtime replacement for the ground-floor portion of a tagged OSM box.
UCLASS(Transient, NotBlueprintable)
class ALBInterior : public AActor
{
    GENERATED_BODY()
public:
    ALBInterior();
    static void Install(UWorld* World);
    virtual void Tick(float DeltaSeconds) override;
    FVector2D FootprintCenter;
    FVector2D FootprintHalf;
    FString Title;
    FName FoundKey;
    FName VisitedKey;
    bool IsFound() const;
    bool IsVisited() const;

private:
    UPROPERTY() TObjectPtr<class UMaterial> Surface;
    bool Build(class AStaticMeshActor* Original, double Offset, bool bResidential, FName Supply, int32 Way);
};

