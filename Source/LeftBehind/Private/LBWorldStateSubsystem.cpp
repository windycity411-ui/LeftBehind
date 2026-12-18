// LeftBehind - 세계 상태 서브시스템

#include "LBWorldStateSubsystem.h"
#include "LBInteractionSubsystem.h"
#include "LBDataLibrary.h"
#include "SkillComponent.h"
#include "InventoryComponent.h"
#include "SurvivalComponent.h"
#include "GeneratorActor.h"
#include "CampfireActor.h"
#include "ZoneVolume.h"
#include "Engine/World.h"
#include "Engine/DirectionalLight.h"
#include "Components/DirectionalLightComponent.h"
#include "Components/LightComponent.h"
#include "EngineUtils.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/Pawn.h"
#include "HAL/PlatformTime.h"

ULBWorldStateSubsystem* ULBWorldStateSubsystem::Get(const UObject* WorldContext)
{
	const UWorld* World = WorldContext ? WorldContext->GetWorld() : nullptr;
	return World ? World->GetSubsystem<ULBWorldStateSubsystem>() : nullptr;
}

bool ULBWorldStateSubsystem::ShouldCreateSubsystem(UObject* Outer) const
{
	const UWorld* World = Cast<UWorld>(Outer);
	return World && (World->WorldType == EWorldType::Game || World->WorldType == EWorldType::PIE);
}

void ULBWorldStateSubsystem::OnWorldBeginPlay(UWorld& InWorld)
{
	Super::OnWorldBeginPlay(InWorld);

	for (TActorIterator<ADirectionalLight> It(&InWorld); It; ++It)
	{
		Sun = *It;
		if (InWorld.GetMapName().EndsWith(TEXT("LB_Bongdam_Blockout")) && It->ActorHasTag(TEXT("LB_OSM_GENERATED")))
		{
			// Keep the saved blockout unchanged. The sun owns this runtime-only light.
			auto* Moon = NewObject<UDirectionalLightComponent>(*It, NAME_None, RF_Transient);
			Moon->SetMobility(EComponentMobility::Movable);
			Moon->SetCastShadows(false);
			Moon->SetForwardShadingPriority(1);
			Moon->SetAtmosphereSunLight(true);
			Moon->SetAtmosphereSunLightIndex(1);
			Moon->SetLightColor(FLinearColor(0.34f, 0.56f, 1.f));
			Moon->SetIntensity(0.f);
			Moon->SetWorldRotation(FRotator(-52.f, -125.f, 0.f));
			Moon->RegisterComponent();
			Moonlight = Moon;
		}
		break;
	}
	UpdateSun();
}

APawn* ULBWorldStateSubsystem::GetPlayerPawn() const
{
	const UWorld* World = GetWorld();
	const APlayerController* PC = World ? World->GetFirstPlayerController() : nullptr;
	return PC ? PC->GetPawn() : nullptr;
}

void ULBWorldStateSubsystem::Tick(float DeltaTime)
{
	Super::Tick(DeltaTime);

	const UWorld* World = GetWorld();
	if (!World || !World->HasBegunPlay() || World->IsPaused())
	{
		return;
	}

	const bool bWasNight = IsNight();
	AdvanceHours(DeltaTime * GameMinutesPerSecond / 60.f);

	if (!bWasNight && IsNight())
	{
		ULBInteractionSubsystem::PushMessage(this, TEXT("해가 졌다. 밤에는 춥고 위험하다. 불 곁이나 실내로 가자."));
	}
	else if (bWasNight && !IsNight())
	{
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("%d일째 아침이 밝았다."), Day));
	}

	ObjectiveTimer += DeltaTime;
	if (ObjectiveTimer >= 0.5f)
	{
		ObjectiveTimer = 0.f;
		EvaluateObjective();
	}
}

