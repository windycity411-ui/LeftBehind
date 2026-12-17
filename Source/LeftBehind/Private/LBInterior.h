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
    int32 WayId = 0;
    bool bHome = false;
    void SetHome(bool Active);
    bool ContainsPawn(const APawn* Pawn) const;
    bool NearLocker(const APawn* Pawn) const;
    bool bShop = false;
    bool HasSupplies() const;
    TWeakObjectPtr<class AItemPickupActor> Pickup;
    FName FoundKey;
    FName VisitedKey;
    bool IsFound() const;
    bool IsVisited() const;

private:
    bool bWasInside = false;
    TWeakObjectPtr<class ABedActor> Bed;
    TWeakObjectPtr<class ACampfireActor> Stove;
    UPROPERTY() TObjectPtr<class UStaticMeshComponent> Locker;
    UPROPERTY() TObjectPtr<class UMaterial> Surface;
    bool Build(class AStaticMeshActor* Original, double Offset, bool bResidential, FName Supply, int32 Way);
};

