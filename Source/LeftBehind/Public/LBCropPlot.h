#pragma once
#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "SkillTypes.h"
#include "LBCropPlot.generated.h"

UCLASS()
class LEFTBEHIND_API ALBCropPlot : public AInteractableActor
{
    GENERATED_BODY()
public:
    ALBCropPlot();
    virtual void Interact_Implementation(AActor* User) override;
    UPROPERTY(EditAnywhere, Category="Farming") FName SeedId=TEXT("VegetableSeeds");
    UPROPERTY(EditAnywhere, Category="Farming") FName HarvestId=TEXT("Vegetables");
    UPROPERTY(EditAnywhere, Category="Farming") float GrowthHours=24.f;
    UPROPERTY(VisibleAnywhere, Category="Farming") bool bPlanted=false;
    UPROPERTY(VisibleAnywhere, Category="Farming") float Growth=0.f;
    UPROPERTY(VisibleAnywhere, Category="Farming") float Moisture=0.f;
    virtual FText GetInteractionText_Implementation() const override;
    virtual void Tick(float DeltaSeconds) override;
    private: double LastGameHour=-1.0;
};
