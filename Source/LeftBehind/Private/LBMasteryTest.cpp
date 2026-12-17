#include "LBSaveGame.h"
#if WITH_DEV_AUTOMATION_TESTS
#include "SkillComponent.h"
#include "Misc/AutomationTest.h"
#include "Kismet/GameplayStatics.h"

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FLBMasteryTest, "LeftBehind.P5.MasteryAndSave",
    EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)

bool FLBMasteryTest::RunTest(const FString&)
{
    auto* Skills = NewObject<USkillComponent>();
    const FName Farm(TEXT("Farming"));
    const FName Cook(TEXT("Cooking"));
    TestEqual(TEXT("unlearned"), Skills->GetSuccessChance(Farm,2), 0.f);
    Skills->LearnFromRelic(Farm,FText::FromString(TEXT("농사")),2);
    bool Allowed=false;
    float Chance=0.f;
    Skills->AttemptSkill(Farm,2,Allowed,Chance);
    TestTrue(TEXT("practice recorded on either outcome"),Allowed && Skills->GetSkills()[0].Practice==1);
    TestEqual(TEXT("no cross skill gain"),Skills->GetSuccessChance(Cook,1),0.f);
    Skills->RecordSearch();
    Skills->RecordSearch();
    TestEqual(TEXT("two complete searches"),Skills->SearchBonus(),1);

    auto* Save = NewObject<ULBSaveGame>();
    Save->Version=ULBSaveGame::CurrentVersion;
    Save->Skills=Skills->GetSkills();
    Save->RunLayout.Seed=75;
    Save->RunLayout.Visitor=2;
    Save->RunLayout.VisitorWay=1230233406;
    Save->RunLayout.RoomBooks.Add(1230233406,FName(TEXT("FarmDiary")));
    const FName Key(TEXT("LB_Supply_1230235032"));
    Save->RunLayout.Supplies.Add(Key,FName(TEXT("Vegetables")));
    Save->RunLayout.Stock.Add(Key,4);
    Save->IndoorRemaining.Add(Key,1);
    TArray<uint8> Bytes;
    if (!TestTrue(TEXT("serialize"),UGameplayStatics::SaveGameToMemory(Save,Bytes))) return false;
    const auto* Copy=Cast<ULBSaveGame>(UGameplayStatics::LoadGameFromMemory(Bytes));
    if (!TestNotNull(TEXT("deserialize"),Copy)) return false;
    TestEqual(TEXT("save version"), Copy->Version, ULBSaveGame::CurrentVersion);
    TestTrue(TEXT("same run"),Copy->RunLayout.Seed==75 && Copy->RunLayout.Visitor==2 &&
        Copy->RunLayout.RoomBooks.FindRef(Copy->RunLayout.VisitorWay)==TEXT("FarmDiary"));
    TestTrue(TEXT("partial stock"),Copy->RunLayout.Supplies.FindRef(Key)==TEXT("Vegetables") &&
        Copy->RunLayout.Stock.FindRef(Key)==4 && Copy->IndoorRemaining.FindRef(Key)==1);
    auto* Fresh=NewObject<USkillComponent>();
    TestTrue(TEXT("new character"),Fresh->GetSkills().IsEmpty() && Fresh->SearchBonus()==0);
    TestTrue(TEXT("legacy default"),NewObject<ULBSaveGame>()->RunLayout.Seed==0);
    Fresh->RestoreSkills(Copy->Skills);
    TestTrue(TEXT("load progress"),Fresh->GetStage(Farm)==ESkillStage::Tried && Fresh->SearchBonus()==1);
    return true;
}
#endif
