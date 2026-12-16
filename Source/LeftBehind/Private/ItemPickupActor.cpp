// LeftBehind - 주울 수 있는 아이템

#include "ItemPickupActor.h"
#include "InventoryComponent.h"
#include "LBDataLibrary.h"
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
	if (!Inventory)
	{
		return;
	}

	const int32 Added = Inventory->AddItem(ItemId, Count);
	const FString Name = ULBDataLibrary::GetItemName(ItemId).ToString();

	if (Added <= 0)
	{
		ULBInteractionSubsystem::PushMessage(this, TEXT("가방이 꽉 찼다."));
		return;
	}

	ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[획득] %s x%d"), *Name, Added));
	BP_OnInteracted(InstigatorActor);

	Count -= Added;
	ULBInteractionSubsystem::NotifyProgressChanged(this);
	if (Count <= 0)
	{
		MarkConsumed();
	}
	else
	{
		ULBInteractionSubsystem::PushMessage(this, TEXT("가방이 꽉 차서 일부만 챙겼다."));
	}
}
