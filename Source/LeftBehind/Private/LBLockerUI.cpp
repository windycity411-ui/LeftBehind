// [피티] P3 · Keep drag payloads read-only until a valid cross-panel drop.
#include "LBInteractionSubsystem.h"
#include "LBLocker.h"
#include "LBInterior.h"
#include "LBUIStyle.h"
#include "LBDataLibrary.h"
#include "InventoryComponent.h"
#include "MountComponent.h"
#include "Engine/World.h"
#include "Engine/GameViewportClient.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/Pawn.h"
#include "Input/DragAndDrop.h"
#include "Widgets/SCompoundWidget.h"
#include "Widgets/SOverlay.h"
#include "Widgets/SBoxPanel.h"
#include "Widgets/Input/SButton.h"
#include "Widgets/Layout/SBorder.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Layout/SScrollBox.h"
#include "Widgets/Text/STextBlock.h"
#include "Styling/CoreStyle.h"

namespace
{
    struct FLBParcel
    {
        bool FromBag = false;
        bool Single = false;
        int32 Index = INDEX_NONE;
        FInventoryEntry Item;
        TWeakPtr<SWidget> Window;
    };

    class FLBItemDrag final : public FDragDropOperation
    {
    public:
        DRAG_DROP_OPERATOR_TYPE(FLBItemDrag, FDragDropOperation)
        FLBParcel Parcel;

        static TSharedRef<FLBItemDrag> Start(FLBParcel Value)
        {
            auto Drag = MakeShared<FLBItemDrag>();
            Drag->Parcel = Value;
            Drag->Construct();
            return Drag;
        }

        virtual TSharedPtr<SWidget> GetDefaultDecorator() const override
        {
            const auto& E = Parcel.Item;
            return SNew(SBorder).BorderImage(&LBUI::Brushes().Panel).Padding(10.f)
            [
                SNew(STextBlock).Font(LBUI::Font(14)).ColorAndOpacity(LBUI::Amber)
                .Text(FText::FromString(FString::Printf(TEXT("%s × %d"),
                    *ULBDataLibrary::GetItemName(E.ItemId).ToString(), Parcel.Single ? 1 : E.Count)))
            ];
        }
    };

    class SLBStackRow final : public SCompoundWidget
    {
    public:
        SLATE_BEGIN_ARGS(SLBStackRow) {}
            SLATE_ARGUMENT(FLBParcel, Parcel)
        SLATE_END_ARGS()

        void Construct(const FArguments& Args)
        {
            Data = Args._Parcel;
            ChildSlot
            [
                SNew(SBorder).BorderImage(&LBUI::Brushes().PanelLight).Padding(FMargin(14.f,10.f))
                [
                    SNew(SHorizontalBox)
                    + SHorizontalBox::Slot().FillWidth(1.f)
                    [
                        SNew(STextBlock).Font(LBUI::Font(14)).ColorAndOpacity(LBUI::Paper)
                        .Text(ULBDataLibrary::GetItemName(Data.Item.ItemId)).AutoWrapText(true)
                    ]
                    + SHorizontalBox::Slot().AutoWidth().Padding(8.f,0.f)
                    [
                        SNew(STextBlock).Font(LBUI::Font(14,"Bold")).ColorAndOpacity(LBUI::Amber)
                        .Text(FText::FromString(FString::Printf(TEXT("× %d"),Data.Item.Count)))
                    ]
                ]
            ];
        }

        virtual FReply OnMouseButtonDown(const FGeometry&, const FPointerEvent& Event) override
        {
            if (Event.GetEffectingButton() != EKeys::LeftMouseButton) return FReply::Unhandled();
            Data.Single = Event.IsShiftDown();
            return FReply::Handled().DetectDrag(SharedThis(this), EKeys::LeftMouseButton);
        }

        virtual FReply OnDragDetected(const FGeometry&, const FPointerEvent&) override
        {
            return FReply::Handled().BeginDragDrop(FLBItemDrag::Start(Data));
        }
    private:
        FLBParcel Data;
    };

    class SLBLockerWindow final : public SCompoundWidget
    {
    public:
        SLATE_BEGIN_ARGS(SLBLockerWindow) {}
            SLATE_ARGUMENT(TWeakObjectPtr<ULBInteractionSubsystem>, System)
        SLATE_END_ARGS()

