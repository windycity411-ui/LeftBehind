// LeftBehind - 유물 액터

#include "RelicActor.h"
#include "SkillComponent.h"
#include "InventoryComponent.h"
#include "LBDataLibrary.h"
#include "LBInteractionSubsystem.h"
#include "LBWorldStateSubsystem.h"
#include "Components/StaticMeshComponent.h"

ARelicActor::ARelicActor()
{
	bSingleUse = true;
	Mesh->SetRelativeScale3D(FVector(0.25f, 0.35f, 0.08f)); // 책·매뉴얼 비율

	// 테이블이 없을 때의 기본값: 자전거 수리 매뉴얼
	RelicData.DisplayName = NSLOCTEXT("LeftBehind", "BikeManual", "자전거 수리 매뉴얼");
	RelicData.Description = NSLOCTEXT("LeftBehind", "BikeManualDesc", "기름때가 묻은 얇은 책자. 누군가 체인 그림에 볼펜으로 동그라미를 쳐 놓았다.");
	RelicData.RelicType = ERelicType::Record;
	RelicData.SkillId = TEXT("BikeRepair");
	RelicData.SkillDisplayName = NSLOCTEXT("LeftBehind", "BikeRepair", "자전거 수리");
	RelicData.Knowledge = 2;
}

TArray<FString> ARelicActor::GetRelicIdOptions() const
{
	return ULBDataLibrary::GetRowNames(GetDefault<ULBGameSettings>()->RelicTable);
}

FRelicRow ARelicActor::GetRelicData() const
{
	FRelicRow Row;
	if (ULBDataLibrary::GetRelic(RelicId, Row))
	{
		return Row;
	}
	return RelicData;
}

FText ARelicActor::GetInteractionText_Implementation() const
{
	return FText::Format(NSLOCTEXT("LeftBehind", "ReadRelic", "{0} 살펴보기"), GetRelicData().DisplayName);
}

void ARelicActor::Interact_Implementation(AActor* InstigatorActor)
{
    if (!IsValid(InstigatorActor) || bConsumed || !bInteractionEnabled) return;
	const FRelicRow Data = GetRelicData();
	ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this);

	// 디지털 유산: 전기가 있어야 열람 가능
	if (Data.bRequiresPower && (!WS || !WS->IsLocationPowered(GetActorLocation())))
	{
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("%s — 전원 버튼을 눌러도 반응이 없다. 전기가 필요하다."), *Data.DisplayName.ToString()));
		return;
	}

    // A full bag must not destroy the only seed packet or award repeat knowledge.
    if (!Data.GrantItemId.IsNone() && Data.GrantItemCount > 0)
    {
        auto* Bag = InstigatorActor->FindComponentByClass<UInventoryComponent>();
        if (!Bag) return;
        const auto Before = Bag->GetEntries();
        if (Bag->AddItem(Data.GrantItemId, Data.GrantItemCount) != Data.GrantItemCount)
        {
            Bag->RestoreEntries(Before);
            ULBInteractionSubsystem::PushMessage(this, TEXT("가방에 여유 공간을 만든 후 다시 살펴보세요."));
            return;
        }
        ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[획득] %s x%d"),
            *ULBDataLibrary::GetItemName(Data.GrantItemId).ToString(), Data.GrantItemCount));
    }

	if (!Data.Description.IsEmpty())
	{
		ULBInteractionSubsystem::PushMessage(this, Data.Description.ToString());
	}

	// 지식 획득
	if (USkillComponent* Skills = InstigatorActor ? InstigatorActor->FindComponentByClass<USkillComponent>() : nullptr)
	{
		if (!Data.SkillId.IsNone() && Data.Knowledge > 0)
		{
			FSkillRow SkillRow;
			const FText SkillName = ULBDataLibrary::GetSkill(Data.SkillId, SkillRow) ? SkillRow.DisplayName : Data.SkillDisplayName;

			Skills->LearnFromRelic(Data.SkillId, SkillName, Data.Knowledge);
			ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[배움] %s +%d  →  %s"),
				*SkillName.ToString(), Data.Knowledge,
				*USkillComponent::GetStageText(Skills->GetStage(Data.SkillId)).ToString()));
		}
	}

	// 음성·영상 편지
	if (WS && !Data.LetterText.IsEmpty())
	{
		WS->ShowLetter(Data.DisplayName, Data.LetterText);
	}

	if (WS)
	{
		const FName Key = RelicId.IsNone() ? GetFName() : RelicId;
		WS->AddFlag(FName(*FString::Printf(TEXT("Relic.%s"), *Key.ToString())));
		if (Data.RelicType == ERelicType::Message)
		{
			WS->AddFlag(FName(*FString::Printf(TEXT("Letter.%s"), *Key.ToString())));
		}
	}

	BP_OnRelicLearned(InstigatorActor, Data);
	BP_OnInteracted(InstigatorActor);

	// 살펴본 유물은 사라짐
	MarkConsumed();
	ULBInteractionSubsystem::NotifyProgressChanged(this);
}
