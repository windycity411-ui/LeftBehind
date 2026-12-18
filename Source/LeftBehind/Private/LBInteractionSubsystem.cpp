// LeftBehind - 플레이어 자동 설정 + HUD 서브시스템

#include "LBInteractionSubsystem.h"
#include "LBSaveGuard.h"
#include "Misc/Guid.h"
#include "InteractionComponent.h"
#include "SkillComponent.h"
#include "InventoryComponent.h"
#include "LBDataLibrary.h"
#include "LBSaveGame.h"
#include "ItemPickupActor.h"
#include "LBFirstDay.h"
#include "LBBuiltStructure.h"
#include "LBCropPlot.h"
#include "MountComponent.h"
#include "SurvivalComponent.h"
#include "LBWorldStateSubsystem.h"
#include "InteractableActor.h"
#include "RepairableActor.h"
#include "EngineUtils.h"
#include "TimerManager.h"
#include "Kismet/GameplayStatics.h"
#include "SLBHud.h"
#include "LBInterior.h"
#include "SLBMinimap.h"
#include "SLBPauseMenu.h"
#include "Kismet/KismetSystemLibrary.h"
#include "Engine/World.h"
#include "Engine/Engine.h"
#include "Engine/GameViewportClient.h"
#include "Engine/LocalPlayer.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/Pawn.h"
#include "EnhancedInputComponent.h"
#include "EnhancedInputSubsystems.h"
#include "InputAction.h"
#include "InputMappingContext.h"
#include "HAL/PlatformTime.h"

const FString ULBInteractionSubsystem::SaveSlotName = TEXT("LeftBehind_Slot0");

namespace
{
    FString StableMapName(FString Name)
    {
        if (Name.StartsWith(TEXT("UEDPIE_")))
        {
            Name.RightChopInline(7);
            int32 Separator = INDEX_NONE;
            if (Name.FindChar(TEXT('_'), Separator))
            {
                Name.RightChopInline(Separator + 1);
            }
        }
        return Name;
    }

    FString MapSlot(const UWorld* World)
    {
        return TEXT("LeftBehind_Map_") + StableMapName(World->GetMapName());
    }

    bool MatchesMap(const ULBSaveGame* Save, const UWorld* World)
    {
        return Save && World && StableMapName(Save->MapName) == StableMapName(World->GetMapName());
    }

    bool DeleteMapProgress(UWorld* World, const FString& LegacySlot)
    {
        if (!World) return false;
        const FString Names[] = {MapSlot(World), LegacySlot};
        TArray<uint8> Bytes[2];
        auto InspectSlot = [&](int32 Index)
        {
            if (!UGameplayStatics::DoesSaveGameExist(Names[Index], 0))
                return LBSaveGuard::Slot::Skip;
            if (!UGameplayStatics::LoadDataFromSlot(Bytes[Index], Names[Index], 0))
                return LBSaveGuard::Slot::Protected;
            const auto* Data = Cast<ULBSaveGame>(UGameplayStatics::LoadGameFromMemory(Bytes[Index]));
            return LBSaveGuard::Inspect(true, Data != nullptr, MatchesMap(Data, World),
                Index == 1, Data ? Data->Version : 0, ULBSaveGame::CurrentVersion);
        };
        const auto MapState = InspectSlot(0);
        const auto LegacyState = InspectSlot(1);
        const FString Suffix = TEXT("_BeforeReset_") + FGuid::NewGuid().ToString(EGuidFormats::Digits);
        return LBSaveGuard::Reset(false, MapState, LegacyState,
            [&](int32 Index)
            {
                const FString Backup = Names[Index] + Suffix;
                TArray<uint8> Check;
                return !UGameplayStatics::DoesSaveGameExist(Backup, 0) &&
                    UGameplayStatics::SaveDataToSlot(Bytes[Index], Backup, 0) &&
                    UGameplayStatics::LoadDataFromSlot(Check, Backup, 0) && Check == Bytes[Index];
            },
            [&](int32 Index)
            {
                TArray<uint8> Current;
                return UGameplayStatics::LoadDataFromSlot(Current, Names[Index], 0) &&
                    Current == Bytes[Index] && UGameplayStatics::DeleteGameInSlot(Names[Index], 0);
            });
    }
}

bool ULBInteractionSubsystem::ShouldCreateSubsystem(UObject* Outer) const
{
	const UWorld* World = Cast<UWorld>(Outer);
	return World && (World->WorldType == EWorldType::Game || World->WorldType == EWorldType::PIE);
}

