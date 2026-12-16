// LeftBehind - 인벤토리 컴포넌트

#include "InventoryComponent.h"
#include "LBDataLibrary.h"

UInventoryComponent::UInventoryComponent()
{
	PrimaryComponentTick.bCanEverTick = false;
	SetIsReplicatedByDefault(true);
}

int32 UInventoryComponent::AddItem(FName ItemId, int32 Count)
{
	if (ItemId.IsNone() || Count <= 0)
	{
		return 0;
	}

	const int32 MaxStack = ULBDataLibrary::GetItemMaxStack(ItemId);
	int32 Remaining = Count;

	// 기존 묶음부터 채움
	for (FInventoryEntry& E : Entries)
	{
		if (E.ItemId == ItemId && E.Count < MaxStack)
		{
			const int32 Add = FMath::Min(MaxStack - E.Count, Remaining);
			E.Count += Add;
			Remaining -= Add;
			if (Remaining <= 0) break;
		}
	}

	// 남으면 새 칸
	while (Remaining > 0 && Entries.Num() < MaxSlots)
	{
		const int32 Add = FMath::Min(MaxStack, Remaining);
		FInventoryEntry NewEntry;
		NewEntry.ItemId = ItemId;
		NewEntry.Count = Add;
		Entries.Add(NewEntry);
		Remaining -= Add;
	}

	const int32 Added = Count - Remaining;
	if (Added > 0)
	{
		OnInventoryChanged.Broadcast();
	}
	return Added;
}

bool UInventoryComponent::RemoveItem(FName ItemId, int32 Count)
{
	if (Count <= 0 || GetCount(ItemId) < Count)
	{
		return false;
	}

	int32 Remaining = Count;
	for (int32 i = Entries.Num() - 1; i >= 0 && Remaining > 0; --i)
	{
		if (Entries[i].ItemId == ItemId)
		{
			const int32 Take = FMath::Min(Entries[i].Count, Remaining);
			Entries[i].Count -= Take;
			Remaining -= Take;
			if (Entries[i].Count <= 0)
			{
				Entries.RemoveAt(i);
			}
		}
	}

	OnInventoryChanged.Broadcast();
	return true;
}

int32 UInventoryComponent::GetCount(FName ItemId) const
{
	int32 Total = 0;
	for (const FInventoryEntry& E : Entries)
	{
		if (E.ItemId == ItemId)
		{
			Total += E.Count;
		}
	}
	return Total;
}
