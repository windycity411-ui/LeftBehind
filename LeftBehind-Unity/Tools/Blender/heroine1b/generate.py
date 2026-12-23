# Hunyuan3D-2mv batch runner (Claude). Runs ComfyUI headless, makes A/B meshes.
import json, os, shutil, subprocess, sys, time, urllib.request, random
ROOT = os.path.dirname(os.path.abspath(__file__))
CUI = os.path.join(ROOT, "ComfyUI_windows_portable", "ComfyUI")
PY = os.path.join(ROOT, "ComfyUI_windows_portable", "python_embeded", "python.exe")
OUT = os.path.join(ROOT, "output"); os.makedirs(OUT, exist_ok=True)
PORT = 8189; URL = f"http://127.0.0.1:{PORT}"
LOG = open(os.path.join(ROOT, "generate_log.txt"), "w", encoding="utf-8")
def log(*a):
    s = " ".join(str(x) for x in a); print(s); LOG.write(s + "\n"); LOG.flush()

for k in ["front", "left", "back", "right"]:
    shutil.copy(os.path.join(ROOT, "input", f"w_{k}.png"), os.path.join(CUI, "input", f"h1b_{k}.png"))

srv = subprocess.Popen([PY, "-s", "main.py", "--listen", "127.0.0.1", "--port", str(PORT),
                        "--disable-auto-launch", "--windows-standalone-build"],
                       cwd=CUI, stdout=open(os.path.join(ROOT, "comfy_server_log.txt"), "w", encoding="utf-8"),
                       stderr=subprocess.STDOUT)
def get(p):
    return json.load(urllib.request.urlopen(URL + p, timeout=10))
for i in range(180):
    try: get("/system_stats"); break
    except Exception: time.sleep(2)
else:
    log("SERVER_FAILED"); srv.kill(); sys.exit(1)
log("server up")

def workflow(left_img, right_img, prefix, seed, octree=256):
    return {
      "54": {"class_type": "ImageOnlyCheckpointLoader", "inputs": {"ckpt_name": "hunyuan3d-dit-v2-mv.safetensors"}},
      "70": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["54", 0], "shift": 1.0}},
      "56": {"class_type": "LoadImage", "inputs": {"image": "h1b_front.png"}},
      "78": {"class_type": "LoadImage", "inputs": {"image": left_img}},
      "80": {"class_type": "LoadImage", "inputs": {"image": "h1b_back.png"}},
      "87": {"class_type": "LoadImage", "inputs": {"image": right_img}},
      "51": {"class_type": "CLIPVisionEncode", "inputs": {"clip_vision": ["54", 1], "image": ["56", 0], "crop": "none"}},
      "79": {"class_type": "CLIPVisionEncode", "inputs": {"clip_vision": ["54", 1], "image": ["78", 0], "crop": "none"}},
      "81": {"class_type": "CLIPVisionEncode", "inputs": {"clip_vision": ["54", 1], "image": ["80", 0], "crop": "none"}},
      "86": {"class_type": "CLIPVisionEncode", "inputs": {"clip_vision": ["54", 1], "image": ["87", 0], "crop": "none"}},
      "65": {"class_type": "Hunyuan3Dv2ConditioningMultiView", "inputs": {"front": ["51", 0], "left": ["79", 0], "back": ["81", 0], "right": ["86", 0]}},
      "66": {"class_type": "EmptyLatentHunyuan3Dv2", "inputs": {"resolution": 3072, "batch_size": 1}},
      "3": {"class_type": "KSampler", "inputs": {"model": ["70", 0], "positive": ["65", 0], "negative": ["65", 1],
            "latent_image": ["66", 0], "seed": seed, "steps": 30, "cfg": 7.5, "sampler_name": "euler",
            "scheduler": "normal", "denoise": 1.0}},
      "61": {"class_type": "VAEDecodeHunyuan3D", "inputs": {"samples": ["3", 0], "vae": ["54", 2], "num_chunks": 8000, "octree_resolution": octree}},
      "82": {"class_type": "VoxelToMesh", "inputs": {"voxel": ["61", 0], "algorithm": "surface net", "threshold": 0.6}},
      "83": {"class_type": "SaveGLB", "inputs": {"mesh": ["82", 0], "filename_prefix": "h1b/" + prefix}},
    }

jobs = [("h1b_left.png", "h1b_right.png", "A"), ("h1b_right.png", "h1b_left.png", "B")]
seed = 1234
for l, r, name in jobs:
    t = time.time()
    req = urllib.request.Request(URL + "/prompt", data=json.dumps({"prompt": workflow(l, r, name, seed)}).encode(),
                                 headers={"Content-Type": "application/json"})
    try:
        pid = json.load(urllib.request.urlopen(req))["prompt_id"]
    except urllib.error.HTTPError as e:
        log("PROMPT_REJECTED", name, e.read().decode(errors="replace")[:2000]); continue
    log("queued", name, pid)
    while True:
        time.sleep(3)
        h = get("/history/" + pid)
        if pid in h:
            st = h[pid].get("status", {})
            log(name, "status", st.get("status_str"), f"{time.time()-t:.0f}s")
            if st.get("status_str") != "success":
                log(json.dumps(st)[:3000])
            break
        if time.time() - t > 1500:
            log(name, "TIMEOUT"); break

src = os.path.join(CUI, "output", "h1b")
if os.path.isdir(src):
    for f in os.listdir(src):
        shutil.copy(os.path.join(src, f), os.path.join(OUT, f)); log("saved", f)
srv.terminate()
log("GENERATE_DONE")
