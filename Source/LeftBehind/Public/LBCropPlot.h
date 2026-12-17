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
    UPROPERTY(VisibleInstanceOnly, Category="Save") FGuid StableId;
    virtual void OnConstruction(const FTransform& Transform) override;
#if WITH_EDITOR
    /** 에디터에서 복사·붙여넣기/Alt 드래그로 복제된 밭은 새 StableId를 받음 (PIE 복제는 해당 없음) */
    virtual void PostEditImport() override;
#endif
    void RestoreCropState(bool bInPlanted, float InGrowth, float InMoisture);
    virtual void Interact_Implementation(AActor* User) override;
    UPROPERTY(EditAnywhere, Category="Farming") FName SeedId=TEXT("VegetableSeeds");
    UPROPERTY(EditAnywhere, Category="Farming") FName HarvestId=TEXT("Vegetables");
    UPROPERTY(EditAnywhere, Category="Farming") float GrowthHours=24.f;
    UPROPERTY(VisibleAnywhere, Category="Farming") bool bPlanted=false;
    UPROPERTY(VisibleAnywhere, Category="Farming") float Growth=0.f;
    UPROPERTY(VisibleAnywhere, Category="Farming") float Moisture=0.f;
    virtual FText GetInteractionText_Implementation() const override;
    virtual void Tick(float DeltaSeconds) override;
private:
    UPROPERTY() TObjectPtr<class UStaticMeshComponent> Sprout;
    void RefreshSprout();
    FName RiceFlag() const;
    bool IsRice() const;
    double LastGameHour=-1.0;
};
