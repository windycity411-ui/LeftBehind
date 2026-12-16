// LeftBehind - 탈것 탑승 컴포넌트

#include "MountComponent.h"
#include "BicycleActor.h"
#include "GameFramework/Character.h"
#include "GameFramework/CharacterMovementComponent.h"

UMountComponent::UMountComponent()
{
	PrimaryComponentTick.bCanEverTick = false;
	SetIsReplicatedByDefault(true);
}

bool UMountComponent::MountBicycle(ABicycleActor* Bicycle)
{
	ACharacter* Character = Cast<ACharacter>(GetOwner());
	if (!Bicycle || !Character || IsMounted() || Bicycle->IsRidden())
	{
		return false;
	}

	UCharacterMovementComponent* Move = Character->GetCharacterMovement();
	OriginalWalkSpeed = Move->MaxWalkSpeed;
	Move->MaxWalkSpeed = OriginalWalkSpeed * Bicycle->SpeedMultiplier;

	CurrentBicycle = Bicycle;
	Bicycle->OnMounted(Character);
	return true;
}

bool UMountComponent::Dismount()
{
	ACharacter* Character = Cast<ACharacter>(GetOwner());
	ABicycleActor* Bicycle = CurrentBicycle.Get();
	if (!Character || !Bicycle)
	{
		return false;
	}

	Character->GetCharacterMovement()->MaxWalkSpeed = OriginalWalkSpeed;

	// 캐릭터 오른쪽 옆 바닥에 내려놓음
	const FVector Drop = Character->GetActorLocation()
		+ Character->GetActorRightVector() * 90.f
		- FVector(0.f, 0.f, Character->GetSimpleCollisionHalfHeight() - 35.f);
	Bicycle->OnDismounted(Drop);

	CurrentBicycle.Reset();
	return true;
}
