// LeftBehind - 기술 숙련도 컴포넌트

#include "SkillComponent.h"

USkillComponent::USkillComponent()
{
	PrimaryComponentTick.bCanEverTick = false;
	SetIsReplicatedByDefault(true);
}

FSkillProgress* USkillComponent::Find(FName SkillId)
{
	return Skills.FindByPredicate([SkillId](const FSkillProgress& P) { return P.SkillId == SkillId; });
}

const FSkillProgress* USkillComponent::Find(FName SkillId) const
{
	return Skills.FindByPredicate([SkillId](const FSkillProgress& P) { return P.SkillId == SkillId; });
}

ESkillStage USkillComponent::ComputeStage(const FSkillProgress& P) const
{
	if (P.Practice >= ProficientPractice && P.Successes > 0) return ESkillStage::Proficient;
	if (P.Practice >= FamiliarPractice && P.Successes > 0)  return ESkillStage::Familiar;
	if (P.Practice > 0)                                     return ESkillStage::Tried;
	if (P.Knowledge > 0)                                    return ESkillStage::Studied;
	return ESkillStage::Unknown;
}

ESkillStage USkillComponent::GetStage(FName SkillId) const
{
	const FSkillProgress* P = Find(SkillId);
	return P ? ComputeStage(*P) : ESkillStage::Unknown;
}

FText USkillComponent::GetStageText(ESkillStage Stage)
{
	return UEnum::GetDisplayValueAsText(Stage);
}

float USkillComponent::GetSuccessChance(FName SkillId, int32 Difficulty) const
{
	const FSkillProgress* P = Find(SkillId);
	if (!P || P->Knowledge <= 0)
	{
		return 0.f;
	}
	// 기본 35% + 지식 10%씩 + 연습 4%씩 - 난이도 10%씩, 5~95% 사이
	const float Chance = 0.35f + 0.10f * P->Knowledge + 0.04f * P->Practice - 0.10f * Difficulty;
	return FMath::Clamp(Chance, 0.05f, 0.95f);
}

void USkillComponent::LearnFromRelic(FName SkillId, const FText& DisplayName, int32 KnowledgeAmount)
{
	if (SkillId.IsNone())
	{
		return;
	}

	FSkillProgress* P = Find(SkillId);
	if (!P)
	{
		FSkillProgress NewSkill;
		NewSkill.SkillId = SkillId;
		NewSkill.DisplayName = DisplayName;
		P = &Skills.Add_GetRef(NewSkill);
	}

	const ESkillStage Before = ComputeStage(*P);
	P->Knowledge += FMath::Max(KnowledgeAmount, 0);
	const ESkillStage After = ComputeStage(*P);

	OnSkillChanged.Broadcast(SkillId, After);
	(void)Before;
}

bool USkillComponent::AttemptSkill(FName SkillId, int32 Difficulty, bool& bOutCouldTry, float& OutChance)
{
	FSkillProgress* P = Find(SkillId);
	OutChance = GetSuccessChance(SkillId, Difficulty);
	bOutCouldTry = (P != nullptr && P->Knowledge > 0);
	if (!bOutCouldTry)
	{
		return false;
	}

	const ESkillStage Before = ComputeStage(*P);
	const bool bSuccess = FMath::FRand() < OutChance;

	P->Practice++;
	if (bSuccess)
	{
		P->Successes++;
	}

	const ESkillStage After = ComputeStage(*P);
	if (After != Before)
	{
		OnSkillChanged.Broadcast(SkillId, After);
	}
	return bSuccess;
}
