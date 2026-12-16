// LeftBehind - 게임 HUD (Slate)
// 상태 카드 / 목표 카드 / 상호작용 안내 / 메시지 / 편지 / 기술·가방 창

#pragma once

#include "CoreMinimal.h"
#include "Widgets/SCompoundWidget.h"

class ULBInteractionSubsystem;
class ULBWorldStateSubsystem;

class SLBHud : public SCompoundWidget
{
public:
	SLATE_BEGIN_ARGS(SLBHud) {}
		SLATE_ARGUMENT(TWeakObjectPtr<ULBInteractionSubsystem>, Owner)
	SLATE_END_ARGS()

	void Construct(const FArguments& InArgs);

private:
	ULBInteractionSubsystem* Sub() const { return Owner.Get(); }
	ULBWorldStateSubsystem* World() const;

	TSharedRef<SWidget> MakeStatusCard();
	TSharedRef<SWidget> MakeObjectiveCard();
	TSharedRef<SWidget> MakePrompt();
	TSharedRef<SWidget> MakeMessages();
	TSharedRef<SWidget> MakeLetter();
	TSharedRef<SWidget> MakeJournal();

	TSharedRef<SWidget> MakeBar(const FText& Label, const FLinearColor& Color, TFunction<float()> Value);
	TSharedRef<SWidget> MakeSkillRow(int32 Index);
	TSharedRef<SWidget> MakeInventorySlot(int32 Index);

	TWeakObjectPtr<ULBInteractionSubsystem> Owner;
};
