#pragma once
#include "CoreMinimal.h"
#include "LBInteractionSubsystem.h"
#include "LBUIStyle.h"
#include "LBInterior.h"
#include "Widgets/SLeafWidget.h"
#include "Engine/World.h"
#include "Engine/StaticMeshActor.h"
#include "EngineUtils.h"
#include "LBWorkbenchActor.h"
#include "LBBuildStation.h"
#include "LBCropPlot.h"
#include "Input/Events.h"
#include "Input/Reply.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/Pawn.h"
#include "Rendering/DrawElements.h"
#include "Styling/CoreStyle.h"

class SLBMinimap : public SLeafWidget
{
public:
    SLATE_BEGIN_ARGS(SLBMinimap) : _Expanded(false) {}
        SLATE_ARGUMENT(bool, Expanded)
        SLATE_ARGUMENT(TWeakObjectPtr<ULBInteractionSubsystem>, Source)
    SLATE_END_ARGS()
    void Construct(const FArguments& Args)
    {
        Source = Args._Source;
        bFull = Args._Expanded;
        MapWorld = Source.IsValid() ? Source->GetWorld() : nullptr;
        ForceVolatile(true);
        SetClipping(EWidgetClipping::ClipToBounds);
    }
    virtual bool SupportsKeyboardFocus() const override { return bFull; }

