// LeftBehind - 기술 숙련도 컴포넌트

#include "SkillComponent.h"
#include "LBMasteryRules.h"
#include "LBDataLibrary.h"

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
	const bool Search = P.SkillId == TEXT("Scavenging");
    return static_cast<ESkillStage>(LBMastery::Stage(P.Knowledge, P.Practice, P.Successes,
        Search ? 2 : FamiliarPractice, Search ? 5 : ProficientPractice));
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
	return P ? LBMastery::Chance(P->Knowledge, P->Practice, Difficulty) : 0.f;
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

namespace
{
    struct FPracticeGuide
    {
        const TCHAR* Id;
        const TCHAR* Source;
    };
    constexpr FPracticeGuide PracticeGuides[] = {
        {TEXT("Scavenging"), TEXT("물자 한 묶음을 모두 회수하세요")},
        {TEXT("Cooking"), TEXT("엄마의 레시피 수첩 또는 영상")},
        {TEXT("Farming"), TEXT("농사 일지")},
        {TEXT("Welding"), TEXT("용접 교본 또는 전원이 있는 태블릿")},
        {TEXT("BikeRepair"), TEXT("수리 매뉴얼 또는 할아버지의 공구함")},
        {TEXT("Electrical"), TEXT("전기 기사의 작업 수첩")},
        {TEXT("FirstAid"), TEXT("구급상자 안내문 또는 민지와 대화")}
    };
}

int32 USkillComponent::SearchBonus() const
{
    const auto* P = Find(TEXT("Scavenging"));
    return P ? LBMastery::Extra(P->Practice) : 0;
}

void USkillComponent::RecordSearch()
{
    const FName Id(TEXT("Scavenging"));
    FSkillProgress* P = Find(Id);
    if (!P)
    {
        P = &Skills.AddDefaulted_GetRef();
        P->SkillId = Id;
        P->DisplayName = FText::FromString(TEXT("수색"));
        P->Knowledge = 1;
    }
    const auto Before = ComputeStage(*P);
    ++P->Practice;
    ++P->Successes;
    const auto After = ComputeStage(*P);
    if (After != Before) OnSkillChanged.Broadcast(Id, After);
}

FString USkillComponent::ActionHint(FName Id, int32 Difficulty, ESkillStage Required) const
{
    const auto Current = GetStage(Id);
    if (Current == ESkillStage::Unknown)
    {
        for (const auto& Guide : PracticeGuides)
            if (Id == Guide.Id) return FString::Printf(TEXT("잠김 · %s 필요"), Guide.Source);
        return TEXT("잠김 · 관련 기록 필요");
    }
    if (Current < Required)
        return FString::Printf(TEXT("잠김 · %s ‘%s’ 필요"), *ULBDataLibrary::GetSkillName(Id).ToString(),
            *GetStageText(Required).ToString());
    return FString::Printf(TEXT("%s · 성공 %d%%"), *GetStageText(Current).ToString(),
        FMath::RoundToInt(GetSuccessChance(Id, Difficulty) * 100.f));
}

bool USkillComponent::DescribeSkill(int32 Index, FText& Name, FText& Stage, float& Progress, FText& Detail) const
{
    if (Index < 0 || Index >= int32(UE_ARRAY_COUNT(PracticeGuides))) return false;
    const auto& Guide = PracticeGuides[Index];
    const FName Id(Guide.Id);
    const bool Search = Id == TEXT("Scavenging");
    Name = Search ? FText::FromString(TEXT("수색")) : ULBDataLibrary::GetSkillName(Id);
    const auto Current = GetStage(Id);
    const auto* P = Find(Id);
    Progress = 0.f;
    if (!P || Current == ESkillStage::Unknown)
    {
        Stage = FText::FromString(Search ? TEXT("바로 가능") : TEXT("잠김"));
        Detail = FText::FromString(Guide.Source);
        return true;
    }
    Stage = GetStageText(Current);
    const int32 Target = Search ? 5 : FMath::Max(1, ProficientPractice);
    Progress = Current == ESkillStage::Proficient ? 1.f : FMath::Clamp(float(P->Practice) / Target, 0.f, .98f);
    if (Search)
    {
        Detail = FText::FromString(FString::Printf(TEXT("회수 %d회 · 식재료 추가 +%d · 2회/5회 향상"),
            P->Practice, LBMastery::Extra(P->Practice)));
        return true;
    }
    const int32 Next = Current == ESkillStage::Studied ? 1 :
        (Current == ESkillStage::Familiar ? Target : FamiliarPractice);
    FString Goal = Current == ESkillStage::Proficient ? FString(TEXT("최고 숙련")) :
        FString::Printf(TEXT("다음까지 %d회"), FMath::Max(0, Next-P->Practice));
    if (!P->Successes && P->Practice > 0)
        Goal = P->Practice >= Next ? FString(TEXT("성공 1회 필요")) : Goal + TEXT(" · 성공 필요");
    Detail = FText::FromString(FString::Printf(TEXT("지식 %d · 연습 %d · 성공 %d · %s"),
        P->Knowledge, P->Practice, P->Successes, *Goal));
    return true;
}
