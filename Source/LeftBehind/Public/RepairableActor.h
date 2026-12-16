// LeftBehind - 수리 가능한 물건 (고장 난 자전거, 발전기, 수도 펌프 등)
// 기술을 모르면 시도조차 못 함. 부품이 없으면 시도 불가, 도구가 없으면 성공률 감소.

#pragma once

#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "SkillTypes.h"
#include "RepairableActor.generated.h"

UCLASS(Blueprintable)
class LEFTBEHIND_API ARepairableActor : public AInteractableActor
{
	GENERATED_BODY()

public:
	ARepairableActor();

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Repair")
	FText ObjectName = NSLOCTEXT("LeftBehind", "BrokenBike", "고장 난 자전거");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Repair")
	FName RequiredSkill = TEXT("BikeRepair");

	/** 1(쉬움)~5(어려움) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Repair", meta = (ClampMin = 1, ClampMax = 5))
	int32 Difficulty = 3;

	/** 있으면 좋은 도구 (없으면 난이도 +ToolMissingPenalty) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Repair")
	FName RequiredToolId = TEXT("HexWrenchSet");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Repair", meta = (ClampMin = 0, ClampMax = 4))
	int32 ToolMissingPenalty = 2;

	/** 반드시 있어야 하는 부품 (성공 시 소모) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Repair")
	TArray<FInventoryEntry> RequiredParts;

	/** 실패 시 무작위로 보여줄 문구 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Repair")
	TArray<FText> FailureLines;

	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Repair")
	bool bRepaired = false;

	/** 저장 데이터에서 복원할 때 호출 */
	virtual void SetRepaired(bool bInRepaired);

	virtual void Interact_Implementation(AActor* InstigatorActor) override;
	virtual FText GetInteractionText_Implementation() const override;
	virtual bool CanInteract_Implementation(AActor* InstigatorActor) const override;

protected:
	void TryRepair(AActor* InstigatorActor);

	UFUNCTION(BlueprintImplementableEvent, Category = "Repair", meta = (DisplayName = "On Repaired"))
	void BP_OnRepaired(AActor* InstigatorActor);

	UFUNCTION(BlueprintImplementableEvent, Category = "Repair", meta = (DisplayName = "On Repair Failed"))
	void BP_OnRepairFailed(AActor* InstigatorActor);
};
