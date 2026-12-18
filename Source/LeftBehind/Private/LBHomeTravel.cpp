// [피티] P3 · instant return and relocation are separate player decisions.
#include "LBInteractionSubsystem.h"
#include "LBInterior.h"
#include "LBReturnPolicy.h"
#include "CollisionShape.h"
#include "LBUIStyle.h"
#include "LBWorldStateSubsystem.h"
#include "InteractionComponent.h"
#include "InventoryComponent.h"
#include "MountComponent.h"
#include "Components/CapsuleComponent.h"
#include "Engine/GameViewportClient.h"
#include "Engine/World.h"
#include "GameFramework/Character.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerController.h"
#include "Widgets/SCompoundWidget.h"
#include "Widgets/SOverlay.h"
#include "Widgets/SBoxPanel.h"
#include "Widgets/Input/SButton.h"
#include "Widgets/Layout/SBorder.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Text/STextBlock.h"
#include "Styling/CoreStyle.h"

namespace
{
    class SLBHomeConfirm final : public SCompoundWidget
    {
    public:
        SLATE_BEGIN_ARGS(SLBHomeConfirm) {}
            SLATE_ARGUMENT(TWeakObjectPtr<ULBInteractionSubsystem>, System)
            SLATE_ARGUMENT(FString, TargetName)
            SLATE_ARGUMENT(bool, Relocate)
        SLATE_END_ARGS()

        void Construct(const FArguments& Args)
        {
            System = Args._System;
            const bool MoveBase = Args._Relocate;
            ChildSlot
            [
                SNew(SOverlay)
                + SOverlay::Slot()
                [
                    SNew(SBorder).BorderImage(FCoreStyle::Get().GetBrush("WhiteBrush"))
                    .BorderBackgroundColor(FLinearColor(0.f,0.f,0.f,0.62f))
                ]
                + SOverlay::Slot().HAlign(HAlign_Center).VAlign(VAlign_Center)
                [
                    SNew(SBox).WidthOverride(440.f)
                    [
                        SNew(SBorder).BorderImage(&LBUI::Brushes().Panel).Padding(28.f)
                        [
                            SNew(SVerticalBox)
                            + SVerticalBox::Slot().AutoHeight()
                            [
                                SNew(STextBlock).Font(LBUI::Font(14)).ColorAndOpacity(LBUI::Amber)
                                .Text(FText::FromString(Args._TargetName))
                            ]
                            + SVerticalBox::Slot().AutoHeight().Padding(0.f,12.f)
                            [
                                SNew(STextBlock).Font(LBUI::Font(19,"Bold")).ColorAndOpacity(LBUI::Paper)
                                .Text(FText::FromString(MoveBase ? TEXT("이곳으로 거점을 이전할까요?") : TEXT("거점으로 귀환하시겠습니까?")))
                            ]
                            + SVerticalBox::Slot().AutoHeight().Padding(0.f,0.f,0.f,24.f)
                            [
                                SNew(STextBlock).Font(LBUI::Font(13)).ColorAndOpacity(LBUI::Paper)
                                .Text(FText::FromString(MoveBase ? TEXT("개인 창고와 생활 시설도 함께 옮깁니다.") : TEXT("시간 소모 없이 거점 입구로 이동합니다.")))
                            ]
                            + SVerticalBox::Slot().AutoHeight()
                            [
                                SNew(SHorizontalBox)
                                + SHorizontalBox::Slot().Padding(0.f,0.f,6.f,0.f)[Choice(TEXT("취소  Esc"),false)]
                                + SHorizontalBox::Slot().Padding(6.f,0.f,0.f,0.f)[Choice(MoveBase ? TEXT("이전 확정") : TEXT("즉시 귀환"),true)]
                            ]
                        ]
                    ]
                ]
            ];
        }

        virtual bool SupportsKeyboardFocus() const override { return true; }
        virtual FReply OnPreviewKeyDown(const FGeometry&, const FKeyEvent& Event) override
        {
            if (Event.GetKey() != EKeys::Escape) return FReply::Unhandled();
            if (System.IsValid()) System->ResolveHomeDialog(false);
            return FReply::Handled();
        }

    private:
        TWeakObjectPtr<ULBInteractionSubsystem> System;
        TSharedRef<SWidget> Choice(const TCHAR* Label, bool Accept)
        {
            return SNew(SButton).HAlign(HAlign_Center).ContentPadding(FMargin(10.f,9.f))
                .OnClicked_Lambda([Weak = System, Accept]()
                {
                    if (Weak.IsValid()) Weak->ResolveHomeDialog(Accept);
                    return FReply::Handled();
                })
                [ SNew(STextBlock).Font(LBUI::Font(14,"Bold")).ColorAndOpacity(FLinearColor::Black)
                    .Text(FText::FromString(Label)) ];
        }
    };