void ULBWorldStateSubsystem::AdvanceHours(float Hours)
{
	Hour += Hours;
	while (Hour >= 24.f)
	{
		Hour -= 24.f;
		Day++;
		NextWeatherHour = FMath::Max(0.f, NextWeatherHour - 24.f);
	}
	if (Hour >= NextWeatherHour)
	{
		UpdateWeather();
	}
	UpdateSun();
}

void ULBWorldStateSubsystem::UpdateSun()
{
	if (UDirectionalLightComponent* Moon = Moonlight.Get())
	{
		// Fade in before the sun reaches the horizon, fade out after dawn.
		const float Night = FMath::SmoothStep(4.75f, 6.f, FMath::Abs(Hour - 12.f));
		Moon->SetIntensity(0.055f * Night);
	}
	if (ADirectionalLight* Light = Sun.Get())
	{
		// 6시 지평선(0) → 12시 머리 위(-90) → 18시 반대편 지평선(-180), 밤에는 지평선 아래
		const float Pitch = -((Hour - 6.f) / 12.f) * 180.f;
		Light->SetActorRotation(FRotator(Pitch, 35.f, 0.f));
	}
}

void ULBWorldStateSubsystem::UpdateWeather()
{
	const ELBWeather Old = Weather;
	const float Roll = FMath::FRand();
	Weather = Roll < 0.5f ? ELBWeather::Clear : Roll < 0.75f ? ELBWeather::Cloudy : Roll < 0.92f ? ELBWeather::Rain : ELBWeather::Cold;
	NextWeatherHour = Hour + FMath::FRandRange(3.f, 6.f);

	if (Weather != Old)
	{
		switch (Weather)
		{
		case ELBWeather::Rain: ULBInteractionSubsystem::PushMessage(this, TEXT("빗방울이 떨어지기 시작했다. 젖으면 체온이 빨리 떨어진다.")); break;
		case ELBWeather::Cold: ULBInteractionSubsystem::PushMessage(this, TEXT("갑자기 찬바람이 분다. 손끝이 시리다.")); break;
		case ELBWeather::Clear: ULBInteractionSubsystem::PushMessage(this, TEXT("구름이 걷혔다.")); break;
		default: break;
		}
	}
}

void ULBWorldStateSubsystem::AddFlag(FName Flag)
{
	if (!Flag.IsNone() && !Flags.Contains(Flag))
	{
		Flags.Add(Flag);
		ULBInteractionSubsystem::NotifyProgressChanged(this);
	}
}

void ULBWorldStateSubsystem::EvaluateObjective()
{
	if (!bObjectiveInitialized)
	{
		bObjectiveInitialized = true;
		CurrentObjectiveId = GetDefault<ULBGameSettings>()->FirstObjectiveId;
	}

	FObjectiveRow Row;
	if (CurrentObjectiveId.IsNone() || !ULBDataLibrary::GetObjective(CurrentObjectiveId, Row))
	{
		return;
	}

	APawn* Pawn = GetPlayerPawn();
	bool bDone = false;
	switch (Row.Type)
	{
	case EObjectiveType::Flag:
		bDone = HasFlag(Row.TargetId);
		break;
	case EObjectiveType::SkillStage:
		if (const USkillComponent* Skills = Pawn ? Pawn->FindComponentByClass<USkillComponent>() : nullptr)
		{
			bDone = static_cast<int32>(Skills->GetStage(Row.TargetId)) >= Row.TargetAmount;
		}
		break;
	case EObjectiveType::HaveItem:
		if (const UInventoryComponent* Inv = Pawn ? Pawn->FindComponentByClass<UInventoryComponent>() : nullptr)
		{
			bDone = Inv->GetCount(Row.TargetId) >= Row.TargetAmount;
		}
		break;
	}

	if (!bDone)
	{
		return;
	}

	ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[목표 달성] %s"), *Row.Title.ToString()));

	if (!Row.RewardItemId.IsNone() && Row.RewardCount > 0)
	{
		if (UInventoryComponent* Inv = Pawn ? Pawn->FindComponentByClass<UInventoryComponent>() : nullptr)
		{
			if (Inv->AddItem(Row.RewardItemId, Row.RewardCount) > 0)
			{
				ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[획득] %s x%d"),
					*ULBDataLibrary::GetItemName(Row.RewardItemId).ToString(), Row.RewardCount));
			}
		}
	}

	Flags.Add(FName(*FString::Printf(TEXT("Objective.%s"), *CurrentObjectiveId.ToString())));
	CurrentObjectiveId = Row.NextId;

	FObjectiveRow Next;
	if (ULBDataLibrary::GetObjective(CurrentObjectiveId, Next))
	{
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[새 목표] %s"), *Next.Title.ToString()));
	}
	else
	{
		CurrentObjectiveId = NAME_None;
		ULBInteractionSubsystem::PushMessage(this, TEXT("지금 할 수 있는 일은 다 했다. 내일은 더 멀리 가 보자."));
	}
	ULBInteractionSubsystem::NotifyProgressChanged(this);
}

