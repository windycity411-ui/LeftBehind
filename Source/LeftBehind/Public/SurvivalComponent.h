// LeftBehind - 생존 수치 (배고픔·피로·체온). 100이 좋은 상태, 낮을수록 작업이 어려워짐.

#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "SurvivalComponent.generated.h"

UCLASS(ClassGroup = (LeftBehind), meta = (BlueprintSpawnableComponent))
class LEFTBEHIND_API USurvivalComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	USurvivalComponent();

	virtual void TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction) override;

	/** 배부름 (0이면 굶주림) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Survival")
	float Hunger = 85.f;

	/** 기력 (0이면 탈진) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Survival")
	float Energy = 90.f;

	/** 체온 (0이면 저체온) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Survival")
	float Warmth = 100.f;

	/** 게임 1시간당 감소량 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Survival|Tuning")
	float HungerPerHour = 4.f;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Survival|Tuning")
	float EnergyPerHour = 3.f;

	/** 작업 난이도 가산치 (수치가 30 미만이면 +1, 10 미만이면 +2, 항목별 합산, 최대 3) */
	UFUNCTION(BlueprintPure, Category = "Survival")
	int32 GetDifficultyPenalty() const;

	/** 가방에서 가장 든든한 음식을 먹음 (F키) */
	UFUNCTION(BlueprintCallable, Category = "Survival")
	bool EatBestFood();

	/** 잠자기 */
	void Sleep(float Hours);

private:
	float WarningCooldown = 0.f;
};
