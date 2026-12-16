// LeftBehind - 생존 수치

#include "SurvivalComponent.h"
#include "InventoryComponent.h"
#include "LBDataLibrary.h"
#include "LBWorldStateSubsystem.h"
#include "LBInteractionSubsystem.h"
#include "GameFramework/Pawn.h"

USurvivalComponent::USurvivalComponent()
{
	PrimaryComponentTick.bCanEverTick = true;
	PrimaryComponentTick.TickInterval = 0.25f;
	SetIsReplicatedByDefault(true);
}

void USurvivalComponent::TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction)
{
	Super::TickComponent(DeltaTime, TickType, ThisTickFunction);

	const ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this);
	if (!WS)
	{
		return;
	}

	const float GameHours = DeltaTime * WS->GameMinutesPerSecond / 60.f;
	Hunger = FMath::Clamp(Hunger - HungerPerHour * GameHours, 0.f, 100.f);
	Energy = FMath::Clamp(Energy - EnergyPerHour * GameHours, 0.f, 100.f);

	// 체온: 환경에 따라 오르내림
	const FVector Loc = GetOwner()->GetActorLocation();
	float WarmthDelta = 0.f;
	if (WS->IsNearCampfire(Loc))
	{
		WarmthDelta = 30.f;
	}
	else
	{
		float Loss = 0.f;
		if (WS->IsNight()) Loss += 6.f;
		switch (WS->GetWeather())
		{
		case ELBWeather::Rain:   Loss += 8.f; break;
		case ELBWeather::Cold:   Loss += 10.f; break;
		case ELBWeather::Cloudy: Loss += 1.f; break;
		default: break;
		}
		if (WS->IsSheltered()) Loss *= 0.3f;
		WarmthDelta = Loss > 0.f ? -Loss : 8.f; // 따뜻한 낮에는 서서히 회복
	}
	Warmth = FMath::Clamp(Warmth + WarmthDelta * GameHours, 0.f, 100.f);

	// 경고 (가끔만)
	WarningCooldown -= DeltaTime;
	if (WarningCooldown <= 0.f)
	{
		if (Hunger < 15.f)
		{
			ULBInteractionSubsystem::PushMessage(this, TEXT("배가 고파 손이 떨린다. (F: 먹기)"));
			WarningCooldown = 45.f;
		}
		else if (Warmth < 20.f)
		{
			ULBInteractionSubsystem::PushMessage(this, TEXT("몸이 덜덜 떨린다. 불을 찾아야 한다."));
			WarningCooldown = 45.f;
		}
		else if (Energy < 15.f)
		{
			ULBInteractionSubsystem::PushMessage(this, TEXT("눈꺼풀이 무겁다. 어디서든 눈을 붙여야 한다."));
			WarningCooldown = 45.f;
		}
	}
}

int32 USurvivalComponent::GetDifficultyPenalty() const
{
	auto Score = [](float V) { return V < 10.f ? 2 : (V < 30.f ? 1 : 0); };
	return FMath::Min(Score(Hunger) + Score(Energy) + Score(Warmth), 3);
}

bool USurvivalComponent::EatBestFood()
{
	UInventoryComponent* Inv = GetOwner()->FindComponentByClass<UInventoryComponent>();
	if (!Inv)
	{
		return false;
	}

	FName BestId;
	FItemRow Best;
	for (const FInventoryEntry& E : Inv->GetEntries())
	{
		FItemRow Row;
		if (ULBDataLibrary::GetItem(E.ItemId, Row) && Row.FoodValue > Best.FoodValue)
		{
			Best = Row;
			BestId = E.ItemId;
		}
	}

	if (BestId.IsNone())
	{
		ULBInteractionSubsystem::PushMessage(this, TEXT("먹을 만한 게 없다. 생쌀을 씹을 수는 없다..."));
		return false;
	}

	Inv->RemoveItem(BestId, 1);
	Hunger = FMath::Clamp(Hunger + Best.FoodValue, 0.f, 100.f);
	Warmth = FMath::Clamp(Warmth + Best.WarmthValue, 0.f, 100.f);
	ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("%s을(를) 먹었다. (배고픔 +%d)"),
		*Best.DisplayName.ToString(), Best.FoodValue));

	if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
	{
		WS->AddFlag(FName(*FString::Printf(TEXT("Ate.%s"), *BestId.ToString())));
	}
	ULBInteractionSubsystem::NotifyProgressChanged(this);
	return true;
}

void USurvivalComponent::Sleep(float Hours)
{
	Energy = 100.f;
	Hunger = FMath::Clamp(Hunger - HungerPerHour * Hours * 0.6f, 0.f, 100.f);
}