void ULBInteractionSubsystem::OnWorldBeginPlay(UWorld& InWorld)
{
	Super::OnWorldBeginPlay(InWorld);

	// 입력 액션과 매핑을 런타임에 생성 (에셋 없이 사용)
	InteractAction = NewObject<UInputAction>(this, TEXT("IA_Interact_Runtime"));
	InteractAction->ValueType = EInputActionValueType::Boolean;

	SkillsAction = NewObject<UInputAction>(this, TEXT("IA_Skills_Runtime"));
	SkillsAction->ValueType = EInputActionValueType::Boolean;

	InputContext = NewObject<UInputMappingContext>(this, TEXT("IMC_LeftBehind_Runtime"));
	InputContext->MapKey(InteractAction, EKeys::E);
	InputContext->MapKey(SkillsAction, EKeys::Tab);

	ResetAction = NewObject<UInputAction>(this, TEXT("IA_ResetSave_Runtime"));
	ResetAction->ValueType = EInputActionValueType::Boolean;
	InputContext->MapKey(ResetAction, EKeys::F8);

	EatAction = NewObject<UInputAction>(this, TEXT("IA_Eat_Runtime"));
	EatAction->ValueType = EInputActionValueType::Boolean;
	InputContext->MapKey(EatAction, EKeys::F);

	MenuAction = NewObject<UInputAction>(this, TEXT("IA_Menu_Runtime"));
	MenuAction->ValueType = EInputActionValueType::Boolean;
	InputContext->MapKey(MenuAction, EKeys::P);
	InputContext->MapKey(MenuAction, EKeys::Escape);
    if (StableMapName(InWorld.GetMapName()) == TEXT("LB_Bongdam_Blockout"))
    {
        MapAction = NewObject<UInputAction>(this);
        ZoomInAction = NewObject<UInputAction>(this);
        ZoomOutAction = NewObject<UInputAction>(this);
        InputContext->MapKey(MapAction, EKeys::M);
        ReturnAction = NewObject<UInputAction>(this);
        InputContext->MapKey(ReturnAction, EKeys::B);
        InputContext->MapKey(ZoomInAction, EKeys::Equals);
        InputContext->MapKey(ZoomInAction, EKeys::Add);
        InputContext->MapKey(ZoomOutAction, EKeys::Hyphen);
        InputContext->MapKey(ZoomOutAction, EKeys::Subtract);
    }

	CreateHud();

	for (FConstPlayerControllerIterator It = InWorld.GetPlayerControllerIterator(); It; ++It)
	{
		SetupController(It->Get());
	}
}

void ULBInteractionSubsystem::Deinitialize()
{
    CloseLocker();
    ResolveHomeDialog(false);
    if (IsMapExpanded()) ToggleMap();
	CloseMenu();
	RemoveHud();
	Super::Deinitialize();
}

void ULBInteractionSubsystem::CreateHud()
{
	UWorld* World = GetWorld();
	UGameViewportClient* Viewport = World ? World->GetGameViewport() : nullptr;
	if (!Viewport || HudWidget.IsValid())
	{
		return;
	}

	TWeakObjectPtr<ULBInteractionSubsystem> WeakThis(this);

	HudWidget = SNew(SLBHud).Owner(WeakThis);

	Viewport->AddViewportWidgetContent(HudWidget.ToSharedRef(), 10);
}

void ULBInteractionSubsystem::RemoveHud()
{
	if (!HudWidget.IsValid())
	{
		return;
	}
	UWorld* World = GetWorld();
	if (UGameViewportClient* Viewport = World ? World->GetGameViewport() : nullptr)
	{
		Viewport->RemoveViewportWidgetContent(HudWidget.ToSharedRef());
	}
	HudWidget.Reset();
}

void ULBInteractionSubsystem::SetupController(APlayerController* PC)
{
	if (!PC || !PC->IsLocalController() || BoundControllers.Contains(PC))
	{
		return;
	}
	BoundControllers.Add(PC);

	PC->OnPossessedPawnChanged.AddDynamic(this, &ULBInteractionSubsystem::HandlePossessedPawnChanged);

	if (ULocalPlayer* LP = PC->GetLocalPlayer())
	{
		if (UEnhancedInputLocalPlayerSubsystem* InputSub = LP->GetSubsystem<UEnhancedInputLocalPlayerSubsystem>())
		{
			InputSub->AddMappingContext(InputContext, 1);
		}
	}

	if (UEnhancedInputComponent* EIC = Cast<UEnhancedInputComponent>(PC->InputComponent))
	{
		EIC->BindAction(SkillsAction, ETriggerEvent::Started, this, &ULBInteractionSubsystem::ToggleSkills);
		EIC->BindAction(ResetAction, ETriggerEvent::Started, this, &ULBInteractionSubsystem::ResetProgress);
		EIC->BindAction(EatAction, ETriggerEvent::Started, this, &ULBInteractionSubsystem::HandleEat);
		EIC->BindAction(MenuAction, ETriggerEvent::Started, this, &ULBInteractionSubsystem::ToggleMenu);
        if (MapAction)
        {
            EIC->BindAction(ReturnAction, ETriggerEvent::Started, this, &ULBInteractionSubsystem::RequestReturn);
            EIC->BindAction(MapAction, ETriggerEvent::Started, this, &ULBInteractionSubsystem::ToggleMap);
            EIC->BindAction(ZoomInAction, ETriggerEvent::Started, this, &ULBInteractionSubsystem::ZoomIn);
            EIC->BindAction(ZoomOutAction, ETriggerEvent::Started, this, &ULBInteractionSubsystem::ZoomOut);
        }
	}

	if (APawn* Pawn = PC->GetPawn())
	{
		SetupPawn(PC, Pawn);
	}
}

