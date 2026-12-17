// LeftBehind - 주울 수 있는 아이템

#include "ItemPickupActor.h"
#include "InventoryComponent.h"
#include "LBDataLibrary.h"
#include "SkillComponent.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"

AItemPickupActor::AItemPickupActor()
{
	bSingleUse = true;
	Mesh->SetRelativeScale3D(FVector(0.2f));
}

TArray<FString> AItemPickupActor::GetItemIdOptions() const
{
	return ULBDataLibrary::GetRowNames(GetDefault<ULBGameSettings>()->ItemTable);
}

FText AItemPickupActor::GetInteractionText_Implementation() const
{
	const FText Name = ULBDataLibrary::GetItemName(ItemId);
	return Count > 1
		? FText::Format(NSLOCTEXT("LeftBehind", "PickupN", "{0} {1}개 줍기"), Name, FText::AsNumber(Count))
		: FText::Format(NSLOCTEXT("LeftBehind", "Pickup1", "{0} 줍기"), Name);
}

void AItemPickupActor::Interact_Implementation(AActor* InstigatorActor)
{
	UInventoryComponent* Inventory = InstigatorActor ? InstigatorActor->FindComponentByClass<UInventoryComponent>() : nullptr;
	if (!Inventory || bConsumed || !bInteractionEnabled || Count <= 0)
	{
		return;
	}

	const int32 Before = Inventory->GetCount(ItemId);
	const int32 Added = Inventory->AddItem(ItemId, Count);
	const FString Name = ULBDataLibrary::GetItemName(ItemId).ToString();

	if (Added <= 0)
	{
		ULBInteractionSubsystem::PushMessage(this, TEXT("가방이 꽉 찼다."));
		return;
	}

    Count -= Added;
    ULBInteractionSubsystem::PushMessage(this, FString::Printf(
        TEXT("[획득] %s +%d · 가방 %d → %d"), *Name, Added, Before, Inventory->GetCount(ItemId)));
	if (Count <= 0)
	{
		MarkConsumed();
        if (auto* Skills = InstigatorActor->FindComponentByClass<USkillComponent>())
        {
            // Apply the skill held before this pickup. Never duplicate tools or quest items.
            const int32 Extra = Skills->SearchBonus();
            if (Extra && (ItemId == TEXT("Rice") || ItemId == TEXT("Vegetables") || ItemId == TEXT("InstantNoodles")))
            {
                const int32 Bonus = Inventory->AddItem(ItemId, Extra);
                ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("수색 · %s 추가 %d/%d개"), *Name, Bonus, Extra));
            }
            Skills->RecordSearch();
        }
	}
	else
	{
        ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("가방 공간 부족 · %d개 남음"), Count));
    }
    BP_OnInteracted(InstigatorActor);
    ULBInteractionSubsystem::NotifyProgressChanged(this);
}
