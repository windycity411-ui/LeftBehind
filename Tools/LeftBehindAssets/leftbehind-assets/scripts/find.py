"""Offline LeftBehind asset lookup and dependency-preserving staging. Python 3.10+."""
import argparse,json,shutil,os,re,sys
from pathlib import Path
from urllib.parse import unquote
default=Path(os.environ.get('LB_ASSETS',Path.home()/'Documents/Codex/LeftBehind-Assets/Toolkit'))
def terms(r):
 return ' '.join([r['id'],r['pack'],r['name'],*r.get('tags',[]),*r['clips']]).casefold()
def stage(root,r,dest):
 lib=(root/'library').resolve()
 pack=(lib/r['pack']).resolve()
 src=(lib/r['path']).resolve()
 if not pack.is_relative_to(lib) or not src.is_relative_to(pack):raise ValueError('Unsafe catalog path')
 data=src.read_bytes()
 g=json.loads(data[20:20+int.from_bytes(data[12:16],'little')] if data[:4]==b'glTF' else data)
 files={src,(lib/r['license']).resolve()}
 for it in g.get('buffers',[])+g.get('images',[]):
  uri=it.get('uri','')
  if uri and not uri.startswith('data:'):
   files.add((src.parent/unquote(uri)).resolve())
 if not all(p.is_relative_to(pack) and p.is_file() for p in files):raise ValueError('Missing or external dependency')
 target=(dest/r['id']).resolve()
 if target.is_relative_to(lib) or target.is_relative_to((root.parent/'Incoming').resolve()):raise ValueError('Choose a separate output')
 target.mkdir(parents=True,exist_ok=False)
 for f in files:
  to=target/f.relative_to(pack);to.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(f,to)
 (target/'leftbehind-source.json').write_text(json.dumps(r,ensure_ascii=False,indent=2),encoding='utf8')
 print(target/src.relative_to(pack))
def main():
 p=argparse.ArgumentParser()
 p.add_argument('query',nargs='*');p.add_argument('--root',type=Path,default=default)
 p.add_argument('--pack',default='');p.add_argument('--limit',type=int,default=12)
 p.add_argument('--stage',type=Path);p.add_argument('--json',action='store_true')
 a=p.parse_args();idx=a.root/'catalog/assets.json'
 if not idx.exists():idx=Path(__file__).resolve().parents[1]/'references/assets.json'
 rows=json.loads(idx.read_text(encoding='utf8'))
 q=' '.join(a.query).lower().split()
 found=[r for r in rows if a.pack.lower() in r['pack'].lower() and all(x in terms(r) for x in q)]
 found.sort(key=lambda r:(r['name'].lower()!=' '.join(q),len(r['name']),r['name']))
 if a.stage:
  if len(found)!=1 or q!=[found[0]['id']]:p.error('Use exactly one asset ID with --stage')
  stage(a.root,found[0],a.stage);return
 if a.json:print(json.dumps(found[:a.limit],ensure_ascii=False));return
 print(len(found),'matches')
 for r in found[:a.limit]:
  print(r['id'],r['path'],r['tris'],'tri',r['size'],'m',', '.join(c for c in r['clips'] if any(x in c.lower() for x in q))[:140])
if __name__=='__main__': main()