void ULBInteractionSubsystem::HandlePossessedPawnChanged(APawn* OldPawn, APawn* NewPawn)
{
	if (OldPawn == LockerUser.Get()) CloseLocker();
    if (OldPawn == HomeTraveler.Get()) ResolveHomeDialog(false);
    if (NewPawn)
	{
		SetupPawn(Cast<APlayerController>(NewPawn->GetController()), NewPawn);
	}
}

void ULBInteractionSubsystem::SetupPawn(APlayerController* PC, APawn* Pawn)
{
	if (!PC || !Pawn)
	{
		return;
	}

	UInteractionComponent* Interaction = Pawn->FindComponentByClass<UInteractionComponent>();
	if (!Interaction)
	{
		Interaction = NewObject<UInteractionComponent>(Pawn, TEXT("InteractionComponent"));
		Interaction->RegisterComponent();
		Pawn->AddInstanceComponent(Interaction);
	}

	USkillComponent* Skills = Pawn->FindComponentByClass<USkillComponent>();
	if (!Skills)
	{
		Skills = NewObject<USkillComponent>(Pawn, TEXT("SkillComponent"));
		Skills->RegisterComponent();
		Pawn->AddInstanceComponent(Skills);
	}
	PlayerSkills = Skills;

	UInventoryComponent* Inventory = Pawn->FindComponentByClass<UInventoryComponent>();
	if (!Inventory)
	{
		Inventory = NewObject<UInventoryComponent>(Pawn, TEXT("InventoryComponent"));
		Inventory->RegisterComponent();
		Pawn->AddInstanceComponent(Inventory);
	}
	PlayerInventory = Inventory;

	if (!Pawn->FindComponentByClass<USurvivalComponent>())
	{
		USurvivalComponent* Survival = NewObject<USurvivalComponent>(Pawn, TEXT("SurvivalComponent"));
		Survival->RegisterComponent();
		Pawn->AddInstanceComponent(Survival);
	}

	if (!Pawn->FindComponentByClass<UMountComponent>())
	{
		UMountComponent* Mount = NewObject<UMountComponent>(Pawn, TEXT("MountComponent"));
		Mount->RegisterComponent();
		Pawn->AddInstanceComponent(Mount);
	}

	// 처음 한 번 저장 데이터 불러오기
	if (!bLoadedOnce)
	{
		bLoadedOnce = true;
        ALBInterior::Install(GetWorld());
        if (HasBongdamMap())
        {
            ApplyHome(HomeWay);
            AddMessage(TEXT("M 지도 J 상가 · H 거점 안내 · B 즉시 귀환"));
        }
		if (LoadProgress())
		{
			AddMessage(TEXT("이어하기: 지난번 기억이 돌아왔다. (P 메뉴에서 새 게임)"));
		}
		else
		{
			if (!bSlotReadFailed)
            {
                if (HasBongdamMap())
                {
                    RunLayout.Generate(GetWorld());
                    RunLayout.Apply(GetWorld());
                    UE_LOG(LogTemp, Display, TEXT("[LB Run] seed=%u supplies=%d books=%d"), RunLayout.Seed, RunLayout.Supplies.Num(), RunLayout.RoomBooks.Num());
                }
                AddMessage(TEXT("새 회차 · Tab에서 기술을 익히는 방법을 확인하세요."));
                NotifyProgressChanged(this);
            }
		}
	}

	Interaction->OnFocusChanged.AddUniqueDynamic(this, &ULBInteractionSubsystem::HandleFocusChanged);

	if (UEnhancedInputComponent* EIC = Cast<UEnhancedInputComponent>(PC->InputComponent))
	{
		EIC->BindAction(InteractAction, ETriggerEvent::Started, Interaction, &UInteractionComponent::TryInteract);
	}
	else
	{
		AddMessage(TEXT("[오류] Enhanced Input 컴포넌트를 찾지 못해 E키 연결 실패"));
	}
}

void ULBInteractionSubsystem::HandleFocusChanged(AActor* NewFocus, FText InteractionText)
{
	CurrentPrompt = NewFocus
		? FText::Format(NSLOCTEXT("LeftBehind", "PromptFmt", "[E]  {0}"), InteractionText)
		: FText::GetEmpty();
}

void ULBInteractionSubsystem::HandleEat()
{
	const UInventoryComponent* Inv = PlayerInventory.Get();
	if (USurvivalComponent* Survival = Inv ? Inv->GetOwner()->FindComponentByClass<USurvivalComponent>() : nullptr)
	{
		Survival->EatBestFood();
	}
}

void ULBInteractionSubsystem::ToggleSkills()
{
	if (IsMapExpanded()) ToggleMap();
    bShowSkills = !bShowSkills;
}

void ULBInteractionSubsystem::PushMessage(const UObject* WorldContext, const FString& Message)
{
	const UWorld* World = WorldContext ? WorldContext->GetWorld() : nullptr;
	if (ULBInteractionSubsystem* Sub = World ? World->GetSubsystem<ULBInteractionSubsystem>() : nullptr)
	{
		Sub->AddMessage(Message);
	}
}

void ULBInteractionSubsystem::AddMessage(const FString& Message)
{
	Messages.Add({ Message, FPlatformTime::Seconds() });
	if (Messages.Num() > MaxMessages)
	{
		Messages.RemoveAt(0, Messages.Num() - MaxMessages);
	}
}

