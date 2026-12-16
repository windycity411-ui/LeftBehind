// LeftBehind - 기술(Skill)·유물(Relic) 공용 타입

#pragma once

#include "CoreMinimal.h"
#include "Engine/DataTable.h"
#include "SkillTypes.generated.h"

/** 기술 숙련 단계: 모름 → 기록 읽음 → 시도함 → 익숙함 → 능숙함 */
UENUM(BlueprintType)
enum class ESkillStage : uint8
{
	Unknown     UMETA(DisplayName = "모름"),
	Studied     UMETA(DisplayName = "기록 읽음"),
	Tried       UMETA(DisplayName = "시도함"),
	Familiar    UMETA(DisplayName = "익숙함"),
	Proficient  UMETA(DisplayName = "능숙함")
};

/** 유물 종류 */
UENUM(BlueprintType)
enum class ERelicType : uint8
{
	Tool     UMETA(DisplayName = "손때 묻은 도구"),
	Record   UMETA(DisplayName = "어른들의 기록"),
	Digital  UMETA(DisplayName = "꺼져가는 디지털 유산"),
	Message  UMETA(DisplayName = "음성·영상 편지")
};

/** 기술 분류 */
UENUM(BlueprintType)
enum class ESkillCategory : uint8
{
	Repair     UMETA(DisplayName = "수리"),
	Cooking    UMETA(DisplayName = "요리"),
	Farming    UMETA(DisplayName = "농사"),
	Welding    UMETA(DisplayName = "용접"),
	Electrical UMETA(DisplayName = "전기"),
	Medical    UMETA(DisplayName = "응급처치"),
	Survival   UMETA(DisplayName = "생존")
};

/** 아이템 분류 */
UENUM(BlueprintType)
enum class EItemCategory : uint8
{
	Tool      UMETA(DisplayName = "도구"),
	Part      UMETA(DisplayName = "부품"),
	Material  UMETA(DisplayName = "재료"),
	Food      UMETA(DisplayName = "음식"),
	Medicine  UMETA(DisplayName = "약품"),
	Misc      UMETA(DisplayName = "기타")
};

/** 기술 데이터 테이블 행 (DT_Skills) */
USTRUCT(BlueprintType)
struct FSkillRow : public FTableRowBase
{
	GENERATED_BODY()

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Skill")
	FText DisplayName;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Skill", meta = (MultiLine = true))
	FText Description;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Skill")
	ESkillCategory Category = ESkillCategory::Repair;
};

/** 아이템 데이터 테이블 행 (DT_Items) */
USTRUCT(BlueprintType)
struct FItemRow : public FTableRowBase
{
	GENERATED_BODY()

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Item")
	FText DisplayName;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Item", meta = (MultiLine = true))
	FText Description;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Item")
	EItemCategory Category = EItemCategory::Misc;

	/** 한 칸에 쌓을 수 있는 최대 개수 */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Item")
	int32 MaxStack = 1;

	/** 먹으면 회복되는 배고픔 (0이면 먹을 수 없음) */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Item")
	int32 FoodValue = 0;

	/** 먹으면 회복되는 체온 */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Item")
	int32 WarmthValue = 0;
};

/** 인벤토리 한 칸 (멀티 복제를 위해 TArray로 보관) */
USTRUCT(BlueprintType)
struct FInventoryEntry
{
	GENERATED_BODY()

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Item")
	FName ItemId;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Item")
	int32 Count = 0;
};

/** 캐릭터가 가진 기술 하나의 진행 상태 (멀티 복제를 위해 TArray로 보관) */
USTRUCT(BlueprintType)
struct FSkillProgress
{
	GENERATED_BODY()

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Skill")
	FName SkillId;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Skill")
	FText DisplayName;

	/** 기록·도구로 얻은 지식 */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Skill")
	int32 Knowledge = 0;

	/** 직접 해 본 횟수 (실패 포함) */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Skill")
	int32 Practice = 0;

	/** 성공 횟수 */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Skill")
	int32 Successes = 0;
};

/** 유물 데이터 테이블 행 (Content/Data/DT_Relics 로 관리) */
USTRUCT(BlueprintType)
struct FRelicRow : public FTableRowBase
{
	GENERATED_BODY()

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic")
	FText DisplayName;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic", meta = (MultiLine = true))
	FText Description;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic")
	ERelicType RelicType = ERelicType::Record;

	/** 이 유물이 가르쳐 주는 기술 */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic")
	FName SkillId;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic")
	FText SkillDisplayName;

	/** 얻는 지식량 (1~5 권장) */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic")
	int32 Knowledge = 2;

	/** 전력이 있어야 열람 가능한지 (디지털 유산) */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic")
	bool bRequiresPower = false;

	/** 도구 유물이면 인벤토리에 들어갈 아이템 (DT_Items 의 행 이름) */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic")
	FName GrantItemId;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic")
	int32 GrantItemCount = 0;

	/** 음성·영상 편지 본문 (화면 가운데 표시) */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Relic", meta = (MultiLine = true))
	FText LetterText;
};

/** 요리 레시피 (DT_Recipes) */
USTRUCT(BlueprintType)
struct FRecipeRow : public FTableRowBase
{
	GENERATED_BODY()

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Recipe")
	FText DisplayName;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Recipe")
	FName SkillId = TEXT("Cooking");

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Recipe", meta = (ClampMin = 1, ClampMax = 5))
	int32 Difficulty = 2;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Recipe")
	TArray<FInventoryEntry> Inputs;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Recipe")
	FName OutputItemId;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Recipe")
	int32 OutputCount = 1;

	/** 실패 시 나오는 것 (탄 밥 등). 비우면 재료만 날림 */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Recipe")
	FName FailItemId;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Recipe")
	int32 FailCount = 1;
};

/** 목표 판정 방식 */
UENUM(BlueprintType)
enum class EObjectiveType : uint8
{
	Flag        UMETA(DisplayName = "진행 플래그"),
	SkillStage  UMETA(DisplayName = "기술 단계"),
	HaveItem    UMETA(DisplayName = "아이템 보유")
};

/** 목표 (DT_Objectives) - NextId 로 이어지는 사슬 */
USTRUCT(BlueprintType)
struct FObjectiveRow : public FTableRowBase
{
	GENERATED_BODY()

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Objective")
	FText Title;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Objective", meta = (MultiLine = true))
	FText Description;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Objective")
	EObjectiveType Type = EObjectiveType::Flag;

	/** Flag: 플래그 이름 / SkillStage: 기술 ID / HaveItem: 아이템 ID */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Objective")
	FName TargetId;

	/** SkillStage: 단계 번호(1=기록 읽음 … 4=능숙함) / HaveItem: 개수 */
	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Objective")
	int32 TargetAmount = 1;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Objective")
	FName NextId;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Objective")
	FName RewardItemId;

	UPROPERTY(EditAnywhere, BlueprintReadOnly, Category = "Objective")
	int32 RewardCount = 0;
};

/** 날씨 */
UENUM(BlueprintType)
enum class ELBWeather : uint8
{
	Clear   UMETA(DisplayName = "맑음"),
	Cloudy  UMETA(DisplayName = "흐림"),
	Rain    UMETA(DisplayName = "비"),
	Cold    UMETA(DisplayName = "한파")
};
