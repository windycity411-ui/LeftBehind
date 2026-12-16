#pragma once
#include "CoreMinimal.h"
#include "LBInteractionSubsystem.h"
#include "LBUIStyle.h"
#include "Widgets/SLeafWidget.h"
#include "Engine/World.h"
#include "Engine/StaticMeshActor.h"
#include "EngineUtils.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/Pawn.h"
#include "Rendering/DrawElements.h"
#include "Styling/CoreStyle.h"

class SLBMinimap : public SLeafWidget
{
public:
    SLATE_BEGIN_ARGS(SLBMinimap) {}
        SLATE_ARGUMENT(TWeakObjectPtr<ULBInteractionSubsystem>, Source)
    SLATE_END_ARGS()
    void Construct(const FArguments& Args) { Source = Args._Source; MapWorld = Source.IsValid() ? Source->GetWorld() : nullptr; ForceVolatile(true); SetClipping(EWidgetClipping::ClipToBounds); }
    virtual FVector2D ComputeDesiredSize(float) const override { return FVector2D(280,280); }
    virtual void Tick(const FGeometry& Geometry, double Now, float Delta) override
    {
        SLeafWidget::Tick(Geometry,Now,Delta);
        if (Now < NextScan) return;
        NextScan = Now + 5.0;
        Shapes.Reset();
        Plaza.Reset();
        UWorld* W = MapWorld.Get();
        if (!W) return;
        for (TActorIterator<AStaticMeshActor> It(W); It; ++It)
        {
            if (!It->ActorHasTag(TEXT("LB_OSM_GENERATED"))) continue;
            const FVector Scale = It->GetActorScale3D().GetAbs();
            const FVector Pos = It->GetActorLocation();
            if (Scale.X >= 100 && Scale.Y >= 100 && Pos.Z < 0)
            {
                Center = FVector2D(Pos.X,Pos.Y);
                Span = FMath::Max(Scale.X,Scale.Y)*100.0;
                continue;
            }
            if (Scale.X <= 0 || Scale.Y <= 0) continue;
            FShape Shape;
            Shape.Center = FVector2D(Pos.X,Pos.Y);
            Shape.Half = FVector2D(Scale.X,Scale.Y)*50.0;
            Shape.Yaw = It->GetActorRotation().Yaw;
            Shape.bRoad = Scale.Z < 0.1;
            // OSM way 1230235028, measured in the existing Bongdam blockout (cm).
            if (!Shape.bRoad && (Shape.Center - FVector2D(-566.852,600.012)).SizeSquared() < 100.0)
                Plaza = Shape.Center;
            Shapes.Add(Shape);
        }
        Invalidate(EInvalidateWidgetReason::Paint);
    }
    virtual int32 OnPaint(const FPaintArgs&, const FGeometry& G, const FSlateRect&, FSlateWindowElementList& Out, int32 Layer, const FWidgetStyle&, bool) const override
    {
        const FVector2D Size = G.GetLocalSize();
        const FSlateBrush* Brush = FCoreStyle::Get().GetBrush("WhiteBrush");
        FSlateDrawElement::MakeBox(Out,Layer,G.ToPaintGeometry(),Brush,ESlateDrawEffect::None,FLinearColor(0.035f,0.055f,0.065f,0.95f));
        const int32 Zoom = Source.IsValid() ? Source->MapZoom() : 1;
        const double Factor = FMath::Min(Size.X,Size.Y)*Zoom/FMath::Max(Span,1.0);
        FVector2D Focus = Center;
        if (Zoom > 1 && MapWorld.IsValid())
            if (auto* Controller = MapWorld->GetFirstPlayerController())
                if (APawn* Player = Controller->GetPawn())
                    Focus = FVector2D(Player->GetActorLocation());
        auto Project = [&](FVector2D P){ return (P-Focus)*Factor+Size*0.5; };
        auto Line = [&](const TArray<FVector2D>& P, FLinearColor Color, float Width, int32 L)
        {
            FSlateDrawElement::MakeLines(Out,L,G.ToPaintGeometry(),P,ESlateDrawEffect::None,Color,true,Width);
        };
        for (const FShape& S : Shapes)
        {
            const FVector2D Offset = Project(S.Center) - Size*0.5;
            const double Radius = S.Half.Size()*Factor + 2;
            if (FMath::Abs(Offset.X)>Size.X*0.5+Radius || FMath::Abs(Offset.Y)>Size.Y*0.5+Radius) continue;
            const FVector2D A = FVector2D(1,0).GetRotated(S.Yaw);
            const FVector2D B = FVector2D(0,1).GetRotated(S.Yaw);
            if (S.bRoad)
            {
                Line({Project(S.Center-A*S.Half.X),Project(S.Center+A*S.Half.X)},FLinearColor(0.45f,0.49f,0.51f),FMath::Max(1.f,float(S.Half.Y*2*Factor)),Layer+1);
            }
            else
            {
                const FVector2D X=A*S.Half.X,Y=B*S.Half.Y;
                Line({Project(S.Center-X-Y),Project(S.Center+X-Y),Project(S.Center+X+Y),Project(S.Center-X+Y),Project(S.Center-X-Y)},FLinearColor(0.32f,0.68f,0.65f),1.f,Layer+2);
            }
        }
        if (Plaza.IsSet())
        {
            const FVector2D Point = Project(Plaza.GetValue());
            if (Point.X >= 0 && Point.Y >= 0 && Point.X < Size.X && Point.Y < Size.Y)
            {
                const FLinearColor Tint(1.f,0.55f,0.36f);
                Line({Point-FVector2D(3,0),Point+FVector2D(3,0)},Tint,6.f,Layer+3);
                const FVector2f Label(float(FMath::Clamp(Point.X-52.,0.,FMath::Max(0.,Size.X-114.))),float(FMath::Max(0.,Point.Y-29.)));
                const auto Geo = G.ToPaintGeometry(FVector2f(114,21),FSlateLayoutTransform(Label));
                FSlateDrawElement::MakeBox(Out,Layer+3,Geo,Brush,ESlateDrawEffect::None,FLinearColor(0.02f,0.03f,0.04f,0.94f));
                FSlateDrawElement::MakeText(Out,Layer+4,Geo,FString(TEXT(" 어반센터프라자")),LBUI::Font(11),ESlateDrawEffect::None,Tint);
            }
        }
        if (UWorld* W = MapWorld.Get())
            if (APlayerController* PC = W->GetFirstPlayerController())
                if (APawn* Pawn = PC->GetPawn())
                {
                    const FVector P=Pawn->GetActorLocation(), F=Pawn->GetActorForwardVector();
                    FVector2D C=Project(FVector2D(P.X,P.Y));
                    C.X=FMath::Clamp(C.X,8.0,Size.X-8.0); C.Y=FMath::Clamp(C.Y,8.0,Size.Y-8.0);
                    const FVector2D D=FVector2D(F.X,F.Y).GetSafeNormal(), R(-D.Y,D.X);
                    Line({C+D*9,C-D*5+R*5,C-D*5-R*5,C+D*9},FLinearColor(1.f,0.75f,0.15f),2.5f,Layer+5);
                }
        return Layer+5;
    }
private:
    struct FShape { FVector2D Center,Half; double Yaw=0; bool bRoad=false; };
    TWeakObjectPtr<ULBInteractionSubsystem> Source;
    TOptional<FVector2D> Plaza;
    TWeakObjectPtr<UWorld> MapWorld;
    TArray<FShape> Shapes;
    FVector2D Center=FVector2D::ZeroVector;
    double Span=100000.0;
    double NextScan=0;
};
