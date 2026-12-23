import numpy as np, json, subprocess, cv2
T=np.load('tri.npz'); P,N,U=T['P'],T['N'],T['U']
bb=json.load(open('img_bb.json'))
allp=P.reshape(-1,3); mn=allp.min(0); mx=allp.max(0); rg=mx-mn
views={
 'front':dict(img='front',axis=lambda p:(p[...,0]-mn[0])/rg[0], depth=lambda p:p[...,1], d=(0,-1,0), w=1.0),
 'back': dict(img='back', axis=lambda p:(mx[0]-p[...,0])/rg[0], depth=lambda p:-p[...,1], d=(0,1,0), w=1.0),
 'px':   dict(img='left', axis=lambda p:(p[...,1]-mn[1])/rg[1], depth=lambda p:-p[...,0], d=(1,0,0), w=0.35),
 'nx':   dict(img='right',axis=lambda p:(mx[1]-p[...,1])/rg[1], depth=lambda p:p[...,0], d=(-1,0,0), w=0.6),
}
def to_img(v,p):
    x0,y0,x1,y1,S=bb[v['img']]
    u=(x0+v['axis'](p)*(x1-x0))/S
    r=(y1-(p[...,2]-mn[2])/rg[2]*(y1-y0))/S
    return u,r
R=1024
def run(mode,res,arr,out):
    with open('in.bin','wb') as f:
        f.write(np.int32(arr.shape[0]).tobytes()); f.write(arr.astype(np.float32).tobytes())
    subprocess.check_call(['./rast',str(mode),str(res),'in.bin',out])
    ch=7 if mode==0 else 1
    return np.fromfile(out,np.float32).reshape(res,res,ch)
dmaps={}
for k,v in views.items():
    u,r=to_img(v,P); z=v['depth'](P)
    dmaps[k]=run(1,R,np.stack([u,r,z],-1),'d.bin')[...,0]
    dmaps[k]=cv2.erode(dmaps[k],np.ones((3,3)))*0+cv2.dilate(-dmaps[k],np.ones((3,3)))*-1  # min over 3x3
TR=2048
uvr=np.stack([U[...,0],1-U[...,1]],-1)
tex=run(0,TR,np.concatenate([uvr,P,N],-1),'t.bin')
mask=tex[...,6]>0; pos=tex[...,0:3]; nrm=tex[...,3:6]
nrm/=np.linalg.norm(nrm,axis=-1,keepdims=True)+1e-9
acc=np.zeros((TR,TR,3),np.float32); wacc=np.zeros((TR,TR),np.float32)
acc2=np.zeros_like(acc); w2=np.zeros_like(wacc)
for k,v in views.items():
    img=cv2.cvtColor(cv2.imread(f'/mnt/user-data/outputs/h3d/w_{v["img"]}.png'),cv2.COLOR_BGR2RGB).astype(np.float32)
    S=img.shape[0]
    raw=cv2.imread(f'/mnt/user-data/outputs/h3d/w_{v["img"]}.png')
    fg=(raw.min(axis=2)<235).astype(np.uint8)
    fg=cv2.erode(fg,np.ones((3,3),np.uint8))
    img=cv2.inpaint(raw,(1-fg)*255,5,cv2.INPAINT_TELEA)
    img=cv2.cvtColor(img,cv2.COLOR_BGR2RGB).astype(np.float32)
    fgf=cv2.GaussianBlur(fg.astype(np.float32),(5,5),0)
    u,r=to_img(v,pos); z=v['depth'](pos)
    xi=np.clip((u*R).astype(int),0,R-1); yi=np.clip((r*R).astype(int),0,R-1)
    vis=z<=dmaps[k][yi,xi]+0.012
    nd=np.clip((nrm*np.array(v['d'],np.float32)).sum(-1),0,1)
    w=(nd**3)*v['w']
    col=cv2.remap(img,(u*S).astype(np.float32),(r*S).astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
    fgs=cv2.remap(fgf,(u*S).astype(np.float32),(r*S).astype(np.float32),cv2.INTER_LINEAR,borderValue=0)
    w=w*(0.02+0.98*fgs**2)
    wv=w*vis*mask
    acc+=col*wv[...,None]; wacc+=wv
    acc2+=col*(w*mask)[...,None]; w2+=w*mask
out=np.where((wacc>1e-4)[...,None],acc/np.maximum(wacc,1e-6)[...,None],acc2/np.maximum(w2,1e-6)[...,None])
out=np.clip(out,0,255).astype(np.uint8)
print('covered',mask.sum(),'visible-weighted',(wacc>1e-4).sum(),'fallback',(mask&(wacc<=1e-4)).sum())
# dilate seams
m8=(mask*255).astype(np.uint8)
inp=cv2.inpaint(cv2.cvtColor(out,cv2.COLOR_RGB2BGR),255-m8,3,cv2.INPAINT_TELEA) if False else None
o=out.copy(); mm=mask.copy()
for i in range(12):
    dil=cv2.dilate(o,np.ones((3,3),np.uint8)); dm=cv2.dilate(mm.astype(np.uint8),np.ones((3,3),np.uint8))>0
    new=dm&~mm; o[new]=dil[new]; mm=dm
cv2.imwrite('CH_Heroine1B_albedo.png',cv2.cvtColor(o,cv2.COLOR_RGB2BGR))
