// LeftBehind - 상호작용 가능한 오브젝트 인터페이스
// 유물, 공구함, 매뉴얼, 고장 난 자전거 등 "조사하기/줍기/수리하기"가 가능한 모든 액터가 구현함

#pragma once

#include "CoreMinimal.h"
#include "UObject/Interface.h"
#include "Interactable.generated.h"

UINTERFACE(MinimalAPI, Blueprintable)
class UInteractable : public UInterface
{
	GENERATED_BODY()
};

class LEFTBEHIND_API IInteractable
{
	GENERATED_BODY()

public:
	/** 플레이어가 상호작용 키를 눌렀을 때 호출됨 */
	UFUNCTION(BlueprintNativeEvent, BlueprintCallable, Category = "Interaction")
	void Interact(AActor* InstigatorActor);

	/** 화면에 표시할 안내 문구 (예: "공구함 열기", "매뉴얼 읽기") */
	UFUNCTION(BlueprintNativeEvent, BlueprintCallable, Category = "Interaction")
	FText GetInteractionText() const;

	/** 지금 상호작용 가능한 상태인지 (예: 이미 주운 유물은 false) */
	UFUNCTION(BlueprintNativeEvent, BlueprintCallable, Category = "Interaction")
	bool CanInteract(AActor* InstigatorActor) const;
};
