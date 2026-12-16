// LeftBehind - 잠자리: 기력 회복, 시간 흐름

#pragma once

#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "BedActor.generated.h"

UCLASS(Blueprintable)
class LEFTBEHIND_API ABedActor : public AInteractableActor
{
	GENERATED_BODY()

public:
	ABedActor();

	/** 눈을 뜨는 시각 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Bed")
	float WakeHour = 7.f;

	virtual void Interact_Implementation(AActor* InstigatorActor) override;
	virtual FText GetInteractionText_Implementation() const override;
};
