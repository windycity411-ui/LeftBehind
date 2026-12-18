// LeftBehind - 생존 수치

#include "SurvivalComponent.h"
#include "LBFirstDay.h"
#include "Engine/World.h"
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
    const bool Bongdam = GetWorld()->GetMapName().EndsWith(TEXT("LB_Bongdam_Blockout"));
    const bool Moving = GetOwner()->GetVelocity().SizeSquared2D() > 100.0;
    const float Effort = Bongdam ? LBFirstDay::Effort(Moving) : 1.f;
    const float Previous = Hunger;
    Hunger = FMath::Clamp(Hunger - HungerPerHour * GameHours * Effort, 0.f, 100.f);
    Energy = FMath::Clamp(Energy - EnergyPerHour * GameHours * Effort, 0.f, 100.f);
    if (Bongdam && Previous >= 35.f && Hunger < 35.f)
        ULBInteractionSubsystem::PushMessage(this,TEXT("포만감 35 미만 · F 식사 · M → H 202동 안내"));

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

    if (Hunger >= 100.f && (Warmth >= 100.f || Best.WarmthValue <= 0))
    {
        ULBInteractionSubsystem::PushMessage(this,TEXT("이미 배가 부릅니다. 음식은 남겨 두었습니다."));
        return false;
    }
    if (!Inv->RemoveItem(BestId, 1)) return false;
    const float BeforeMeal = Hunger;
	Hunger = FMath::Clamp(Hunger + Best.FoodValue, 0.f, 100.f);
	Warmth = FMath::Clamp(Warmth + Best.WarmthValue, 0.f, 100.f);
	ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("%s 식사 · 포만감 %.0f → %.0f · 남은 수량 %d"),
        *Best.DisplayName.ToString(), BeforeMeal, Hunger, Inv->GetCount(BestId)));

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
