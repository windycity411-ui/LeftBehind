// LeftBehind - 데이터 테이블 조회 도우미
// 테이블 위치: /Game/Data/DT_Relics, DT_Skills, DT_Items
// (프로젝트 설정 > Game > LeftBehind 에서 바꿀 수 있음)

#pragma once

#include "CoreMinimal.h"
#include "Engine/DeveloperSettings.h"
#include "Kismet/BlueprintFunctionLibrary.h"
#include "SkillTypes.h"
#include "LBDataLibrary.generated.h"

class UDataTable;

UCLASS(Config = Game, DefaultConfig, meta = (DisplayName = "LeftBehind"))
class LEFTBEHIND_API ULBGameSettings : public UDeveloperSettings
{
	GENERATED_BODY()

public:
	ULBGameSettings();

	virtual FName GetCategoryName() const override { return TEXT("Game"); }

	UPROPERTY(Config, EditAnywhere, Category = "Data", meta = (RequiredAssetDataTags = "RowStructure=/Script/LeftBehind.RelicRow"))
	TSoftObjectPtr<UDataTable> RelicTable;

	UPROPERTY(Config, EditAnywhere, Category = "Data", meta = (RequiredAssetDataTags = "RowStructure=/Script/LeftBehind.SkillRow"))
	TSoftObjectPtr<UDataTable> SkillTable;

	UPROPERTY(Config, EditAnywhere, Category = "Data", meta = (RequiredAssetDataTags = "RowStructure=/Script/LeftBehind.ItemRow"))
	TSoftObjectPtr<UDataTable> ItemTable;

	UPROPERTY(Config, EditAnywhere, Category = "Data", meta = (RequiredAssetDataTags = "RowStructure=/Script/LeftBehind.RecipeRow"))
	TSoftObjectPtr<UDataTable> RecipeTable;

	UPROPERTY(Config, EditAnywhere, Category = "Data", meta = (RequiredAssetDataTags = "RowStructure=/Script/LeftBehind.ObjectiveRow"))
	TSoftObjectPtr<UDataTable> ObjectiveTable;

	/** 새 게임 첫 목표 */
	UPROPERTY(Config, EditAnywhere, Category = "Data")
	FName FirstObjectiveId = TEXT("O01");
};

UCLASS()
class LEFTBEHIND_API ULBDataLibrary : public UBlueprintFunctionLibrary
{
	GENERATED_BODY()

public:
	UFUNCTION(BlueprintCallable, Category = "LeftBehind|Data")
	static bool GetRelic(FName RelicId, FRelicRow& OutRow);

	UFUNCTION(BlueprintCallable, Category = "LeftBehind|Data")
	static bool GetSkill(FName SkillId, FSkillRow& OutRow);

	UFUNCTION(BlueprintCallable, Category = "LeftBehind|Data")
	static bool GetItem(FName ItemId, FItemRow& OutRow);

	UFUNCTION(BlueprintCallable, Category = "LeftBehind|Data")
	static bool GetObjective(FName ObjectiveId, FObjectiveRow& OutRow);

	/** 모든 레시피 (테이블 순서대로) */
	static void GetAllRecipes(TArray<TPair<FName, FRecipeRow>>& OutRecipes);

	/** 기술 표시 이름 (테이블 없으면 ID 그대로) */
	UFUNCTION(BlueprintPure, Category = "LeftBehind|Data")
	static FText GetSkillName(FName SkillId);

	/** 아이템 표시 이름 (테이블 없으면 ID 그대로) */
	UFUNCTION(BlueprintPure, Category = "LeftBehind|Data")
	static FText GetItemName(FName ItemId);

	/** 아이템 최대 묶음 수 (테이블 없으면 99) */
	static int32 GetItemMaxStack(FName ItemId);

	static TArray<FString> GetRowNames(const TSoftObjectPtr<UDataTable>& Table);
};
