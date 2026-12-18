#include "LBInterior.h"
#include "LBWorldStateSubsystem.h"
#include "LBArtPilot.h"
#include "LBWayMatch.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "LBInteractionSubsystem.h"
#include "ItemPickupActor.h"
#include "BedActor.h"
#include "CampfireActor.h"
#include "ZoneVolume.h"
#include "Components/BoxComponent.h"
#include "Materials/Material.h"
#include "UObject/ConstructorHelpers.h"
#include "Components/StaticMeshComponent.h"
#include "Components/PointLightComponent.h"
#include "Engine/StaticMeshActor.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/Pawn.h"
#include "Materials/MaterialInstanceDynamic.h"

namespace
{
    struct FEntrance
    {
        int32 Way;
        double X, Y, InwardYaw, Offset;
        const TCHAR* Title;
        const TCHAR* Supply;
        bool Residential;
    };

    // Center in cm and signed door offset along the facade's local Y axis.
    // Interiors are fictional. IDs and centers refer to the existing OSM blockout.
    constexpr FEntrance Entrances[] = {
        {1230235028, -566.85, 600.01, 180, 1640, TEXT("어반센터프라자"), TEXT("InstantNoodles"), false},
        {1230233406, 7305.25,-2943.29, 0, -300, TEXT("아파트 202동"), TEXT("Rice"), true},
        {1230233407, 4574.70,-8387.37,-90,-1100, TEXT("아파트 203동"), TEXT("Screwdriver"), true},
        {1230235031, 646.63,6408.66,180,0, TEXT("토마토 메디칼 타워"), TEXT("Bandage"), false},
        {1230235032,-4196.65,-6912.94,180,-900, TEXT("플리프라자 1"), TEXT("Vegetables"), false}
    };
    constexpr double Depth = 1080.;
    constexpr double Width = 1200.;
    constexpr double Height = 440.;
    constexpr double DiscoverRadius = 3500.;
}

