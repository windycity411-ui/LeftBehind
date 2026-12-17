#include "LBRunLayout.h"
#include "LBMasteryRules.h"
#include "LBInterior.h"
#include "LBDataLibrary.h"
#include "RelicActor.h"
#include "CompanionActor.h"
#include "ItemPickupActor.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/World.h"
#include "EngineUtils.h"

namespace
{
    const FName RecipeBook(TEXT("RecipeNotebook"));
    const FName GardenBook(TEXT("FarmDiary"));
    const FName WorkshopBook(TEXT("WeldingTextbook"));
    const FName PowerBook(TEXT("ElectricianNote"));
    const FName BikeBook(TEXT("BikeManual"));

    void ShuffleAssignments(TArray<FName> Keys, TMap<FName,FName>& Result, LBMastery::Stream& Rng)
    {
        Keys.Sort([](FName A, FName B){ return A.LexicalLess(B); });
        TArray<FName> Values;
        for (FName Key : Keys) Values.Add(Result.FindChecked(Key));
        Rng.Shuffle(Values, Values.Num());
        for (int32 I=0; I<Keys.Num(); ++I) Result[Keys[I]]=Values[I];
    }

    template<class T>
    T* RoomActor(ALBInterior* Room, FName Name, FVector Point)
    {
        auto* World = Room->GetWorld();
        for (TActorIterator<T> It(World); It; ++It)
            if (It->GetFName()==Name) return *It;
        FActorSpawnParameters Params;
        Params.Name = Name;
        Params.NameMode = FActorSpawnParameters::ESpawnActorNameMode::Required_ReturnNull;
        Params.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
        return World->SpawnActor<T>(Room->GetActorTransform().TransformPosition(Point), Room->GetActorRotation(), Params);
    }
}

void FLBRunLayout::Generate(UWorld* World)
{
    *this = FLBRunLayout();
    Seed = FGuid::NewGuid().A | 1u;
    LBMastery::Stream Rng{Seed};
    TArray<int32> Rooms;
    for (TActorIterator<ALBInterior> It(World); It; ++It)
        if (It->WayId) Rooms.AddUnique(It->WayId);
    Rooms.Sort();
    Rng.Shuffle(Rooms, Rooms.Num());

    // Only ordinary, unpowered records can move. No letters, video or quest tools.
    TArray<FName> Missing{RecipeBook, GardenBook, WorkshopBook, BikeBook, PowerBook};
    TArray<FName> Domestic, Technical;
    for (TActorIterator<ARelicActor> It(World); It; ++It)
    {
        const FName Id = It->RelicId;
        if (Id!=RecipeBook && Id!=GardenBook && Id!=WorkshopBook && Id!=BikeBook && Id!=PowerBook) continue;
        const auto Data = It->GetRelicData();
        if (Data.bRequiresPower || Data.RelicType!=ERelicType::Record || !It->bInteractionEnabled) continue;
        Missing.Remove(Id);
        Books.Add(It->GetFName(),Id);
        (Id==RecipeBook || Id==GardenBook ? Domestic : Technical).Add(It->GetFName());
    }
    ShuffleAssignments(Domestic, Books, Rng);
    ShuffleAssignments(Technical, Books, Rng);

    // Populate absent manuals only, prioritizing food when fewer rooms exist.
    auto Available = Rooms;
    for (const FName Id : Missing)
    {
        const int32 Index = LBMastery::RoomIndex(Available, Available.Num(), Id==RecipeBook || Id==GardenBook);
        if (Index<0) break;
        RoomBooks.Add(Available[Index],Id);
        Available.RemoveAt(Index);
    }
    if (Rooms.Num())
    {
        VisitorWay=Rooms[Rng.Pick(Rooms.Num())];
        Visitor=1+Rng.Pick(2);
    }

    TArray<FName> Food;
    for (TActorIterator<AItemPickupActor> It(World); It; ++It)
    {
        if (It->InitialIndoorCount<=0) continue;
        const FName Key=It->GetFName();
        Supplies.Add(Key,It->ItemId);
        if (It->ItemId==TEXT("InstantNoodles") || It->ItemId==TEXT("Vegetables")) Food.Add(Key);
    }
    ShuffleAssignments(Food,Supplies,Rng);
    TArray<FName> Keys;
    Supplies.GetKeys(Keys);
    Keys.Sort([](FName A, FName B){ return A.LexicalLess(B); });
    for (const FName Key : Keys)
    {
        const FName Id=Supplies[Key];
        // Keep rice at the starting apartment and tools at their authored locations.
        const int32 Count = Id==TEXT("Vegetables") ? 3+int32(Rng.Pick(2)) :
            Id==TEXT("InstantNoodles") ? 2+int32(Rng.Pick(2)) :
            Id==TEXT("Rice") ? 1+int32(Rng.Pick(2)) : 1;
        Stock.Add(Key,Count);
    }
}

void FLBRunLayout::Apply(UWorld* World) const
{
    if (!Seed || !World) return;
    for (TActorIterator<ARelicActor> It(World); It; ++It)
        if (const FName* Id=Books.Find(It->GetFName())) It->RelicId=*Id;
    for (TActorIterator<AItemPickupActor> It(World); It; ++It)
    {
        if (It->InitialIndoorCount<=0) continue;
        const FName Key=It->GetFName();
        if (const FName* Id=Supplies.Find(Key))
        {
            It->ItemId=*Id;
            It->InitialIndoorCount=FMath::Clamp(Stock.FindRef(Key),1,10);
            It->Count=It->InitialIndoorCount;
        }
    }
    for (TActorIterator<ALBInterior> It(World); It; ++It)
    {
        const int32 Way=It->WayId;
        if (const FName* Id=RoomBooks.Find(Way))
        {
            const FName Name(*FString::Printf(TEXT("LB_RunBook_%d"),Way));
            FRelicRow Row;
            if (ULBDataLibrary::GetRelic(*Id,Row))
            {
                // Keep clear of the large counter pickup target and the doorway.
                if (auto* Book=RoomActor<ARelicActor>(*It,Name,FVector(455,325,11)))
                {
                    Book->RelicId=*Id;
                    if (auto* Shape=Book->FindComponentByClass<UStaticMeshComponent>())
                    {
                        Shape->SetWorldScale3D(FVector(.42,.52,.12));
                        Shape->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
                        Shape->SetCollisionResponseToAllChannels(ECR_Ignore);
                        Shape->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
                    }
                }
            }
            else UE_LOG(LogTemp,Warning,TEXT("P5 missing record %s"),*Id->ToString());
        }
        if (VisitorWay!=Way || !Visitor) continue;
        auto* Person=RoomActor<ACompanionActor>(*It,FName(TEXT("LB_RunVisitor")),FVector(365,-325,90));
        if (!Person) continue;
        Person->CompanionId=Visitor==1 ? FName(TEXT("Run.Harin")) : FName(TEXT("Run.Jun"));
        Person->DisplayName=FText::FromString(Visitor==1 ? TEXT("하린") : TEXT("준"));
        Person->Greeting=FText::FromString(Visitor==1 ?
            TEXT("난 하린이야. 조리대에서 물을 받아 봐. 비 오는 날엔 밭에 물을 안 줘도 돼.") :
            TEXT("난 준이야. 물자를 남김없이 챙겨 봐. 두 번만 해 보면 식재료를 더 찾아낼 수 있어."));
        Person->TeachSkillId=NAME_None;
        Person->LearnSkillId=NAME_None;
    }
}
