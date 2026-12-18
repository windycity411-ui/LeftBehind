// LeftBehind - 플레이어 상호작용 컴포넌트
// 카메라가 바라보는 방향으로 짧은 탐색을 해서 가장 가까운 상호작용 대상을 찾고,
// 상호작용 키 입력 시 대상의 Interact()를 호출함.
// 멀티 확장 대비: 탐색(포커스)은 로컬에서, 실제 실행은 TryInteract 한 곳으로 모아 둠
// (나중에 이 함수만 서버 RPC로 바꾸면 됨)

#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "InteractionComponent.generated.h"

DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FOnInteractionFocusChanged, AActor*, NewFocus, FText, InteractionText);

UCLASS(ClassGroup = (LeftBehind), meta = (BlueprintSpawnableComponent))
class LEFTBEHIND_API UInteractionComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	UInteractionComponent();

	virtual void TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction) override;

	/** 상호작용 키 입력 시 호출 (블루프린트 입력 이벤트에서 연결) */
	UFUNCTION(BlueprintCallable, Category = "Interaction")
	void TryInteract();

	/** 현재 바라보고 있는 상호작용 대상 */
	UFUNCTION(BlueprintPure, Category = "Interaction")
	AActor* GetFocusedActor() const { return FocusedActor.Get(); }

	/** 포커스 대상이 바뀔 때 UI가 구독함 (안내 문구 표시/숨김) */
	UPROPERTY(BlueprintAssignable, Category = "Interaction")
	FOnInteractionFocusChanged OnFocusChanged;

	/** 상호작용 가능 거리 (cm) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Interaction")
	float InteractionDistance = 300.f;

	/** 탐색 구의 반지름 (cm) - 작은 물건도 잡히도록 약간 두껍게 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Interaction")
	float TraceRadius = 25.f;

	/** 디버그 선 표시 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Interaction|Debug")
	bool bDrawDebug = false;

    // Refresh immediately after teleporting, before the next interaction tick.
    void UpdateFocus();

private:
	bool GetViewPoint(FVector& OutLocation, FRotator& OutRotation) const;

	TWeakObjectPtr<AActor> FocusedActor;
};
