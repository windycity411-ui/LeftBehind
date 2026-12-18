"""Offline centimetre preview. Does not edit levels. Entry floor = local origin."""
import json
from pathlib import Path

def scene(way, floors, center, yaw, offset, measured=None):
    parts, slots = [], []
    def box(name,x,y,b,w,d,h):
        parts.append(dict(name=name, bottom=[x,y,b], size=[w,d,h]))
    def reserve(name,x,y,z,w,d):
        slots.append(dict(name=name,bottom=[x,y,z],size=[w,d,200]))
    for i in range(floors):
        z=i*360
        p=f'L{i+1}_'
        # Clear longitudinal strip for two flights. Top exit at x=150.
        box(p+'floor',600,0,z-12,1200,1200,12)
        box(p+'landing',75,730,z-12,150,260,12)
        box(p+'turn',915,730,z+168,150,260,12)
        for n in range(10):
            box(p+'up'+str(n),184.5+n*69,665,z+n*18,69,130,18)
            box(p+'back'+str(n),805.5-n*69,795,z+180+n*18,69,130,18)
        box(p+'ceiling',600,0,z+340,1200,1200,8)
        for y in (-610,870):
            box(p+'wall'+str(y),600,y,z,1200,20,360)
        box(p+'rear',1210,130,z,20,1460,360)
        box(p+'front_stair',-10,730,z,20,260,360)
        box(p+'shaft_end',1095,730,z,210,260,360)
        box(p+'divider',675,610,z,1050,20,360)
        box(p+'spine',495,730,z,690,6,360)
        if i:
            box(p+'front',-10,0,z,20,1200,360)
        else:
            for y in (-390,390):
                box(p+'door_side'+str(y),-10,y,z,20,420,360)
            box(p+'lintel',-10,0,300,20,360,60)
    top=floors*360
    box('roof',600,0,top-12,1200,1200,12)
    box('roof_exit',75,730,top-12,150,260,12)
    box('penthouse_cap',500,730,top+300,1000,280,15)
    for y in (-610,870):
        box('rail'+str(y),600,y,top,1200,20,110)
    for x in (-10,1210):
        box('edge'+str(x),x,130,top,20,1460,110)
    box('shaft_end',1095,730,top,210,260,110)
    box('stair_guard',675,610,top,1050,20,110)
    reserve('garden',370,-380,top,300,300)
    reserve('solar',880,-380,top,360,300)
    reserve('rain',1030,170,top,160,160)
    reserve('workbench',850,-430,0,200,160)
    reserve('furniture',1000,180,0,180,150)
    for i,a in enumerate(slots):
        x,y,z=a['bottom']
        w,d,h=a['size']
        assert 0<x-w/2 and x+w/2<1200 and -600<y-d/2 and y+d/2<320
        for b in parts+slots[:i]:
            X,Y,Z=b['bottom']
            W,D,H=b['size']
            assert abs(x-X)*2>=w+W or abs(y-Y)*2>=d+D or z>=Z+H or Z>=z+h
    return dict(way=way,floors=floors,oldCenterXY=center,inwardYaw=yaw,oldOffset=offset,
        scaleOK=None if measured is None else all(a*3<=b for a,b in zip((1240,1500),measured)),
        anchors=dict(Entry=[0,0,0],Supply=[700,110,112],Locker=[240,320,56],
            Sign=[-21,0,330],RoofEntry=[75,730,top]),
        regions=dict(alley='X < 0',managed='roof and base'),parts=parts,slots=slots)

def export(s,out):
    lines=['# Z up, cm, entry origin']
    for i,p in enumerate(s['parts']):
        x,y,z=p['bottom']
        w,d,h=p['size']
        lines.append('o '+p['name'])
        for a in (-1,1):
            for b in (-1,1):
                for c in (0,1):
                    lines.append(f'v {x+a*w/2} {y+b*d/2} {z+c*h}')
        for face in ((1,2,4,3),(5,7,8,6),(1,5,6,2),(3,4,8,7),(1,3,7,5),(2,6,8,4)):
            lines.append('f '+' '.join(str(8*i+j) for j in face))
    out.with_suffix('.obj').write_text('\n'.join(lines)+'\n')
    out.with_suffix('.json').write_text(json.dumps(s,indent=2))

if __name__=='__main__':
    for args in [(1230233406,5,[7305.25,-2943.29],0,-300),(1230235028,3,[-566.85,600.01],180,1640)]:
        s=scene(*args)
        export(s,Path(str(s['way'])))
        print(s['way'],len(s['parts']),len(s['slots']))
