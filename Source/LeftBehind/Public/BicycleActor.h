// LeftBehind - 자전거
// 고장 난 상태에서는 수리 대상, 고치고 나면 E로 탑승. 빈 곳에서 E를 누르면 내림.

#pragma once

#include "CoreMinimal.h"
#include "RepairableActor.h"
#include "BicycleActor.generated.h"

UCLASS(Blueprintable)
class LEFTBEHIND_API ABicycleActor : public ARepairableActor
{
	GENERATED_BODY()

public:
	ABicycleActor();

	/** 탑승 시 이동 속도 배율 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Bicycle")
	float SpeedMultiplier = 2.4f;

	/** 탑승 중 캐릭터 기준 위치 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Bicycle")
	FVector RideOffset = FVector(0.f, 0.f, -55.f);

	UFUNCTION(BlueprintPure, Category = "Bicycle")
	bool IsRidden() const { return Rider.IsValid(); }

	void OnMounted(AActor* InRider);
	void OnDismounted(const FVector& DropLocation);

	virtual void Interact_Implementation(AActor* InstigatorActor) override;
	virtual FText GetInteractionText_Implementation() const override;
	virtual bool CanInteract_Implementation(AActor* InstigatorActor) const override;
	virtual void SetRepaired(bool bInRepaired) override;

private:
	TWeakObjectPtr<AActor> Rider;
};
