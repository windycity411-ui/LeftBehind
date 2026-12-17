// LeftBehind - 저장 데이터

#pragma once

#include "CoreMinimal.h"
#include "GameFramework/SaveGame.h"
#include "SkillTypes.h"
#include "UObject/SoftObjectPath.h"
#include "LBRunLayout.h"
#include "LBSaveGame.generated.h"

USTRUCT()
struct FLBBuiltStructureState
{
    GENERATED_BODY()
    UPROPERTY() FSoftClassPath StructureClass;
    UPROPERTY() FTransform Transform;
    UPROPERTY() FGuid StableId;
};

USTRUCT()
struct FLBCropPlotState
{
    GENERATED_BODY()
    UPROPERTY() FGuid StableId;
    UPROPERTY() bool bPlanted=false;
    UPROPERTY() float Growth=0.f;
    UPROPERTY() float Moisture=0.f;
};

UCLASS()
class LEFTBEHIND_API ULBSaveGame : public USaveGame
{
	GENERATED_BODY()

public:
	// Keep the legacy default for pre-versioned saves. Set explicitly on write.
	static constexpr int32 CurrentVersion = 2;
	UPROPERTY()
	int32 Version = 1;

	UPROPERTY()
	FString MapName;
    UPROPERTY() FLBRunLayout RunLayout;

	UPROPERTY()
	FTransform PlayerTransform;

	UPROPERTY()
	TArray<FSkillProgress> Skills;

	UPROPERTY()
	TArray<FInventoryEntry> Inventory;

    // P3: legacy saves have no selected entrance and an empty locker.
    UPROPERTY() int32 HomeWay = 0;
    UPROPERTY() TArray<FInventoryEntry> HomeLocker;

	/** 이미 줍거나 읽어서 사라진 물건 (레벨 액터 이름) */
	UPROPERTY()
    TArray<FName> ConsumedActors;

    // Stable runtime supply names. Missing in older saves: retain authored stock.
    UPROPERTY() TMap<FName, int32> IndoorRemaining;

	/** 수리 완료한 물건 */
	UPROPERTY()
	TArray<FName> RepairedActors;

	// 생존
	UPROPERTY() float Hunger = 85.f;
	UPROPERTY() float Energy = 90.f;
	UPROPERTY() float Warmth = 100.f;

	// 세계
	UPROPERTY() int32 Day = 1;
	UPROPERTY() float Hour = 8.f;
	UPROPERTY() ELBWeather Weather = ELBWeather::Clear;
	UPROPERTY() TArray<FName> Flags;
	UPROPERTY() FName CurrentObjectiveId;
	UPROPERTY() bool bHasObjectiveState = false;
    UPROPERTY() bool bHasConstructionFarmingState = false;
    UPROPERTY() TArray<FLBBuiltStructureState> BuiltStructures;
    UPROPERTY() TArray<FLBCropPlotState> CropPlots;
};
