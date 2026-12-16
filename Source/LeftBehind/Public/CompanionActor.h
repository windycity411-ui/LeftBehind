// LeftBehind - 동료 생존자 NPC
// 각자 할 줄 아는 게 다름: 물건을 주면 기술을 가르쳐 주고(Teach),
// 내가 익숙해진 기술은 가르쳐 줄 수 있음(Learn) → 보답으로 아이템.

#pragma once

#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "SkillTypes.h"
#include "CompanionActor.generated.h"

UCLASS(Blueprintable)
class LEFTBEHIND_API ACompanionActor : public AInteractableActor
{
	GENERATED_BODY()

public:
	ACompanionActor();

	/** 저장·목표용 고유 ID */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion")
	FName CompanionId = TEXT("Minji");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion")
	FText DisplayName = NSLOCTEXT("LeftBehind", "Minji", "민지");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion", meta = (MultiLine = true))
	FText Greeting = NSLOCTEXT("LeftBehind", "MinjiHi", "…사람이다. 진짜 사람이야. 나 민지. 스무 살. 간호학과 1학년이었어. 주사 놓는 법은 배우기도 전에 다 끝나 버렸지만.");

	// 나에게 가르쳐 줄 기술
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion|Teach")
	FName TeachSkillId = TEXT("FirstAid");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion|Teach")
	int32 TeachKnowledge = 3;

	/** 가르쳐 주는 대가 (비우면 공짜) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion|Teach")
	FName TeachCostItemId = TEXT("CookedRice");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion|Teach")
	int32 TeachCostCount = 1;

	// 내가 가르쳐 줄 수 있는 기술
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion|Learn")
	FName LearnSkillId = TEXT("BikeRepair");

	/** 내가 이 단계 이상이어야 가르칠 수 있음 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion|Learn")
	ESkillStage LearnRequiredStage = ESkillStage::Familiar;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion|Learn")
	FName LearnRewardItemId = TEXT("Bandage");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Companion|Learn")
	int32 LearnRewardCount = 2;

	virtual void Interact_Implementation(AActor* InstigatorActor) override;
	virtual FText GetInteractionText_Implementation() const override;

private:
	FName MakeFlag(const TCHAR* Prefix) const;
	void Say(const FString& Line) const;
};
