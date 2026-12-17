// LeftBehind - 플레이어 상호작용 컴포넌트

#include "InteractionComponent.h"
#include "Interactable.h"
#include "MountComponent.h"
#include "LBWorldStateSubsystem.h"
#include "LBInteractionSubsystem.h"
#include "GameFramework/Pawn.h"
#include "GameFramework/Controller.h"
#include "Engine/World.h"
#include "DrawDebugHelpers.h"

UInteractionComponent::UInteractionComponent()
{
	PrimaryComponentTick.bCanEverTick = true;
	PrimaryComponentTick.TickInterval = 0.05f; // 초당 20회면 충분함
}

void UInteractionComponent::TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction)
{
	Super::TickComponent(DeltaTime, TickType, ThisTickFunction);

	// 로컬 플레이어만 포커스를 계산함 (멀티 대비)
	const APawn* Pawn = Cast<APawn>(GetOwner());
	if (!Pawn || !Pawn->IsLocallyControlled())
	{
		return;
	}

	UpdateFocus();
}

bool UInteractionComponent::GetViewPoint(FVector& OutLocation, FRotator& OutRotation) const
{
	const APawn* Pawn = Cast<APawn>(GetOwner());
	if (!Pawn)
	{
		return false;
	}

	if (const AController* Controller = Pawn->GetController())
	{
		Controller->GetPlayerViewPoint(OutLocation, OutRotation);
		return true;
	}

	OutLocation = Pawn->GetPawnViewLocation();
	OutRotation = Pawn->GetViewRotation();
	return true;
}

void UInteractionComponent::UpdateFocus()
{
	FVector ViewLocation;
	FRotator ViewRotation;
	if (!GetViewPoint(ViewLocation, ViewRotation))
	{
		return;
	}

	AActor* Owner = GetOwner();

	// 3인칭 카메라는 캐릭터 뒤에 있으므로, 캐릭터 위치까지의 거리만큼 시작점을 앞으로 밀어줌
	const FVector Forward = ViewRotation.Vector();
	const float CameraToOwner = FVector::DotProduct(Owner->GetActorLocation() - ViewLocation, Forward);
	const FVector Start = ViewLocation + Forward * FMath::Max(CameraToOwner, 0.f);
	const FVector End = Start + Forward * InteractionDistance;

	FCollisionQueryParams Params(SCENE_QUERY_STAT(LeftBehindInteraction), false, Owner);

	TArray<FHitResult> Hits;
	GetWorld()->SweepMultiByChannel(Hits, Start, End, FQuat::Identity, ECC_Visibility,
		FCollisionShape::MakeSphere(TraceRadius), Params);

	AActor* NewFocus = nullptr;
	for (const FHitResult& Hit : Hits)
	{
		AActor* HitActor = Hit.GetActor();
		if (HitActor && HitActor->Implements<UInteractable>() &&
			IInteractable::Execute_CanInteract(HitActor, Owner))
		{
			NewFocus = HitActor;
			break; // 가장 가까운 대상
		}
	}

	if (bDrawDebug)
	{
		DrawDebugLine(GetWorld(), Start, End, NewFocus ? FColor::Green : FColor::Red, false, 0.06f);
	}

	if (NewFocus != FocusedActor.Get())
	{
		FocusedActor = NewFocus;
		const FText Text = NewFocus ? IInteractable::Execute_GetInteractionText(NewFocus) : FText::GetEmpty();
		OnFocusChanged.Broadcast(NewFocus, Text);
	}
}

void UInteractionComponent::TryInteract()
{
	// 편지·영상이 떠 있으면 E는 '닫기'
	if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
	{
		if (WS->IsLetterVisible())
		{
			WS->HideLetter();
			return;
		}
	}

    // Respect an explicit interaction prompt before the proximity-only locker.
    AActor* Target = FocusedActor.Get();
    if (!Target)
    {
        if (auto* Sub = GetWorld()->GetSubsystem<ULBInteractionSubsystem>(); Sub && Sub->TryOpenLocker(GetOwner()))
            return;
    }
	if (!Target || !Target->Implements<UInteractable>())
	{
		// 바라보는 대상이 없으면: 탈것에서 내리기
		if (UMountComponent* Mount = GetOwner()->FindComponentByClass<UMountComponent>())
		{
			Mount->Dismount();
		}
		return;
	}

	AActor* Owner = GetOwner();
	if (!IInteractable::Execute_CanInteract(Target, Owner))
	{
		return;
	}

	// TODO(멀티): 여기서 서버 RPC(Server_Interact)로 전환
    IInteractable::Execute_Interact(Target, Owner);
    // A partial pickup changes its quantity without changing the focused actor.
    if (IsValid(Target) && FocusedActor.Get() == Target)
    {
        if (IInteractable::Execute_CanInteract(Target, Owner))
            OnFocusChanged.Broadcast(Target, IInteractable::Execute_GetInteractionText(Target));
        else
        {
            FocusedActor.Reset();
            OnFocusChanged.Broadcast(nullptr, FText::GetEmpty());
        }
    }
}
