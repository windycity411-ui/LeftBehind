// LeftBehind - 게임 HUD (Slate)

#include "SLBHud.h"
#include "SLBMinimap.h"
#include "LBUIStyle.h"
#include "LBInteractionSubsystem.h"
#include "LBWorldStateSubsystem.h"
#include "Widgets/SOverlay.h"
#include "Widgets/SBoxPanel.h"
#include "Widgets/Layout/SBorder.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Layout/SSpacer.h"
#include "Widgets/Layout/SUniformGridPanel.h"
#include "Widgets/Text/STextBlock.h"
#include "Widgets/Notifications/SProgressBar.h"

using namespace LBUI;

ULBWorldStateSubsystem* SLBHud::World() const
{
	return Owner.IsValid() ? ULBWorldStateSubsystem::Get(Owner.Get()) : nullptr;
}

void SLBHud::Construct(const FArguments& InArgs)
{
	Owner = InArgs._Owner;

	ChildSlot
	[
		SNew(SOverlay)
		.Visibility(EVisibility::SelfHitTestInvisible)

		+ SOverlay::Slot().HAlign(HAlign_Left).VAlign(VAlign_Top).Padding(36.f, 28.f, 0.f, 0.f)
		[ MakeStatusCard() ]

		+ SOverlay::Slot().HAlign(HAlign_Right).VAlign(VAlign_Top).Padding(0.f, 28.f, 36.f, 0.f)
		[ SNew(SVerticalBox)
            + SVerticalBox::Slot().AutoHeight()[ MakeObjectiveCard() ]
            + SVerticalBox::Slot().AutoHeight().HAlign(HAlign_Right).Padding(0,10)
            [ SNew(SVerticalBox)
                .Visibility_Lambda([this]() { return Owner.IsValid() && Owner->HasBongdamMap() && !Owner->IsMapExpanded() ? EVisibility::HitTestInvisible : EVisibility::Collapsed; })
                + SVerticalBox::Slot().AutoHeight()[ SNew(STextBlock).Text(FText::FromString(TEXT("봉담  N ↑   M 지도   + / − 확대·축소"))).Font(Font(12)).ColorAndOpacity(Paper) ]
                + SVerticalBox::Slot().AutoHeight()[ SNew(SLBMinimap).Source(Owner) ]
                + SVerticalBox::Slot().AutoHeight()[ SNew(STextBlock).Text(FText::FromString(TEXT("© OpenStreetMap contributors"))).Font(Font(10)).ColorAndOpacity(Paper) ]
            ]
        ]

		+ SOverlay::Slot().HAlign(HAlign_Left).VAlign(VAlign_Bottom).Padding(36.f, 0.f, 0.f, 36.f)
		[ MakeMessages() ]

		+ SOverlay::Slot().HAlign(HAlign_Center).VAlign(VAlign_Bottom).Padding(0.f, 0.f, 0.f, 150.f)
		[ MakePrompt() ]

		+ SOverlay::Slot().HAlign(HAlign_Center).VAlign(VAlign_Center)
		[ MakeJournal() ]

        + SOverlay::Slot()
        [ SNew(SBorder)
            .Visibility_Lambda([this]() { return Owner.IsValid() && Owner->IsMapExpanded() ? EVisibility::HitTestInvisible : EVisibility::Collapsed; })
            .BorderImage(FCoreStyle::Get().GetBrush("WhiteBrush"))
            .BorderBackgroundColor(FLinearColor(0.01f,0.02f,0.03f,0.96f))
            .Padding(24)
            [ SNew(SVerticalBox)
                + SVerticalBox::Slot().AutoHeight().HAlign(HAlign_Center)
                [ SNew(STextBlock).Font(Font(16)).Text_Lambda([this]() { return FText::FromString(FString::Printf(TEXT("봉담   N ↑     %d×     + / − 확대·축소     M 닫기"), Owner.IsValid() ? Owner->MapZoom() : 1)); }) ]
                + SVerticalBox::Slot().FillHeight(1).Padding(0,12)
                [ SNew(SLBMinimap).Source(Owner) ]
                + SVerticalBox::Slot().AutoHeight().HAlign(HAlign_Center)
                [ SNew(STextBlock).Font(Font(12)).Text(FText::FromString(TEXT("노란 화살표  내 위치     ·     © OpenStreetMap contributors"))) ]
            ]
        ]

		+ SOverlay::Slot().HAlign(HAlign_Center).VAlign(VAlign_Center)
		[ MakeLetter() ]
	];
}

