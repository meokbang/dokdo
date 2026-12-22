# 한국령(韓國領) 새김 바위 — 하윤이 독도에서 찍은 사진을 참고해 그린 도트 (글자: DotGothic16, OFL)
import numpy as np, sys
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage
W,H=92,122
rng=np.random.default_rng(5)
yy,xx=np.mgrid[0:H,0:W]
# 비탈 실루엣: 왼쪽 낮고 오른쪽 높음
px=[0,3,8,14,20,27,34,42,50,60,70,78,84,88,91]
py=[112,96,84,70,57,44,31,19,10,4,3,8,18,40,104]
top=np.interp(np.arange(W),px,py)+ndimage.gaussian_filter1d(rng.normal(size=W),1.2)*2.2
bot=H-5+ndimage.gaussian_filter1d(rng.normal(size=W),2)*3
mask=(yy>=top)&(yy<=bot)
mask=ndimage.binary_opening(mask,iterations=1)
# 바위 면: 비스듬히 눌린 보로노이 조각
n=46; sx=rng.uniform(0,W,n); sy=rng.uniform(0,H,n)
u=xx+0.12*yy+ndimage.gaussian_filter(rng.normal(size=(H,W)),3)*8; v=yy-0.2*xx+ndimage.gaussian_filter(rng.normal(size=(H,W)),3)*14
su=sx+0.12*sy; sv=sy-0.2*sx
d=np.stack([np.hypot((u-a)*1.35,(v-b)*0.62) for a,b in zip(su,sv)])
o=np.argsort(d,0); cell=o[0]; ds=np.sort(d,0); edge=ds[1]-ds[0]
base=rng.uniform(0.38,0.68,n)[cell]
cu=su[cell];cv=sv[cell]
light=-(v-cv)*0.009-(u-cu)*0.022      # 빛은 왼쪽 위
val=base+np.clip(light,-.2,.2)+ndimage.gaussian_filter(rng.normal(size=(H,W)),0.9)*0.10
val-=0.16*np.clip((yy-70)/50,0,1)     # 아래로 갈수록 그늘
val-=0.10*np.clip((xx-72)/18,0,1)
crack=edge<1.1
val=np.where(crack,val-0.30,val)
hl=np.roll(np.roll(crack,1,0),0,1)&~crack; val=np.where(hl,val+0.10,val)
PAL=np.array([(33,32,35),(47,44,49),(61,57,63),(76,72,78),(91,87,93),(107,102,109),(126,121,128)])   # 절벽 타일과 같은 보랏빛 회색
q=np.clip((val*7.2).astype(int),0,6)
# 새김판
P0,P1,Q0,Q1=48,69,27,85
panel=(xx>=P0)&(xx<=P1)&(yy>=Q0)&(yy<=Q1)
pn=ndimage.gaussian_filter(rng.normal(size=(H,W)),1)
q=np.where(panel,np.where(pn>0.33,2,1),q)
q[(yy==Q0)&(xx>=P0)&(xx<=P1)]=0; q[(xx==P0)&(yy>=Q0)&(yy<=Q1)]=0; q[(yy==Q0+1)&(xx>P0)&(xx<P1)]=1
q[(yy==Q1)&(xx>=P0)&(xx<=P1)]=5; q[(xx==P1)&(yy>Q0)&(yy<=Q1)]=5
img=PAL[q].copy()
# 절벽처럼 틈새의 붉은 갈색 + 현무암 구멍
rust=(ndimage.gaussian_filter(rng.normal(size=(H,W)),3)>0.16)&crack&~panel; img[rust]=(66,36,24)
for _ in range(26):
    hx,hy=int(rng.integers(8,W-8)),int(rng.integers(20,H-14))
    if not panel[hy,hx] and q[hy,hx]>1: img[hy:hy+2,hx]=PAL[1]
# 글자
f=ImageFont.truetype('dot.ttf',16)
L=Image.new('1',(W,H)); dr=ImageDraw.Draw(L)
for i,ch in enumerate('韓國領'):
    g=Image.new('1',(24,24)); ImageDraw.Draw(g).text((2,2),ch,font=f,fill=1); g=g.crop(g.getbbox())
    L.paste(g,(P0+(P1-P0+1-g.width)//2+ (0),Q0+3+i*18+(16-g.height)//2))
L=np.asarray(L).astype(bool)
sh=np.roll(np.roll(L,1,0),1,1)&~L; img[sh&panel]=PAL[0]
img[L]=(228,226,224)
worn=L&(rng.random((H,W))<0.10); img[worn]=(184,180,180)
# 윤곽
inner=ndimage.binary_erosion(mask); line=mask&~inner
img[line]=(36,32,38)
out=np.zeros((H,W,4),np.uint8); out[...,:3]=img; out[...,3]=mask*255
# 풀: 등성이 왼쪽 비탈과 바닥
GR=[(70,74,18),(94,98,20),(116,120,28)]   # 바닥 잔디와 같은 색
def tuft(x,y,h):
    for k in range(-2,3):
        hh=h-abs(k)+int(rng.integers(-1,2)); lean=np.sign(k)*0.5
        for t in range(max(1,hh)):
            X=int(round(x+k+lean*t*0.6)); Y=y-t
            if 0<=X<W and 0<=Y<H: out[Y,X]=(*GR[min(2,int(3*t/max(1,hh)))],255)
for x in (10,24,81): tuft(x,int(top[x])+2,4)
for x in (4,9,20,33,38,54,60,73,86): tuft(x+int(rng.integers(-1,2)),min(H-1,int(bot[min(x,W-1)])+3),int(rng.integers(3,6)))
for x,y in ((76,74),(24,96)): tuft(x,y,4)
Image.fromarray(out).save('한국령바위.png')
bg=Image.open('/mnt/user-data/uploads/dokdo/Temp/Claude/stone_before.png').convert('RGBA').resize((384,352),0)
s=Image.open('한국령바위.png'); cx,by=-25.34375,42.1875
bg2=bg.copy(); bg2.alpha_composite(s,(int((cx+32)*32-W/2),int((50-by)*32-H)))
house=bg.crop((262,130,384,320)); 
pv=Image.new('RGBA',(384*2+W*5+20,704),(40,40,40,255)); pv.paste(bg2.resize((768,704),0),(0,0)); b=s.resize((W*5,H*5),0); pv.alpha_composite(b,(780,40)); pv.convert('RGB').save('/tmp/stone_pv.png')
