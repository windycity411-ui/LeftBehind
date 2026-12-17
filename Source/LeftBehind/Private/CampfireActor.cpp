// LeftBehind - 모닥불 + 요리

#include "CampfireActor.h"
#include "LBRecipeDetails.h"
#include "Engine/GameViewportClient.h"
#include "Engine/World.h"
#include "GameFramework/Pawn.h"
#include "GameFramework/PlayerController.h"
#include "Widgets/Input/SButton.h"
#include "Widgets/SCompoundWidget.h"
#include "InputCoreTypes.h"
#include "Widgets/Layout/SBorder.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Layout/SScrollBox.h"
#include "Widgets/SBoxPanel.h"
#include "Widgets/Text/STextBlock.h"
#include "LBInterior.h"
#include "SkillComponent.h"
#include "InventoryComponent.h"
#include "SurvivalComponent.h"
#include "LBDataLibrary.h"
#include "LBWorldStateSubsystem.h"
#include "LBInteractionSubsystem.h"
#include "Components/StaticMeshComponent.h"
#include "Components/PointLightComponent.h"
#include "Engine/StaticMesh.h"
#include "UObject/ConstructorHelpers.h"

namespace
{
    class SLBKitchenKeys final : public SCompoundWidget
    {
    public:
        SLATE_BEGIN_ARGS(SLBKitchenKeys) {}
            SLATE_DEFAULT_SLOT(FArguments, Content)
            SLATE_EVENT(FSimpleDelegate, OnDismiss)
        SLATE_END_ARGS()
        void Construct(const FArguments& Args)
        {
            Dismiss = Args._OnDismiss;
            ChildSlot[Args._Content.Widget];
        }
        virtual FReply OnPreviewKeyDown(const FGeometry&, const FKeyEvent& Event) override
        {
            if (Event.GetKey() != EKeys::Escape && Event.GetKey() != EKeys::E)
                return FReply::Unhandled();
            if (!Event.IsRepeat()) Dismiss.ExecuteIfBound();
            return FReply::Handled();
        }
    private:
        FSimpleDelegate Dismiss;
    };
}

ACampfireActor::ACampfireActor()
{
	static ConstructorHelpers::FObjectFinder<UStaticMesh> Cyl(TEXT("/Game/LevelPrototyping/Meshes/SM_Cylinder.SM_Cylinder"));
	if (Cyl.Succeeded())
	{
		Mesh->SetStaticMesh(Cyl.Object);
	}
	Mesh->SetRelativeScale3D(FVector(0.6f, 0.6f, 0.15f));

	UPointLightComponent* Fire = CreateDefaultSubobject<UPointLightComponent>(TEXT("FireLight"));
	Fire->SetupAttachment(Mesh);
	Fire->SetRelativeLocation(FVector(0.f, 0.f, 300.f));
	Fire->SetLightColor(FLinearColor(1.f, 0.45f, 0.15f));
	Fire->SetIntensityUnits(ELightUnits::Candelas);
	Fire->SetIntensity(40.f);
	Fire->SetAttenuationRadius(800.f);
}

void ACampfireActor::BeginPlay()
{
	Super::BeginPlay();
    // P3 cooktops use the recipe system without becoming heat sources.
    if (Cast<ALBInterior>(GetOwner()))
    {
        if (auto* Light = FindComponentByClass<UPointLightComponent>()) Light->SetVisibility(false);
        return;
    }
	if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
	{
		WS->RegisterCampfire(this);
	}
}

FText ACampfireActor::GetInteractionText_Implementation() const
{
	if (Cast<ALBInterior>(GetOwner())) return FText::FromString(TEXT("거점 조리대 · 요리 및 농업용수 보충"));
    return NSLOCTEXT("LeftBehind", "Cook", "모닥불 · 요리 및 농업용수 보충");
}

void ACampfireActor::CloseKitchen()
{
    if (KitchenMenu.IsValid())
    {
        if (GetWorld() && GetWorld()->GetGameViewport())
            GetWorld()->GetGameViewport()->RemoveViewportWidgetContent(KitchenMenu.ToSharedRef());
        KitchenMenu.Reset();
    }
    if (auto* PC = KitchenController.Get())
    {
        PC->SetInputMode(FInputModeGameOnly());
        PC->bShowMouseCursor = false;
    }
    KitchenController.Reset();
}

