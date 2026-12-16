// LeftBehind - 유물 액터
// 살펴보면 기술 지식을 얻고, 도구 유물이면 인벤토리에 도구가 들어옴.
// RelicId 로 DT_Relics 의 행을 고르거나, 비워두고 RelicData 에 직접 입력해서 씀.

#pragma once

#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "SkillTypes.h"
#include "RelicActor.generated.h"

UCLASS(Blueprintable)
class LEFTBEHIND_API ARelicActor : public AInteractableActor
{
	GENERATED_BODY()

public:
	ARelicActor();

	/** DT_Relics 의 행 이름 (비워두면 아래 직접 입력 값 사용) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Relic", meta = (GetOptions = "GetRelicIdOptions"))
	FName RelicId;

	/** 직접 입력 값 (RelicId 가 비어 있거나 테이블에 없을 때) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Relic")
	FRelicRow RelicData;

	virtual void Interact_Implementation(AActor* InstigatorActor) override;
	virtual FText GetInteractionText_Implementation() const override;

	UFUNCTION(BlueprintPure, Category = "Relic")
	FRelicRow GetRelicData() const;

	UFUNCTION()
	TArray<FString> GetRelicIdOptions() const;

protected:
	/** 블루프린트 확장용: 유물을 읽은 직후 */
	UFUNCTION(BlueprintImplementableEvent, Category = "Relic", meta = (DisplayName = "On Relic Learned"))
	void BP_OnRelicLearned(AActor* InstigatorActor, const FRelicRow& Data);
};
