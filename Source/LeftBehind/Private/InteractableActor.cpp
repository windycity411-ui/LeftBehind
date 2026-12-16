// LeftBehind - 상호작용 가능한 액터의 기본 클래스

#include "InteractableActor.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/Engine.h"
#include "LBInteractionSubsystem.h"
#include "Engine/StaticMesh.h"
#include "UObject/ConstructorHelpers.h"

AInteractableActor::AInteractableActor()
{
	PrimaryActorTick.bCanEverTick = false;
	bReplicates = true; // 멀티 확장 대비

	Mesh = CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Mesh"));
	SetRootComponent(Mesh);
	Mesh->SetCollisionResponseToChannel(ECC_Visibility, ECR_Block);

	// 배치 즉시 보이도록 기본 모양 지정 (블루프린트에서 교체 가능)
	static ConstructorHelpers::FObjectFinder<UStaticMesh> DefaultMesh(TEXT("/Game/LevelPrototyping/Meshes/SM_ChamferCube.SM_ChamferCube"));
	if (DefaultMesh.Succeeded())
	{
		Mesh->SetStaticMesh(DefaultMesh.Object);
		Mesh->SetRelativeScale3D(FVector(0.5f));
	}
}

void AInteractableActor::Interact_Implementation(AActor* InstigatorActor)
{
	{
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[상호작용] %s"), *InteractionText.ToString()));
	}

	BP_OnInteracted(InstigatorActor);

	if (bSingleUse)
	{
		bInteractionEnabled = false;
	}
}

FText AInteractableActor::GetInteractionText_Implementation() const
{
	return InteractionText;
}

bool AInteractableActor::CanInteract_Implementation(AActor* InstigatorActor) const
{
	return bInteractionEnabled;
}

void AInteractableActor::MarkConsumed()
{
	bConsumed = true;
	bInteractionEnabled = false;
	SetActorHiddenInGame(true);
	SetActorEnableCollision(false);
}
