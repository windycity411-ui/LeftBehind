#include "LBCropPlot.h"
#include "InventoryComponent.h"
#include "SkillComponent.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"
#include "UObject/ConstructorHelpers.h"
#include "LBWorldStateSubsystem.h"

ALBCropPlot::ALBCropPlot()
{
    InteractionText=FText::FromString(TEXT("심기 / 물주기 / 수확"));
    bSingleUse=false;
    PrimaryActorTick.bCanEverTick=true;
    static ConstructorHelpers::FObjectFinder<UStaticMesh> Cube(TEXT("/Engine/BasicShapes/Cube.Cube"));
    if (Cube.Succeeded()) Mesh->SetStaticMesh(Cube.Object);
}
void ALBCropPlot::Tick(float DeltaSeconds)
{
    Super::Tick(DeltaSeconds);
    auto* WorldState=ULBWorldStateSubsystem::Get(this);
    if (!WorldState) return;
    const double Now=double(WorldState->GetDay())*24.0+WorldState->GetHour();
    const float Elapsed=LastGameHour<0?0.f:float(FMath::Max(0.0,Now-LastGameHour));
    LastGameHour=Now;
    if (!bPlanted || Growth>=1.f) return;
    const auto Weather=WorldState->GetWeather();
    if (Weather==ELBWeather::Rain) Moisture=1.f;
    const float WetHours=FMath::Min(Elapsed,Moisture*12.f);
    Growth=FMath::Clamp(Growth+WetHours/FMath::Max(1.f,GrowthHours)*(Weather==ELBWeather::Cold?0.25f:1.f),0.f,1.f);
    if (Weather!=ELBWeather::Rain) Moisture=FMath::Max(0.f,Moisture-Elapsed/12.f);
}
void ALBCropPlot::Interact_Implementation(AActor* User)
{
    if (!IsValid(User) || !CanInteract_Implementation(User) || FVector::DistSquared(User->GetActorLocation(),GetActorLocation())>FMath::Square(300.f)) return;
    auto* Inv=User->FindComponentByClass<UInventoryComponent>();
    if (!Inv) return;
    if (!bPlanted) {
        if (!Inv->RemoveItem(SeedId,1)) return;
        bPlanted=true; Growth=0; Moisture=0; LastGameHour=-1;
        ULBInteractionSubsystem::PushMessage(this,TEXT("씨앗을 심었습니다"));
    } else if (Growth>=1.f) {
        if (Inv->AddItem(HarvestId,1)!=1) return;
        bPlanted=false; Growth=0; Moisture=0;
        ULBInteractionSubsystem::PushMessage(this,TEXT("수확 완료"));
    } else {
        Moisture=1.f;
        ULBInteractionSubsystem::PushMessage(this,TEXT("물을 주었습니다 (임시 무료 물주기)"));
    }
    ULBInteractionSubsystem::NotifyProgressChanged(this);
}