void ACampfireActor::EndPlay(const EEndPlayReason::Type Reason)
{
    CloseKitchen();
    Super::EndPlay(Reason);
}

void ACampfireActor::Interact_Implementation(AActor* User)
{
    auto* Pawn = Cast<APawn>(User);
    auto* PC = Pawn ? Cast<APlayerController>(Pawn->GetController()) : nullptr;
    auto* Viewport = GetWorld() ? GetWorld()->GetGameViewport() : nullptr;
    if (!PC || !PC->IsLocalController() || !Viewport || !CanInteract_Implementation(User)) return;
    const auto* Bag = User->FindComponentByClass<UInventoryComponent>();
    const auto* Skills = User->FindComponentByClass<USkillComponent>();
    if (!Bag || !Skills) return;
    CloseKitchen();
    KitchenController = PC;
    TWeakObjectPtr<ACampfireActor> WeakFire(this);
    TWeakObjectPtr<AActor> WeakUser(User);
    TSharedRef<SVerticalBox> Rows = SNew(SVerticalBox);
    auto AddChoice = [&](FName Id, const FString& Label, bool Enabled)
    {
        Rows->AddSlot().AutoHeight().Padding(4)
        [
            SNew(SButton).IsEnabled(Enabled).Text(FText::FromString(Label))
            .OnClicked_Lambda([WeakFire, WeakUser, Id]()
            {
                if (auto* Fire = WeakFire.Get())
                {
                    Fire->CloseKitchen();
                    Fire->ApplyChoice(WeakUser.Get(), Id);
                }
                return FReply::Handled();
            })
        ];
    };

    const int32 Held = Bag->GetCount(TEXT("FarmWater"));
    AddChoice(NAME_None, FString::Printf(TEXT("농업용수 3개까지 보충   · 현재 %d개"), Held), LBHarvest::Refill(Held) > 0);
    TArray<TPair<FName, FRecipeRow>> Recipes;
    ULBDataLibrary::GetAllRecipes(Recipes);
    for (const auto& Pair : Recipes)
    {
        if (Pair.Value.SkillId != TEXT("Cooking") || Pair.Key.ToString().StartsWith(TEXT("Craft"))) continue;
        FString Detail;
        const bool Ready = LBRecipeDetails::Describe(Pair.Value, *Bag, Detail);
        if (Detail.IsEmpty()) continue;
        const bool Learned = Skills->GetStage(Pair.Value.SkillId) != ESkillStage::Unknown;
        const auto* Survival = User->FindComponentByClass<USurvivalComponent>();
        const int32 Penalty = Survival ? Survival->GetDifficultyPenalty() : 0;
        Detail += TEXT("\n") + Skills->ActionHint(Pair.Value.SkillId, Pair.Value.Difficulty + Penalty, ESkillStage::Studied);
        AddChoice(Pair.Key, Detail, Ready && Learned);
    }
    TSharedRef<SButton> Close = SNew(SButton).Text(FText::FromString(TEXT("닫기")))
        .OnClicked_Lambda([WeakFire]()
        {
            if (auto* Fire = WeakFire.Get()) Fire->CloseKitchen();
            return FReply::Handled();
        });
    KitchenMenu = SNew(SLBKitchenKeys)
        .OnDismiss_Lambda([WeakFire]() { if (auto* Fire = WeakFire.Get()) Fire->CloseKitchen(); })
    [
    SNew(SBox).HAlign(HAlign_Center).VAlign(VAlign_Center)
    [
        SNew(SBorder).Padding(18)
        [
            SNew(SVerticalBox)
            + SVerticalBox::Slot().AutoHeight()[SNew(STextBlock).Text(FText::FromString(TEXT("요리 선택   · 식사는 F")))]
            + SVerticalBox::Slot().AutoHeight().Padding(0,8)
            [SNew(SBox).WidthOverride(440).HeightOverride(320)[SNew(SScrollBox)+SScrollBox::Slot()[Rows]]]
            + SVerticalBox::Slot().AutoHeight()[Close]
        ]
    ]
    ];
    Viewport->AddViewportWidgetContent(KitchenMenu.ToSharedRef(), 60);
    FInputModeUIOnly Mode;
    TSharedPtr<SWidget> FocusTarget = Close;
    Mode.SetWidgetToFocus(FocusTarget);
    PC->SetInputMode(Mode);
    PC->bShowMouseCursor = true;
}