FText ULBWorldStateSubsystem::GetObjectiveText() const
{
	FObjectiveRow Row;
	if (CurrentObjectiveId.IsNone() || !ULBDataLibrary::GetObjective(CurrentObjectiveId, Row))
	{
		return FText::GetEmpty();
	}
	return FText::Format(NSLOCTEXT("LeftBehind", "ObjFmt", "목표 · {0}\n{1}"), Row.Title, Row.Description);
}

void ULBWorldStateSubsystem::RegisterGenerator(AGeneratorActor* Generator)
{
	Generators.AddUnique(Generator);
}

void ULBWorldStateSubsystem::RegisterCampfire(ACampfireActor* Campfire)
{
	Campfires.AddUnique(Campfire);
}

AZoneVolume* ULBWorldStateSubsystem::GetCurrentZone() const
{
	return CurrentZone.Get();
}

bool ULBWorldStateSubsystem::IsLocationPowered(const FVector& Location) const
{
	for (const TWeakObjectPtr<AGeneratorActor>& G : Generators)
	{
		if (G.IsValid() && G->IsPowering() &&
			FVector::DistSquared(G->GetActorLocation(), Location) <= FMath::Square(G->PowerRadius))
		{
			return true;
		}
	}
	return false;
}

bool ULBWorldStateSubsystem::IsNearCampfire(const FVector& Location) const
{
	for (const TWeakObjectPtr<ACampfireActor>& C : Campfires)
	{
		if (C.IsValid() && FVector::DistSquared(C->GetActorLocation(), Location) <= FMath::Square(C->WarmthRadius))
		{
			return true;
		}
	}
	return false;
}

void ULBWorldStateSubsystem::EnterZone(AZoneVolume* Zone, APawn* Pawn)
{
	if (!Zone || Pawn != GetPlayerPawn())
	{
		return;
	}
	CurrentZone = Zone;

	const FName Flag(*FString::Printf(TEXT("Zone.%s"), *Zone->ZoneId.ToString()));
	if (!HasFlag(Flag))
	{
		AddFlag(Flag);
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[새 구역] %s — %s"),
			*Zone->ZoneName.ToString(), *Zone->Description.ToString()));
	}
}

void ULBWorldStateSubsystem::LeaveZone(AZoneVolume* Zone, APawn* Pawn)
{
	if (CurrentZone.Get() == Zone && Pawn == GetPlayerPawn())
	{
		CurrentZone.Reset();
	}
}

bool ULBWorldStateSubsystem::IsSheltered() const
{
	const AZoneVolume* Zone = CurrentZone.Get();
	return Zone && Zone->bIndoor;
}

FText ULBWorldStateSubsystem::GetTimeLine() const
{
	const int32 H = FMath::FloorToInt(Hour);
	const int32 M = FMath::FloorToInt((Hour - H) * 60.f);
	return FText::FromString(FString::Printf(TEXT("%d일째   %02d:%02d   %s"), Day, H, M, *UEnum::GetDisplayValueAsText(Weather).ToString()));
}