    bool TryDoorSpot(ACharacter* Character, const ALBInterior* Room, double Side)
    {
        // LBInterior builds a 5 cm floor and leaves the center of the entrance clear.
        const UCapsuleComponent* Capsule = Character->GetCapsuleComponent();
        float Radius, HalfHeight;
        Capsule->GetScaledCapsuleSize(Radius, HalfHeight);
        const FCollisionShape Shape = FCollisionShape::MakeCapsule(Radius, HalfHeight);
        FCollisionQueryParams Params(SCENE_QUERY_STAT(LBHomeLanding), false, Character);
        UWorld* World = Character->GetWorld();
        const FVector Spot = Room->GetActorTransform().TransformPosition(FVector(110., Side, 7. + HalfHeight));
        if (World->OverlapBlockingTestByProfile(Spot, FQuat::Identity, Capsule->GetCollisionProfileName(), Shape, Params))
            return false;
        if (!Character->TeleportTo(Spot, Room->GetActorRotation(), false, false)) return false;
        Character->GetCharacterMovement()->StopMovementImmediately();
        return true;
    }
}

void ULBInteractionSubsystem::MenuRelocate()
{
    if (!IsMenuOpen()) return;
    CloseMenu();
    OpenHomeDialog(true);
}

void ULBInteractionSubsystem::OpenHomeDialog(bool Relocate)
{
    UWorld* World = GetWorld();
    auto* PC = World ? World->GetFirstPlayerController() : nullptr;
    auto* Viewport = World ? World->GetGameViewport() : nullptr;
    if (!PC || !Viewport || !PC->IsLocalController() || PC->bShowMouseCursor ||
        !HasBongdamMap() || HomeDialog.IsValid() || IsMapExpanded() || IsMenuOpen() || bShowSkills) return;
    if (const auto* State = ULBWorldStateSubsystem::Get(this); State && State->IsLetterVisible()) return;
    auto* Character = Cast<ACharacter>(PC->GetPawn());
    if (!Character || !PlayerInventory.IsValid() || PlayerInventory->GetOwner() != Character) return;
    if (const auto* Mount = Character->FindComponentByClass<UMountComponent>(); Mount && Mount->IsMounted())
    {
        AddMessage(TEXT("탈것에서 내린 뒤 다시 시도하세요."));
        return;
    }
    ALBInterior* Room = nullptr;
    if (Relocate)
    {
        Room = CurrentRoom();
        if (!Room || Room->bHome)
        {
            AddMessage(TEXT("다른 거점 후보 건물 안에서 이전을 선택하세요."));
            return;
        }
    }
    else
    {
        for (const auto& Weak : HomeRooms)
            if (Weak.IsValid() && Weak->bHome && Weak->WayId == HomeWay) { Room = Weak.Get(); break; }
        if (!Room) { AddMessage(TEXT("현재 거점 입구를 찾을 수 없습니다.")); return; }
    }
    HomeController = PC;
    HomeTraveler = Character;
    HomeTarget = Room;
    bRelocating = Relocate;
    HomeDialog = SNew(SLBHomeConfirm).System(TWeakObjectPtr<ULBInteractionSubsystem>(this))
        .TargetName(Room->Title).Relocate(Relocate);
    Viewport->AddViewportWidgetContent(HomeDialog.ToSharedRef(), 60);
    FInputModeUIOnly Mode;
    Mode.SetWidgetToFocus(HomeDialog);
    Mode.SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);
    PC->SetInputMode(Mode);
    PC->bShowMouseCursor = true;
}

void ULBInteractionSubsystem::ResolveHomeDialog(bool Confirm)
{
    if (!HomeDialog.IsValid()) return;
    auto* PC = HomeController.Get();
    auto* Character = Cast<ACharacter>(HomeTraveler.Get());
    auto* Room = HomeTarget.Get();
    const bool Relocate = bRelocating;
    TSharedPtr<SWidget> Closing = MoveTemp(HomeDialog);
    HomeController.Reset();
    HomeTraveler.Reset();
    HomeTarget.Reset();
    if (auto* Viewport = GetWorld() ? GetWorld()->GetGameViewport() : nullptr)
        Viewport->RemoveViewportWidgetContent(Closing.ToSharedRef());
    if (!PC) return;
    PC->SetInputMode(FInputModeGameOnly());
    PC->bShowMouseCursor = false;
    if (!Confirm || !Room || !Character || PC->GetPawn() != Character ||
        !PlayerInventory.IsValid() || PlayerInventory->GetOwner() != Character) return;
    if (Relocate)
    {
        if (bSlotReadFailed) { AddMessage(TEXT("저장 파일 오류로 거점을 이전할 수 없습니다.")); return; }
        if (Room != CurrentRoom() || Room->bHome) return;
        ApplyHome(Room->WayId);
        AddMessage(TEXT("거점 이전 · ") + Room->Title);
    }
    else
    {
        const auto* Mount = Character->FindComponentByClass<UMountComponent>();
        if (!LBReturnPolicy::TryEntrance(Confirm, PC->GetPawn() == Character,
            Room->bHome && Room->WayId == HomeWay, Mount && Mount->IsMounted(),
            [Character, Room](double Side) { return TryDoorSpot(Character, Room, Side); }))
        {
            AddMessage(TEXT("귀환할 수 없습니다. 거점 입구와 탑승 상태를 확인하세요."));
            return;
        }
        PC->SetControlRotation(Room->GetActorRotation());
        if (auto* Interaction = Character->FindComponentByClass<UInteractionComponent>()) Interaction->UpdateFocus();
        AddMessage(TEXT("귀환 완료 · ") + Room->Title);
    }
    NotifyProgressChanged(this);
}