void ACampfireActor::ApplyChoice(AActor* User, FName Id)
{
    if (!IsValid(User) || !CanInteract_Implementation(User) ||
        FVector::DistSquared(User->GetActorLocation(), GetActorLocation()) > FMath::Square(350.f))
    {
        ULBInteractionSubsystem::PushMessage(this, TEXT("조리대 가까이에서 다시 시도하세요"));
        return;
    }
    auto* Bag = User->FindComponentByClass<UInventoryComponent>();
    auto* Skills = User->FindComponentByClass<USkillComponent>();
    if (!Bag || !Skills) return;
    if (Id.IsNone())
    {
        FItemRow Water;
        if (!ULBDataLibrary::GetItem(TEXT("FarmWater"), Water))
        {
            ULBInteractionSubsystem::PushMessage(this, TEXT("농업용수 데이터 없음 · DT_Items 확인"));
            return;
        }
        const int32 Amount = LBHarvest::Refill(Bag->GetCount(TEXT("FarmWater")));
        if (Amount <= 0) return;
        const int32 Added = Bag->AddItem(TEXT("FarmWater"), Amount);
        ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("농업용수 %d개 보충"), Added));
        if (Added) ULBInteractionSubsystem::NotifyProgressChanged(this);
        return;
    }

    TArray<TPair<FName,FRecipeRow>> Recipes;
    ULBDataLibrary::GetAllRecipes(Recipes);
    const auto* Selected = Recipes.FindByPredicate([Id](const auto& Pair){ return Pair.Key == Id; });
    if (!Selected || Id.ToString().StartsWith(TEXT("Craft"))) return;
    const auto& Recipe = Selected->Value;
    TMap<FName,int32> Costs;
    if (Recipe.SkillId != TEXT("Cooking") || Skills->GetStage(Recipe.SkillId) == ESkillStage::Unknown ||
        !LBRecipeDetails::Costs(Recipe, Costs)) return;

    const auto Before = Bag->GetEntries();
    const auto SkillBefore = Skills->GetSkills();
    for (const auto& Cost : Costs)
    {
        if (!Bag->RemoveItem(Cost.Key, Cost.Value))
        {
            Bag->RestoreEntries(Before);
            ULBInteractionSubsystem::PushMessage(this, TEXT("재료 부족 · 가방을 확인하세요"));
            return;
        }
    }
    const auto* Survival = User->FindComponentByClass<USurvivalComponent>();
    const int32 Penalty = Survival ? Survival->GetDifficultyPenalty() : 0;
    bool CouldTry = false;
    float Chance = 0.f;
    const bool Success = Skills->AttemptSkill(Recipe.SkillId, Recipe.Difficulty + Penalty, CouldTry, Chance);
    const FName Output = Success ? Recipe.OutputItemId : Recipe.FailItemId;
    const int32 Count = Success ? Recipe.OutputCount : Recipe.FailCount;
    if (!CouldTry || (!Output.IsNone() && (Count <= 0 || Bag->AddItem(Output, Count) != Count)))
    {
        Bag->RestoreEntries(Before);
        Skills->RestoreSkills(SkillBefore);
        ULBInteractionSubsystem::PushMessage(this, TEXT("조리 불가 · 재료 복원 완료. 가방 공간과 기술을 확인하세요"));
        return;
    }
    if (Success)
    {
        if (auto* WS = ULBWorldStateSubsystem::Get(this))
            WS->AddFlag(FName(*FString::Printf(TEXT("Cooked.%s"), *Output.ToString())));
    }
    const FString Result = Output.IsNone() ? FString(TEXT("재료 소진")) : ULBDataLibrary::GetItemName(Output).ToString();
    ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("요리 %s · %s (성공 확률 %d%%)"),
        Success ? TEXT("성공") : TEXT("실패"), *Result, FMath::RoundToInt(Chance * 100.f)));
    BP_OnInteracted(User);
    ULBInteractionSubsystem::NotifyProgressChanged(this);
}