ALBInterior::ALBInterior()
{
    static ConstructorHelpers::FObjectFinder<UMaterial> Paint(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"));
    Surface = Paint.Object;
    SetRootComponent(CreateDefaultSubobject<USceneComponent>(TEXT("Entrance")));
    PrimaryActorTick.bCanEverTick = true;
    PrimaryActorTick.TickInterval = 0.2f;
}

void ALBInterior::Install(UWorld* World)
{
    if (!World || !World->GetMapName().EndsWith(TEXT("LB_Bongdam_Blockout"))) return;
    if (TActorIterator<ALBInterior> Existing(World); Existing) return;
    TMap<int32, LBWay::Match<AStaticMeshActor>> Candidates;
    for (const FEntrance& E : Entrances) Candidates.FindOrAdd(E.Way);
    for (TActorIterator<AStaticMeshActor> It(World); It; ++It)
    {
        if (!It->ActorHasTag(TEXT("LB_OSM_GENERATED"))) continue;
        int32 IdCount = 0;
        for (const FName& Tag : It->Tags)
            if (Tag.ToString().StartsWith(TEXT("LB_WAY_"))) ++IdCount;
        const FVector2D Position(It->GetActorLocation());
        const bool bLegacyBox = It->GetActorLocation().Z >= Height/2 &&
            It->GetActorRotation().IsNearlyZero();
        for (const FEntrance& E : Entrances)
        {
            const bool bMatch = IdCount && It->ActorHasTag(
                FName(*FString::Printf(TEXT("LB_WAY_%d"), E.Way)));
            Candidates.FindChecked(E.Way).Add(*It, IdCount, bMatch,
                bLegacyBox && Position.Equals(FVector2D(E.X,E.Y),1.));
        }
    }
    for (const FEntrance& E : Entrances)
    {
        const auto& Match = Candidates.FindChecked(E.Way);
        if (!Match.Resolve() && (Match.tags || Match.locations))
            UE_LOG(LogTemp, Warning, TEXT("[LB Interior] Ambiguous WayId %d; keeping block"), E.Way);
    }
    for (TActorIterator<AStaticMeshActor> It(World); It; ++It)
    {
        if (!It->ActorHasTag(TEXT("LB_OSM_GENERATED")) || It->GetActorLocation().Z < Height/2 ||
            !It->GetActorRotation().IsNearlyZero()) continue;
        const FVector2D Center(It->GetActorLocation());
        const FVector2D Half = FVector2D(It->GetActorScale3D().GetAbs())*50.;
        for (const FEntrance& E : Entrances)
        {
            if (Candidates.FindChecked(E.Way).Resolve() != *It) continue;
            const FRotator Facing(0,E.InwardYaw,0);
            const double HalfDepth = E.InwardYaw == -90 ? Half.Y : Half.X;
            const double HalfWidth = E.InwardYaw == -90 ? Half.X : Half.Y;
            if (HalfDepth*2 <= Depth || HalfWidth <= Width/2+FMath::Abs(E.Offset)) continue;
            const FVector Door = FVector(Center,0) + Facing.RotateVector(FVector(-HalfDepth,E.Offset,0));
            ALBInterior* Room = World->SpawnActor<ALBInterior>(Door,Facing);
            if (!Room) continue;
            Room->FootprintCenter = Center;
            Room->FootprintHalf = Half;
            Room->Title = E.Title;
            Room->FoundKey = FName(*FString::Printf(TEXT("Bongdam.Found.%d"),E.Way));
            Room->VisitedKey = FName(*FString::Printf(TEXT("Bongdam.Visited.%d"),E.Way));
            if (!Room->Build(*It,E.Offset,E.Residential,FName(E.Supply),E.Way))
            {
                Room->Destroy();
                continue;
            }
            // Keep the original transform for map drawing, never save level changes.
            It->SetActorEnableCollision(false);
            It->SetActorHiddenInGame(true);
            UE_LOG(LogTemp,Display,TEXT("[LB Interior] %d door %s"),E.Way,*Door.ToString());
            break;
        }
    }
}

bool ALBInterior::Build(AStaticMeshActor* Original, double Offset, bool bResidential, FName Supply, int32 Way)
{
    UStaticMesh* Cube = Original->GetStaticMeshComponent()->GetStaticMesh();
    if (!Cube || !Surface) return false;
    const FVector Extent = Original->GetActorScale3D().GetAbs()*100.;
    const bool bSide = FMath::Abs(GetActorForwardVector().Y)>0.5;
    const double D = bSide ? Extent.Y : Extent.X;
    const double W = bSide ? Extent.X : Extent.Y;
    const double H = Extent.Z;
    auto Tint = [&](FLinearColor Color)
    {
        auto* Mat = UMaterialInstanceDynamic::Create(Surface,this);
        Mat->SetVectorParameterValue(TEXT("Color"),Color);
        return Mat;
    };
    auto* Trim = Tint(bResidential ? FLinearColor(0.08f,0.34f,0.37f) : FLinearColor(0.12f,0.22f,0.29f));
    auto* Oak = Tint(FLinearColor(0.42f,0.23f,0.11f));
    auto* Accent = Tint(FLinearColor(0.97f,0.58f,0.12f));
    auto Box = [&](FVector At, FVector Size, UMaterialInterface* Material = nullptr)
    {
        auto* Part = NewObject<UStaticMeshComponent>(this);
        Part->SetupAttachment(RootComponent);
        Part->SetStaticMesh(Cube);
        Part->SetRelativeLocation(At);
        Part->SetRelativeScale3D(Size/100.);
        Part->SetCollisionProfileName(TEXT("BlockAll"));
        Part->SetMaterial(0,Material ? Material : Original->GetStaticMeshComponent()->GetMaterial(0));
        Part->RegisterComponent();
        return Part;
    };
    // X goes into the building. Leave the original ground and a clear central aisle.
    Box({Depth/2,0,2.5},{Depth,Width,5},Tint(FLinearColor(0.15f,0.17f,0.18f)));
    Box({D/2,-Offset,(H+Height)/2},{D,W,H-Height});
    Box({(D+Depth)/2,-Offset,Height/2},{D-Depth,W,Height});
    for (double Side : {-1.,1.})
    {
        const double Wing = W/2 - Side*Offset - Width/2;
        Box({Depth/2,Side*(Width+Wing)/2,Height/2},{Depth,Wing,Height});
        Box({12,Side*390,Height/2},{24,420,Height},Trim);
        Box({-5,Side*186,155},{12,18,310},Accent);
        Box({-15,Side*390,62},{32,410,124},Trim);
        Box({Depth-12,Side*360,165},{24,420,330},Trim);
    }
    Box({12,0,375},{24,360,130},Trim);
    Box({-5,0,308},{12,390,18},Accent);
    auto* Canopy = Box({-54,0,342},{150,670,20},Trim);
    if (Way == LBArtPilot::Apartment && FParse::Param(FCommandLine::Get(), TEXT("LBArt202")))
    {
        const TCHAR* Path = TEXT("/Game/ArtPilot/SM_202_Canopy.SM_202_Canopy");
        bool bApplied = false;
        if (auto* Mesh = LoadObject<UStaticMesh>(nullptr, Path))
        {
            const FBox Bounds = Mesh->GetBoundingBox();
            const FVector Size = Bounds.GetSize();
            const FVector Pivot = Bounds.GetCenter();
            if (Bounds.IsValid && LBArtPilot::Fits(Way, Size.X, Size.Y, Size.Z, Pivot.X, Pivot.Y, Pivot.Z))
            {
                auto* Art = NewObject<UStaticMeshComponent>(this);
                Art->SetupAttachment(RootComponent);
                Art->SetRelativeLocation(Canopy->GetRelativeLocation());
                Art->SetCollisionEnabled(ECollisionEnabled::NoCollision);
                Art->SetCanEverAffectNavigation(false);
                if (Art->SetStaticMesh(Mesh))
                {
                    Art->RegisterComponent();
                    bApplied = Art->IsRegistered();
                }
                if (bApplied)
                    Canopy->SetVisibility(false);
                else
                    Art->DestroyComponent();
            }
        }
        UE_LOG(LogTemp, Display, TEXT("[LB Art] 202 canopy %s"), bApplied ? TEXT("applied") : TEXT("fallback"));
    }
    Box({-128,0,342},{6,670,19},Accent);
    Box({Depth-16,0,160},{34,280,320},Oak);
    Box({Depth-36,85,115},{10,12,26},Accent);
    if (bResidential)
    {
        // Hall bench, backrest and a bank of letter boxes.
        Box({535,-489,35},{450,94,70},Oak);
        Box({535,-542,94},{450,16,118},Trim);
        for (int32 Row=0; Row<3; ++Row)
            for (int32 Col=0; Col<5; ++Col)
                Box({360.+Col*64,575,108.+Row*46},{60,50,42},Row==1 ? Oak : Trim);
    }
    else
    {
        for (double Y : {-510.,510.})
        {
            for (double X : {315.,855.}) Box({X,Y,118},{14,134,236},Trim);
            for (double Z : {22.,94.,166.,230.}) Box({585,Y,Z},{540,132,10},Oak);
            for (int32 I=0; I<4; ++I) Box({400.+I*95,Y,126},{64,64,54},I%2 ? Trim : Accent);
        }
    }
    Box({700,170,44},{100,260,88},Trim);
    Box({700,170,94},{116,280,12},Oak);
    auto* Lamp = NewObject<UPointLightComponent>(this);
    Lamp->SetupAttachment(RootComponent);
    Lamp->SetRelativeLocation({490,0,350});
    Lamp->SetLightColor(FLinearColor(1.f,0.78f,0.52f));
    Lamp->SetIntensity(1150.f);
    Lamp->SetAttenuationRadius(820.f);
    Lamp->SetCastShadows(false);
    Lamp->ComponentTags.AddUnique(TEXT("LB_GridLight"));
    Lamp->RegisterComponent();

    auto* EntryLight = NewObject<UPointLightComponent>(this);
    EntryLight->SetupAttachment(RootComponent);
    EntryLight->SetRelativeLocation({-147,0,289});
    EntryLight->SetLightColor(FLinearColor(1.f,0.68f,0.22f));
    EntryLight->SetIntensity(650.f);
    EntryLight->SetAttenuationRadius(490.f);
    EntryLight->SetCastShadows(false);
    EntryLight->ComponentTags.AddUnique(TEXT("LB_GridLight"));
    EntryLight->RegisterComponent();

    FActorSpawnParameters Params;
    Params.Name = FName(*FString::Printf(TEXT("LB_Supply_%d"),Way));
    Params.NameMode = FActorSpawnParameters::ESpawnActorNameMode::Required_ReturnNull;
    Params.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
    const FVector ItemPoint = GetActorTransform().TransformPosition({700,110,112});
    auto* Item = GetWorld()->SpawnActor<AItemPickupActor>(ItemPoint,GetActorRotation(),Params);
    if (!Item) return false;
    Item->ItemId = Supply;
    WayId = Way;
    bShop = !bResidential;
    Pickup = Item;
    Item->Count = (Supply == TEXT("InstantNoodles") || Supply == TEXT("Vegetables")) ? 2 : 1;
    Item->InitialIndoorCount = Item->Count;
    if (auto* Visual = Item->FindComponentByClass<UStaticMeshComponent>())
    {
        Visual->SetStaticMesh(Cube);
        Visual->SetMaterial(0,Accent);
        Visual->SetWorldScale3D(FVector(0.32,0.32,0.24));
    }
    // The counter lip can stop the visibility sweep before it reaches the small box.
    // Give only this supply a query surface. MarkConsumed disables it with the pickup.
    auto* Target = NewObject<UBoxComponent>(Item,TEXT("CounterTarget"));
    Target->SetupAttachment(Item->GetRootComponent());
    Target->SetAbsolute(false,false,true);
    Target->SetBoxExtent(FVector(82,172,87));
    Target->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
    Target->SetCollisionObjectType(ECC_WorldDynamic);
    Target->SetCollisionResponseToAllChannels(ECR_Ignore);
    Target->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
    Target->SetGenerateOverlapEvents(false);
    Target->SetCanEverAffectNavigation(false);
    Target->RegisterComponent();
    Target->SetWorldLocation(GetActorTransform().TransformPosition({700,145,108}));

    // [피티] P3 · only the chosen room exposes these facilities.
    {
        const FVector At = GetActorTransform().TransformPosition({535,-342,36});
        FActorSpawnParameters BedParams;
        BedParams.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
        auto* Cot = GetWorld()->SpawnActor<ABedActor>(At,GetActorRotation(),BedParams);
        if (!Cot)
        {
            Item->Destroy();
            return false;
        }
        Bed = Cot;
        Cot->Tags.AddUnique(TEXT("LB_HomeCot"));
        auto* Pad = Cot->FindComponentByClass<UStaticMeshComponent>();
        Pad->SetStaticMesh(Cube);
        Pad->SetWorldScale3D(FVector(2.15,0.88,0.60));
        Pad->SetMaterial(0,Tint(FLinearColor(0.12f,0.62f,0.48f)));
        Pad->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        auto* Aim = NewObject<UBoxComponent>(Cot,TEXT("CotTarget"));
        Aim->SetupAttachment(Cot->GetRootComponent());
        Aim->SetAbsolute(false,false,true);
        Aim->SetBoxExtent(FVector(112,61,65));
        Aim->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
        Aim->SetCollisionResponseToAllChannels(ECR_Ignore);
        Aim->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
        Aim->SetGenerateOverlapEvents(false);
        Aim->SetCanEverAffectNavigation(false);
        Aim->RegisterComponent();
        Aim->SetWorldLocation(At+FVector(0,0,62));

        FActorSpawnParameters Kitchen;
        Kitchen.Owner = this;
        Kitchen.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
        auto* Cooker = GetWorld()->SpawnActor<ACampfireActor>(
            GetActorTransform().TransformPosition({905,-215,55}),GetActorRotation(),Kitchen);
        if (!Cooker)
        {
            Cot->Destroy();
            Item->Destroy();
            return false;
        }
        Stove = Cooker;
        auto* Top = Cooker->FindComponentByClass<UStaticMeshComponent>();
        Top->SetStaticMesh(Cube);
        Top->SetMaterial(0,Tint(FLinearColor(0.98f,0.24f,0.05f)));
        Top->SetWorldScale3D(FVector(1.15,1.35,1.0));
        Top->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
        Top->SetCollisionResponseToAllChannels(ECR_Ignore);
        Top->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
        Locker = Box({240,320,56},{110,125,102},Tint(FLinearColor(0.04f,0.35f,0.92f)));
        // Never trap the player if B is confirmed at the future locker position.
        Locker->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        SetHome(false);
    }

    // Replace only this building's placeholder trigger with a room-sized shelter.
    const FName ZoneId(*FString::Printf(TEXT("OSM_Building_%d"),Way));
    for (TActorIterator<AZoneVolume> It(GetWorld()); It; ++It)
    {
        if (It->ZoneId!=ZoneId || !It->ActorHasTag(TEXT("LB_OSM_GENERATED"))) continue;
        if (UBoxComponent* BoxComp = It->FindComponentByClass<UBoxComponent>())
        {
            It->SetActorEnableCollision(false);
            It->ZoneName = FText::FromString(Title+TEXT(" 1층"));
            It->Description = FText::FromString(TEXT("비와 추위를 피할 수 있습니다"));
            It->bIndoor = true;
            BoxComp->SetMobility(EComponentMobility::Movable);
            It->SetActorLocationAndRotation(GetActorTransform().TransformPosition({Depth/2+55,0,Height/2}),GetActorRotation());
            BoxComp->SetBoxExtent({Depth/2-55,Width/2-50,Height/2-10},false);
            It->SetActorEnableCollision(true);
        }
        break;
    }
    return true;
}

void ALBInterior::SetHome(bool Active)
{
    bHome = Active;
    if (Locker) Locker->SetVisibility(Active);
    for (AInteractableActor* Facility : {static_cast<AInteractableActor*>(Bed.Get()),
                                         static_cast<AInteractableActor*>(Stove.Get())})
    {
        if (!Facility) continue;
        Facility->bInteractionEnabled = Active;
        Facility->SetActorHiddenInGame(!Active);
        Facility->SetActorEnableCollision(Active);
    }
}

bool ALBInterior::ContainsPawn(const APawn* Pawn) const
{
    if (!Pawn) return false;
    const FVector P = GetActorTransform().InverseTransformPosition(Pawn->GetActorLocation());
    return P.Z >= -30 && P.Z <= Height && P.X > 70 && P.X < Depth && FMath::Abs(P.Y) < Width/2;
}

bool ALBInterior::NearLocker(const APawn* Pawn) const
{
    return bHome && Locker && ContainsPawn(Pawn) && FVector::DistSquared(Pawn->GetActorLocation(),
        Locker->GetComponentLocation()) <= 200. * 200.;
}

bool ALBInterior::HasSupplies() const
{
    return Pickup.IsValid() && !Pickup->bConsumed && Pickup->Count > 0;
}

bool ALBInterior::IsFound() const
{
    const auto* WS = ULBWorldStateSubsystem::Get(this);
    return WS && WS->HasFlag(FoundKey);
}

bool ALBInterior::IsVisited() const
{
    const auto* WS = ULBWorldStateSubsystem::Get(this);
    return WS && WS->HasFlag(VisitedKey);
}

void ALBInterior::Tick(float DeltaSeconds)
{
    Super::Tick(DeltaSeconds);
    if (WayId && FParse::Param(FCommandLine::Get(), TEXT("LBScenePilot")))
    {
        if (const auto* State = ULBWorldStateSubsystem::Get(this))
        {
            const FName Area(*FString::Printf(TEXT("OSM_Building_%d"), WayId));
            const auto Settings = State->SceneAt(Area, GetActorLocation());
            TInlineComponentArray<UPointLightComponent*> Lights;
            GetComponents(Lights);
            for (auto* Light : Lights)
            {
                if (!Light->ComponentHasTag(TEXT("LB_GridLight"))) continue;
                Light->SetVisibility(Settings.powered);
                Light->SetUseTemperature(true);
                Light->SetTemperature(Settings.kelvin);
            }
        }
    }
    auto* WS = ULBWorldStateSubsystem::Get(this);
    auto* PC = GetWorld()->GetFirstPlayerController();
    APawn* Pawn = PC ? PC->GetPawn() : nullptr;
    if (!WS || !Pawn) return;
    const FVector P = GetActorTransform().InverseTransformPosition(Pawn->GetActorLocation());
    if (P.Z < -30 || P.Z > Height || P.SizeSquared2D()>DiscoverRadius*DiscoverRadius)
    {
        bWasInside = false;
        return;
    }
    const bool Inside = ContainsPawn(Pawn);
    if (!WS->HasFlag(FoundKey))
    {
        WS->AddFlag(FoundKey);
        if (!Inside) ULBInteractionSubsystem::PushMessage(this,Title+TEXT(" 발견 · 노란 입구로 들어갈 수 있습니다"));
    }
    const bool Entered = Inside && !bWasInside;
    bWasInside = Inside;
    if (Entered)
    {
        WS->AddFlag(VisitedKey);
        const FString Status = HasSupplies() ? TEXT(" · 노란 상자 E 수색") : TEXT(" · 이미 수색한 곳입니다");
        ULBInteractionSubsystem::PushMessage(this,Title+Status);
        if (bHome)
        {
            ULBInteractionSubsystem::PushMessage(this,TEXT("내 거점 · F 식사 · 19시 이후 녹색 매트 E 취침"));
            ULBInteractionSubsystem::NotifyProgressChanged(this);
        }
    }
}

