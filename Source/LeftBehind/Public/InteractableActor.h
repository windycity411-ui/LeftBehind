// LeftBehind - 상호작용 가능한 액터의 기본 클래스
// 유물(Relic), 공구함, 매뉴얼, 고장 난 자전거 등은 이 클래스를 상속한 블루프린트로 만듦

#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "Interactable.h"
#include "InteractableActor.generated.h"

class UStaticMeshComponent;

UCLASS(Blueprintable)
class LEFTBEHIND_API AInteractableActor : public AActor, public IInteractable
{
	GENERATED_BODY()

public:
	AInteractableActor();

	/** 화면에 표시될 안내 문구 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Interaction")
	FText InteractionText = NSLOCTEXT("LeftBehind", "DefaultInteract", "조사하기");

	/** 한 번만 상호작용 가능한지 (줍는 물건 등) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Interaction")
	bool bSingleUse = false;

	/** 현재 상호작용 가능 여부 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Interaction")
	bool bInteractionEnabled = true;

	/** 줍거나 읽어서 사라진 상태 (저장됨) */
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Interaction")
	bool bConsumed = false;

	/** 사라지게 처리 (저장 데이터 복원 시에도 사용) */
	UFUNCTION(BlueprintCallable, Category = "Interaction")
	void MarkConsumed();

	// IInteractable
	virtual void Interact_Implementation(AActor* InstigatorActor) override;
	virtual FText GetInteractionText_Implementation() const override;
	virtual bool CanInteract_Implementation(AActor* InstigatorActor) const override;

protected:
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Components")
	TObjectPtr<UStaticMeshComponent> Mesh;

	/** 블루프린트에서 실제 동작(유물 획득, 매뉴얼 열기 등)을 구현함 */
	UFUNCTION(BlueprintImplementableEvent, Category = "Interaction", meta = (DisplayName = "On Interacted"))
	void BP_OnInteracted(AActor* InstigatorActor);
};
