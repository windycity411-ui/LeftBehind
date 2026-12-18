// LeftBehind - 일시정지 메뉴

#include "SLBPauseMenu.h"
#include "LBUIStyle.h"
#include "LBInteractionSubsystem.h"
#include "Widgets/SOverlay.h"
#include "Widgets/SBoxPanel.h"
#include "Widgets/Layout/SBorder.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Input/SButton.h"
#include "Widgets/Text/STextBlock.h"
#include "Styling/CoreStyle.h"

using namespace LBUI;

void SLBPauseMenu::Construct(const FArguments& InArgs)
{
	Owner = InArgs._Owner;
	TWeakObjectPtr<ULBInteractionSubsystem> W = Owner;

	ChildSlot
	[
		SNew(SOverlay)

		// 화면 전체를 어둡게
		+ SOverlay::Slot()
		[
			SNew(SBorder).BorderImage(FCoreStyle::Get().GetBrush("WhiteBrush")).BorderBackgroundColor(FLinearColor(0.f, 0.f, 0.f, 0.6f))
		]

		+ SOverlay::Slot().HAlign(HAlign_Center).VAlign(VAlign_Center)
		[
			SNew(SBox).WidthOverride(420.f)
			[
				SNew(SBorder).BorderImage(&Brushes().Panel).Padding(FMargin(32.f, 28.f))
				[
					SNew(SVerticalBox)
					+ SVerticalBox::Slot().AutoHeight().HAlign(HAlign_Center)
					[
						SNew(STextBlock).Font(Font(13)).ColorAndOpacity(Amber).Text(NSLOCTEXT("LeftBehind", "MenuSub", "LEFT BEHIND"))
					]
					+ SVerticalBox::Slot().AutoHeight().HAlign(HAlign_Center).Padding(0.f, 4.f, 0.f, 24.f)
					[
						SNew(STextBlock).Font(Font(22, "Bold")).ColorAndOpacity(Paper).Text(NSLOCTEXT("LeftBehind", "MenuTitle", "우울한 세계의 남겨진 아이들"))
					]
					+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 4.f)
					[ MakeButton(NSLOCTEXT("LeftBehind", "MResume", "계속하기"), NSLOCTEXT("LeftBehind", "MResumeH", "P / Esc"), [W]() { if (W.IsValid()) W->CloseMenu(); }) ]
					+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 4.f)
					[
                        SNew(SBox)
                        .Visibility(W.IsValid() && W->HasBongdamMap() ? EVisibility::Visible : EVisibility::Collapsed)
                        [ MakeButton(FText::FromString(TEXT("거점 이전")), FText::FromString(TEXT("현재 실내로")), [W]() { if (W.IsValid()) W->MenuRelocate(); }) ]
                    ]
                    + SVerticalBox::Slot().AutoHeight().Padding(0.f, 4.f)
                    [ MakeButton(NSLOCTEXT("LeftBehind", "MSave", "저장하기"), FText::GetEmpty(), [W]() { if (W.IsValid()) W->MenuSave(); }) ]
					+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 4.f)
					[
						MakeButton(NSLOCTEXT("LeftBehind", "MRestart", "처음부터"), NSLOCTEXT("LeftBehind", "MRestartH", "저장이 지워짐"), [this, W]()
						{
							if (!bConfirmRestart)
							{
								bConfirmRestart = true; // 한 번 더 눌러야 실행
								return;
							}
							if (W.IsValid()) W->MenuRestart();
						})
					]
					+ SVerticalBox::Slot().AutoHeight().HAlign(HAlign_Center).Padding(0.f, 2.f)
					[
						SNew(STextBlock).Font(Font(12)).ColorAndOpacity(WarmthColor)
						.Visibility_Lambda([this]() { return bConfirmRestart ? EVisibility::Visible : EVisibility::Collapsed; })
						.Text(NSLOCTEXT("LeftBehind", "MConfirm", "정말 처음부터 할까? 한 번 더 누르면 지금까지의 기록이 지워진다."))
						.AutoWrapText(true)
					]
					+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 4.f)
					[ MakeButton(NSLOCTEXT("LeftBehind", "MQuit", "게임 종료"), NSLOCTEXT("LeftBehind", "MQuitH", "저장 후 종료"), [this,W]() { bConfirmRestart = false; if (W.IsValid()) W->MenuQuit(); }) ]
                    + SVerticalBox::Slot().AutoHeight()
                    [
                        SNew(SBox)
                        .Visibility_Lambda([W]() {
                            return W.IsValid() && W->QuitSaveFailed() ? EVisibility::Visible : EVisibility::Collapsed;
                        })
                        [
                            SNew(SVerticalBox)
                            + SVerticalBox::Slot().AutoHeight()
                            [
                                SNew(STextBlock).Font(Font(13)).ColorAndOpacity(Amber)
                                .Text(FText::FromString(TEXT("저장 실패 · 게임 종료를 다시 누르면 저장을 재시도합니다.\nEsc로 복귀하거나 변경 사항을 버리고 종료할 수 있습니다.")))
                                .AutoWrapText(true)
                            ]
                            + SVerticalBox::Slot().AutoHeight()
                            [ MakeButton(FText::FromString(TEXT("저장하지 않고 종료")), FText::FromString(TEXT("미저장 진행 손실")), [W]() {
                                if (W.IsValid()) W->MenuDiscardAndQuit();
                            }) ]
                        ]
                    ]
				]
			]
		]
	];
}

TSharedRef<SWidget> SLBPauseMenu::MakeButton(const FText& Label, const FText& Hint, TFunction<void()> OnClick)
{
	return SNew(SButton)
		.ButtonStyle(FCoreStyle::Get(), "NoBorder")
		.OnClicked_Lambda([OnClick]() { OnClick(); return FReply::Handled(); })
		.ContentPadding(FMargin(0.f))
		[
			SNew(SBorder)
			.BorderImage(&Brushes().Button)
			.BorderBackgroundColor_Lambda([this]()
			{
				return FSlateColor(FLinearColor(1.f, 1.f, 1.f, 0.07f));
			})
			.Padding(FMargin(18.f, 12.f))
			[
				SNew(SHorizontalBox)
				+ SHorizontalBox::Slot().FillWidth(1.f)
				[
					SNew(STextBlock).Font(Font(16)).ColorAndOpacity(Paper).Text(Label)
				]
				+ SHorizontalBox::Slot().AutoWidth().VAlign(VAlign_Center)
				[
					SNew(STextBlock).Font(Font(11)).ColorAndOpacity(PaperDim).Text(Hint)
				]
			]
		];
}

FReply SLBPauseMenu::OnKeyDown(const FGeometry& MyGeometry, const FKeyEvent& InKeyEvent)
{
	const FKey Key = InKeyEvent.GetKey();
	if (Key == EKeys::Escape || Key == EKeys::P)
	{
		if (Owner.IsValid())
		{
			Owner->CloseMenu();
		}
		return FReply::Handled();
	}
	return SCompoundWidget::OnKeyDown(MyGeometry, InKeyEvent);
}