// ── 상태 카드 ──
TSharedRef<SWidget> SLBHud::MakeBar(const FText& Label, const FLinearColor& Color, TFunction<float()> Value)
{
	return SNew(SHorizontalBox)
		+ SHorizontalBox::Slot().AutoWidth().VAlign(VAlign_Center)
		[
			SNew(SBox).WidthOverride(52.f)
			[
				SNew(STextBlock).Font(Font(12)).ColorAndOpacity(PaperDim).Text(Label)
			]
		]
		+ SHorizontalBox::Slot().FillWidth(1.f).VAlign(VAlign_Center)
		[
			SNew(SBox).HeightOverride(8.f)
			[
				SNew(SProgressBar)
				.BackgroundImage(&Brushes().BarBack)
				.FillImage(&Brushes().Bar)
				.FillColorAndOpacity(Color)
				.Percent_Lambda([Value]() { return TOptional<float>(Value() / 100.f); })
			]
		]
		+ SHorizontalBox::Slot().AutoWidth().VAlign(VAlign_Center).Padding(8.f, 0.f, 0.f, 0.f)
		[
			SNew(SBox).WidthOverride(28.f)
			[
				SNew(STextBlock).Font(Font(12)).ColorAndOpacity(Paper)
				.Text_Lambda([Value]() { return FText::AsNumber(FMath::RoundToInt(Value())); })
			]
		];
}

TSharedRef<SWidget> SLBHud::MakeStatusCard()
{
	TWeakObjectPtr<ULBInteractionSubsystem> W = Owner;
	auto Stat = [W](int32 Which)
	{
		return [W, Which]()
		{
			float H = 0.f, E = 0.f, T = 0.f; int32 P = 0;
			if (W.IsValid()) W->GetSurvivalValues(H, E, T, P);
			return Which == 0 ? H : (Which == 1 ? E : T);
		};
	};

	return SNew(SBox).WidthOverride(300.f)
	[
		SNew(SBorder).BorderImage(&Brushes().Panel).Padding(FMargin(16.f, 12.f))
		[
			SNew(SVerticalBox)
			+ SVerticalBox::Slot().AutoHeight()
			[
				SNew(STextBlock).Font(Font(14, "Bold")).ColorAndOpacity(Paper)
				.Text_Lambda([this]() { const ULBWorldStateSubsystem* WS = World(); return WS ? WS->GetTimeLine() : FText::GetEmpty(); })
			]
			+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 2.f, 0.f, 10.f)
			[
				SNew(STextBlock).Font(Font(12)).ColorAndOpacity(Amber)
				.Text_Lambda([this]() { const ULBWorldStateSubsystem* WS = World(); return WS ? WS->GetZoneName() : FText::GetEmpty(); })
			]
			+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 2.f)
			[ MakeBar(NSLOCTEXT("LeftBehind", "UIHunger", "배부름"), HungerColor, Stat(0)) ]
			+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 2.f)
			[ MakeBar(NSLOCTEXT("LeftBehind", "UIEnergy", "기력"), EnergyColor, Stat(1)) ]
			+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 2.f)
			[ MakeBar(NSLOCTEXT("LeftBehind", "UIWarmth", "체온"), WarmthColor, Stat(2)) ]
			+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 8.f, 0.f, 0.f)
			[
				SNew(STextBlock).Font(Font(11)).ColorAndOpacity(WarmthColor)
				.Visibility_Lambda([W]()
				{
					float H, E, T; int32 P = 0;
					return (W.IsValid() && W->GetSurvivalValues(H, E, T, P) && P > 0) ? EVisibility::HitTestInvisible : EVisibility::Collapsed;
				})
				.Text_Lambda([W]()
				{
					float H, E, T; int32 P = 0;
					if (W.IsValid()) W->GetSurvivalValues(H, E, T, P);
					return FText::FromString(FString::Printf(TEXT("몸 상태가 나빠 손이 둔하다 (난이도 +%d)"), P));
				})
			]
		]
	];
}

