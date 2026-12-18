// LeftBehind - 주울 수 있는 아이템 (부품, 재료, 음식 등)

#pragma once

#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "ItemPickupActor.generated.h"

UCLASS(Blueprintable)
class LEFTBEHIND_API AItemPickupActor : public AInteractableActor
{
	GENERATED_BODY()

public:
	AItemPickupActor();

	/** DT_Items 의 행 이름 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Item", meta = (GetOptions = "GetItemIdOptions"))
	FName ItemId = TEXT("BikeChain");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Item", meta = (ClampMin = 1))
	int32 Count = 1;

    // Nonzero only for runtime interior supplies. Independent of remaining Count.
    int32 InitialIndoorCount = 0;

    virtual void Interact_Implementation(AActor* InstigatorActor) override;
	virtual FText GetInteractionText_Implementation() const override;

	UFUNCTION()
	TArray<FString> GetItemIdOptions() const;
};
