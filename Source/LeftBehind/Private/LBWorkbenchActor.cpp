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
    static ConstructorHelpers::FObjectFinder<UDataTable> Table(TEXT("/Game/Data/DT_Recipes.DT_Recipes"));
    if (Table.Succeeded()) Recipes=Table.Object;
    
    static ConstructorHelpers::FObjectFinder<UStaticMesh> Cube(TEXT("/Engine/BasicShapes/Cube.Cube"));
    if (Cube.Succeeded()) Mesh->SetStaticMesh(Cube.Object);
}
bool ALBWorkbenchActor::TryCraft(AActor* User)
{
    auto Fail=[this](const FString& Reason){ ULBInteractionSubsystem::PushMessage(this,Reason); return false; };
    if (!IsValid(User) || !Recipes || !CanInteract_Implementation(User) || FVector::DistSquared(User->GetActorLocation(),GetActorLocation())>FMath::Square(300.f)) return Fail(TEXT("작업대 접근 또는 설정 확인 필요"));
    auto* Inv=User->FindComponentByClass<UInventoryComponent>();
    auto* Skills=User->FindComponentByClass<USkillComponent>();
    const auto* R=Recipes->FindRow<FRecipeRow>(RecipeId,TEXT("Workbench"));
    if (!Inv || !Skills || !R || R->OutputItemId.IsNone() || R->OutputCount<=0 || R->Inputs.IsEmpty() || Skills->GetStage(R->SkillId)<RequiredStage || Skills->GetStage(R->SkillId)==ESkillStage::Unknown) return Fail(TEXT("레시피 또는 숙련 조건 부족"));
    TMap<FName,int32> Costs;
    for (const auto& I:R->Inputs) {
        if (I.ItemId.IsNone() || I.Count<=0 || I.Count>10000 || Costs.FindRef(I.ItemId)>10000-I.Count) return false;
        Costs.FindOrAdd(I.ItemId)+=I.Count;
    }
    for (const auto& C:Costs) if (!Inv->HasItem(C.Key,C.Value)) return Fail(FString::Printf(TEXT("재료 부족: %s %d개 필요"),*C.Key.ToString(),C.Value));
    const auto Before=Inv->GetEntries();
    const auto SkillsBefore=Skills->GetSkills();
    bool bCouldTry=false; float Chance=0;
    const bool bSuccess=Skills->AttemptSkill(R->SkillId,R->Difficulty,bCouldTry,Chance);
    if (!bCouldTry) return false;
    for (const auto& C:Costs) {
        if (!Inv->RemoveItem(C.Key,bSuccess?C.Value:FMath::Max(1,C.Value/2))) {
            Inv->RestoreEntries(Before); Skills->RestoreSkills(SkillsBefore); return Fail(TEXT("제작 처리 실패: 재료 또는 인벤토리 공간 확인"));
        }
    }
    const FName Output=bSuccess?R->OutputItemId:R->FailItemId;
    const int32 Count=bSuccess?R->OutputCount:R->FailCount;
    if (!Output.IsNone() && Count>0 && Inv->AddItem(Output,Count)!=Count) {
        Inv->RestoreEntries(Before); Skills->RestoreSkills(SkillsBefore); return false;
    }
    ULBInteractionSubsystem::NotifyProgressChanged(this);
    ULBInteractionSubsystem::PushMessage(this,bSuccess?TEXT("제작 성공"):TEXT("제작 실패: 일부 재료 손실"));
    return bSuccess;
}
void ALBWorkbenchActor::Interact_Implementation(AActor* User) { TryCraft(User); }
