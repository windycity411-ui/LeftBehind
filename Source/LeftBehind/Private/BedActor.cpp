// LeftBehind - 잠자리

#include "BedActor.h"
#include "LBFirstDay.h"
#include "SurvivalComponent.h"
#include "LBWorldStateSubsystem.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"

ABedActor::ABedActor()
{
	Mesh->SetRelativeScale3D(FVector(2.f, 1.f, 0.45f));
}

FText ABedActor::GetInteractionText_Implementation() const
{
    if (ActorHasTag(TEXT("LB_HomeCot")))
        return FText::FromString(TEXT("202동 · 밤에 아침 7시까지 자기"));
    return NSLOCTEXT("LeftBehind", "Sleep", "눈 붙이기");
}

void ABedActor::Interact_Implementation(AActor* InstigatorActor)
{
	ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this);
	USurvivalComponent* Survival = InstigatorActor ? InstigatorActor->FindComponentByClass<USurvivalComponent>() : nullptr;
	if (!WS || !Survival)
	{
		return;
	}

    if (ActorHasTag(TEXT("LB_HomeCot")))
    {
        if (!WS->IsNight())
        {
            ULBInteractionSubsystem::PushMessage(this,TEXT("19시부터 다음 날 6시 전까지 잘 수 있습니다."));
            return;
        }
        const float Rest = LBFirstDay::UntilMorning(WS->GetHour());
        WS->AdvanceHours(Rest);
        Survival->Sleep(Rest);
        ULBInteractionSubsystem::PushMessage(this,FString::Printf(
            TEXT("%d일째 아침 · 기력 회복 · 포만감 %.0f · M → J 상가 찾기"),
            WS->GetDay(),Survival->Hunger));
        ULBInteractionSubsystem::NotifyProgressChanged(this);
        BP_OnInteracted(InstigatorActor);
        return;
    }

    if (!WS->IsNight() && Survival->Energy > 60.f)
	{
		ULBInteractionSubsystem::PushMessage(this, TEXT("아직 잠이 오지 않는다."));
		return;
	}

	float Hours = WakeHour - WS->GetHour();
	if (Hours <= 0.f)
	{
		Hours += 24.f;
	}
	Hours = FMath::Min(Hours, 10.f);

	WS->AdvanceHours(Hours);
	Survival->Sleep(Hours);
	ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("눈을 감았다. 꿈에 엄마가 나왔다... (%.0f시간 잠)"), Hours));
	BP_OnInteracted(InstigatorActor);
	ULBInteractionSubsystem::NotifyProgressChanged(this);
}
