// LeftBehind - 일시정지 메뉴 (P / Esc)

#pragma once

#include "CoreMinimal.h"
#include "Widgets/SCompoundWidget.h"

class ULBInteractionSubsystem;

class SLBPauseMenu : public SCompoundWidget
{
public:
	SLATE_BEGIN_ARGS(SLBPauseMenu) {}
		SLATE_ARGUMENT(TWeakObjectPtr<ULBInteractionSubsystem>, Owner)
	SLATE_END_ARGS()

	void Construct(const FArguments& InArgs);

	virtual bool SupportsKeyboardFocus() const override { return true; }
	virtual FReply OnKeyDown(const FGeometry& MyGeometry, const FKeyEvent& InKeyEvent) override;

private:
	TSharedRef<SWidget> MakeButton(const FText& Label, const FText& Hint, TFunction<void()> OnClick);

	TWeakObjectPtr<ULBInteractionSubsystem> Owner;
	bool bConfirmRestart = false;
};
