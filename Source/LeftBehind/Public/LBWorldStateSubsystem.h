// LeftBehind - 세계 상태 서브시스템
// 시간(낮·밤), 날씨, 진행 플래그, 목표 사슬, 전력·모닥불·구역 조회를 담당함.

#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "SkillTypes.h"
#include "LBSceneState.h"
#include "LBWorldStateSubsystem.generated.h"

class AGeneratorActor;
class ACampfireActor;
class AZoneVolume;
class APawn;

UCLASS()
class LEFTBEHIND_API ULBWorldStateSubsystem : public UTickableWorldSubsystem
{
	GENERATED_BODY()

public:
	static ULBWorldStateSubsystem* Get(const UObject* WorldContext);

	virtual bool ShouldCreateSubsystem(UObject* Outer) const override;
	virtual void OnWorldBeginPlay(UWorld& InWorld) override;
	virtual void Tick(float DeltaTime) override;
	virtual TStatId GetStatId() const override { RETURN_QUICK_DECLARE_CYCLE_STAT(ULBWorldStateSubsystem, STATGROUP_Tickables); }

	// ── 시간 ──
	/** 현실 1초 = 게임 몇 분 */
	UPROPERTY(EditAnywhere, Category = "Time")
	float GameMinutesPerSecond = 1.f;

	UFUNCTION(BlueprintPure, Category = "Time")
	float GetHour() const { return Hour; }

	UFUNCTION(BlueprintPure, Category = "Time")
	int32 GetDay() const { return Day; }

	UFUNCTION(BlueprintPure, Category = "Time")
	bool IsNight() const { return Hour < 6.f || Hour >= 19.f; }

	/** 시간을 앞으로 돌림 (잠자기 등) */
	void AdvanceHours(float Hours);
	void SetTime(int32 InDay, float InHour) { Day = InDay; Hour = InHour; UpdateSun(); }

	// ── 날씨 ──
	UFUNCTION(BlueprintPure, Category = "Weather")
	ELBWeather GetWeather() const { return Weather; }
	void SetWeather(ELBWeather InWeather) { Weather = InWeather; }

	// ── 진행 플래그 (예: Zone.Garage, Repaired.BikeRepair, Talk.Minji) ──
	UFUNCTION(BlueprintCallable, Category = "Progress")
	void AddFlag(FName Flag);

	UFUNCTION(BlueprintPure, Category = "Progress")
	bool HasFlag(FName Flag) const { return Flags.Contains(Flag); }

	TArray<FName> GetFlags() const { return Flags.Array(); }
	void RestoreFlags(const TArray<FName>& InFlags) { Flags = TSet<FName>(InFlags); }

	// ── 목표 ──
	FName GetCurrentObjectiveId() const { return CurrentObjectiveId; }
	void SetCurrentObjectiveId(FName Id) { CurrentObjectiveId = Id; bObjectiveInitialized = true; }
	FText GetObjectiveText() const;

	// ── 전력 · 모닥불 · 구역 ──
	LBScene::Params SceneAt(FName ZoneId, const FVector& Position) const;
    UFUNCTION(BlueprintCallable, Category="Power")
    void SetAreaPower(FName ZoneId, bool bOutage, bool bRestored);

    void RegisterGenerator(AGeneratorActor* Generator);
	void RegisterCampfire(ACampfireActor* Campfire);

	UFUNCTION(BlueprintPure, Category = "Power")
	bool IsLocationPowered(const FVector& Location) const;

	bool IsNearCampfire(const FVector& Location) const;

	void EnterZone(AZoneVolume* Zone, APawn* Pawn);
	void LeaveZone(AZoneVolume* Zone, APawn* Pawn);
	AZoneVolume* GetCurrentZone() const;
	bool IsSheltered() const;

	// ── HUD 문구 ──
	FText GetStatusLine() const;
	FText GetTimeLine() const;
	FText GetZoneName() const;
	bool GetObjective(FText& OutTitle, FText& OutDesc) const;
	FText GetLetterTitle() const { return LetterTitle; }
	FText GetLetterBody() const { return LetterBody; }

	/** 편지·영상 본문을 화면 가운데에 일정 시간 표시 */
	void ShowLetter(const FText& Title, const FText& Body, float Seconds = 18.f);
	FText GetLetterText() const;

	bool IsLetterVisible() const;
	void HideLetter() { LetterUntil = 0.0; }

private:
	void UpdateSun();
	void UpdateWeather();
	void EvaluateObjective();
	APawn* GetPlayerPawn() const;

	float Hour = 8.f;
	int32 Day = 1;
	ELBWeather Weather = ELBWeather::Clear;
	float NextWeatherHour = 11.f;

	TSet<FName> Flags;
	FName CurrentObjectiveId;
	float ObjectiveTimer = 0.f;
	bool bObjectiveInitialized = false;

	TArray<TWeakObjectPtr<AGeneratorActor>> Generators;
	TArray<TWeakObjectPtr<ACampfireActor>> Campfires;
	TWeakObjectPtr<AZoneVolume> CurrentZone;
	TWeakObjectPtr<class ADirectionalLight> Sun;
	TWeakObjectPtr<class UDirectionalLightComponent> Moonlight;

	FText LetterTitle;
	FText LetterBody;
	double LetterUntil = 0.0;
};