// ── 목표 카드 ──
TSharedRef<SWidget> SLBHud::MakeObjectiveCard()
{
	return SNew(SBox).WidthOverride(340.f)
	.Visibility_Lambda([this]()
	{
		FText T, D; const ULBWorldStateSubsystem* WS = World();
		return (WS && WS->GetObjective(T, D)) ? EVisibility::HitTestInvisible : EVisibility::Collapsed;
	})
	[
		SNew(SBorder).BorderImage(&Brushes().Panel).Padding(FMargin(16.f, 12.f))
		[
			SNew(SVerticalBox)
			+ SVerticalBox::Slot().AutoHeight()
			[
				SNew(STextBlock).Font(Font(11)).ColorAndOpacity(Amber).Text(NSLOCTEXT("LeftBehind", "UIGoal", "지금 할 일"))
			]
			+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 4.f, 0.f, 4.f)
			[
				SNew(STextBlock).Font(Font(16, "Bold")).ColorAndOpacity(Paper)
				.Text_Lambda([this]() { FText T, D; const ULBWorldStateSubsystem* WS = World(); if (WS) WS->GetObjective(T, D); return T; })
			]
			+ SVerticalBox::Slot().AutoHeight()
			[
				SNew(STextBlock).Font(Font(12)).ColorAndOpacity(PaperDim).AutoWrapText(true)
				.Text_Lambda([this]() { FText T, D; const ULBWorldStateSubsystem* WS = World(); if (WS) WS->GetObjective(T, D); return D; })
			]
		]
	];
}

// ── 상호작용 안내 ──
TSharedRef<SWidget> SLBHud::MakePrompt()
{
	TWeakObjectPtr<ULBInteractionSubsystem> W = Owner;
	return SNew(SBorder)
	.BorderImage(&Brushes().Panel)
	.Padding(FMargin(10.f, 8.f, 16.f, 8.f))
	.Visibility_Lambda([W]() { return (W.IsValid() && !W->GetPromptText().IsEmpty() && !W->IsMenuOpen()) ? EVisibility::HitTestInvisible : EVisibility::Collapsed; })
	[
		SNew(SHorizontalBox)
		+ SHorizontalBox::Slot().AutoWidth().VAlign(VAlign_Center)
		[
			SNew(SBox).WidthOverride(30.f).HeightOverride(30.f)
			[
				SNew(SBorder).BorderImage(&Brushes().KeyCap).HAlign(HAlign_Center).VAlign(VAlign_Center)
				[
					SNew(STextBlock).Font(Font(14, "Bold")).ColorAndOpacity(Ink).Text(FText::FromString(TEXT("E")))
				]
			]
		]
		+ SHorizontalBox::Slot().AutoWidth().VAlign(VAlign_Center).Padding(12.f, 0.f, 0.f, 0.f)
		[
			SNew(STextBlock).Font(Font(17)).ColorAndOpacity(Paper)
			.Text_Lambda([W]()
			{
				if (!W.IsValid()) return FText::GetEmpty();
				FString S = W->GetPromptText().ToString();
				S.RemoveFromStart(TEXT("[E]"));
				return FText::FromString(S.TrimStart());
			})
		]
	];
}

// ── 메시지 (최대 5줄, 서서히 사라짐) ──
TSharedRef<SWidget> SLBHud::MakeMessages()
{
	TSharedRef<SVerticalBox> Box = SNew(SVerticalBox);
	TWeakObjectPtr<ULBInteractionSubsystem> W = Owner;

	for (int32 i = 0; i < 5; ++i)
	{
		Box->AddSlot().AutoHeight().Padding(0.f, 2.f)
		[
			SNew(SBox).MaxDesiredWidth(620.f)
			.Visibility_Lambda([W, i]() { FString T; float A; return (W.IsValid() && W->GetMessageLine(i, T, A)) ? EVisibility::HitTestInvisible : EVisibility::Collapsed; })
			[
				SNew(SBorder).BorderImage(&Brushes().PanelLight).Padding(FMargin(12.f, 6.f))
				.ColorAndOpacity_Lambda([W, i]() { FString T; float A = 0.f; if (W.IsValid()) W->GetMessageLine(i, T, A); return FLinearColor(1.f, 1.f, 1.f, A); })
				[
					SNew(STextBlock).Font(Font(14)).ColorAndOpacity(Paper).AutoWrapText(true)
					.Text_Lambda([W, i]() { FString T; float A; if (W.IsValid()) W->GetMessageLine(i, T, A); return FText::FromString(T); })
				]
			]
		];
	}
	return Box;
}

