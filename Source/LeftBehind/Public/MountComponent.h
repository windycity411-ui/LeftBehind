// LeftBehind - 탈것 탑승 컴포넌트 (지금은 자전거, 나중에 다른 탈것도)

#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "MountComponent.generated.h"

class ABicycleActor;

UCLASS(ClassGroup = (LeftBehind), meta = (BlueprintSpawnableComponent))
class LEFTBEHIND_API UMountComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	UMountComponent();

	UFUNCTION(BlueprintCallable, Category = "Mount")
	bool MountBicycle(ABicycleActor* Bicycle);

	UFUNCTION(BlueprintCallable, Category = "Mount")
	bool Dismount();

	UFUNCTION(BlueprintPure, Category = "Mount")
	bool IsMounted() const { return CurrentBicycle.IsValid(); }

private:
	TWeakObjectPtr<ABicycleActor> CurrentBicycle;
	float OriginalWalkSpeed = 0.f;
};
