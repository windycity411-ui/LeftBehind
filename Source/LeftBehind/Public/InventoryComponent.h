// LeftBehind - 인벤토리 컴포넌트
// 도구·부품·재료·음식 보관. 같은 아이템은 묶음 단위로 쌓임.

#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "SkillTypes.h"
#include "InventoryComponent.generated.h"

DECLARE_DYNAMIC_MULTICAST_DELEGATE(FOnInventoryChanged);

UCLASS(ClassGroup = (LeftBehind), meta = (BlueprintSpawnableComponent))
class LEFTBEHIND_API UInventoryComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	UInventoryComponent();

	/** 아이템 추가. 칸이 모자라면 들어간 만큼만 반환 */
	UFUNCTION(BlueprintCallable, Category = "Inventory")
	int32 AddItem(FName ItemId, int32 Count = 1);

	/** 아이템 제거. 부족하면 아무것도 제거하지 않고 false */
	UFUNCTION(BlueprintCallable, Category = "Inventory")
	bool RemoveItem(FName ItemId, int32 Count = 1);

	UFUNCTION(BlueprintPure, Category = "Inventory")
	int32 GetCount(FName ItemId) const;

	UFUNCTION(BlueprintPure, Category = "Inventory")
	bool HasItem(FName ItemId, int32 Count = 1) const { return GetCount(ItemId) >= Count; }

	UFUNCTION(BlueprintPure, Category = "Inventory")
	TArray<FInventoryEntry> GetEntries() const { return Entries; }

	/** 저장 데이터 복원 */
	void RestoreEntries(const TArray<FInventoryEntry>& InEntries) { Entries = InEntries; OnInventoryChanged.Broadcast(); }

	UPROPERTY(BlueprintAssignable, Category = "Inventory")
	FOnInventoryChanged OnInventoryChanged;

	/** 최대 칸 수 (가방을 찾으면 늘어나게 할 예정) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Inventory")
	int32 MaxSlots = 12;

private:
	// TODO(멀티): Replicated + OnRep 으로 전환
	UPROPERTY()
	TArray<FInventoryEntry> Entries;
};
