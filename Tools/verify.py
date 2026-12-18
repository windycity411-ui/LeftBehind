"""Run selected standalone checks from repo root. No UE build or save writes."""
import argparse, json, os, shutil, subprocess, sys, tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
os.chdir(root)
parser = argparse.ArgumentParser()
parser.add_argument("scope", choices=["clock","life","art","way","scene","p65","all"])
scope = parser.parse_args().scope
groups = {"clock":["ClockTest","LifeTest"],"life":["LifeTest"],"art":["ArtTest"],
          "way":["WayTest","tags"],"scene":["SceneTest","layout"]}
groups["p65"] = groups["art"]+groups["way"]+groups["scene"]
groups["all"] = groups["clock"]+groups["p65"]
out = Path(tempfile.mkdtemp(prefix="LB-check-"))
def run(*cmd, cwd=root):
    with (out/"checks.log").open("ab") as log:
        subprocess.run(cmd,cwd=cwd,stdout=log,stderr=subprocess.STDOUT,check=True)
results = {}
for check in groups[scope]:
    try:
        if check=="tags":
            run(sys.executable,"-E","-B","Tests/P65/test_tags.py")
        elif check=="layout":
            run(sys.executable,"-E",root/"Data/p65_scene.py",cwd=out)
            for way,count in [(1230233406,5),(1230235028,3)]:
                data=json.loads((out/f"{way}.json").read_text())
                if data["way"]!=way or data["floors"]!=count or len(data["slots"])!=5:
                    raise ValueError("unexpected layout")
        else:
            folder="P6" if check in groups["clock"] else "P65"
            src=root/"Tests"/folder/(check+".cpp")
            exe=out/(check+".exe")
            if shutil.which("cl"):
                run("cl","/nologo","/std:c++17","/EHsc","/utf-8","/UNDEBUG",src,"/Fe"+str(exe),cwd=out)
            else:
                run("g++","-std=c++17","-UNDEBUG",src,"-o",exe,cwd=out)
            run(exe,cwd=out)
        results[check]="PASS"
    except (OSError,subprocess.CalledProcessError,ValueError,KeyError) as e:
        results[check]="FAIL"
        print(check,str(e)[:200])
git=subprocess.run(["git","rev-parse","HEAD"],capture_output=True,text=True) if shutil.which("git") else None
sha=git.stdout.strip() if git and not git.returncode else "unknown"
report=dict(commit=sha,scope=scope,checks=results,UE="NOT RUN",play="NOT RUN")
(out/"VALIDATION.json").write_text(json.dumps(report,indent=2))
print(json.dumps(report),out)
sys.exit(int("FAIL" in results.values()))
