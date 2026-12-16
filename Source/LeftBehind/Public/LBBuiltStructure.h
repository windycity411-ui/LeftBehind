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
private:
    UPROPERTY(VisibleAnywhere) TObjectPtr<class UStaticMeshComponent> Mesh;
};