// ── 편지·영상 (종이 카드) ──
TSharedRef<SWidget> SLBHud::MakeLetter()
{
	return SNew(SBox).WidthOverride(600.f)
	.Visibility_Lambda([this]() { const ULBWorldStateSubsystem* WS = World(); return (WS && WS->IsLetterVisible()) ? EVisibility::HitTestInvisible : EVisibility::Collapsed; })
	[
		SNew(SBorder).BorderImage(&Brushes().Paper).Padding(FMargin(40.f, 34.f))
		[
			SNew(SVerticalBox)
			+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 0.f, 0.f, 16.f)
			[
				SNew(STextBlock).Font(Font(18, "Bold")).ColorAndOpacity(Ink)
				.Text_Lambda([this]() { const ULBWorldStateSubsystem* WS = World(); return WS ? WS->GetLetterTitle() : FText::GetEmpty(); })
			]
			+ SVerticalBox::Slot().AutoHeight()
			[
				SNew(STextBlock).Font(Font(16)).ColorAndOpacity(Ink).AutoWrapText(true).LineHeightPercentage(1.25f)
				.Text_Lambda([this]() { const ULBWorldStateSubsystem* WS = World(); return WS ? WS->GetLetterBody() : FText::GetEmpty(); })
			]
			+ SVerticalBox::Slot().AutoHeight().HAlign(HAlign_Right).Padding(0.f, 20.f, 0.f, 0.f)
			[
				SNew(STextBlock).Font(Font(12)).ColorAndOpacity(FLinearColor(0.35f, 0.3f, 0.25f)).Text(NSLOCTEXT("LeftBehind", "UIClose", "[E] 닫기"))
			]
		]
	];
}

// ── 기술·가방 창 (Tab) ──
TSharedRef<SWidget> SLBHud::MakeSkillRow(int32 Index)
{
	TWeakObjectPtr<ULBInteractionSubsystem> W = Owner;
	auto Get = [W, Index](FText& N, FText& S, float& P, FText& D) { return W.IsValid() && W->GetSkillInfo(Index, N, S, P, D); };

	return SNew(SBorder).BorderImage(&Brushes().Slot).Padding(FMargin(12.f, 8.f))
	.Visibility_Lambda([Get]() { FText N, S, D; float P; return Get(N, S, P, D) ? EVisibility::Visible : EVisibility::Collapsed; })
	[
		SNew(SVerticalBox)
		+ SVerticalBox::Slot().AutoHeight()
		[
			SNew(SHorizontalBox)
			+ SHorizontalBox::Slot().FillWidth(1.f)
			[
				SNew(STextBlock).Font(Font(15, "Bold")).ColorAndOpacity(Paper)
				.Text_Lambda([Get]() { FText N, S, D; float P; Get(N, S, P, D); return N; })
			]
			+ SHorizontalBox::Slot().AutoWidth()
			[
				SNew(STextBlock).Font(Font(13)).ColorAndOpacity(Amber)
				.Text_Lambda([Get]() { FText N, S, D; float P; Get(N, S, P, D); return S; })
			]
		]
		+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 6.f)
		[
			SNew(SBox).HeightOverride(5.f)
			[
				SNew(SProgressBar).BackgroundImage(&Brushes().BarBack).FillImage(&Brushes().Bar).FillColorAndOpacity(Amber)
				.Percent_Lambda([Get]() { FText N, S, D; float P = 0.f; Get(N, S, P, D); return TOptional<float>(P); })
			]
		]
		+ SVerticalBox::Slot().AutoHeight()
		[
			SNew(STextBlock).Font(Font(11)).ColorAndOpacity(PaperDim)
			.Text_Lambda([Get]() { FText N, S, D; float P; Get(N, S, P, D); return D; })
		]
	];
}

TSharedRef<SWidget> SLBHud::MakeInventorySlot(int32 Index)
{
	TWeakObjectPtr<ULBInteractionSubsystem> W = Owner;
	auto Get = [W, Index](FText& N, int32& C, FLinearColor& Col) { return W.IsValid() && W->GetInventorySlot(Index, N, C, Col); };

	return SNew(SBox).WidthOverride(104.f).HeightOverride(78.f)
	[
		SNew(SBorder).BorderImage(&Brushes().Slot).Padding(FMargin(8.f, 6.f))
		[
			SNew(SVerticalBox)
			+ SVerticalBox::Slot().AutoHeight()
			[
				SNew(SBox).HeightOverride(3.f)
				[
					SNew(SBorder).BorderImage(&Brushes().Bar)
					.BorderBackgroundColor_Lambda([Get]() { FText N; int32 C; FLinearColor Col(0, 0, 0, 0); return Get(N, C, Col) ? FSlateColor(Col) : FSlateColor(FLinearColor::Transparent); })
				]
			]
			+ SVerticalBox::Slot().FillHeight(1.f).VAlign(VAlign_Center).Padding(0.f, 4.f)
			[
				SNew(STextBlock).Font(Font(12)).ColorAndOpacity(Paper).AutoWrapText(true)
				.Text_Lambda([Get]() { FText N; int32 C; FLinearColor Col; return Get(N, C, Col) ? N : FText::GetEmpty(); })
			]
			+ SVerticalBox::Slot().AutoHeight().HAlign(HAlign_Right)
			[
				SNew(STextBlock).Font(Font(12, "Bold")).ColorAndOpacity(Amber)
				.Text_Lambda([Get]() { FText N; int32 C = 0; FLinearColor Col; return (Get(N, C, Col) && C > 1) ? FText::FromString(FString::Printf(TEXT("x%d"), C)) : FText::GetEmpty(); })
			]
		]
	];
}