        void Construct(const FArguments& Args)
        {
            System = Args._System;
            ChildSlot
            [
                SNew(SOverlay)
                + SOverlay::Slot()
                [
                    SNew(SBorder).BorderImage(FCoreStyle::Get().GetBrush("WhiteBrush"))
                    .BorderBackgroundColor(FLinearColor(0.f,0.f,0.f,0.70f))
                ]
                + SOverlay::Slot().HAlign(HAlign_Center).VAlign(VAlign_Center).Padding(16.f)
                [
                    SNew(SBox).WidthOverride(820.f).HeightOverride(510.f)
                    [
                        SNew(SBorder).BorderImage(&LBUI::Brushes().Panel).Padding(22.f)
                        [
                            SNew(SVerticalBox)
                            + SVerticalBox::Slot().AutoHeight()
                            [
                                SNew(SHorizontalBox)
                                + SHorizontalBox::Slot().VAlign(VAlign_Center)
                                [
                                    SNew(STextBlock).Text(FText::FromString(TEXT("거점 보관함")))
                                    .Font(LBUI::Font(21,"Bold")).ColorAndOpacity(LBUI::Paper)
                                ]
                                + SHorizontalBox::Slot().AutoWidth()
                                [
                                    SNew(SButton).ContentPadding(FMargin(12.f,6.f))
                                    .OnClicked_Lambda([Weak = System]()
                                    {
                                        if (Weak.IsValid()) Weak->CloseLocker();
                                        return FReply::Handled();
                                    })
                                    [ SNew(STextBlock).Font(LBUI::Font(12)).ColorAndOpacity(LBUI::Ink)
                                        .Text(FText::FromString(TEXT("닫기   Esc"))) ]
                                ]
                            ]
                            + SVerticalBox::Slot().AutoHeight().Padding(0.f,8.f,0.f,14.f)
                            [
                                SNew(STextBlock).Font(LBUI::Font(13)).ColorAndOpacity(LBUI::PaperDim)
                                .Text(FText::FromString(TEXT("반대쪽으로 드래그해 한 묶음 이동   ·   Shift를 누르고 드래그하면 1개 이동")))
                            ]
                            + SVerticalBox::Slot().FillHeight(1.f)
                            [
                                SNew(SHorizontalBox)
                                + SHorizontalBox::Slot().Padding(0.f,0.f,7.f,0.f)[MakePane(0)]
                                + SHorizontalBox::Slot().Padding(7.f,0.f,0.f,0.f)[MakePane(1)]
                            ]
                            + SVerticalBox::Slot().AutoHeight().Padding(0.f,12.f,0.f,0.f)
                            [
                                SAssignNew(Status,STextBlock).Font(LBUI::Font(13)).ColorAndOpacity(LBUI::Amber)
                                .Text(FText::FromString(TEXT("가방에서 창고로 맡기기   ·   창고에서 가방으로 꺼내기")))
                            ]
                        ]
                    ]
                ]
            ];
            Refresh();
        }

        virtual bool SupportsKeyboardFocus() const override { return true; }
        virtual FReply OnPreviewKeyDown(const FGeometry&, const FKeyEvent& Event) override
        {
            if (Event.GetKey() != EKeys::Escape && Event.GetKey() != EKeys::E) return FReply::Unhandled();
            if (!Event.IsRepeat() && System.IsValid()) System->CloseLocker();
            return FReply::Handled();
        }

        virtual void Tick(const FGeometry& Geometry, const double Time, const float Delta) override
        {
            SCompoundWidget::Tick(Geometry,Time,Delta);
            if (System.IsValid() && !System->CanUseLocker()) System->CloseLocker();
        }

        virtual FReply OnDrop(const FGeometry&, const FDragDropEvent& Event) override
        {
            auto Drag = Event.GetOperationAs<FLBItemDrag>();
            if (!Drag.IsValid() || !System.IsValid() || Drag->Parcel.Window.Pin().Get() != this)
                return FReply::Unhandled();
            const FLBParcel& Data = Drag->Parcel;
            const int32 Target = Data.FromBag ? 1 : 0;
            if (!Panes[Target]->GetCachedGeometry().IsUnderLocation(Event.GetScreenSpacePosition()))
                return FReply::Handled();
            const FString Result = System->DropStack(Data.FromBag, Data.Index, Data.Item, Data.Single);
            Status->SetText(FText::FromString(Result));
            Refresh();
            return FReply::Handled();
        }

    private:
        TWeakObjectPtr<ULBInteractionSubsystem> System;
        TSharedPtr<SBorder> Panes[2];
        TSharedPtr<SScrollBox> Lists[2];
        TSharedPtr<STextBlock> Titles[2];
        TSharedPtr<STextBlock> Status;

        TSharedRef<SWidget> MakePane(int32 Side)
        {
            return SAssignNew(Panes[Side],SBorder).BorderImage(&LBUI::Brushes().Slot).Padding(12.f)
            [
                SNew(SVerticalBox)
                + SVerticalBox::Slot().AutoHeight().Padding(0.f,0.f,0.f,10.f)
                [ SAssignNew(Titles[Side],STextBlock).Font(LBUI::Font(15,"Bold"))
                    .ColorAndOpacity(Side == 0 ? LBUI::Paper : LBUI::EnergyColor) ]
                + SVerticalBox::Slot().FillHeight(1.f)
                [ SAssignNew(Lists[Side],SScrollBox) ]
            ];
        }

