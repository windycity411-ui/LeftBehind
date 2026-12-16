// LeftBehind - 동료 생존자 NPC

#include "CompanionActor.h"
#include "SkillComponent.h"
#include "InventoryComponent.h"
#include "LBDataLibrary.h"
#include "LBWorldStateSubsystem.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "UObject/ConstructorHelpers.h"

ACompanionActor::ACompanionActor()
{
	static ConstructorHelpers::FObjectFinder<UStaticMesh> Cyl(TEXT("/Game/LevelPrototyping/Meshes/SM_Cylinder.SM_Cylinder"));
	if (Cyl.Succeeded())
	{
		Mesh->SetStaticMesh(Cyl.Object);
	}
	Mesh->SetRelativeScale3D(FVector(0.45f, 0.45f, 1.7f)); // 사람 크기 임시 기둥
}

FName ACompanionActor::MakeFlag(const TCHAR* Prefix) const
{
	return FName(*FString::Printf(TEXT("%s.%s"), Prefix, *CompanionId.ToString()));
}

void ACompanionActor::Say(const FString& Line) const
{
	ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("%s: %s"), *DisplayName.ToString(), *Line));
}

FText ACompanionActor::GetInteractionText_Implementation() const
{
	return FText::Format(NSLOCTEXT("LeftBehind", "TalkTo", "{0}와(과) 이야기하기"), DisplayName);
}

void ACompanionActor::Interact_Implementation(AActor* InstigatorActor)
{
	ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this);
	USkillComponent* Skills = InstigatorActor ? InstigatorActor->FindComponentByClass<USkillComponent>() : nullptr;
	UInventoryComponent* Inv = InstigatorActor ? InstigatorActor->FindComponentByClass<UInventoryComponent>() : nullptr;
	if (!WS || !Skills || !Inv)
	{
		return;
	}

	// 첫 만남
	const FName TalkFlag = MakeFlag(TEXT("Talk"));
	if (!WS->HasFlag(TalkFlag))
	{
		Say(Greeting.ToString());
		WS->AddFlag(TalkFlag);
		BP_OnInteracted(InstigatorActor);
		return;
	}

	// 1) 동료가 나에게 가르쳐 줌
	const FName TaughtFlag = MakeFlag(TEXT("Taught"));
	if (!TeachSkillId.IsNone() && !WS->HasFlag(TaughtFlag))
	{
		const FText SkillName = ULBDataLibrary::GetSkillName(TeachSkillId);
		const bool bFree = TeachCostItemId.IsNone() || TeachCostCount <= 0;
		if (bFree || Inv->HasItem(TeachCostItemId, TeachCostCount))
		{
			if (!bFree)
			{
				Inv->RemoveItem(TeachCostItemId, TeachCostCount);
			}
			Skills->LearnFromRelic(TeachSkillId, SkillName, TeachKnowledge);
			WS->AddFlag(TaughtFlag);
			Say(FString::Printf(TEXT("고마워, 진짜 오랜만에 먹어 보는 밥이야. 자, %s 알려 줄게. 손 이리 줘 봐."), *SkillName.ToString()));
			ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[배움] %s +%d (%s에게 배움)"),
				*SkillName.ToString(), TeachKnowledge, *DisplayName.ToString()));
		}
		else
		{
			Say(FString::Printf(TEXT("%s %d개만 구해 줄래? 그럼 %s 가르쳐 줄게."),
				*ULBDataLibrary::GetItemName(TeachCostItemId).ToString(), TeachCostCount, *SkillName.ToString()));
		}
		BP_OnInteracted(InstigatorActor);
		return;
	}

	// 2) 내가 동료에게 가르쳐 줌
	const FName LearnedFlag = MakeFlag(TEXT("Learned"));
	if (!LearnSkillId.IsNone() && !WS->HasFlag(LearnedFlag))
	{
		const FText SkillName = ULBDataLibrary::GetSkillName(LearnSkillId);
		if (Skills->GetStage(LearnSkillId) >= LearnRequiredStage)
		{
			WS->AddFlag(LearnedFlag);
			if (!LearnRewardItemId.IsNone() && LearnRewardCount > 0)
			{
				Inv->AddItem(LearnRewardItemId, LearnRewardCount);
			}
			Say(FString::Printf(TEXT("와, %s 이렇게 하는 거구나! 이거 받아. 아껴 둔 거야."), *SkillName.ToString()));
			ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[가르침] %s에게 %s를 가르쳐 주었다. %s x%d 받음"),
				*DisplayName.ToString(), *SkillName.ToString(),
				*ULBDataLibrary::GetItemName(LearnRewardItemId).ToString(), LearnRewardCount));
		}
		else
		{
			Say(FString::Printf(TEXT("너 %s 할 줄 알지? 손에 좀 익으면 나도 가르쳐 줘. (%s 필요)"),
				*SkillName.ToString(), *USkillComponent::GetStageText(LearnRequiredStage).ToString()));
		}
		BP_OnInteracted(InstigatorActor);
		return;
	}

	Say(TEXT("오늘도 살아 있네, 우리. 내일도 그러자."));
	BP_OnInteracted(InstigatorActor);
}
