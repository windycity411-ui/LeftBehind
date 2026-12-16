#include "LBBuildStation.h"
#include "LBBuiltStructure.h"
#include "InventoryComponent.h"
#include "SkillComponent.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"
#include "UObject/ConstructorHelpers.h"
#include "Engine/World.h"
#include "Engine/OverlapResult.h"
#include "Components/PrimitiveComponent.h"

ALBBuildStation::ALBBuildStation()
{
    InteractionText=FText::FromString(TEXT("구조물 설치"));
    bSingleUse=false;
    StructureClass=ALBBuiltStructure::StaticClass();
    
    static ConstructorHelpers::FObjectFinder<UStaticMesh> Cube(TEXT("/Engine/BasicShapes/Cube.Cube"));
    if (Cube.Succeeded()) Mesh->SetStaticMesh(Cube.Object);
}
bool ALBBuildStation::TryBuild(AActor* User)
{
    auto Fail=[this](const FString& Reason){ ULBInteractionSubsystem::PushMessage(this,Reason); return false; };
    if (!IsValid(User) || !StructureClass || !StructureClass->IsChildOf(ALBBuiltStructure::StaticClass()) || MaterialId.IsNone() || MaterialCount<=0 || HalfExtent.GetMin()<=0 || !CanInteract_Implementation(User) || FVector::DistSquared(User->GetActorLocation(),GetActorLocation())>FMath::Square(300.f)) return Fail(TEXT("건설 설정 또는 접근 거리 확인"));
    auto* Inv=User->FindComponentByClass<UInventoryComponent>();
    if (!Inv || !Inv->HasItem(MaterialId,MaterialCount)) return Fail(FString::Printf(TEXT("재료 부족: %s %d개"),*MaterialId.ToString(),MaterialCount));
    FCollisionQueryParams Params; Params.AddIgnoredActor(User);
    const FVector Target=User->GetActorLocation()+User->GetActorForwardVector()*300.f;
    FHitResult Ground;
    if (!GetWorld()->LineTraceSingleByChannel(Ground,Target+FVector(0,0,200),Target-FVector(0,0,500),ECC_Visibility,Params) || Ground.ImpactNormal.Z<0.9f) return Fail(TEXT("평평한 땅이 아닙니다"));
    const FVector Location=Ground.ImpactPoint+FVector(0,0,HalfExtent.Z+2);
    const FRotator Rotation(0,User->GetActorRotation().Yaw,0);
    FCollisionQueryParams OverlapParams;
    FCollisionObjectQueryParams Objects; Objects.AddObjectTypesToQuery(ECC_WorldStatic); Objects.AddObjectTypesToQuery(ECC_WorldDynamic); Objects.AddObjectTypesToQuery(ECC_Pawn);
    // 구역(ZoneVolume) 같은 트리거는 무시하고, 실제로 몸을 막는 물체만 설치 방해로 판정
    TArray<FOverlapResult> Overlaps;
    GetWorld()->OverlapMultiByObjectType(Overlaps,Location,Rotation.Quaternion(),Objects,FCollisionShape::MakeBox(HalfExtent),OverlapParams);
    for (const FOverlapResult& Hit:Overlaps)
    {
        const UPrimitiveComponent* Comp=Hit.GetComponent();
        if (Comp && Comp->IsCollisionEnabled() && Comp->GetCollisionResponseToChannel(ECC_Pawn)==ECR_Block)
            return Fail(TEXT("설치 공간이 막혀 있습니다"));
    }
    FActorSpawnParameters Spawn; Spawn.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
    AActor* Built=GetWorld()->SpawnActor<AActor>(StructureClass,Location,Rotation,Spawn);
    if (!Built) return Fail(TEXT("구조물 생성 실패"));
    if (!Inv->RemoveItem(MaterialId,MaterialCount)) { Built->Destroy(); return Fail(TEXT("재료 차감 실패")); }
    CastChecked<ALBBuiltStructure>(Built)->StableId=FGuid::NewGuid();
    Built->Tags.AddUnique(TEXT("LB_PlayerBuilt"));
    ULBInteractionSubsystem::NotifyProgressChanged(this);
    ULBInteractionSubsystem::PushMessage(this,TEXT("구조물 설치 완료"));
    return true;
}
void ALBBuildStation::Interact_Implementation(AActor* User) { TryBuild(User); }
