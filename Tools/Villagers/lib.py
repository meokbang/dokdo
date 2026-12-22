from PIL import Image
import numpy as np
P='/mnt/user-data/uploads/dokdo/Assets/Assets/person/'
CH='abcdefghijklmnopqrstuvwxyz'
def load(n, crop=None):
    im=Image.open(P+n+'.png').convert('RGBA')
    if crop: im=im.crop(crop)
    return np.array(im)
def quant(a,k=14):
    m=a[...,3]>0
    q=Image.fromarray(a[...,:3]).quantize(colors=k, method=Image.Quantize.MEDIANCUT)
    idx=np.array(q); pal=np.array(q.getpalette()[:k*3]).reshape(-1,3)
    return idx,m,pal
def grid_from(a,k=14):
    idx,m,pal=quant(a,k)
    rows=[''.join(CH[idx[y,x]] if m[y,x] else '.' for x in range(a.shape[1])) for y in range(a.shape[0])]
    return rows,{CH[i]:tuple(int(v) for v in pal[i]) for i in range(len(pal))}
def render(rows,pal,W=32,H=32):
    out=np.zeros((H,W,4),np.uint8)
    for y,r in enumerate(rows):
        for x,c in enumerate(r):
            if c=='.' or c==' ': continue
            out[y,x,:3]=pal[c]; out[y,x,3]=255
    return out
def R(start,s,W=32):
    r='.'*start+s; return (r+'.'*W)[:W]
def sheet(arrs, names, path, S=8):
    from PIL import ImageDraw, ImageFont
    f=ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-DemiLight.ttc',14)
    W=len(arrs)*(32*S+10); H=max(a.shape[0] for a in arrs)*S+24
    out=Image.new('RGBA',(W,H),(60,60,70,255)); d=ImageDraw.Draw(out)
    for i,(a,n) in enumerate(zip(arrs,names)):
        im=Image.fromarray(a,'RGBA'); big=im.resize((im.width*S,im.height*S),Image.NEAREST)
        bg=Image.new('RGBA',big.size,(140,150,120,255)); bg.alpha_composite(big); out.paste(bg,(i*(32*S+10),22)); d.text((i*(32*S+10)+4,2),n,fill='white',font=f)
    out.save(path)
