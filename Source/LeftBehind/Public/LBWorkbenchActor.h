#pragma once
#include "CoreMinimal.h"
#include "InteractableActor.h"
#include "SkillTypes.h"
#include "LBWorkbenchActor.generated.h"

UCLASS()
class LEFTBEHIND_API ALBWorkbenchActor : public AInteractableActor
{
    GENERATED_BODY()
public:
    ALBWorkbenchActor();
    virtual void Interact_Implementation(AActor* User) override;
    UPROPERTY(EditAnywhere, Category="Crafting") TObjectPtr<UDataTable> Recipes;
    UPROPERTY(EditAnywhere, Category="Crafting") FName RecipeId = TEXT("CraftPlank");
    UPROPERTY(EditAnywhere, Category="Crafting") ESkillStage RequiredStage = ESkillStage::Studied;
    UFUNCTION(BlueprintCallable, Category="Crafting") bool TryCraft(AActor* User);
};
