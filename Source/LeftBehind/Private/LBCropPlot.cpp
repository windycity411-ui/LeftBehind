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
    PrimaryActorTick.TickInterval=1.f;
    static ConstructorHelpers::FObjectFinder<UStaticMesh> Cube(TEXT("/Engine/BasicShapes/Cube.Cube"));
    if (Cube.Succeeded()) Mesh->SetStaticMesh(Cube.Object);
}
void ALBCropPlot::OnConstruction(const FTransform& Transform)
{
    Super::OnConstruction(Transform);
    if (!StableId.IsValid()) StableId=FGuid::NewGuid();
}
#if WITH_EDITOR
void ALBCropPlot::PostEditImport()
{
    Super::PostEditImport();
    StableId=FGuid::NewGuid();
}
#endif
void ALBCropPlot::RestoreCropState(bool bInPlanted, float InGrowth, float InMoisture)
{
    bPlanted=bInPlanted;
    Growth=bPlanted?FMath::Clamp(InGrowth,0.f,1.f):0.f;
    Moisture=bPlanted?FMath::Clamp(InMoisture,0.f,1.f):0.f;
    LastGameHour=-1.0;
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
    const float WetHours=Weather==ELBWeather::Rain?Elapsed:FMath::Min(Elapsed,Moisture*12.f);
    Growth=FMath::Clamp(Growth+WetHours/FMath::Max(1.f,GrowthHours)*(Weather==ELBWeather::Cold?0.25f:1.f),0.f,1.f);
    if (Weather!=ELBWeather::Rain) Moisture=FMath::Max(0.f,Moisture-Elapsed/12.f);
}
FText ALBCropPlot::GetInteractionText_Implementation() const
{
    if (!bPlanted) return FText::FromString(TEXT("씨앗 심기"));
    if (Growth>=1.f) return FText::FromString(TEXT("수확하기"));
    return FText::FromString(FString::Printf(TEXT("성장 %d%% / 물주기"),FMath::RoundToInt(Growth*100.f)));
}
void ALBCropPlot::Interact_Implementation(AActor* User)
{
    if (!IsValid(User) || !CanInteract_Implementation(User) || FVector::DistSquared(User->GetActorLocation(),GetActorLocation())>FMath::Square(300.f)) return;
    auto* Inv=User->FindComponentByClass<UInventoryComponent>();
    auto* Skills=User->FindComponentByClass<USkillComponent>();
    if (!Inv || !Skills || Skills->GetStage(TEXT("Farming"))<ESkillStage::Studied) { ULBInteractionSubsystem::PushMessage(this,TEXT("농사 기록을 먼저 읽어야 합니다")); return; }
    if (!bPlanted) {
        if (!Inv->RemoveItem(SeedId,1)) { ULBInteractionSubsystem::PushMessage(this,TEXT("씨앗 부족")); return; }
        bPlanted=true; Growth=0; Moisture=0; LastGameHour=-1;
        ULBInteractionSubsystem::PushMessage(this,TEXT("씨앗을 심었습니다"));
    } else if (Growth>=1.f) {
        const auto Before=Inv->GetEntries();
        const auto SkillBefore=Skills->GetSkills();
        bool bCouldTry=false; float Chance=0;
        const bool bSuccess=Skills->AttemptSkill(TEXT("Farming"),2,bCouldTry,Chance);
        if (!bCouldTry) return;
        const int32 Yield=bSuccess?9:6;
        const bool bReturnSeed=FMath::FRand()<0.5f;
        if (Inv->AddItem(HarvestId,Yield)!=Yield || (bReturnSeed && Inv->AddItem(SeedId,1)!=1)) {
            Inv->RestoreEntries(Before); Skills->RestoreSkills(SkillBefore);
            ULBInteractionSubsystem::PushMessage(this,TEXT("인벤토리 공간 부족")); return;
        }
        bPlanted=false; Growth=0; Moisture=0;
        ULBInteractionSubsystem::PushMessage(this,FString::Printf(TEXT("수확 완료: 채소 %d개"), Yield));
    } else {
        Moisture=1.f;
        ULBInteractionSubsystem::PushMessage(this,TEXT("물을 주었습니다 (임시 무료 물주기)"));
    }
    ULBInteractionSubsystem::NotifyProgressChanged(this);
}
