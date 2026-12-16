// LeftBehind - UI 공용 스타일 (색·글꼴·패널 브러시)
// 톤: 해가 진 뒤의 폐허. 어두운 숯색 패널 + 바랜 종이색 글자 + 호박색 강조

#pragma once

#include "CoreMinimal.h"
#include "Brushes/SlateRoundedBoxBrush.h"
#include "Styling/CoreStyle.h"

namespace LBUI
{
	inline const FLinearColor Paper(0.92f, 0.89f, 0.82f, 1.f);
	inline const FLinearColor PaperDim(0.70f, 0.67f, 0.60f, 1.f);
	inline const FLinearColor Amber(1.00f, 0.72f, 0.35f, 1.f);
	inline const FLinearColor Ink(0.13f, 0.11f, 0.09f, 1.f);

	inline const FLinearColor HungerColor(0.95f, 0.62f, 0.25f, 1.f);
	inline const FLinearColor EnergyColor(0.45f, 0.68f, 0.95f, 1.f);
	inline const FLinearColor WarmthColor(0.92f, 0.38f, 0.32f, 1.f);

	inline FSlateFontInfo Font(int32 Size, const char* Weight = "Regular") { return FCoreStyle::GetDefaultFontStyle(Weight, Size); }

	struct FBrushes
	{
		FSlateRoundedBoxBrush Panel { FLinearColor(0.035f, 0.035f, 0.045f, 0.78f), 10.f };
		FSlateRoundedBoxBrush PanelLight { FLinearColor(0.035f, 0.035f, 0.045f, 0.45f), 8.f };
		FSlateRoundedBoxBrush Slot { FLinearColor(1.f, 1.f, 1.f, 0.06f), 6.f };
		FSlateRoundedBoxBrush KeyCap { FLinearColor(0.92f, 0.89f, 0.82f, 1.f), 5.f };
		FSlateRoundedBoxBrush Paper { FLinearColor(0.90f, 0.85f, 0.74f, 0.97f), 4.f };
		FSlateRoundedBoxBrush Button { FLinearColor(1.f, 1.f, 1.f, 1.f), 6.f };
		FSlateRoundedBoxBrush Bar { FLinearColor(1.f, 1.f, 1.f, 1.f), 3.f };
		FSlateRoundedBoxBrush BarBack { FLinearColor(1.f, 1.f, 1.f, 0.10f), 3.f };
	};

	/** 위젯들이 공유하는 브러시 (게임 실행 동안 유지) */
	inline const FBrushes& Brushes()
	{
		static FBrushes Instance;
		return Instance;
	}
}
