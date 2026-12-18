// LeftBehind - 모닥불 + 요리

#include "CampfireActor.h"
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
	if (Cast<ALBInterior>(GetOwner())) return FText::FromString(TEXT("거점 조리대 · 가방 재료로 요리"));
    return NSLOCTEXT("LeftBehind", "Cook", "모닥불에서 요리하기");
}

void ACampfireActor::Interact_Implementation(AActor* InstigatorActor)
{
	USkillComponent* Skills = InstigatorActor ? InstigatorActor->FindComponentByClass<USkillComponent>() : nullptr;
	UInventoryComponent* Inv = InstigatorActor ? InstigatorActor->FindComponentByClass<UInventoryComponent>() : nullptr;
	if (!Skills || !Inv)
	{
		return;
	}

	TArray<TPair<FName, FRecipeRow>> Recipes;
	ULBDataLibrary::GetAllRecipes(Recipes);

	// 재료가 다 있는 첫 레시피를 고름
	const TPair<FName, FRecipeRow>* Chosen = nullptr;
	FString MissingHint;
	for (const TPair<FName, FRecipeRow>& R : Recipes)
	{
		bool bHasAll = true;
		for (const FInventoryEntry& In : R.Value.Inputs)
		{
			if (!Inv->HasItem(In.ItemId, In.Count))
			{
				bHasAll = false;
				if (MissingHint.IsEmpty())
				{
					MissingHint = FString::Printf(TEXT("%s에는 %s이(가) 필요하다."),
						*R.Value.DisplayName.ToString(), *ULBDataLibrary::GetItemName(In.ItemId).ToString());
				}
				break;
			}
		}
		if (bHasAll)
		{
			Chosen = &R;
			break;
		}
	}

	if (!Chosen)
	{
		ULBInteractionSubsystem::PushMessage(this, MissingHint.IsEmpty() ? TEXT("불은 따뜻하지만, 요리할 재료가 없다.") : *MissingHint);
		return;
	}

	const FRecipeRow& Recipe = Chosen->Value;
    if (Cast<ALBInterior>(GetOwner()))
    {
        // Reserve enough empty slots even if consuming ingredients frees none.
        auto Required = [](FName Id, int32 Amount)
        {
            if (Id.IsNone() || Amount <= 0) return 0;
            const int32 Stack = FMath::Max(1, ULBDataLibrary::GetItemMaxStack(Id));
            return 1 + (Amount - 1) / Stack;
        };
        if (Inv->MaxSlots - Inv->GetEntries().Num() < FMath::Max(
            Required(Recipe.OutputItemId, Recipe.OutputCount), Required(Recipe.FailItemId, Recipe.FailCount)))
        {
            ULBInteractionSubsystem::PushMessage(this, TEXT("조리 결과를 담을 빈칸을 확보하세요. 파란 창고에 물품을 맡길 수 있습니다."));
            return;
        }
    }
	if (Skills->GetStage(Recipe.SkillId) == ESkillStage::Unknown)
	{
		ULBInteractionSubsystem::PushMessage(this, TEXT("재료는 있는데, 어떻게 익혀야 하는지 모르겠다. 누가 적어 둔 게 있을 텐데..."));
		return;
	}

	for (const FInventoryEntry& In : Recipe.Inputs)
	{
		Inv->RemoveItem(In.ItemId, In.Count);
	}

	const USurvivalComponent* Survival = InstigatorActor->FindComponentByClass<USurvivalComponent>();
	const int32 Penalty = Survival ? Survival->GetDifficultyPenalty() : 0;

	bool bCouldTry = false;
	float Chance = 0.f;
	const bool bSuccess = Skills->AttemptSkill(Recipe.SkillId, Recipe.Difficulty + Penalty, bCouldTry, Chance);
	const FString Stage = USkillComponent::GetStageText(Skills->GetStage(Recipe.SkillId)).ToString();

	if (bSuccess)
	{
		Inv->AddItem(Recipe.OutputItemId, Recipe.OutputCount);
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[요리 성공] %s 완성! (숙련도: %s)"), *Recipe.DisplayName.ToString(), *Stage));
		if (ULBWorldStateSubsystem* WS = ULBWorldStateSubsystem::Get(this))
		{
			WS->AddFlag(FName(*FString::Printf(TEXT("Cooked.%s"), *Recipe.OutputItemId.ToString())));
		}
	}
	else
	{
		if (!Recipe.FailItemId.IsNone())
		{
			Inv->AddItem(Recipe.FailItemId, Recipe.FailCount);
		}
		ULBInteractionSubsystem::PushMessage(this, FString::Printf(TEXT("[요리 실패] 냄새가 이상하다... %s (성공 확률 %d%% · 숙련도: %s)"),
			Recipe.FailItemId.IsNone() ? TEXT("재료를 버렸다.") : *FString::Printf(TEXT("%s이(가) 되었다."), *ULBDataLibrary::GetItemName(Recipe.FailItemId).ToString()),
			FMath::RoundToInt(Chance * 100.f), *Stage));
	}

	BP_OnInteracted(InstigatorActor);
	ULBInteractionSubsystem::NotifyProgressChanged(this);
}
