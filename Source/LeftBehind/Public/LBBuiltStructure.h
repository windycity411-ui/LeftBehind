#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "LBBuiltStructure.generated.h"
UCLASS()
class LEFTBEHIND_API ALBBuiltStructure : public AActor
{
    GENERATED_BODY()
public:
    ALBBuiltStructure();
    UPROPERTY(VisibleInstanceOnly, Category="Save") FGuid StableId;
private:
    UPROPERTY(VisibleAnywhere) TObjectPtr<class UStaticMeshComponent> Mesh;
};
