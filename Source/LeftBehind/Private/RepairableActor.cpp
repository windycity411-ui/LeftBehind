// LeftBehind - 수리 가능한 물건

#include "RepairableActor.h"
#include "SkillComponent.h"
#include "InventoryComponent.h"
#include "LBDataLibrary.h"
#include "LBInteractionSubsystem.h"
#include "LBWorldStateSubsystem.h"
#include "SurvivalComponent.h"
#include "Components/StaticMeshComponent.h"

ARepairableActor::ARepairableActor()
{
	bSingleUse = false;
	Mesh->SetRelativeScale3D(FVector(1.2f, 0.3f, 0.7f)); // 자전거 크기 비율의 임시 상자

	FInventoryEntry Chain;
	Chain.ItemId = TEXT("BikeChain");
	Chain.Count = 1;
	RequiredParts.Add(Chain);

	FailureLines = {
		NSLOCTEXT("LeftBehind", "Fail1", "체인을 끼우자마자 다시 빠졌다."),
		NSLOCTEXT("LeftBehind", "Fail2", "렌치가 미끄러져 손등을 긁었다. 볼트는 그대로다."),
		NSLOCTEXT("LeftBehind", "Fail3", "매뉴얼 그림과 실물이 달라 보인다. 어디가 앞이지?"),
		NSLOCTEXT("LeftBehind", "Fail4", "바퀴가 휘청거린다. 뭔가 순서를 틀린 것 같다.")
	};
}

void ARepairableActor::SetRepaired(bool bInRepaired)
{
	bRepaired = bInRepaired;
}

bool ARepairableActor::CanInteract_Implementation(AActor* InstigatorActor) const
{
	return !bRepaired && bInteractionEnabled;
}

FText ARepairableActor::GetInteractionText_Implementation() const
{
	return FText::Format(NSLOCTEXT("LeftBehind", "TryRepair", "{0} 고쳐 보기"), ObjectName);
}

void ARepairableActor::Interact_Implementation(AActor* InstigatorActor)
{
	TryRepair(InstigatorActor);
}

void ARepairableActor::TryRepair(AActor* InstigatorActor)
{
	USkillComponent* Skills = InstigatorActor ? InstigatorActor->FindComponentByClass<USkillComponent>() : nullptr;
	UInventoryComponent* Inventory = InstigatorActor ? InstigatorActor->FindComponentByClass<UInventoryComponent>() : nullptr;
	if (!Skills)
	{
		return;
	}

	// 1) 기술을 아는가
	if (Skills->GetStage(RequiredSkill) == ESkillStage::Unknown)
	{
		ULBInteractionSubsystem::PushMessage(this, TEXT("어디서부터 손대야 할지 모르겠다. 검색할 인터넷도, 물어볼 어른도 없다..."));
		return;
	}

	// 2) 부품이 있는가
	for (const FInventoryEntry& Part : RequiredParts)
	{
		const int32 Have = Inventory ? Inventory->GetCount(Part.ItemId) : 0;
		if (Have < Part.Count)
		{
			ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("%s이(가) 필요하다. (%d/%d)"),
				*ULBDataLibrary::GetItemName(Part.ItemId).ToString(), Have, Part.Count));
			return;
		}
	}

	// 3) 도구가 있는가 (없으면 더 어려움)
	const bool bHasTool = RequiredToolId.IsNone() || (Inventory && Inventory->HasItem(RequiredToolId));
	const USurvivalComponent* Survival = InstigatorActor->FindComponentByClass<USurvivalComponent>();
	const int32 BodyPenalty = Survival ? Survival->GetDifficultyPenalty() : 0;
	const int32 EffectiveDifficulty = Difficulty + (bHasTool ? 0 : ToolMissingPenalty) + BodyPenalty;

	bool bCouldTry = false;
	float Chance = 0.f;
	const bool bSuccess = Skills->AttemptSkill(RequiredSkill, EffectiveDifficulty, bCouldTry, Chance);
	const FText StageText = USkillComponent::GetStageText(Skills->GetStage(RequiredSkill));
	FString ToolNote = bHasTool ? FString() :
		FString::Printf(TEXT(" · %s 없음"), *ULBDataLibrary::GetItemName(RequiredToolId).ToString());
	if (BodyPenalty > 0)
	{
		ToolNote += TEXT(" · 몸 상태 나쁨");
	}

	if (bSuccess)
	{
		if (Inventory)
		{
			for (const FInventoryEntry& Part : RequiredParts)
			{
				Inventory->RemoveItem(Part.ItemId, Part.Count);
			}
		}
		SetRepaired(true);
		if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
		{
			WS->AddFlag(FName(*FString::Printf(TEXT("Repaired.%s"), *RequiredSkill.ToString())));
		}
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[성공] %s를 고쳤다! (숙련도: %s)"),
			*ObjectName.ToString(), *StageText.ToString()));
		BP_OnRepaired(InstigatorActor);
	}
	else
	{
		const FText Line = FailureLines.Num() > 0 ? FailureLines[FMath::RandRange(0, FailureLines.Num() - 1)] : FText::GetEmpty();
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[실패] %s (성공 확률 %d%%%s · 숙련도: %s)"),
			*Line.ToString(), FMath::RoundToInt(Chance * 100.f), *ToolNote, *StageText.ToString()));
		BP_OnRepairFailed(InstigatorActor);
	}

	BP_OnInteracted(InstigatorActor);
	ULBInteractionSubsystem::NotifyProgressChanged(this);
}
