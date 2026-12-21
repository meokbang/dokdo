from PIL import Image
import numpy as np, colorsys, sys
src, dst = sys.argv[1], sys.argv[2]
h=np.array(Image.open(src).convert('RGBA')).astype(float)
out=h.copy()
H,W,_=h.shape
gm=[];
cls=np.zeros((H,W),int)
for y in range(H):
    for x in range(W):
        r,g,b,a=h[y,x]
        if a==0: continue
        hh,s,v=colorsys.rgb_to_hsv(r/255,g/255,b/255); hd=hh*360
        if 50<=hd<=100 and s>0.6: cls[y,x]=1
        elif v<0.5 and (hd<50 or s<0.6): cls[y,x]=2
        else: cls[y,x]=3
g=h[cls==1][:,:3]; gmean=g.mean(0)
target=np.array([114,117,27.])
for y in range(H):
    for x in range(W):
        r,gg,b,a=h[y,x]
        if a==0: continue
        c=np.array([r,gg,b])
        if cls[y,x]==1:
            d=(c-gmean)*0.6
            n=target+d
        elif cls[y,x]==2:
            L=0.3*r+0.59*gg+0.11*b
            n=np.array([L*1.08,L*1.02,L*1.08])
        else:
            n=c*0.85+np.array([114,117,27.])*0.15
        out[y,x,:3]=np.clip(n,0,255)
Image.fromarray(out.astype(np.uint8),'RGBA').save(dst)
print(gmean, (cls==1).sum(),(cls==2).sum(),(cls==3).sum())
