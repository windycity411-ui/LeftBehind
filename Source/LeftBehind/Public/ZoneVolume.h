// LeftBehind - 구역 볼륨 (정비소 거리, 상가, 농가, 공단 등)
// 들어가면 구역 이름이 뜨고 발견 기록이 남음. 실내 구역은 비·추위를 막아 줌.

#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "ZoneVolume.generated.h"

class UBoxComponent;

UCLASS(Blueprintable)
class LEFTBEHIND_API AZoneVolume : public AActor
{
	GENERATED_BODY()

public:
	AZoneVolume();

    UFUNCTION(BlueprintCallable, Category="Zone")
    void SetGridState(bool bOutage, bool bRestored);

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Zone")
	FName ZoneId = TEXT("Garage");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Zone")
	FText ZoneName = NSLOCTEXT("LeftBehind", "ZoneGarage", "봉담 정비소 거리");

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Zone", meta = (MultiLine = true))
	FText Description = NSLOCTEXT("LeftBehind", "ZoneGarageDesc", "셔터가 반쯤 내려간 가게들. 아직 기름 냄새가 남아 있다.");

	/** 실내(비·추위 피해 감소) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Zone")
	bool bIndoor = false;

protected:
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Zone")
	TObjectPtr<UBoxComponent> Box;

	UFUNCTION()
	void OnBoxBegin(UPrimitiveComponent* Comp, AActor* Other, UPrimitiveComponent* OtherComp, int32 BodyIndex, bool bFromSweep, const FHitResult& Hit);

	UFUNCTION()
	void OnBoxEnd(UPrimitiveComponent* Comp, AActor* Other, UPrimitiveComponent* OtherComp, int32 BodyIndex);
};