    virtual FReply OnKeyDown(const FGeometry&, const FKeyEvent& E) override
    {
        if (!Source.IsValid() || !bFull) return FReply::Unhandled();
        const FKey Key = E.GetKey();
        if (Key == EKeys::M || Key == EKeys::Escape || Key == EKeys::P)
        {
            if (!E.IsRepeat()) Source->ToggleMap();
            return FReply::Handled().ReleaseMouseCapture();
        }
        if (Key == EKeys::Equals || Key == EKeys::Add) Source->ZoomIn();
        if (Key == EKeys::Hyphen || Key == EKeys::Subtract) Source->ZoomOut();
        if (Key == EKeys::SpaceBar) Pan.Reset();
        // Route to an actual entrance, even before the first discovery scan.
        if ((Key == EKeys::H || Key == EKeys::J) && !E.IsRepeat())
        {
            const bool Home = Key == EKeys::H;
            double Best = TNumericLimits<double>::Max();
            TOptional<FVector2D> Door;
            if (UWorld* W = MapWorld.Get())
            {
                const FVector2D From = PlayerXY();
                for (TActorIterator<ALBInterior> It(W); It; ++It)
                {
                    if (Home ? !It->bHome : !(It->bShop && It->HasSupplies())) continue;
                    const FVector2D Point(It->GetActorLocation());
                    const double Distance = (Point - From).SizeSquared();
                    if (Distance < Best)
                    {
                        Best = Distance;
                        Door = Point;
                    }
                }
            }
            if (Door.IsSet())
            {
                Source->SetDestination(Door);
                Pan.Reset();
                RouteHint = Home ? TEXT("내 거점 입구 지정") : TEXT("물자가 남은 상가 입구 지정");
            }
            else RouteHint = Home ? TEXT("거점 입구 없음") : TEXT("수색할 상가 없음");
        }
        if (Key == EKeys::Delete) { Source->SetDestination({}); RouteHint.Reset(); }
        return FReply::Handled();
    }
    virtual FReply OnMouseWheel(const FGeometry& G, const FPointerEvent& E) override
    {
        if (!bFull || !Source.IsValid()) return FReply::Unhandled();
        const FVector2D Cursor = LocalOffset(G,E);
        const FVector2D Anchor = Focus() + Cursor / ScaleFor(G);
        if (E.GetWheelDelta()>0) Source->ZoomIn();
        else if (E.GetWheelDelta()<0) Source->ZoomOut();
        Pan = Bound(Anchor - Cursor / ScaleFor(G));
        return FReply::Handled();
    }
    virtual FReply OnMouseButtonDown(const FGeometry& G, const FPointerEvent& E) override
    {
        if (!bFull || !Source.IsValid()) return FReply::Unhandled();
        if (E.GetEffectingButton() == EKeys::LeftMouseButton)
        {
            DragStart = LocalOffset(G,E);
            DragCenter = Focus();
            return FReply::Handled().CaptureMouse(SharedThis(this)).SetUserFocus(SharedThis(this));
        }
        if (E.GetEffectingButton() == EKeys::RightMouseButton)
        {
            const FVector2D P = Focus()+LocalOffset(G,E)/ScaleFor(G);
            if (Bound(P).Equals(P,0.01)) { Source->SetDestination(P); RouteHint.Reset(); }
        }
        return FReply::Handled().SetUserFocus(SharedThis(this));
    }
    virtual FReply OnMouseMove(const FGeometry& G, const FPointerEvent& E) override
    {
        if (HasMouseCapture() && E.IsMouseButtonDown(EKeys::LeftMouseButton))
            Pan = Bound(DragCenter - (LocalOffset(G,E)-DragStart)/ScaleFor(G));
        return bFull ? FReply::Handled() : FReply::Unhandled();
    }
    virtual FReply OnMouseButtonUp(const FGeometry&, const FPointerEvent& E) override
    {
        if (E.GetEffectingButton()==EKeys::LeftMouseButton && HasMouseCapture())
            return FReply::Handled().ReleaseMouseCapture();
        return bFull ? FReply::Handled() : FReply::Unhandled();
    }
    virtual FVector2D ComputeDesiredSize(float) const override { return FVector2D(280,280); }
    virtual void Tick(const FGeometry& Geometry, double Now, float Delta) override
    {
        SLeafWidget::Tick(Geometry,Now,Delta);
        if (Now < NextScan) return;
        NextScan = Now + 5.0;
        Shapes.Reset();
        Plaza.Reset();
        Sites.Reset();
        Interiors.Reset();
        UWorld* W = MapWorld.Get();
        if (!W) return;
        for (TActorIterator<ALBInterior> It(W); It; ++It)
            Interiors.Add(*It);
        AddSites<ALBWorkbenchActor>(W,TEXT("작업대"));
        AddSites<ALBBuildStation>(W,TEXT("건설대"));
        AddSites<ALBCropPlot>(W,TEXT("텃밭"));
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
            const double Yaw = It->GetActorRotation().Yaw;
            Shape.X = FVector2D(Shape.Half.X,0).GetRotated(Yaw);
            Shape.Y = FVector2D(0,Shape.Half.Y).GetRotated(Yaw);
            Shape.Radius = Shape.Half.Size();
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
        FSlateDrawElement::MakeBox(Out,Layer,G.ToPaintGeometry(),Brush,ESlateDrawEffect::None,FLinearColor(0.014f,0.033f,0.044f,1.f));
        const double Factor = ScaleFor(G);
        const FVector2D ViewCenter = Focus();
        auto Project = [&](FVector2D P){ return (P-ViewCenter)*Factor+Size*0.5; };
        auto Line = [&](const TArray<FVector2D>& P, FLinearColor Color, float Width, int32 L)
        {
            FSlateDrawElement::MakeLines(Out,L,G.ToPaintGeometry(),P,ESlateDrawEffect::None,Color,true,Width);
        };
        for (const FShape& S : Shapes)
        {
            const FVector2D Offset = Project(S.Center) - Size*0.5;
            const double Radius = S.Radius*Factor + 2;
            if (FMath::Abs(Offset.X)>Size.X*0.5+Radius || FMath::Abs(Offset.Y)>Size.Y*0.5+Radius) continue;
            if (S.bRoad)
            {
                Line({Project(S.Center-S.X),Project(S.Center+S.X)},FLinearColor(0.16f,0.23f,0.27f),FMath::Clamp(float(S.Half.Y*2*Factor),1.f,38.f),Layer+1);
            }
            else
            {
                const FVector2D X=S.X,Y=S.Y;
                Line({Project(S.Center-X-Y),Project(S.Center+X-Y),Project(S.Center+X+Y),Project(S.Center-X+Y),Project(S.Center-X-Y)},FLinearColor(0.23f,0.32f,0.35f),1.f,Layer+2);
            }
        }
        auto Caption = [&](FVector2D At, double Width, const FString& Text, FLinearColor Ink, int32 Z)
        {
            const auto Geo = G.ToPaintGeometry(FVector2f(float(Width),bFull ? 33.f : 24.f),FSlateLayoutTransform(FVector2f(At)));
            FSlateDrawElement::MakeBox(Out,Layer+Z,Geo,Brush,ESlateDrawEffect::None,FLinearColor(0.006f,0.016f,0.023f,1.f));
            FSlateDrawElement::MakeText(Out,Layer+Z+1,Geo,Text,LBUI::Font(bFull ? 14 : 11),ESlateDrawEffect::None,Ink);
        };
        const FLinearColor Mint(0.37f,1.f,0.79f);
        if (bFull)
        {
            TArray<FSite> Groups;
            for (const auto& Site : Sites)
            {
                const FVector2D Point = Project(Site.Point);
                if (Point.X<0 || Point.Y<0 || Point.X>Size.X || Point.Y>Size.Y) continue;
                FSite* Group = Groups.FindByPredicate([&](const FSite& Other)
                {
                    return FMath::Abs(Other.Point.X-Point.X)<105 && FMath::Abs(Other.Point.Y-Point.Y)<32;
                });
                if (Group) Group->Name += FString(TEXT(" · ")) + Site.Name;
                else Groups.Add(FSite{Point,Site.Name});
            }
            for (const auto& Site : Groups)
            {
                const FVector2D P = Site.Point;
                const FVector2D X(6,0), Y(0,6);
                Line({P-X,P-Y,P+X,P+Y,P-X},Mint,2,Layer+3);
                const double Width = Site.Name.Len()*17.+16.;
                const double Left = P.X+Width+18.<Size.X ? P.X+13. : P.X-Width-13.;
                Caption({Left,P.Y+8.},Width,FString(TEXT(" "))+Site.Name,Mint,4);
            }
        }
        if (Plaza.IsSet())
        {
            const FVector2D Point = Project(Plaza.GetValue());
            if (Point.X >= 0 && Point.Y >= 0 && Point.X < Size.X && Point.Y < Size.Y)
            {
                const FLinearColor Tint(1.f,0.55f,0.36f);
                Line({Point-FVector2D(3,0),Point+FVector2D(3,0)},Tint,6.f,Layer+3);
                const double LabelWidth = bFull ? 149. : 114.;
                Caption({FMath::Clamp(Point.X-LabelWidth*0.5,0.,FMath::Max(0.,Size.X-LabelWidth)),
                    FMath::Max(0.,Point.Y-(bFull ? 42. : 29.))},LabelWidth,TEXT(" 어반센터프라자"),Tint,3);
            }
        }
        // Read flags every frame so crossing a threshold immediately updates both maps.
        const float Pulse = 0.5f+0.5f*float(FMath::Sin(FPlatformTime::Seconds()*2.5));
        for (const auto& WeakRoom : Interiors)
        {
            const ALBInterior* Room = WeakRoom.Get();
            if (!Room) continue;
            if (Room->bHome)
            {
                const FVector2D WorldDoor(Room->GetActorLocation());
                const FVector2D Point = Project(WorldDoor);
                const FVector2D Pin(FMath::Clamp(Point.X,12.,FMath::Max(12.,Size.X-12.)),
                    FMath::Clamp(Point.Y,20.,FMath::Max(20.,Size.Y-12.)));
                const FVector2D R(7,0), Up(0,7);
                Line({Pin-R,Pin-R-Up,Pin-Up*2,Pin+R-Up,Pin+R,Pin-R},Mint,2.5f,Layer+7);
                const int32 Distance = FMath::RoundToInt((WorldDoor-PlayerXY()).Size()/100.);
                Caption({FMath::Clamp(Pin.X-54.,0.,FMath::Max(0.,Size.X-112.)),
                    Pin.Y>65 ? Pin.Y-47 : Pin.Y+6},112,FString::Printf(TEXT(" 집 %d m"),Distance),Mint,8);
            }
            if (!Room->IsFound()) continue;
            const bool Visited = Room->IsVisited();
            const FVector2D C = Project(Room->FootprintCenter);
            const FVector2D Half = Room->FootprintHalf*Factor;
            const FVector2D X(Half.X,0), Y(0,Half.Y);
            const TArray<FVector2D> Loop{C-X-Y,C+X-Y,C+X+Y,C-X+Y,C-X-Y};
            if (!Visited)
                Line(Loop,FLinearColor(0.68f,0.88f,1.f,0.10f+Pulse*0.21f),5.f+Pulse*3.f,Layer+3);
            const float Brightness = Visited ? 0.92f : 0.38f+0.62f*Pulse;
            Line(Loop,FLinearColor(Brightness,Brightness,Brightness),Visited ? 1.8f : 2.2f+Pulse,Layer+4);
            const FVector2D Door = Project(FVector2D(Room->GetActorLocation()));
            const FVector2D In = FVector2D(Room->GetActorForwardVector());
            const FVector2D Side(-In.Y,In.X);
            const FLinearColor Gold(1.f,0.68f,0.12f);
            if (Room->IsVisited() && !Room->HasSupplies() && bFull && Half.X > 42)
                Caption(Door+FVector2D(9,8),82,TEXT(" 수색 완료"),Mint,6);
            const double Arrow = bFull ? 7. : 4.;
            Line({Door+(Side-In)*Arrow,Door+In*Arrow,Door-(Side+In)*Arrow},Gold,2.5f,Layer+5);
            if (bFull && Half.X>42 && Half.Y>27 && !Room->Title.Contains(TEXT("어반센터")))
            {
                const double LabelWidth = Room->Title.Len()*17.+15.;
                Caption(C-FVector2D(LabelWidth/2,16),LabelWidth,TEXT(" ")+Room->Title,FLinearColor::White,4);
            }
        }
        if (UWorld* W = MapWorld.Get())
            if (APlayerController* PC = W->GetFirstPlayerController())
                if (APawn* Pawn = PC->GetPawn())
                {
                    const FVector P=Pawn->GetActorLocation(), F=Pawn->GetActorForwardVector();
                    FVector2D C=Project(FVector2D(P.X,P.Y));
                    if (!bFull || (C.X>=0 && C.X<=Size.X && C.Y>=0 && C.Y<=Size.Y))
                    {
                        const FVector2D D=FVector2D(F.X,F.Y).GetSafeNormal(), R(-D.Y,D.X);
                        Line({C+D*9,C-D*5+R*5,C-D*5-R*5,C+D*9},FLinearColor(1.f,0.75f,0.15f),2.5f,Layer+6);
                    }
                }
        if (Source.IsValid())
        {
            const auto Target = Source->GetDestination();
            if (Target.IsSet())
            {
                const FVector2D Goal = Target.GetValue();
                const FVector2D Pixel = Project(Goal);
                bool HomeTarget = false;
                for (const auto& Room : Interiors)
                    if (Room.IsValid() && Room->bHome && Goal.Equals(FVector2D(Room->GetActorLocation()), 1.))
                        HomeTarget = true;
                const double Margin = bFull ? 53. : 17.;
                const FVector2D Pin(FMath::Clamp(Pixel.X,12.,FMath::Max(12.,Size.X-12.)),
                    FMath::Clamp(Pixel.Y,Margin,FMath::Max(Margin,Size.Y-Margin)));
                const FLinearColor Coral(1.f,0.18f,0.21f);
                const FVector2D X(7,0),Y(0,8);
                if (!HomeTarget) Line({Pin,Pin-X-Y,Pin-Y*2,Pin+X-Y,Pin},Coral,3.f,Layer+7);
                const int32 Meters = FMath::RoundToInt((Goal-PlayerXY()).Size()/100.);
                if (!HomeTarget) Caption({FMath::Clamp(Pin.X-65.,0.,FMath::Max(0.,Size.X-138.)),Pin.Y>Margin+44 ? Pin.Y-52 : Pin.Y+5},
                    138,TEXT(" 목적지 ")+FString::FromInt(Meters)+TEXT(" m"),FLinearColor(1,0.6f,0.6f),8);
            }
            if (bFull)
            {
                Caption({14,47},368,TEXT("  점멸  미방문    흰색  방문    노란 화살표  입구"),FLinearColor::White,10);
                Caption({14,82},FMath::Min(480.,double(Size.X)-14.),
                    FString(TEXT("  J  가까운 상가    H  거점 안내    ")) + RouteHint,Mint,10);
                // Distances use the same cm-to-Slate transform as map geometry.
                const double PixelsPerMeter = Factor*100.;
                int32 ScaleMeters = 1;
                for (int32 Candidate : {2,5,10,20,50,100,200,500})
                    if (Candidate*PixelsPerMeter <= 164.) ScaleMeters = Candidate;
                const double Length = ScaleMeters*PixelsPerMeter;
                const FVector2D Start(Size.X-Length-32.,Size.Y-62.);
                const FVector2D End = Start+FVector2D(Length,0);
                Caption(Start-FVector2D(8,34),Length+16,FString::Printf(TEXT(" %d m"),ScaleMeters),Mint,8);
                Line({Start-FVector2D(0,7),Start,End,End-FVector2D(0,7)},Mint,2,Layer+10);
                Caption({0,0},Size.X,FString::Printf(TEXT("   봉담    N ↑     %d×      휠 / + −  확대·축소     왼쪽 드래그  이동     Space  내 위치     M / Esc  닫기"),Source->MapZoom()),Mint,10);
                Caption({0,Size.Y-33},Size.X,TEXT("   우클릭  목적지 지정     Delete  해제     거리 기준  직선거리     ·     © OpenStreetMap contributors"),FLinearColor::White,10);
            }
        }
        return Layer+11;
    }
private:
    struct FShape { FVector2D Center,Half,X,Y; double Radius=0; bool bRoad=false; };
    struct FSite { FVector2D Point; FString Name; };
    TArray<FSite> Sites;
    FString RouteHint;
    TArray<TWeakObjectPtr<ALBInterior>> Interiors;
    template<class T> void AddSites(UWorld* W, const TCHAR* Name)
    {
        for (TActorIterator<T> It(W); It; ++It)
            Sites.Add(FSite{FVector2D(It->GetActorLocation()),FString(Name)});
    }
    bool bFull = false;
    TOptional<FVector2D> Pan;
    FVector2D DragStart = FVector2D::ZeroVector, DragCenter = FVector2D::ZeroVector;
    FVector2D PlayerXY() const
    {
        if (MapWorld.IsValid())
            if (APlayerController* PC = MapWorld->GetFirstPlayerController())
                if (APawn* Pawn = PC->GetPawn()) return FVector2D(Pawn->GetActorLocation());
        return Center;
    }
    FVector2D Focus() const
    {
        if (Pan.IsSet()) return Pan.GetValue();
        return Source.IsValid() && Source->MapZoom()>1 ? PlayerXY() : Center;
    }
    FVector2D Bound(FVector2D P) const
    {
        const double H = Span*0.5;
        return Center+FVector2D(FMath::Clamp(P.X-Center.X,-H,H),FMath::Clamp(P.Y-Center.Y,-H,H));
    }
    static FVector2D LocalOffset(const FGeometry& G, const FPointerEvent& E)
    {
        return FVector2D(G.AbsoluteToLocal(E.GetScreenSpacePosition()))-FVector2D(G.GetLocalSize())*0.5;
    }
    double ScaleFor(const FGeometry& G) const
    {
        const FVector2D Size = G.GetLocalSize();
        return FMath::Max(1.,FMath::Min(Size.X,Size.Y)-(bFull ? 104. : 0.))*
            (Source.IsValid() ? Source->MapZoom() : 1)/FMath::Max(1.,Span);
    }
    TWeakObjectPtr<ULBInteractionSubsystem> Source;
    TOptional<FVector2D> Plaza;
    TWeakObjectPtr<UWorld> MapWorld;
    TArray<FShape> Shapes;
    FVector2D Center=FVector2D::ZeroVector;
    double Span=100000.0;
    double NextScan=0;
};