FText ULBInteractionSubsystem::GetMessagesText() const
{
	const double Now = FPlatformTime::Seconds();
	FString Out;
	for (const FHudMessage& M : Messages)
	{
		if (Now - M.Time <= MessageLifetime)
		{
			if (!Out.IsEmpty())
			{
				Out += TEXT("\n");
			}
			Out += M.Text;
		}
	}
	return FText::FromString(Out);
}

FText ULBInteractionSubsystem::GetSkillsText() const
{
	FString Out;

	// 기술
	const USkillComponent* Skills = PlayerSkills.Get();
	if (!Skills || Skills->GetSkills().Num() == 0)
	{
		Out += TEXT("아직 아무것도 할 줄 모른다.\n어른들이 남긴 것을 찾아보자.");
	}
	else
	{
		for (const FSkillProgress& P : Skills->GetSkills())
		{
			if (!Out.IsEmpty())
			{
				Out += TEXT("\n\n");
			}
			FSkillRow Row;
			const FText Name = ULBDataLibrary::GetSkill(P.SkillId, Row) ? Row.DisplayName : P.DisplayName;
			Out += FString::Printf(TEXT("%s  —  %s\n지식 %d · 연습 %d회 · 성공 %d회"),
				*Name.ToString(),
				*USkillComponent::GetStageText(Skills->GetStage(P.SkillId)).ToString(),
				P.Knowledge, P.Practice, P.Successes);
		}
	}

	// 가방
	const UInventoryComponent* Inventory = PlayerInventory.Get();
	Out += TEXT("\n\n────────  가방  ────────\n");
	if (!Inventory || Inventory->GetEntries().Num() == 0)
	{
		Out += TEXT("비어 있음");
	}
	else
	{
		Out += FString::Printf(TEXT("(%d / %d칸)\n"), Inventory->GetEntries().Num(), Inventory->MaxSlots);
		for (const FInventoryEntry& E : Inventory->GetEntries())
		{
			Out += FString::Printf(TEXT("· %s x%d\n"), *ULBDataLibrary::GetItemName(E.ItemId).ToString(), E.Count);
		}
	}

	return FText::FromString(Out);
}

// ───────────────────────── 저장 / 불러오기 ─────────────────────────

void ULBInteractionSubsystem::NotifyProgressChanged(const UObject* WorldContext)
{
	UWorld* World = WorldContext ? WorldContext->GetWorld() : nullptr;
	ULBInteractionSubsystem* Sub = World ? World->GetSubsystem<ULBInteractionSubsystem>() : nullptr;
	if (!Sub || Sub->bSaveQueued)
	{
		return;
	}
	Sub->bSaveQueued = true;

	// 같은 프레임의 변경(소모 처리 등)이 끝난 뒤 저장
	TWeakObjectPtr<ULBInteractionSubsystem> WeakSub(Sub);
	World->GetTimerManager().SetTimerForNextTick([WeakSub]()
	{
		if (WeakSub.IsValid())
		{
			WeakSub->bSaveQueued = false;
			WeakSub->SaveProgress();
		}
	});
}

void ULBInteractionSubsystem::SaveProgress()
{
    TrySaveProgress();
}

