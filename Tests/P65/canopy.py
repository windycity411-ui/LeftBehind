"""Generate a ribbed, closed test canopy OBJ in cm. No external packages."""
from itertools import product
from pathlib import Path
lines = ["# UE target X150 Y670 Z20 cm, Z up, centered"]
vertices = []
def box(x,y,z,dx,dy,dz):
    offset = len(vertices)
    for i,j,k in product((-1,1), repeat=3):
        vertices.append((x+i*dx/2,y+j*dy/2,z+k*dz/2))
        lines.append("v %g %g %g" % vertices[-1])
    for face in [(1,2,4,3),(5,7,8,6),(1,5,6,2),(3,4,8,7),(1,3,7,5),(2,6,8,4)]:
        lines.append("f "+" ".join(str(offset+n) for n in face))
box(0,0,-3,150,670,14)
for n in range(-5,6):
    box(0,n*64,7,146,5,6)
assert [(min(axis),max(axis)) for axis in zip(*vertices)] == [(-75,75),(-335,335),(-10,10)]
path = Path(__file__).with_name("SM_202_Canopy.obj")
path.write_text("\n".join(lines)+"\n", encoding="ascii")
print(len(vertices), "vertices")
