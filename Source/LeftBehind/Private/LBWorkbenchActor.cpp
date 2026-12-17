#include "LBWorkbenchActor.h"
#include "LBRecipeDetails.h"
#include "SkillComponent.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"
#include "UObject/ConstructorHelpers.h"
#include "Engine/DataTable.h"
#include "Engine/World.h"
#include "Engine/GameViewportClient.h"
#include "GameFramework/Pawn.h"
#include "GameFramework/PlayerController.h"
#include "Widgets/Layout/SBorder.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Layout/SScrollBox.h"
#include "Widgets/SBoxPanel.h"
#include "Widgets/Input/SButton.h"
#include "Widgets/Text/STextBlock.h"

namespace
{
    ESkillStage CraftStage(FName Id, ESkillStage Base)
    {
        return Id == TEXT("CraftPlankBatch") && Base < ESkillStage::Familiar ? ESkillStage::Familiar : Base;
    }
}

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
    if (!Inv || !Skills || !R || R->OutputItemId.IsNone() || R->OutputCount<=0 || R->Inputs.IsEmpty() || Skills->GetStage(R->SkillId)<CraftStage(RecipeId, RequiredStage) || Skills->GetStage(R->SkillId)==ESkillStage::Unknown) return Fail(TEXT("레시피 또는 숙련 조건 부족"));
    TMap<FName,int32> Costs;
    if (!RecipeId.ToString().StartsWith(TEXT("Craft")) || !LBRecipeDetails::Costs(*R, Costs)) return false;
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
        Inv->RestoreEntries(Before); Skills->RestoreSkills(SkillsBefore); return Fail(TEXT("가방 공간 부족 · 재료를 돌려받았습니다"));
    }
    ULBInteractionSubsystem::NotifyProgressChanged(this);
    ULBInteractionSubsystem::PushMessage(this,bSuccess?TEXT("제작 성공"):TEXT("제작 실패: 일부 재료 손실"));
    return bSuccess;
}
void ALBWorkbenchActor::CloseCraftMenu()
{
    if (CraftMenu.IsValid())
    {
        if (UWorld* World = GetWorld())
            if (UGameViewportClient* Viewport = World->GetGameViewport())
                Viewport->RemoveViewportWidgetContent(CraftMenu.ToSharedRef());
        CraftMenu.Reset();
    }
    if (APlayerController* PC = MenuController.Get())
    {
        PC->SetInputMode(FInputModeGameOnly());
        PC->bShowMouseCursor = false;
    }
    MenuController.Reset();
}

void ALBWorkbenchActor::EndPlay(const EEndPlayReason::Type Reason)
{
    CloseCraftMenu();
    Super::EndPlay(Reason);
}

void ALBWorkbenchActor::Interact_Implementation(AActor* User)
{
    if (!IsValid(User) || !Recipes || !CanInteract_Implementation(User) ||
        FVector::DistSquared(User->GetActorLocation(), GetActorLocation()) > FMath::Square(300.f)) return;
    APawn* Pawn = Cast<APawn>(User);
    APlayerController* PC = Pawn ? Cast<APlayerController>(Pawn->GetController()) : nullptr;
    UGameViewportClient* Viewport = GetWorld() ? GetWorld()->GetGameViewport() : nullptr;
    if (!PC || !PC->IsLocalController() || !Viewport) return;
    CloseCraftMenu();
    MenuController = PC;
    TWeakObjectPtr<ALBWorkbenchActor> Self(this);
    TWeakObjectPtr<AActor> WeakUser(User);
    TSharedRef<SVerticalBox> Rows = SNew(SVerticalBox);
    TArray<FName> Names = Recipes->GetRowNames();
    Names.Sort([](const FName& A, const FName& B){ return A.ToString() < B.ToString(); });
    for (FName Id : Names)
    {
        if (!Id.ToString().StartsWith(TEXT("Craft"))) continue;
        const FRecipeRow* R = Recipes->FindRow<FRecipeRow>(Id, TEXT("CraftMenu"));
        if (!R) continue;
        FString Detail;
        const auto* Bag = User->FindComponentByClass<UInventoryComponent>();
        if (!Bag) continue;
        const bool bReady = LBRecipeDetails::Describe(*R, *Bag, Detail);
        if (Detail.IsEmpty()) continue;
        const USkillComponent* Skills = User->FindComponentByClass<USkillComponent>();
        const auto Need = CraftStage(Id, RequiredStage);
        const bool bUnlocked = Skills && Skills->GetStage(R->SkillId) != ESkillStage::Unknown &&
            Skills->GetStage(R->SkillId) >= Need;
        if (Skills) Detail += TEXT("\n") + Skills->ActionHint(R->SkillId, R->Difficulty, Need);
        Rows->AddSlot().AutoHeight().Padding(4)
        [
            SNew(SButton).IsEnabled(bUnlocked && bReady)
            .OnClicked_Lambda([Self, WeakUser, Id]()
            {
                if (ALBWorkbenchActor* Workbench = Self.Get())
                {
                    Workbench->RecipeId = Id;
                    Workbench->TryCraft(WeakUser.Get());
                    Workbench->CloseCraftMenu();
                }
                return FReply::Handled();
            })
            [SNew(STextBlock).Text(FText::FromString(Detail))]
        ];
    }
    TSharedRef<SWidget> Menu = SNew(SBorder).Padding(20)
        [SNew(SVerticalBox)
            + SVerticalBox::Slot().AutoHeight()[SNew(STextBlock).Text(FText::FromString(TEXT("제작 레시피 선택")))]
            + SVerticalBox::Slot().AutoHeight().Padding(0,8)
            [SNew(SBox).HeightOverride(320).WidthOverride(440)[SNew(SScrollBox)+SScrollBox::Slot()[Rows]]]
            + SVerticalBox::Slot().AutoHeight()
            [SNew(SButton).Text(FText::FromString(TEXT("닫기"))).OnClicked_Lambda([Self]()
            {
                if (ALBWorkbenchActor* Workbench = Self.Get()) Workbench->CloseCraftMenu();
                return FReply::Handled();
            })]
        ];
    CraftMenu = SNew(SBox).HAlign(HAlign_Center).VAlign(VAlign_Center)[Menu];
    Viewport->AddViewportWidgetContent(CraftMenu.ToSharedRef(), 60);
    FInputModeUIOnly Mode;
    Mode.SetWidgetToFocus(CraftMenu);
    PC->SetInputMode(Mode);
    PC->bShowMouseCursor = true;
}
