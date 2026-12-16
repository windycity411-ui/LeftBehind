#include "LBWorkbenchActor.h"
#include "InventoryComponent.h"
#include "SkillComponent.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"
#include "UObject/ConstructorHelpers.h"

ALBWorkbenchActor::ALBWorkbenchActor()
{
    InteractionText=FText::FromString(TEXT("작업대 제작"));
    bSingleUse=false;
    
    static ConstructorHelpers::FObjectFinder<UStaticMesh> Cube(TEXT("/Engine/BasicShapes/Cube.Cube"));
    if (Cube.Succeeded()) Mesh->SetStaticMesh(Cube.Object);
}
bool ALBWorkbenchActor::TryCraft(AActor* User)
{
    if (!IsValid(User) || !Recipes || !CanInteract_Implementation(User) || FVector::DistSquared(User->GetActorLocation(),GetActorLocation())>FMath::Square(300.f)) return false;
    auto* Inv=User->FindComponentByClass<UInventoryComponent>();
    auto* Skills=User->FindComponentByClass<USkillComponent>();
    const auto* R=Recipes->FindRow<FRecipeRow>(RecipeId,TEXT("Workbench"));
    if (!Inv || !Skills || !R || R->OutputItemId.IsNone() || R->OutputCount<=0 || R->Inputs.IsEmpty() || Skills->GetStage(R->SkillId)<RequiredStage || Skills->GetStage(R->SkillId)==ESkillStage::Unknown) return false;
    TMap<FName,int32> Costs;
    for (const auto& I:R->Inputs) {
        if (I.ItemId.IsNone() || I.Count<=0 || I.Count>10000 || Costs.FindRef(I.ItemId)>10000-I.Count) return false;
        Costs.FindOrAdd(I.ItemId)+=I.Count;
    }
    for (const auto& C:Costs) if (!Inv->HasItem(C.Key,C.Value)) return false;
    const auto Before=Inv->GetEntries();
    const auto SkillsBefore=Skills->GetSkills();
    bool bCouldTry=false; float Chance=0;
    const bool bSuccess=Skills->AttemptSkill(R->SkillId,R->Difficulty,bCouldTry,Chance);
    if (!bCouldTry) return false;
    for (const auto& C:Costs) {
        if (!Inv->RemoveItem(C.Key,bSuccess?C.Value:FMath::Max(1,C.Value/2))) {
            Inv->RestoreEntries(Before); Skills->RestoreSkills(SkillsBefore); return false;
        }
    }
    if (bSuccess && Inv->AddItem(R->OutputItemId,R->OutputCount)!=R->OutputCount) {
        Inv->RestoreEntries(Before); Skills->RestoreSkills(SkillsBefore); return false;
    }
    ULBInteractionSubsystem::NotifyProgressChanged(this);
    ULBInteractionSubsystem::PushMessage(this,bSuccess?TEXT("제작 성공"):TEXT("제작 실패: 일부 재료 손실"));
    return bSuccess;
}
void ALBWorkbenchActor::Interact_Implementation(AActor* User) { TryCraft(User); }
