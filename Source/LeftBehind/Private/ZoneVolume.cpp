// LeftBehind - 구역 볼륨

#include "ZoneVolume.h"
#include "LBWorldStateSubsystem.h"
#include "Components/BoxComponent.h"
#include "GameFramework/Pawn.h"

AZoneVolume::AZoneVolume()
{
	PrimaryActorTick.bCanEverTick = false;

	Box = CreateDefaultSubobject<UBoxComponent>(TEXT("Box"));
	SetRootComponent(Box);
	Box->SetBoxExtent(FVector(1200.f, 1200.f, 500.f));
	Box->SetCollisionProfileName(TEXT("Trigger"));
	Box->SetGenerateOverlapEvents(true);
	Box->ShapeColor = FColor(80, 200, 255);

	Box->OnComponentBeginOverlap.AddDynamic(this, &AZoneVolume::OnBoxBegin);
	Box->OnComponentEndOverlap.AddDynamic(this, &AZoneVolume::OnBoxEnd);
}

void AZoneVolume::OnBoxBegin(UPrimitiveComponent* Comp, AActor* Other, UPrimitiveComponent* OtherComp, int32 BodyIndex, bool bFromSweep, const FHitResult& Hit)
{
	if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
	{
		WS->EnterZone(this, Cast<APawn>(Other));
	}
}

void AZoneVolume::OnBoxEnd(UPrimitiveComponent* Comp, AActor* Other, UPrimitiveComponent* OtherComp, int32 BodyIndex)
{
	if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
	{
		WS->LeaveZone(this, Cast<APawn>(Other));
	}
}

void AZoneVolume::SetGridState(bool bOutage, bool bRestored)
{
    if (auto* WS = ULBWorldStateSubsystem::Get(this))
        WS->SetAreaPower(ZoneId,bOutage,bRestored);
}
