// LeftBehind - 플레이어 자동 설정 + HUD 서브시스템
// 게임 시작 시 플레이어 캐릭터에 상호작용·기술 컴포넌트를 붙이고,
// E(상호작용)·Tab(기술 목록) 입력과 HUD를 연결함. 템플릿 블루프린트 수정 불필요.

#pragma once

#include "CoreMinimal.h"
#include "LBSaveGuard.h"
#include "Subsystems/WorldSubsystem.h"
#include "SkillTypes.h"
#include "LBRunLayout.h"
#include "LBInteractionSubsystem.generated.h"

class APlayerController;
class ALBInterior;
class APawn;
class UInputAction;
class UInputMappingContext;
class USkillComponent;
class UInventoryComponent;
class SWidget;

UCLASS()
class LEFTBEHIND_API ULBInteractionSubsystem : public UWorldSubsystem
{
	GENERATED_BODY()

public:
	virtual bool ShouldCreateSubsystem(UObject* Outer) const override;
	virtual void OnWorldBeginPlay(UWorld& InWorld) override;
	virtual void Deinitialize() override;

	/** 화면 왼쪽 아래 메시지 기록에 한 줄 추가 (어디서든 호출 가능) */
	static void PushMessage(const UObject* WorldContext, const FString& Message);

	UFUNCTION(BlueprintCallable, Category = "LeftBehind|HUD")
	void AddMessage(const FString& Message);

	UFUNCTION(BlueprintCallable, Category = "LeftBehind|HUD")
	void ToggleSkills();

	/** 진행 상황이 바뀌었음을 알림 → 다음 프레임에 자동 저장 */
	static void NotifyProgressChanged(const UObject* WorldContext);

	UFUNCTION(BlueprintCallable, Category = "LeftBehind|Save")
	void SaveProgress();

	UFUNCTION(BlueprintCallable, Category = "LeftBehind|Save")
	bool LoadProgress();

	/** 새 게임 확인 메뉴 열기 (F8) */
	UFUNCTION(BlueprintCallable, Category = "LeftBehind|Save")
	void ResetProgress();

	static const FString SaveSlotName;

	// ── UI 데이터 (SLBHud / SLBPauseMenu 가 읽음) ──
	FText GetPromptText() const
    {
        if (LockerWidget.IsValid() || HomeDialog.IsValid()) return FText::GetEmpty();
        if (CurrentPrompt.IsEmpty() && CanUseLocker()) return FText::FromString(TEXT("개인 창고 열기"));
        return CurrentPrompt;
    }
	bool GetMessageLine(int32 Index, FString& OutText, float& OutAlpha) const;
	bool IsSkillsPanelOpen() const { return bShowSkills; }
	bool GetSkillInfo(int32 Index, FText& OutName, FText& OutStage, float& OutProgress, FText& OutDetail) const;
	bool GetInventorySlot(int32 Index, FText& OutName, int32& OutCount, FLinearColor& OutColor) const;
	int32 GetInventoryUsed() const;
	int32 GetInventoryMax() const;
	bool GetSurvivalValues(float& OutHunger, float& OutEnergy, float& OutWarmth, int32& OutPenalty) const;

	// ── 일시정지 메뉴 ──
	void ToggleMenu();
	void OpenMenu();
	void CloseMenu();
	bool IsMenuOpen() const { return MenuWidget.IsValid(); }
	void MenuSave();
	void MenuRestart();
	void MenuQuit();
    bool QuitSaveFailed() const { return ExitGuard.failed; }
    void MenuDiscardAndQuit();

	/** 메시지 유지 시간 (초) */
	float MessageLifetime = 7.f;

	/** 화면에 동시에 보이는 최대 메시지 수 */
	int32 MaxMessages = 5;

    bool HasBongdamMap() const { return MapAction != nullptr; }
    bool IsMapExpanded() const { return ExpandedMap.IsValid(); }
    void ToggleMap();
    void ZoomIn();
    void ZoomOut();
    void SetDestination(TOptional<FVector2D> Point) { Destination = Point; }
    TOptional<FVector2D> GetDestination() const { return Destination; }
    int32 MapZoom() const { return Zoom; }

    FString HomePanel() const;
    bool TryOpenLocker(AActor* User);
    void CloseLocker();
    bool CanUseLocker() const;
    TArray<FInventoryEntry> LockerSide(bool Bag) const;
    FString DropStack(bool FromBag, int32 Index, FInventoryEntry Expected, bool Single);
    void MenuRelocate();
    void ResolveHomeDialog(bool Confirm);

private:
    UPROPERTY() TArray<FInventoryEntry> HomeLocker;
    UPROPERTY() TObjectPtr<UInputAction> ReturnAction;
    TSharedPtr<SWidget> LockerWidget;
    TWeakObjectPtr<APlayerController> LockerController;
    TWeakObjectPtr<APawn> LockerUser;
    int32 HomeWay = 1230233406;
    void OpenHomeDialog(bool Relocate);
    TSharedPtr<SWidget> HomeDialog;
    TWeakObjectPtr<APlayerController> HomeController;
    TWeakObjectPtr<APawn> HomeTraveler;
    TWeakObjectPtr<ALBInterior> HomeTarget;
    bool bRelocating = false;
    TArray<TWeakObjectPtr<ALBInterior>> HomeRooms;
    ALBInterior* CurrentRoom() const;
    void ApplyHome(int32 Way);
    void RequestReturn();
    bool TrySaveProgress();
    void FinishQuit();
    LBSaveGuard::Exit ExitGuard;
    bool bQuitPending = false;
    bool bSlotReadFailed = false;
    FLBRunLayout RunLayout;
    bool bRestartPending = false;
    TSharedPtr<SWidget> ExpandedMap;
    TOptional<FVector2D> Destination;
    int32 Zoom = 1;
    UPROPERTY()
    TObjectPtr<UInputAction> MapAction;
    UPROPERTY()
    TObjectPtr<UInputAction> ZoomInAction;
    UPROPERTY()
    TObjectPtr<UInputAction> ZoomOutAction;

	void SetupController(APlayerController* PC);
	void SetupPawn(APlayerController* PC, APawn* Pawn);
	void CreateHud();
	void RemoveHud();

	FText GetMessagesText() const;
	FText GetSkillsText() const;

	UFUNCTION()
	void HandlePossessedPawnChanged(APawn* OldPawn, APawn* NewPawn);

	UFUNCTION()
	void HandleFocusChanged(AActor* NewFocus, FText InteractionText);

	UPROPERTY()
	TObjectPtr<UInputAction> InteractAction;

	UPROPERTY()
	TObjectPtr<UInputAction> SkillsAction;

	UPROPERTY()
	TObjectPtr<UInputAction> ResetAction;

	UPROPERTY()
	TObjectPtr<UInputAction> EatAction;

	UPROPERTY()
	TObjectPtr<UInputAction> MenuAction;

	TSharedPtr<class SWidget> MenuWidget;
	TWeakObjectPtr<APlayerController> MenuController;

	void HandleEat();

	UPROPERTY()
	TObjectPtr<UInputMappingContext> InputContext;

	bool bLoadedOnce = false;
	bool bSaveQueued = false;

	TSet<TWeakObjectPtr<APlayerController>> BoundControllers;
	TWeakObjectPtr<USkillComponent> PlayerSkills;
	TWeakObjectPtr<UInventoryComponent> PlayerInventory;

	struct FHudMessage
	{
		FString Text;
		double Time = 0.0;
	};
	TArray<FHudMessage> Messages;

	FText CurrentPrompt;
	bool bShowSkills = false;
	TSharedPtr<SWidget> HudWidget;
};
