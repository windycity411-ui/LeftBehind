// LeftBehind - 기술 숙련도 컴포넌트
// 유물로 지식을 얻고, 직접 시도하며 숙련도가 오름. 실패해도 경험은 쌓임.

#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "SkillTypes.h"
#include "SkillComponent.generated.h"

DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FOnSkillChanged, FName, SkillId, ESkillStage, NewStage);

UCLASS(ClassGroup = (LeftBehind), meta = (BlueprintSpawnableComponent))
class LEFTBEHIND_API USkillComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	USkillComponent();

	/** 유물에서 지식을 얻음 */
	UFUNCTION(BlueprintCallable, Category = "Skill")
	void LearnFromRelic(FName SkillId, const FText& DisplayName, int32 KnowledgeAmount);

	/**
	 * 기술을 시도함. 결과와 상관없이 연습 횟수가 오름.
	 * @param Difficulty 1(쉬움)~5(어려움)
	 * @return 성공 여부. 기술을 전혀 모르면 시도 자체가 불가(false, bOutCouldTry=false)
	 */
	UFUNCTION(BlueprintCallable, Category = "Skill")
	bool AttemptSkill(FName SkillId, int32 Difficulty, bool& bOutCouldTry, float& OutChance);

	UFUNCTION(BlueprintPure, Category = "Skill")
	ESkillStage GetStage(FName SkillId) const;

	UFUNCTION(BlueprintPure, Category = "Skill")
	float GetSuccessChance(FName SkillId, int32 Difficulty) const;

	UFUNCTION(BlueprintPure, Category = "Skill")
	TArray<FSkillProgress> GetSkills() const { return Skills; }

	/** 저장 데이터 복원 */
	void RestoreSkills(const TArray<FSkillProgress>& InSkills) { Skills = InSkills; }

	UFUNCTION(BlueprintPure, Category = "Skill")
	static FText GetStageText(ESkillStage Stage);

	UPROPERTY(BlueprintAssignable, Category = "Skill")
	FOnSkillChanged OnSkillChanged;

	/** 단계별 기준 연습 횟수 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Skill|Tuning")
	int32 FamiliarPractice = 5;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Skill|Tuning")
	int32 ProficientPractice = 15;

    void RecordSearch();
    int32 SearchBonus() const;
    bool DescribeSkill(int32 Index, FText& Name, FText& Stage, float& Progress, FText& Detail) const;
    FString ActionHint(FName Id, int32 Difficulty, ESkillStage Required) const;

private:
	FSkillProgress* Find(FName SkillId);
	const FSkillProgress* Find(FName SkillId) const;
	ESkillStage ComputeStage(const FSkillProgress& P) const;

	// TODO(멀티): Replicated + OnRep 으로 전환
	UPROPERTY()
	TArray<FSkillProgress> Skills;
};