bool ULBInteractionSubsystem::TrySaveProgress()
{
    UWorld* World = GetWorld();
    if (bQuitPending || bRestartPending || !bLoadedOnce) return false;
    if (!World || !PlayerInventory.IsValid() || !PlayerSkills.IsValid() || bSlotReadFailed)
    {
        AddMessage(TEXT("저장 불가 · 플레이어 또는 기존 저장 파일을 확인하세요."));
        return false;
    }

	ULBSaveGame* Save = Cast<ULBSaveGame>(UGameplayStatics::CreateSaveGameObject(ULBSaveGame::StaticClass()));
	if (!Save)
    {
        AddMessage(TEXT("저장 데이터를 만들지 못했습니다."));
        return false;
    }
	Save->Version = ULBSaveGame::CurrentVersion;
	Save->MapName = StableMapName(World->GetMapName());
    Save->RunLayout = RunLayout;
    if (HasBongdamMap())
    {
        Save->HomeWay = HomeWay;
        Save->HomeLocker = HomeLocker;
    }

	if (const USkillComponent* Skills = PlayerSkills.Get())
	{
		Save->Skills = Skills->GetSkills();
	}
	if (const UInventoryComponent* Inventory = PlayerInventory.Get())
	{
		Save->Inventory = Inventory->GetEntries();
		if (const AActor* Owner = Inventory->GetOwner())
		{
			Save->PlayerTransform = Owner->GetActorTransform();
		}
	}

	if (const UInventoryComponent* Inv = PlayerInventory.Get())
	{
		if (const USurvivalComponent* S = Inv->GetOwner()->FindComponentByClass<USurvivalComponent>())
		{
			Save->Hunger = S->Hunger;
			Save->Energy = S->Energy;
			Save->Warmth = S->Warmth;
		}
	}
	if (const ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
	{
		Save->Day = WS->GetDay();
		Save->Hour = WS->GetHour();
		Save->Weather = WS->GetWeather();
		Save->Flags = WS->GetFlags();
		Save->CurrentObjectiveId = WS->GetCurrentObjectiveId();
		Save->bHasObjectiveState = true;
	}

	for (TActorIterator<AInteractableActor> It(World); It; ++It)
	{
		if (It->bConsumed)
		{
            Save->ConsumedActors.Add(It->GetFName());
        }
        else if (const auto* Item = Cast<AItemPickupActor>(*It); Item && Item->InitialIndoorCount > 0)
        {
            Save->IndoorRemaining.Add(Item->GetFName(), Item->Count);
        }
		if (const ARepairableActor* Repairable = Cast<ARepairableActor>(*It))
		{
			if (Repairable->bRepaired)
			{
				Save->RepairedActors.Add(It->GetFName());
			}
		}
	}

    Save->bHasConstructionFarmingState=true;
    TSet<FGuid> BuiltIds;
    for (TActorIterator<ALBBuiltStructure> It(World); It; ++It)
    {
        if (!It->ActorHasTag(TEXT("LB_PlayerBuilt"))) continue;
        if (!It->StableId.IsValid() || BuiltIds.Contains(It->StableId))
            It->StableId=FGuid::NewGuid();
        BuiltIds.Add(It->StableId);
        FLBBuiltStructureState State;
        State.StableId=It->StableId;
        State.StructureClass=FSoftClassPath(It->GetClass());
        State.Transform=It->GetActorTransform();
        Save->BuiltStructures.Add(State);
    }
    TSet<FGuid> PlotIds;
    for (TActorIterator<ALBCropPlot> It(World); It; ++It)
    {
        if (!It->StableId.IsValid() || PlotIds.Contains(It->StableId))
        {
            // 밭 하나의 ID 문제로 전체 진행 저장이 막히지 않도록 그 밭만 건너뜀
            UE_LOG(LogTemp, Warning, TEXT("Invalid or duplicate crop GUID: %s; plot skipped"), *It->GetName());
            continue;
        }
        PlotIds.Add(It->StableId);
        FLBCropPlotState State;
        State.StableId=It->StableId;
        State.bPlanted=It->bPlanted;
        State.Growth=It->Growth;
        State.Moisture=It->Moisture;
        Save->CropPlots.Add(State);
    }
    if (!UGameplayStatics::SaveGameToSlot(Save, MapSlot(World), 0))
    {
        UE_LOG(LogTemp, Error, TEXT("Map save failed: %s"), *MapSlot(World));
        AddMessage(TEXT("저장 실패 · 디스크 공간과 쓰기 권한을 확인하세요."));
        return false;
    }
    return true;
}

bool ULBInteractionSubsystem::LoadProgress()
{
	UWorld* World = GetWorld();
	if (!World)
	{
		return false;
	}

	const FString Slot = MapSlot(World);
    const bool bHasMapSlot = UGameplayStatics::DoesSaveGameExist(Slot, 0);
    const ULBSaveGame* Save = Cast<ULBSaveGame>(UGameplayStatics::LoadGameFromSlot(bHasMapSlot ? Slot : SaveSlotName, 0));
    bSlotReadFailed = bHasMapSlot && !MatchesMap(Save, World);
    if (bSlotReadFailed)
        AddMessage(TEXT("기존 맵 저장 파일을 읽지 못해 덮어쓰기를 차단했습니다."));
    if (!MatchesMap(Save, World)) return false;
    if (Save->Version < 1 || Save->Version > ULBSaveGame::CurrentVersion)
    {
        bSlotReadFailed = true;
        AddMessage(TEXT("지원하지 않는 저장 버전입니다. 덮어쓰기를 차단했습니다."));
        return false;
    }
    // Restore item identities and initial quantities BEFORE applying stock/consumption.
    if (HasBongdamMap())
    {
        RunLayout = Save->RunLayout;
        RunLayout.Apply(World);
        HomeLocker = Save->HomeLocker;
        ApplyHome(Save->HomeWay);
    }

	if (USkillComponent* Skills = PlayerSkills.Get())
	{
		Skills->RestoreSkills(Save->Skills);
	}
	if (UInventoryComponent* Inventory = PlayerInventory.Get())
	{
		Inventory->RestoreEntries(Save->Inventory);
		if (AActor* Owner = Inventory->GetOwner())
		{
			Owner->SetActorLocationAndRotation(Save->PlayerTransform.GetLocation(), Save->PlayerTransform.GetRotation());
		}
	}

	if (const UInventoryComponent* Inv = PlayerInventory.Get())
	{
		if (USurvivalComponent* S = Inv->GetOwner()->FindComponentByClass<USurvivalComponent>())
		{
			S->Hunger = Save->Hunger;
			S->Energy = Save->Energy;
			S->Warmth = Save->Warmth;
		}
	}
	if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
	{
		WS->SetTime(Save->Day, Save->Hour);
		WS->SetWeather(Save->Weather);
		WS->RestoreFlags(Save->Flags);
		if (Save->bHasObjectiveState)
		{
			WS->SetCurrentObjectiveId(Save->CurrentObjectiveId);
		}
	}

	for (TActorIterator<AInteractableActor> It(World); It; ++It)
	{
		if (Save->ConsumedActors.Contains(It->GetFName()))
		{
            It->MarkConsumed();
        }
        else if (auto* Item = Cast<AItemPickupActor>(*It); Item && Item->InitialIndoorCount > 0)
        {
            const int32* Left = Save->IndoorRemaining.Find(Item->GetFName());
            Item->Count = LBFirstDay::RestoreStock(Item->InitialIndoorCount, Left);
            Item->bConsumed = Item->Count == 0;
            Item->bInteractionEnabled = !Item->bConsumed;
            Item->SetActorHiddenInGame(Item->bConsumed);
            Item->SetActorEnableCollision(!Item->bConsumed);
        }
		if (ARepairableActor* Repairable = Cast<ARepairableActor>(*It))
		{
			if (Save->RepairedActors.Contains(It->GetFName()))
			{
				Repairable->SetRepaired(true);
			}
		}
	}
    if (Save->bHasConstructionFarmingState)
    {
        TMap<FGuid, ALBBuiltStructure*> Existing;
        TArray<ALBBuiltStructure*> Stale;
        for (TActorIterator<ALBBuiltStructure> It(World); It; ++It)
        {
            if (!It->ActorHasTag(TEXT("LB_PlayerBuilt"))) continue;
            if (!It->StableId.IsValid() || Existing.Contains(It->StableId)) Stale.Add(*It);
            else Existing.Add(It->StableId,*It);
        }
        TSet<FGuid> Restored;
        for (const FLBBuiltStructureState& State : Save->BuiltStructures)
        {
            if (!State.StableId.IsValid() || Restored.Contains(State.StableId) || State.Transform.ContainsNaN()) continue;
            UClass* Class=State.StructureClass.TryLoadClass<ALBBuiltStructure>();
            if (!Class || Class->HasAnyClassFlags(CLASS_Abstract))
            {
                UE_LOG(LogTemp, Warning, TEXT("Saved structure class unavailable"));
                continue;
            }
            ALBBuiltStructure* Built=Existing.FindRef(State.StableId);
            if (Built && Built->GetClass()!=Class)
            {
                Stale.Add(Built);
                Built=nullptr;
            }
            if (!Built)
            {
                FActorSpawnParameters Params;
                Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
                Built=World->SpawnActor<ALBBuiltStructure>(Class,State.Transform,Params);
            }
            if (!Built) continue;
            Built->StableId=State.StableId;
            Built->Tags.AddUnique(TEXT("LB_PlayerBuilt"));
            Built->SetActorTransform(State.Transform);
            Restored.Add(State.StableId);
        }
        for (const auto& Pair : Existing)
            if (!Restored.Contains(Pair.Key)) Stale.AddUnique(Pair.Value);
        for (ALBBuiltStructure* Built : Stale)
            if (IsValid(Built)) Built->Destroy();

        TMap<FGuid, ALBCropPlot*> Plots;
        for (TActorIterator<ALBCropPlot> It(World); It; ++It)
        {
            if (!It->StableId.IsValid() || Plots.Contains(It->StableId))
            {
                UE_LOG(LogTemp, Warning, TEXT("Invalid or duplicate crop GUID: %s"), *It->GetName());
                continue;
            }
            Plots.Add(It->StableId,*It);
            It->RestoreCropState(false,0.f,0.f);
        }
        for (const FLBCropPlotState& State : Save->CropPlots)
        {
            if (ALBCropPlot* Plot=Plots.FindRef(State.StableId))
                Plot->RestoreCropState(State.bPlanted,State.Growth,State.Moisture);
            else UE_LOG(LogTemp, Warning, TEXT("Saved crop plot missing: %s"), *State.StableId.ToString());
        }
    }
    UE_LOG(LogTemp, Display, TEXT("[LB Loaded] version=%d seed=%u day=%d items=%d locker=%d"), Save->Version, RunLayout.Seed, Save->Day, Save->Inventory.Num(), HomeLocker.Num());
    return true;
}

void ULBInteractionSubsystem::ResetProgress()
{
	// A single key press must never erase a run. Use the menu's existing confirmation.
    if (!IsMenuOpen()) ToggleMenu();
    AddMessage(TEXT("처음부터 시작하려면 메뉴에서 ‘처음부터’를 두 번 선택하세요."));
}

// ───────────────────────── UI 데이터 ─────────────────────────

bool ULBInteractionSubsystem::GetMessageLine(int32 Index, FString& OutText, float& OutAlpha) const
{
	const double Now = FPlatformTime::Seconds();
	TArray<const FHudMessage*, TInlineAllocator<8>> Live;
	for (const FHudMessage& M : Messages)
	{
		if (Now - M.Time <= MessageLifetime)
		{
			Live.Add(&M);
		}
	}
	if (!Live.IsValidIndex(Index))
	{
		return false;
	}
	const FHudMessage* M = Live[Index];
	OutText = M->Text;
	OutAlpha = FMath::Clamp(static_cast<float>((MessageLifetime - (Now - M->Time)) / 1.5), 0.f, 1.f);
	return true;
}

bool ULBInteractionSubsystem::GetSkillInfo(int32 Index, FText& OutName, FText& OutStage, float& OutProgress, FText& OutDetail) const
{
	const USkillComponent* Skills = PlayerSkills.Get();
	if (!Skills)
	{
		return false;
	}
	return Skills->DescribeSkill(Index, OutName, OutStage, OutProgress, OutDetail);
}

bool ULBInteractionSubsystem::GetInventorySlot(int32 Index, FText& OutName, int32& OutCount, FLinearColor& OutColor) const
{
	const UInventoryComponent* Inv = PlayerInventory.Get();
	if (!Inv)
	{
		return false;
	}
	const TArray<FInventoryEntry> Entries = Inv->GetEntries();
	if (!Entries.IsValidIndex(Index))
	{
		return false;
	}
	const FInventoryEntry& E = Entries[Index];
	OutCount = E.Count;

	FItemRow Row;
	EItemCategory Cat = EItemCategory::Misc;
	if (ULBDataLibrary::GetItem(E.ItemId, Row))
	{
		OutName = Row.DisplayName;
		Cat = Row.Category;
	}
	else
	{
		OutName = FText::FromName(E.ItemId);
	}

	switch (Cat)
	{
	case EItemCategory::Tool:     OutColor = FLinearColor(0.35f, 0.55f, 0.80f); break;
	case EItemCategory::Part:     OutColor = FLinearColor(0.55f, 0.55f, 0.58f); break;
	case EItemCategory::Material: OutColor = FLinearColor(0.65f, 0.50f, 0.32f); break;
	case EItemCategory::Food:     OutColor = FLinearColor(0.45f, 0.70f, 0.35f); break;
	case EItemCategory::Medicine: OutColor = FLinearColor(0.85f, 0.35f, 0.35f); break;
	default:                      OutColor = FLinearColor(0.5f, 0.5f, 0.5f); break;
	}
	return true;
}

int32 ULBInteractionSubsystem::GetInventoryUsed() const
{
	const UInventoryComponent* Inv = PlayerInventory.Get();
	return Inv ? Inv->GetEntries().Num() : 0;
}

int32 ULBInteractionSubsystem::GetInventoryMax() const
{
	const UInventoryComponent* Inv = PlayerInventory.Get();
	return Inv ? Inv->MaxSlots : 12;
}

bool ULBInteractionSubsystem::GetSurvivalValues(float& OutHunger, float& OutEnergy, float& OutWarmth, int32& OutPenalty) const
{
	const UInventoryComponent* Inv = PlayerInventory.Get();
	const USurvivalComponent* S = Inv ? Inv->GetOwner()->FindComponentByClass<USurvivalComponent>() : nullptr;
	if (!S)
	{
		return false;
	}
	OutHunger = S->Hunger;
	OutEnergy = S->Energy;
	OutWarmth = S->Warmth;
	OutPenalty = S->GetDifficultyPenalty();
	return true;
}

// ───────────────────────── 일시정지 메뉴 ─────────────────────────

void ULBInteractionSubsystem::ToggleMap()
{
    UWorld* W = GetWorld();
    UGameViewportClient* Viewport = W ? W->GetGameViewport() : nullptr;
    APlayerController* PC = W ? W->GetFirstPlayerController() : nullptr;
    if (ExpandedMap.IsValid())
    {
        if (Viewport) Viewport->RemoveViewportWidgetContent(ExpandedMap.ToSharedRef());
        ExpandedMap.Reset();
        if (PC)
        {
            PC->SetInputMode(FInputModeGameOnly());
            PC->bShowMouseCursor = false;
        }
        return;
    }
    if (!PC || !Viewport || !HasBongdamMap() || IsMenuOpen() || bShowSkills || PC->bShowMouseCursor) return;
    ExpandedMap = SNew(SLBMinimap).Source(TWeakObjectPtr<ULBInteractionSubsystem>(this)).Expanded(true);
    Viewport->AddViewportWidgetContent(ExpandedMap.ToSharedRef(), 40);
    FInputModeUIOnly Mode;
    Mode.SetWidgetToFocus(ExpandedMap);
    Mode.SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);
    PC->SetInputMode(Mode);
    PC->bShowMouseCursor = true;
}
void ULBInteractionSubsystem::ZoomIn()
{
    if (!IsMenuOpen() && !bShowSkills) Zoom = FMath::Min(32, Zoom * 2);
}
void ULBInteractionSubsystem::ZoomOut()
{
    if (!IsMenuOpen() && !bShowSkills) Zoom = FMath::Max(1, Zoom / 2);
}