FText ULBWorldStateSubsystem::GetZoneName() const
{
	const AZoneVolume* Zone = CurrentZone.Get();
	return Zone ? Zone->ZoneName : NSLOCTEXT("LeftBehind", "NoZone", "이름 없는 길");
}

bool ULBWorldStateSubsystem::GetObjective(FText& OutTitle, FText& OutDesc) const
{
	FObjectiveRow Row;
	if (CurrentObjectiveId.IsNone() || !ULBDataLibrary::GetObjective(CurrentObjectiveId, Row))
	{
		return false;
	}
	OutTitle = Row.Title;
	OutDesc = Row.Description;
	return true;
}

FText ULBWorldStateSubsystem::GetStatusLine() const
{
	const int32 H = FMath::FloorToInt(Hour);
	const int32 M = FMath::FloorToInt((Hour - H) * 60.f);
	FString Line = FString::Printf(TEXT("%d일째  %02d:%02d  %s"), Day, H, M, *UEnum::GetDisplayValueAsText(Weather).ToString());

	if (const AZoneVolume* Zone = CurrentZone.Get())
	{
		Line += FString::Printf(TEXT("  ·  %s"), *Zone->ZoneName.ToString());
	}

	if (const APawn* Pawn = GetPlayerPawn())
	{
		if (const USurvivalComponent* S = Pawn->FindComponentByClass<USurvivalComponent>())
		{
			Line += FString::Printf(TEXT("\n배고픔 %d   피로 %d   체온 %d"),
				FMath::RoundToInt(S->Hunger), FMath::RoundToInt(S->Energy), FMath::RoundToInt(S->Warmth));
			const int32 Penalty = S->GetDifficultyPenalty();
			if (Penalty > 0)
			{
				Line += FString::Printf(TEXT("   (손이 둔함 +%d)"), Penalty);
			}
		}
	}
	return FText::FromString(Line);
}

void ULBWorldStateSubsystem::ShowLetter(const FText& Title, const FText& Body, float Seconds)
{
	LetterTitle = Title;
	LetterBody = Body;
	LetterUntil = FPlatformTime::Seconds() + Seconds;
}

bool ULBWorldStateSubsystem::IsLetterVisible() const
{
	return !LetterBody.IsEmpty() && FPlatformTime::Seconds() <= LetterUntil;
}

FText ULBWorldStateSubsystem::GetLetterText() const
{
	if (!IsLetterVisible())
	{
		return FText::GetEmpty();
	}
	return FText::Format(NSLOCTEXT("LeftBehind", "LetterFmt", "{0}\n\n{1}\n\n[E] 닫기"), LetterTitle, LetterBody);
}

void ULBWorldStateSubsystem::SetAreaPower(FName ZoneId, bool bOutage, bool bRestored)
{
    if (ZoneId.IsNone()) return;
    const FName Off(*FString::Printf(TEXT("Grid.Out.%s"), *ZoneId.ToString()));
    const FName Fixed(*FString::Printf(TEXT("Grid.Fixed.%s"), *ZoneId.ToString()));
    Flags.Remove(Off);
    Flags.Remove(Fixed);
    if (bRestored) Flags.Add(Fixed);
    else if (bOutage) Flags.Add(Off);
}

LBScene::Params ULBWorldStateSubsystem::SceneAt(FName ZoneId, const FVector& Position) const
{
    const bool Out = HasFlag(FName(*FString::Printf(TEXT("Grid.Out.%s"), *ZoneId.ToString())));
    const bool Fixed = HasFlag(FName(*FString::Printf(TEXT("Grid.Fixed.%s"), *ZoneId.ToString())));
    return LBScene::Evaluate(Day,Hour,Weather==ELBWeather::Cloudy,Weather==ELBWeather::Rain,
        Weather==ELBWeather::Cold,Out,Out && IsLocationPowered(Position),Fixed);
}
