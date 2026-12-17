#include "LBCropPlot.h"
#include "InventoryComponent.h"
#include "LBHarvestRules.h"
#include "GameFramework/Pawn.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "InputCoreTypes.h"
#include "Engine/StaticMesh.h"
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
    Sprout=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("CropGrowth"));
    Sprout->SetupAttachment(Mesh);
    Sprout->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    Sprout->SetCanEverAffectNavigation(false);
    Sprout->SetCastShadow(false);
    Sprout->SetVisibility(false);
    Sprout->SetAbsolute(false, false, true);
    if (Cube.Succeeded())
    {
        Mesh->SetStaticMesh(Cube.Object);
        Sprout->SetStaticMesh(Cube.Object);
    }
}

// Existing saves restore world flags before restoring individual plots.
// A missing marker always means the original designer-configured crop.
FName ALBCropPlot::RiceFlag() const
{
    return FName(*FString::Printf(TEXT("Farm.Rice.%s"), *StableId.ToString()));
}

bool ALBCropPlot::IsRice() const
{
    const auto* WS = ULBWorldStateSubsystem::Get(this);
    return bPlanted && StableId.IsValid() && WS && WS->HasFlag(RiceFlag());
}

void ALBCropPlot::RefreshSprout()
{
    Sprout->SetVisibility(bPlanted);
    if (!bPlanted) return;
    const int32 Stage = LBHarvest::Stage(Growth);
    const float Height = 8.f + 10.f * Stage;
    const float Width = IsRice() ? 7.f : 14.f;
    Sprout->SetWorldScale3D(FVector(Width, Width, Height) / 100.f);
    Sprout->SetWorldLocation(Mesh->Bounds.Origin + FVector(0,0,Mesh->Bounds.BoxExtent.Z + Height * .5f));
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
    RefreshSprout();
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
    const int32 OldStage = LBHarvest::Stage(Growth);
    LBHarvest::Advance(Growth, Moisture, Elapsed, IsRice() ? 36.f : GrowthHours,
        Weather == ELBWeather::Rain, Weather == ELBWeather::Cold);
    if (OldStage != LBHarvest::Stage(Growth)) RefreshSprout();
}
FText ALBCropPlot::GetInteractionText_Implementation() const
{
    if (!bPlanted) return FText::FromString(TEXT("E 채소 심기 · Shift+E 볍씨 심기"));
    const TCHAR* Crop = IsRice() ? TEXT("밭벼") : TEXT("채소");
    if (Growth>=1.f)
    {
        const auto* PC = GetWorld() ? GetWorld()->GetFirstPlayerController() : nullptr;
        const auto* Pawn = PC ? PC->GetPawn().Get() : nullptr;
        const auto* Skills = Pawn ? Pawn->FindComponentByClass<USkillComponent>() : nullptr;
        const FString Hint = Skills ? Skills->ActionHint(TEXT("Farming"), 2, ESkillStage::Studied) : FString();
        return FText::FromString(FString::Printf(TEXT("%s 수확 · %s"), Crop, *Hint));
    }
    return FText::FromString(FString::Printf(TEXT("%s 성장 %d%% · 수분 %d%% · 급수 1개"), Crop,
        FMath::FloorToInt(Growth*100.f), FMath::RoundToInt(Moisture*100.f)));
}
void ALBCropPlot::Interact_Implementation(AActor* User)
{
    if (!IsValid(User) || !CanInteract_Implementation(User) || FVector::DistSquared(User->GetActorLocation(),GetActorLocation())>FMath::Square(300.f)) return;
    auto* Inv=User->FindComponentByClass<UInventoryComponent>();
    auto* Skills=User->FindComponentByClass<USkillComponent>();
    if (!Inv || !Skills || Skills->GetStage(TEXT("Farming"))<ESkillStage::Studied) { ULBInteractionSubsystem::PushMessage(this,TEXT("농사 기록을 먼저 읽어야 합니다")); return; }
    auto* WS = ULBWorldStateSubsystem::Get(this);
    if (!WS) return;
    if (!bPlanted) {
        const auto* Pawn = Cast<APawn>(User);
        const auto* PC = Pawn ? Cast<APlayerController>(Pawn->GetController()) : nullptr;
        const bool Rice = PC && (PC->IsInputKeyDown(EKeys::LeftShift) || PC->IsInputKeyDown(EKeys::RightShift));
        if (Rice && !StableId.IsValid()) {
            ULBInteractionSubsystem::PushMessage(this,TEXT("밭 저장 ID를 확인하세요")); return;
        }
        const FName Seed = Rice ? FName(TEXT("RiceSeeds")) : SeedId;
        if (!Inv->RemoveItem(Seed,1)) {
            ULBInteractionSubsystem::PushMessage(this,Rice ? TEXT("작업대에서 쌀로 볍씨를 선별하세요") : TEXT("채소 씨앗 부족")); return;
        }
        bPlanted=true; Growth=0; Moisture=0;
        LastGameHour=double(WS->GetDay())*24.0+WS->GetHour();
        if (Rice) WS->AddFlag(RiceFlag());
        else if (WS->HasFlag(RiceFlag())) {
            auto Flags = WS->GetFlags();
            Flags.Remove(RiceFlag());
            WS->RestoreFlags(Flags);
        }
        ULBInteractionSubsystem::PushMessage(this,Rice ? TEXT("밭벼를 심었습니다") : TEXT("채소를 심었습니다"));
    } else if (Growth>=1.f) {
        const auto Before=Inv->GetEntries();
        const auto SkillBefore=Skills->GetSkills();
        bool bCouldTry=false; float Chance=0;
        const bool bSuccess=Skills->AttemptSkill(TEXT("Farming"),2,bCouldTry,Chance);
        if (!bCouldTry) return;
        const bool Rice = IsRice();
        const FName Product = Rice ? FName(TEXT("Rice")) : HarvestId;
        const FName Seed = Rice ? FName(TEXT("RiceSeeds")) : SeedId;
        const int32 Yield=LBHarvest::Yield(Rice,bSuccess);
        const bool bReturnSeed=LBHarvest::ReturnSeed(FMath::FRand());
        if (Inv->AddItem(Product,Yield)!=Yield || (bReturnSeed && Inv->AddItem(Seed,1)!=1)) {
            Inv->RestoreEntries(Before); Skills->RestoreSkills(SkillBefore);
            ULBInteractionSubsystem::PushMessage(this,TEXT("인벤토리 공간 부족")); return;
        }
        if (Rice) {
            auto Flags = WS->GetFlags();
            Flags.Remove(RiceFlag());
            WS->RestoreFlags(Flags);
        }
        bPlanted=false; Growth=0; Moisture=0;
        ULBInteractionSubsystem::PushMessage(this,FString::Printf(TEXT("%s %d개 수확%s"), Rice ? TEXT("쌀") : TEXT("채소"), Yield, bReturnSeed ? TEXT(" · 씨앗 1개 회수") : TEXT("")));
    } else {
        if (WS->GetWeather()==ELBWeather::Rain || Moisture>=.99f) {
            ULBInteractionSubsystem::PushMessage(this,TEXT("지금은 급수가 필요 없습니다")); return;
        }
        if (!Inv->RemoveItem(TEXT("FarmWater"),1)) {
            ULBInteractionSubsystem::PushMessage(this,TEXT("거점 조리대나 모닥불에서 농업용수를 받으세요")); return;
        }
        Moisture=1.f;
        ULBInteractionSubsystem::PushMessage(this,TEXT("급수 완료 · 농업용수 1개 사용"));
    }
    RefreshSprout();
    ULBInteractionSubsystem::NotifyProgressChanged(this);
}