        void Refresh()
        {
            if (!System.IsValid()) return;
            for (int32 Side = 0; Side < 2; ++Side)
            {
                const bool Bag = Side == 0;
                const auto Rows = System->LockerSide(Bag);
                const int32 Capacity = Bag ? System->GetInventoryMax() : LBLocker::Capacity;
                Titles[Side]->SetText(FText::FromString(FString::Printf(TEXT("%s     %d / %d 칸"),
                    Bag ? TEXT("내 가방") : TEXT("개인 창고"), Rows.Num(), Capacity)));
                Lists[Side]->ClearChildren();
                if (Rows.IsEmpty())
                    Lists[Side]->AddSlot().Padding(8.f)
                    [ SNew(STextBlock).Font(LBUI::Font(13)).ColorAndOpacity(LBUI::PaperDim)
                        .Text(FText::FromString(TEXT("비어 있습니다. 여기에 놓으세요."))) ];
                for (int32 Index = 0; Index < Rows.Num(); ++Index)
                {
                    FLBParcel Parcel;
                    Parcel.FromBag = Bag;
                    Parcel.Item = Rows[Index];
                    Parcel.Index = Index;
                    Parcel.Window = AsShared();
                    Lists[Side]->AddSlot().Padding(0.f,2.f)[ SNew(SLBStackRow).Parcel(Parcel) ];
                }
            }
        }
    };
}

bool ULBInteractionSubsystem::CanUseLocker() const
{
    const auto* Room = CurrentRoom();
    if (!Room || !Room->bHome || HomeDialog.IsValid()) return false;
    auto* Pawn = Cast<APawn>(PlayerInventory->GetOwner());
    if (!Pawn || !Room->NearLocker(Pawn)) return false;
    if (auto* Mount = Pawn->FindComponentByClass<UMountComponent>(); Mount && Mount->IsMounted()) return false;
    return !LockerWidget.IsValid() || (LockerController.IsValid() &&
        LockerController->GetPawn() == Pawn && LockerUser.Get() == Pawn);
}

bool ULBInteractionSubsystem::TryOpenLocker(AActor* User)
{
    if (LockerWidget.IsValid()) return true;
    if (!PlayerInventory.IsValid() || User != PlayerInventory->GetOwner() || !CanUseLocker()) return false;
    if (bSlotReadFailed) { AddMessage(TEXT("저장 파일 오류로 창고를 열 수 없습니다.")); return true; }
    auto* World = GetWorld();
    auto* PC = World->GetFirstPlayerController();
    auto* Viewport = World->GetGameViewport();
    if (!PC || !Viewport || PC->GetPawn() != User || PC->bShowMouseCursor) return true;
    LockerController = PC;
    LockerUser = PC->GetPawn();
    LockerWidget = SNew(SLBLockerWindow).System(TWeakObjectPtr<ULBInteractionSubsystem>(this));
    Viewport->AddViewportWidgetContent(LockerWidget.ToSharedRef(),60);
    FInputModeUIOnly Mode;
    Mode.SetWidgetToFocus(LockerWidget);
    Mode.SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);
    PC->SetInputMode(Mode);
    PC->bShowMouseCursor = true;
    return true;
}

void ULBInteractionSubsystem::CloseLocker()
{
    if (!LockerWidget.IsValid()) return;
    TSharedPtr<SWidget> Closing = MoveTemp(LockerWidget);
    if (auto* Viewport = GetWorld() ? GetWorld()->GetGameViewport() : nullptr)
        Viewport->RemoveViewportWidgetContent(Closing.ToSharedRef());
    if (auto* PC = LockerController.Get())
    {
        PC->SetInputMode(FInputModeGameOnly());
        PC->bShowMouseCursor = false;
    }
    LockerController.Reset();
    LockerUser.Reset();
}

TArray<FInventoryEntry> ULBInteractionSubsystem::LockerSide(bool Bag) const
{
    if (!PlayerInventory.IsValid()) return {};
    return Bag ? PlayerInventory->GetEntries() : HomeLocker;
}

FString ULBInteractionSubsystem::DropStack(bool FromBag, int32 Index, FInventoryEntry Expected, bool Single)
{
    if (!LockerWidget.IsValid() || !CanUseLocker() || bSlotReadFailed) return TEXT("창고를 사용할 수 없습니다.");
    auto* Inv = PlayerInventory.Get();
    auto Bag = Inv->GetEntries();
    auto& From = FromBag ? Bag : HomeLocker;
    auto& To = FromBag ? HomeLocker : Bag;
    if (!LBLocker::Drop(From,To,Index,Expected,Single,FromBag ? LBLocker::Capacity : Inv->MaxSlots,
        ULBDataLibrary::GetItemMaxStack(Expected.ItemId)))
        return TEXT("이동하지 못했습니다. 빈칸과 보유 수량을 확인하세요.");
    Inv->RestoreEntries(Bag);
    NotifyProgressChanged(this);
    return FString::Printf(TEXT("%s   %s × %d"), FromBag ? TEXT("맡김") : TEXT("꺼냄"),
        *ULBDataLibrary::GetItemName(Expected.ItemId).ToString(), Single ? 1 : Expected.Count);
}