void ULBInteractionSubsystem::ToggleMenu()
{
    if (LockerWidget.IsValid()) { CloseLocker(); return; }
    if (HomeDialog.IsValid()) { ResolveHomeDialog(false); return; }
    if (IsMapExpanded()) { ToggleMap(); return; }
	if (IsMenuOpen())
	{
		CloseMenu();
	}
	else
	{
		OpenMenu();
	}
}

void ULBInteractionSubsystem::OpenMenu()
{
	UWorld* World = GetWorld();
	UGameViewportClient* Viewport = World ? World->GetGameViewport() : nullptr;
	APlayerController* PC = World ? World->GetFirstPlayerController() : nullptr;
	if (!Viewport || !PC || IsMenuOpen())
	{
		return;
	}

	TSharedRef<SLBPauseMenu> Menu = SNew(SLBPauseMenu).Owner(TWeakObjectPtr<ULBInteractionSubsystem>(this));
	MenuWidget = Menu;
	MenuController = PC;
	Viewport->AddViewportWidgetContent(Menu, 50);

	FInputModeUIOnly Mode;
	Mode.SetWidgetToFocus(Menu);
	Mode.SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);
	PC->SetInputMode(Mode);
	PC->bShowMouseCursor = true;
	PC->SetPause(true);
}