TSharedRef<SWidget> SLBHud::MakeJournal()
{
	TWeakObjectPtr<ULBInteractionSubsystem> W = Owner;

	TSharedRef<SVerticalBox> Skills = SNew(SVerticalBox);
	for (int32 i = 0; i < 8; ++i)
	{
		Skills->AddSlot().AutoHeight().Padding(0.f, 3.f)[ MakeSkillRow(i) ];
	}

	TSharedRef<SUniformGridPanel> Grid = SNew(SUniformGridPanel).SlotPadding(FMargin(3.f));
	for (int32 i = 0; i < 12; ++i)
	{
		Grid->AddSlot(i % 4, i / 4)[ MakeInventorySlot(i) ];
	}

	return SNew(SBox).WidthOverride(840.f)
	.Visibility_Lambda([W]() { return (W.IsValid() && W->IsSkillsPanelOpen() && !W->IsMenuOpen()) ? EVisibility::HitTestInvisible : EVisibility::Collapsed; })
	[
		SNew(SBorder).BorderImage(&Brushes().Panel).Padding(FMargin(24.f, 20.f))
		[
			SNew(SHorizontalBox)

			// 왼쪽: 배운 것들
			+ SHorizontalBox::Slot().FillWidth(1.f).Padding(0.f, 0.f, 20.f, 0.f)
			[
				SNew(SVerticalBox)
				+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 0.f, 0.f, 10.f)
				[
					SNew(STextBlock).Font(Font(18, "Bold")).ColorAndOpacity(Paper).Text(NSLOCTEXT("LeftBehind", "UISkills", "내가 배운 것들"))
				]
				+ SVerticalBox::Slot().AutoHeight()
				[
					SNew(STextBlock).Font(Font(13)).ColorAndOpacity(PaperDim).AutoWrapText(true)
					.Visibility_Lambda([W]() { FText N, S, D; float P; return (W.IsValid() && W->GetSkillInfo(0, N, S, P, D)) ? EVisibility::Collapsed : EVisibility::Visible; })
					.Text(NSLOCTEXT("LeftBehind", "UINoSkills", "아직 아무것도 할 줄 모른다.\n어른들이 남긴 것을 찾아보자."))
				]
				+ SVerticalBox::Slot().AutoHeight()[ Skills ]
			]

			// 오른쪽: 가방
			+ SHorizontalBox::Slot().AutoWidth()
			[
				SNew(SVerticalBox)
				+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 0.f, 0.f, 10.f)
				[
					SNew(SHorizontalBox)
					+ SHorizontalBox::Slot().FillWidth(1.f)
					[
						SNew(STextBlock).Font(Font(18, "Bold")).ColorAndOpacity(Paper).Text(NSLOCTEXT("LeftBehind", "UIBag", "가방"))
					]
					+ SHorizontalBox::Slot().AutoWidth().VAlign(VAlign_Bottom)
					[
						SNew(STextBlock).Font(Font(12)).ColorAndOpacity(PaperDim)
						.Text_Lambda([W]() { return W.IsValid() ? FText::FromString(FString::Printf(TEXT("%d / %d칸"), W->GetInventoryUsed(), W->GetInventoryMax())) : FText::GetEmpty(); })
					]
				]
				+ SVerticalBox::Slot().AutoHeight()[ Grid ]
				+ SVerticalBox::Slot().AutoHeight().Padding(0.f, 12.f, 0.f, 0.f)
				[
					SNew(STextBlock).Font(Font(12)).ColorAndOpacity(PaperDim)
					.Text(NSLOCTEXT("LeftBehind", "UIKeys", "F 먹기    Tab 닫기    P 메뉴"))
				]
			]
		]
	];
}
