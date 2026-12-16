#pragma once
#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "SkillTypes.h"
#include "LBBuildStation.generated.h"

UCLASS()
class LEFTBEHIND_API ALBBuildStation : public AInteractableActor
{
    GENERATED_BODY()
public:
    ALBBuildStation();
    virtual void Interact_Implementation(AActor* User) override;
    UPROPERTY(EditAnywhere, Category="Building") TSubclassOf<AActor> StructureClass;
    UPROPERTY(EditAnywhere, Category="Building") FName MaterialId = TEXT("WoodPlank");
    UPROPERTY(EditAnywhere, Category="Building") int32 MaterialCount=3;
    UPROPERTY(EditAnywhere, Category="Building") FVector HalfExtent=FVector(100,20,150);
    UFUNCTION(BlueprintCallable, Category="Building") bool TryBuild(AActor* User);
};