void ULBInteractionSubsystem::CloseMenu()
{
	if (!MenuWidget.IsValid())
	{
		return;
	}
	UWorld* World = GetWorld();
	if (UGameViewportClient* Viewport = World ? World->GetGameViewport() : nullptr)
	{
		Viewport->RemoveViewportWidgetContent(MenuWidget.ToSharedRef());
	}
	ExitGuard.failed = false;
    MenuWidget.Reset();

	if (APlayerController* PC = MenuController.Get())
	{
		PC->SetPause(false);
		PC->SetInputMode(FInputModeGameOnly());
		PC->bShowMouseCursor = false;
	}
	MenuController.Reset();
}

void ULBInteractionSubsystem::MenuSave()
{
    if (!TrySaveProgress()) { CloseMenu(); return; }
	AddMessage(TEXT("오늘 있었던 일을 공책에 적어 두었다. (저장됨)"));
	CloseMenu();
}

void ULBInteractionSubsystem::MenuRestart()
{
	UWorld* World = GetWorld();
	CloseMenu();
	if (bRestartPending || !World) return;
    if (!bLoadedOnce || bSlotReadFailed || !DeleteMapProgress(World, SaveSlotName))
    {
        AddMessage(TEXT("새 게임 중단 · 보호된 저장 파일 또는 백업·삭제 오류입니다."));
        return;
    }
    // A queued autosave on the outgoing world must not resurrect this run.
    bRestartPending = true;
    UGameplayStatics::OpenLevel(World, FName(*UGameplayStatics::GetCurrentLevelName(World)));
}

