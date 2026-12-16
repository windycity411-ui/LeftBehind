// LeftBehind - 발전기: 고치면 주변에 전기가 들어옴 (디지털 유산 열람 가능)

#pragma once

#include "CoreMinimal.h"
#include "RepairableActor.h"
#include "GeneratorActor.generated.h"

UCLASS(Blueprintable)
class LEFTBEHIND_API AGeneratorActor : public ARepairableActor
{
	GENERATED_BODY()

public:
	AGeneratorActor();

	/** 전기가 닿는 반경 (cm) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Power")
	float PowerRadius = 2500.f;

	UFUNCTION(BlueprintPure, Category = "Power")
	bool IsPowering() const { return bRepaired; }

	virtual void BeginPlay() override;
	virtual void SetRepaired(bool bInRepaired) override;
};
