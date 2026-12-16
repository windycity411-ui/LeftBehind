// LeftBehind - 데이터 테이블 조회 도우미

#include "LBDataLibrary.h"
#include "Engine/DataTable.h"

ULBGameSettings::ULBGameSettings()
{
	RelicTable = TSoftObjectPtr<UDataTable>(FSoftObjectPath(TEXT("/Game/Data/DT_Relics.DT_Relics")));
	SkillTable = TSoftObjectPtr<UDataTable>(FSoftObjectPath(TEXT("/Game/Data/DT_Skills.DT_Skills")));
	ItemTable = TSoftObjectPtr<UDataTable>(FSoftObjectPath(TEXT("/Game/Data/DT_Items.DT_Items")));
	RecipeTable = TSoftObjectPtr<UDataTable>(FSoftObjectPath(TEXT("/Game/Data/DT_Recipes.DT_Recipes")));
	ObjectiveTable = TSoftObjectPtr<UDataTable>(FSoftObjectPath(TEXT("/Game/Data/DT_Objectives.DT_Objectives")));
}

namespace LBData
{
	template <typename RowType>
	bool FindRow(const TSoftObjectPtr<UDataTable>& TablePtr, FName RowId, RowType& OutRow)
	{
		if (RowId.IsNone())
		{
			return false;
		}
		const UDataTable* Table = TablePtr.LoadSynchronous();
		if (!Table || Table->GetRowStruct() != RowType::StaticStruct())
		{
			return false;
		}
		if (const RowType* Row = Table->FindRow<RowType>(RowId, TEXT("LBData"), false))
		{
			OutRow = *Row;
			return true;
		}
		return false;
	}
}

bool ULBDataLibrary::GetRelic(FName RelicId, FRelicRow& OutRow)
{
	return LBData::FindRow(GetDefault<ULBGameSettings>()->RelicTable, RelicId, OutRow);
}

bool ULBDataLibrary::GetSkill(FName SkillId, FSkillRow& OutRow)
{
	return LBData::FindRow(GetDefault<ULBGameSettings>()->SkillTable, SkillId, OutRow);
}

bool ULBDataLibrary::GetItem(FName ItemId, FItemRow& OutRow)
{
	return LBData::FindRow(GetDefault<ULBGameSettings>()->ItemTable, ItemId, OutRow);
}

bool ULBDataLibrary::GetObjective(FName ObjectiveId, FObjectiveRow& OutRow)
{
	return LBData::FindRow(GetDefault<ULBGameSettings>()->ObjectiveTable, ObjectiveId, OutRow);
}

void ULBDataLibrary::GetAllRecipes(TArray<TPair<FName, FRecipeRow>>& OutRecipes)
{
	OutRecipes.Reset();
	const UDataTable* Table = GetDefault<ULBGameSettings>()->RecipeTable.LoadSynchronous();
	if (!Table || Table->GetRowStruct() != FRecipeRow::StaticStruct())
	{
		return;
	}
	for (const FName& Name : Table->GetRowNames())
	{
		if (const FRecipeRow* Row = Table->FindRow<FRecipeRow>(Name, TEXT("Recipes"), false))
		{
			OutRecipes.Emplace(Name, *Row);
		}
	}
}

FText ULBDataLibrary::GetSkillName(FName SkillId)
{
	FSkillRow Row;
	return GetSkill(SkillId, Row) ? Row.DisplayName : FText::FromName(SkillId);
}

FText ULBDataLibrary::GetItemName(FName ItemId)
{
	FItemRow Row;
	return GetItem(ItemId, Row) ? Row.DisplayName : FText::FromName(ItemId);
}

int32 ULBDataLibrary::GetItemMaxStack(FName ItemId)
{
	FItemRow Row;
	return GetItem(ItemId, Row) ? FMath::Max(Row.MaxStack, 1) : 99;
}

TArray<FString> ULBDataLibrary::GetRowNames(const TSoftObjectPtr<UDataTable>& TablePtr)
{
	TArray<FString> Out;
	if (const UDataTable* Table = TablePtr.LoadSynchronous())
	{
		for (const FName& Name : Table->GetRowNames())
		{
			Out.Add(Name.ToString());
		}
	}
	return Out;
}