void ULBInteractionSubsystem::MenuQuit()
{
	UWorld* World = GetWorld();
	APlayerController* PC = World ? World->GetFirstPlayerController() : nullptr;
    if (!PC) return;
    if (!ExitGuard.Allow(false, TrySaveProgress())) return;
    FinishQuit();
}

void ULBInteractionSubsystem::MenuDiscardAndQuit()
{
    if (IsMenuOpen() && ExitGuard.Allow(true, false)) FinishQuit();
}

void ULBInteractionSubsystem::FinishQuit()
{
    UWorld* World = GetWorld();
    APlayerController* PC = World ? World->GetFirstPlayerController() : nullptr;
    if (!PC) return;
    bQuitPending = true;
    CloseMenu();
    UKismetSystemLibrary::QuitGame(World, PC, EQuitPreference::Quit, false);
}

// [피티] P3 · A single locker follows the selected entrance. Never copy it between rooms.
ALBInterior* ULBInteractionSubsystem::CurrentRoom() const
{
    if (!HasBongdamMap() || !PlayerInventory.IsValid() || IsMapExpanded() || IsMenuOpen() || bShowSkills)
        return nullptr;
    const auto* Pawn = Cast<APawn>(PlayerInventory->GetOwner());
    if (!Pawn || !Pawn->IsLocallyControlled()) return nullptr;
    if (auto* WS = ULBWorldStateSubsystem::Get(this); WS && WS->IsLetterVisible()) return nullptr;
    for (const auto& Weak : HomeRooms)
        if (auto* Room = Weak.Get(); Room && Room->ContainsPawn(Pawn)) return Room;
    return nullptr;
}

void ULBInteractionSubsystem::ApplyHome(int32 Way)
{
    CloseLocker();
    ResolveHomeDialog(false);
    HomeRooms.Reset();
    ALBInterior* Choice = nullptr;
    ALBInterior* Fallback = nullptr;
    for (TActorIterator<ALBInterior> It(GetWorld()); It; ++It)
    {
        HomeRooms.Add(*It);
        if (It->WayId == Way) Choice = *It;
        if (!Fallback || It->WayId == 1230233406) Fallback = *It;
    }
    if (!Choice) Choice = Fallback;
    if (!Choice) return;
    if (Way && Way != Choice->WayId)
        AddMessage(TEXT("저장된 거점을 찾지 못해 창고를 이전했습니다 · ") + Choice->Title);
    HomeWay = Choice->WayId;
    for (const auto& Weak : HomeRooms)
    {
        auto* Room = Weak.Get();
        if (!Room) continue;
        if (Room->bHome && Destination.IsSet() &&
            Destination.GetValue().Equals(FVector2D(Room->GetActorLocation()), 1.))
            Destination = FVector2D(Choice->GetActorLocation());
        Room->SetHome(Room == Choice);
    }
}

FString ULBInteractionSubsystem::HomePanel() const
{
    if (HomeDialog.IsValid() || LockerWidget.IsValid()) return {};
    const auto* Room = CurrentRoom();
    if (!Room) return {};
    if (!Room->bHome) return Room->Title + TEXT("   P 메뉴에서 거점 이전 · B 귀환");
    return Room->Title + TEXT("   파란 창고 E · 주황 조리대 E · 녹색 매트 E");
}

void ULBInteractionSubsystem::RequestReturn()
{
    if (!LockerWidget.IsValid()) OpenHomeDialog(false);
}
