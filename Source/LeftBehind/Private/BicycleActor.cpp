// LeftBehind - 자전거

#include "BicycleActor.h"
#include "MountComponent.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"

ABicycleActor::ABicycleActor()
{
	ObjectName = NSLOCTEXT("LeftBehind", "BrokenBike", "고장 난 자전거");
	RequiredSkill = TEXT("BikeRepair");
	Difficulty = 3;
}

bool ABicycleActor::CanInteract_Implementation(AActor* InstigatorActor) const
{
	return bInteractionEnabled && !Rider.IsValid();
}

FText ABicycleActor::GetInteractionText_Implementation() const
{
	if (bRepaired)
	{
		return NSLOCTEXT("LeftBehind", "RideBike", "자전거 타기");
	}
	return Super::GetInteractionText_Implementation();
}

void ABicycleActor::SetRepaired(bool bInRepaired)
{
	Super::SetRepaired(bInRepaired);
	if (bInRepaired)
	{
		ObjectName = NSLOCTEXT("LeftBehind", "FixedBike", "자전거");
	}
}

void ABicycleActor::Interact_Implementation(AActor* InstigatorActor)
{
	if (!bRepaired)
	{
		TryRepair(InstigatorActor);
		return;
	}

	if (UMountComponent* Mount = InstigatorActor ? InstigatorActor->FindComponentByClass<UMountComponent>() : nullptr)
	{
		Mount->MountBicycle(this);
	}
}

void ABicycleActor::OnMounted(AActor* InRider)
{
	Rider = InRider;
	SetActorEnableCollision(false);
	AttachToActor(InRider, FAttachmentTransformRules::KeepWorldTransform);
	SetActorRelativeLocation(RideOffset);
	SetActorRelativeRotation(FRotator::ZeroRotator);
	ULBInteractionSubsystem::PushMessage(this, TEXT("페달을 밟았다. 바람이 얼굴에 닿는다. (빈 곳에서 E: 내리기)"));
}

void ABicycleActor::OnDismounted(const FVector& DropLocation)
{
	DetachFromActor(FDetachmentTransformRules::KeepWorldTransform);
	SetActorLocation(DropLocation);
	SetActorEnableCollision(true);
	Rider.Reset();
}
