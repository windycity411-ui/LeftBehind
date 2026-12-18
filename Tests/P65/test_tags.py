import ast
from pathlib import Path
import sys
from types import SimpleNamespace
root = Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/"Data"))
from tag_existing_buildings import plan

class Actor:
    def __init__(self,*tags):
        self.tags = ["LB_OSM_GENERATED",*tags]
    def get_editor_property(self,k): return self.tags
    def set_editor_property(self,k,v): self.tags=v
    def get_actor_label(self): return self.label
    def set_actor_label(self,v): self.label=v

tree=ast.parse((root/"Data/build_osm_level.py").read_text(encoding="utf-8-sig"))
mark=next(n for n in ast.walk(tree) if isinstance(n,ast.FunctionDef) and n.name=="mark")
env=dict(TAG="LB_OSM_GENERATED",created=[],unreal=SimpleNamespace(Name=str))
exec(compile(ast.Module([mark],type_ignores=[]),"mark","exec"),env)
a=env["mark"](Actor(),"Building_1230233406")
key="LB_WAY_1230233406"
assert a.tags==["LB_OSM_GENERATED",key]
assert env["mark"](Actor(),"Zone_Building_1230233406").tags==["LB_OSM_GENERATED"]
assert not plan([a],[a])
b=Actor("keep")
b.label=a.label
assert plan([b],[b])==[(b,key)] and b.tags[-1]=="keep"
for actors in [[a,b],[b]]:
    if len(actors)==1: b.tags.append("LB_WAY_1")
    try: plan(actors,[b])
    except ValueError: continue
    raise AssertionError()
print("PASS generator and migration")
