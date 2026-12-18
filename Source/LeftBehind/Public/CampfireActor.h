// LeftBehind - 모닥불: 주변을 따뜻하게 하고, 요리를 할 수 있음

#pragma once

#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "CampfireActor.generated.h"

UCLASS(Blueprintable)
class LEFTBEHIND_API ACampfireActor : public AInteractableActor
{
	GENERATED_BODY()

public:
	ACampfireActor();

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Campfire")
	float WarmthRadius = 500.f;

	virtual void BeginPlay() override;
	virtual void Interact_Implementation(AActor* InstigatorActor) override;
	virtual FText GetInteractionText_Implementation() const override;
    virtual void EndPlay(const EEndPlayReason::Type Reason) override;
private:
    void CloseKitchen();
    void ApplyChoice(AActor* User, FName Id);
    TSharedPtr<class SWidget> KitchenMenu;
    TWeakObjectPtr<class APlayerController> KitchenController;
};
