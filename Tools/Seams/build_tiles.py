import numpy as np, json, sys
from PIL import Image
U='/mnt/user-data/uploads/dokdo/Temp/Claude/'
# regions: name fixed clean ox top
regions=json.load(open('regions.json'))
tiles=[]; cells=[]; keys={}
for name,fx,cl,ox,top in regions:
    f=np.asarray(Image.open(fx).convert('RGBA')); o=np.asarray(Image.open(U+cl).convert('RGBA'))
    H,W=f.shape[:2]
    for j in range(H//32):
        for i in range(W//32):
            a=f[j*32:j*32+32,i*32:i*32+32].copy(); b=o[j*32:j*32+32,i*32:i*32+32]
            land=a[...,3]>0
            if not land.any(): continue
            if (np.abs(a[...,:3].astype(int)-b[...,:3].astype(int)).sum(2)[land]>0).sum()==0: continue
            a[~land]=0
            k=a.tobytes()
            if k not in keys: keys[k]=len(tiles); tiles.append(a)
            cells.append([ox+i, top-1-j, keys[k]])
n=len(tiles); cols=16; rows=(n+cols-1)//cols
P=34  # 타일마다 테두리 1px 여백 (옆 타일 색 번짐 방지)
atlas=np.zeros((rows*P,cols*P,4),np.uint8)
for idx,t in enumerate(tiles):
    r,c=divmod(idx,cols); atlas[r*P:r*P+P,c*P:c*P+P]=np.pad(t,((1,1),(1,1),(0,0)),mode='edge')
Image.fromarray(atlas).save('/mnt/user-data/outputs/연결타일_마감.png')
json.dump({'cols':cols,'rows':rows,'pad':1,'cell':34,'cells':cells},open('/mnt/user-data/outputs/연결타일_배치.json','w'))
print('tiles',n,'cells',len(cells))
