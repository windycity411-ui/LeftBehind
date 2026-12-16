// LeftBehind - 발전기

#include "GeneratorActor.h"
#include "LBWorldStateSubsystem.h"
#include "LBInteractionSubsystem.h"
#include "SkillTypes.h"
#include "Components/StaticMeshComponent.h"

AGeneratorActor::AGeneratorActor()
{
	ObjectName = NSLOCTEXT("LeftBehind", "Generator", "멈춘 발전기");
	RequiredSkill = TEXT("Electrical");
	Difficulty = 3;
	RequiredToolId = TEXT("Screwdriver");

	RequiredParts.Reset();
	FInventoryEntry Fuel;
	Fuel.ItemId = TEXT("Gasoline");
	Fuel.Count = 1;
	RequiredParts.Add(Fuel);

	FailureLines = {
		NSLOCTEXT("LeftBehind", "GFail1", "시동 줄을 당겼지만 털털거리다 멈췄다."),
		NSLOCTEXT("LeftBehind", "GFail2", "전선 색깔이 메모와 다르다. 빨간색이 플러스였나?"),
		NSLOCTEXT("LeftBehind", "GFail3", "타는 냄새가 났다. 서둘러 손을 뗐다.")
	};

	Mesh->SetRelativeScale3D(FVector(0.9f, 0.6f, 0.7f));
}

void AGeneratorActor::BeginPlay()
{
	Super::BeginPlay();
	if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
	{
		WS->RegisterGenerator(this);
	}
}

void AGeneratorActor::SetRepaired(bool bInRepaired)
{
	const bool bWas = bRepaired;
	Super::SetRepaired(bInRepaired);
	if (bInRepaired)
	{
		ObjectName = NSLOCTEXT("LeftBehind", "GeneratorOn", "돌아가는 발전기");
		if (!bWas && HasActorBegunPlay())
		{
			ULBInteractionSubsystem::PushMessage(this, TEXT("부르릉— 발전기가 돌기 시작했다. 근처 전등이 깜빡이며 켜졌다."));
		}
	}
}
