#include "LBBuiltStructure.h"
#include "Components/StaticMeshComponent.h"
#include "UObject/ConstructorHelpers.h"
ALBBuiltStructure::ALBBuiltStructure()
{
    Mesh=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Wall"));
    SetRootComponent(Mesh);
    static ConstructorHelpers::FObjectFinder<UStaticMesh> Cube(TEXT("/Engine/BasicShapes/Cube.Cube"));
    if (Cube.Succeeded()) Mesh->SetStaticMesh(Cube.Object);
    Mesh->SetRelativeScale3D(FVector(2,0.4,3));
    Mesh->SetCollisionProfileName(TEXT("BlockAll"));
}
