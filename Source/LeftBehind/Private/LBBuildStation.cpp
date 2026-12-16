#include "LBBuildStation.h"
#include "InventoryComponent.h"
#include "SkillComponent.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"
#include "UObject/ConstructorHelpers.h"
#include "Engine/World.h"

ALBBuildStation::ALBBuildStation()
{
    InteractionText=FText::FromString(TEXT("구조물 설치"));
    bSingleUse=false;
    
    static ConstructorHelpers::FObjectFinder<UStaticMesh> Cube(TEXT("/Engine/BasicShapes/Cube.Cube"));
    if (Cube.Succeeded()) Mesh->SetStaticMesh(Cube.Object);
}
bool ALBBuildStation::TryBuild(AActor* User)
{
    if (!IsValid(User) || !StructureClass || MaterialId.IsNone() || MaterialCount<=0 || HalfExtent.GetMin()<=0 || !CanInteract_Implementation(User) || FVector::DistSquared(User->GetActorLocation(),GetActorLocation())>FMath::Square(300.f)) return false;
    auto* Inv=User->FindComponentByClass<UInventoryComponent>();
    if (!Inv || !Inv->HasItem(MaterialId,MaterialCount)) return false;
    FCollisionQueryParams Params; Params.AddIgnoredActor(User);
    const FVector Target=User->GetActorLocation()+User->GetActorForwardVector()*300.f;
    FHitResult Ground;
    if (!GetWorld()->LineTraceSingleByChannel(Ground,Target+FVector(0,0,200),Target-FVector(0,0,500),ECC_Visibility,Params) || Ground.ImpactNormal.Z<0.9f) return false;
    const FVector Location=Ground.ImpactPoint+FVector(0,0,HalfExtent.Z+2);
    const FRotator Rotation(0,User->GetActorRotation().Yaw,0);
    if (GetWorld()->OverlapBlockingTestByChannel(Location,Rotation.Quaternion(),ECC_WorldStatic,FCollisionShape::MakeBox(HalfExtent),Params)) return false;
    FActorSpawnParameters Spawn; Spawn.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
    AActor* Built=GetWorld()->SpawnActor<AActor>(StructureClass,Location,Rotation,Spawn);
    if (!Built) return false;
    if (!Inv->RemoveItem(MaterialId,MaterialCount)) { Built->Destroy(); return false; }
    Built->Tags.AddUnique(TEXT("LB_PlayerBuilt"));
    ULBInteractionSubsystem::NotifyProgressChanged(this);
    ULBInteractionSubsystem::PushMessage(this,TEXT("구조물 설치 완료 (저장 연결 전)"));
    return true;
}
void ALBBuildStation::Interact_Implementation(AActor* User) { TryBuild(User); }
