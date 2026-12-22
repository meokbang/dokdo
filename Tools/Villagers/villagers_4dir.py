# 마을 사람 4방향 (주인공 비율: 머리 13칸, 높이 25칸 / 옆모습은 가까운 팔·다리가 몸통을 덮음)
from PIL import Image
import sys, os
def hx(s): return tuple(int(s[i:i+2],16) for i in (0,2,4))+(255,)
BASE={'#':'0c0a10','S':'fcbc8c','s':'e4a078','F':'4a3630','f':'2e2220'}
def body_front(mid,back=False):  # 바지 입은 몸
    m=mid
    return {17:"....##MM%sMM##...."%m[0],18:"...#NMM#%s#MMN#..."%m[1],19:"..#NMMM#%s#MMMN#.."%m[2],20:"..#%s#%s#%s#.."%(m[5][0],m[2],m[5][1]),
     21:".#%s#%s#%s#."%(m[6][0],m[2],m[6][1]),22:".#%s##%s##%s#."%(m[7][0],m[2],m[7][1]),23:".#SSs##%s##sSS#."%m[3],24:"..####%s####.."%m[4],
     25:".....#PPPPpPPPP#.....",26:"....#PPPPP#PPPPP#....",27:".....#PPP#.#PPP#.....",28:".....#FFF#.#FFF#.....",29:"......###...###......"}
LONG=[("MMMM","MMMM"),("MMMMm","mMMMM"),("mMMm","mMMm")]
SHORT=[("mMMm","mMMm"),("SSSSs","sSSSS"),("SSSs","sSSS")]
def side_pants(front,arm):
    f,a=front,arm
    return {17:"......#M%sSSs#........"%f[0],18:".....#MMMMMM%s#......."%f[1],19:".....#M#%s#M%s#......."%(a[0],f[1]),20:".....##%s#%s#......."%(a[1],f[1]),21:".....##%s#%s#......."%(a[2],f[2]),
     22:".....##%s#%s#......."%(a[3],f[2]),23:".....##%s#%s#......."%(a[4],f[3]),24:"......#SSs##%s#......."%f[3],25:"......#####Pp#.......",26:"......#PPPP#p#.......",27:"......#PPPP#p#.......",28:"......#FFFF#f#.......",29:".......####.#........"}
C={}
# ---------------- 남자 ----------------
cap={4:"......#########......",5:"....##LLCCCCCCC##....",6:"...#CLLCCCCCCCCCC#...",7:"...#CLCCCCCCCCCCC#...",8:"...#cCCCCCCCCCCCc#...",9:"...##ccccccccccc##..."}
C['마을주민-남자']=dict(pal={'H':'5a4640','h':'463632','C':'46506a','c':'363e54','L':'59647e','k':'262c3e','M':'424b64','m':'333a50','N':'566078','W':'e6d4c0','w':'c0a898','P':'6e5248','p':'523c36'},
 앞={**cap,10:"....#kkkkkkkkkkk#....",11:"....#HHHHHHHsHHH#....",12:"....#HHsHHSSSSsH#....",13:"....SSSS#SSS#SSSS....",14:"....sSSS#SSS#SSSs....",15:".....#sSSSSSSSs#.....",16:"......#sSSSSSs#......",
   **body_front(["wSSSw","MwWwM","MMWMM","mmmwmmm","mmmmmmmmm"]+LONG)},
 뒤={**cap,10:"....#kkkkkkkkkkk#....",11:"....#HHHHHHHHHHH#....",12:"....#HHHHHHHHHHH#....",13:"....SHHHHHHHHHHHS....",14:"....s#HHHHHHHHH#s....",15:".....#hHHHHHHHh#.....",16:"......##hsSsh##......",
   **body_front(["mmmmm","MMMMM","MMmMM","MMMmMMM","mmmmmmmmm"]+LONG)},
 오른쪽={4:".....########........",5:"...##LLCCCCCC##......",6:"..#CLLCCCCCCCCC#.....",7:"..#CLCCCCCCCCCC#.....",8:"..#cCCCCCCCCCCC#.....",9:"..##cccccccccccc##...",10:"...#kkkkkkkkkkkkkk#..",11:"...#HHHHHHHHHHH###...",
   12:"...#HHHHHHHSSHH#.....",13:"...#HHsSHSSS#SS#.....",14:"...#HHsSSSSS#SS#.....",15:"....##SSSSSSSSs#.....",16:".....##sSSSSSs#......",**side_pants("wwWm",["NM","NMMM","NMMM","MMMM","mMMm"])})
# ---------------- 여자 ----------------
scarf={3:".......#######.......",4:".....##WWWWWWW##.....",5:"....#WWWWWWWWWWW#...."}
def body_skirt(b):
    return {17:"....##MM%sMM##...."%b[0],18:"...#NMM#%s#MMN#..."%b[1],19:"..#NMMM#%s#MMMN#.."%b[2],20:"..#MMMM#%s#MMMM#.."%b[2],21:".#MMMMm#%s#mMMMM#."%b[2],22:".#mMMm##%s##mMMm#."%b[3],
     23:".#SSs##%s##sSS#."%b[4],24:"..####%s####.."%b[5],25:"....#%s#...."%b[6],26:"....#%s#...."%b[6],27:"....##%s##...."%b[7],28:"......#FF#.#FF#......",29:".......##...##......."}
C['마을주민-여자']=dict(pal={'H':'5c4a48','h':'443638','W':'ece0d2','w':'c4b4a8','M':'424b64','m':'333a50','N':'566078','A':'ece0d2','a':'bcaca0'},
 앞={**scarf,6:"...#WWWHHHHHHHWWW#...",7:"...#WWHHHHHHHHHWW#...",8:"...#WWHHHHhHHHHWW#...",9:"...#WHHHHHhHHHHHW#...",10:"...#wHHHHsSsHHHHw#...",11:"...#wHsSSSSSSSsHw#...",12:"...#wHSSSSSSSSSHw#...",13:"...#wSSS#SSS#SSSw#...",14:"....#SSS#SSS#SSS#....",15:".....#sSSSSSSSs#.....",16:"......#wsSSSsw#......",
   **body_skirt(["mSSSm","AMMMA","AAAAA","aaaaa","MAAAAAM","MMAAAAAMM","MMMAAAAAMMM","mmmaaammm"])},
 뒤={**scarf,6:"...#WWWWWWWWWWWWW#...",7:"...#WWWWWWWWWWWWW#...",8:"...#WWWWWWWWWWWWW#...",9:"...#WWWwWWWWWwWWW#...",10:"...#WWWwWWWWWwWWW#...",11:"...#wWWWwWWWwWWWw#...",12:"...#wwWWWWWWWWWww#...",13:"....#wwwwwwwwwww#....",14:"....#HHHHHHHHHHH#....",15:".....#hHHHHHHHh#.....",16:"......##hsSsh##......",
   **body_skirt(["mmmmm","AMMMA","MAMAM","AAAAA","MMAaAMM","MMMAMAMMM","MMMMmMmMMMM","mmmmmmmmm"])},
 오른쪽={3:"......######.........",4:"....##WWWWWW##.......",5:"...#WWWWWWWWWW#......",6:"..#WWWWWWWWHHHH#.....",7:"..#WWWWWWWHHHHH#.....",8:"..#WWWWWWwHHHHH#.....",9:"..#WWWWWWwHHHHH#.....",10:"..#WWWWWWwHHHHH#.....",11:"..#wWWWWWwHHHSH#.....",12:"..#wWWWWWwHSSSS#.....",
   13:"...#wWWWWwSS#SS#.....",14:"...##wWWwSSS#SS#.....",15:"..#WW#wSSSSSSs#......",16:"...###.#sSSSs#.......",17:"......#MmSSs#........",18:".....#MMMMMAA#.......",19:".....#M#NM#AA#.......",20:".....##NMMM#A#.......",21:".....##NMMM#A#.......",22:".....##MMMM#a#.......",23:".....##mMMm#A#.......",
   24:".....##SSs#AA#.......",25:"....#MM###MMAA#......",26:"....#MMMMMMMAA#......",27:"....##mmmmmmaa#......",28:"......#FFF#f#........",29:".......###.#........."})
# ---------------- 여자아이 ----------------
gh={8:".......#######.......",9:".....##HHHHHHH##.....",10:"....#HHLLHHHHHHH#....",11:"....#HLLHHHHHHHH#....",12:"....#HHHHHHHHHHH#....",13:"....#HHHHHHHHHHH#...."}
def gb(n,t): return {20:".....#WW%sWW#....."%n,21:"....#WWW#%s#WWW#...."%t,22:"....#WWw#RRR#wWW#....",23:"....#Ss#RRRRR#sS#....",24:".....##RRRRRRR##.....",25:".....#RRRRRRRRR#.....",26:".....#rrrrrrrrr#.....",27:"......#SS#.#SS#......",28:"......#FF#.#FF#......",29:".......##...##......."}
C['마을주민-여자아이']=dict(pal={'H':'5e4644','h':'463436','L':'745a56','W':'eadcd2','w':'c4aca6','R':'b45e60','r':'8c464c'},
 앞={**gh,14:"....#HHHHHHHsHHH#....",15:"..##HHHsHHSSSSsHH##..",16:".#hH#HSS#SSS#SSH#Hh#.",17:"..##.#SS#SSS#SS#.##..",18:".....#sSSSSSSSs#.....",19:"......#sSSSSSs#......",**gb("RSSSR","RRR")},
 뒤={**gh,14:"....#HHHHHHHHHHH#....",15:"..##HHHHHHHHHHHHH##..",16:".#hH#HHHHHHHHHHH#Hh#.",17:"..##.#HHHHHHHHH#.##..",18:".....#hHHHHHHHh#.....",19:"......##hhhhh##......",**gb("RsSsR","RrR")},
 오른쪽={8:"......#######........",9:"....##HHHHHHH##......",10:"...#HHLLHHHHHHH#.....",11:"...#HLLHHHHHHHH#.....",12:"...#HHHHHHHHHHH#.....",13:"...#HHHHHHHHHHh#.....",14:"...#HHHHHHHHHHH#.....",15:"..##HHHHHHHSSHH#.....",16:".#hHHHHHHhSS#SS#.....",17:"..#hHHHHhSSS#SS#.....",18:"...###sSSSSSSs#......",19:"......#sSSSs#........",
   20:"......#RSSRR#........",21:"......#WW#RR#........",22:".....##WWW#R#........",23:".....#RWWw#R#........",24:".....#R#Ss#RR#.......",25:".....#RR##RRR#.......",26:".....#rrrrrrr#.......",27:"......#SSS#s#........",28:"......#FFF#f#........",29:".......###.#........."})
# ---------------- 나쁜어부 ----------------
fh={3:".....#.##.##.##......",4:"....#H#HH#HH#HH#.....",5:"....#HHHHHHHHHHH#....",6:"...#HHLHHLHHHHHHH#...",7:"...#HHHHHHHHHHHHH#...",8:"....#HHHHHHHHHHH#...."}
C['나쁜어부']=dict(pal={'S':'f4a470','s':'d08458','H':'443234','h':'302426','L':'5a4442','W':'ece0d2','w':'c0b0a4','M':'e4d6c6','m':'b8a698','N':'f4eade','O':'d8703c','P':'5a4438','p':'42302a','F':'3a2a26','f':'261c1a'},
 앞={**fh,9:"....#WWWWWWWWWWW#....",10:"....#wWWWWWWWWWw#....",11:"....#hHHsssHHsHh#....",12:"....#S##SSSSS##S#....",13:"....SSSS#SSS#SSSS....",14:"....sSSS#SSS#SSSs....",15:".....#sSSSSSSSs#.....",16:"......#sSSSSSs#......",
   **body_front(["mSSSm","MOOOM","MMOMM","MMMmMMM","ppppppppp"]+SHORT)},
 뒤={**fh,9:"....#WWWWWWWWWWW#....",10:"....#wWWWW#WWWWw#....",11:"....#HHHHWwWHHHH#....",12:"....#HHHWwHwWHHH#....",13:"....SHHHwHHHwHHHS....",14:"....s#HHHHHHHHH#s....",15:".....#hHHHHHHHh#.....",16:"......##hsSsh##......",
   **body_front(["mmmmm","MMMMM","MMmMM","MMMmMMM","ppppppppp"]+SHORT)},
 오른쪽={3:"....#.##.##.##.......",4:"...#H#HH#HH#HH#......",5:"...#HHHHHHHHHHH#.....",6:"..#HHLHHLHHHHHH#.....",7:"..#HHHHHHHHHHHH#.....",8:"...#HHHHHHHHHHH#.....",9:"..#WWWWWWWWWWWW#.....",10:".#WW#wWWWWWWWWw#.....",11:"..##HHHHhHHsHHs#.....",12:"...#HHHHhSS##SS#.....",13:"...#HHsSHSSS#SS#.....",14:"...#HHsSSSSS#SS#.....",
   15:"....##SSSSSSSSs#.....",16:".....##sSSSSSs#......",**side_pants("mOMm",["NM","NMMM","mMMm","SSSs","SSSs"])})
# ---------------- 주인공식 테두리 ----------------
# 머리: 검은 테두리 없음(색이 끝까지, 옆·아래로 갈수록 짙게) / 팔·몸: 옷 색이 바깥으로 점점 짙어짐 / 바지·신발·손 아래: 거의 검정
def mul(c,f): return tuple(max(0,min(255,int(round(v*f)))) for v in c[:3])+(255,)
SKIN_EDGE=(140,78,56,255); BLACK=(12,10,14,255)
def finish(g,pal,chin,legs,ramp,seed):
    H=W=32; at=lambda x,y: g.get((x,y),'.')
    N4=((0,-1),(-1,0),(1,0),(0,1)); N8=N4+((-1,-1),(1,-1),(-1,1),(1,1))
    outer={p for p,c in g.items() if c=='#' and any(at(p[0]+dx,p[1]+dy)=='.' for dx,dy in N4)}
    def mat(p):                                     # 테두리 칸이 감싸는 재질
        for ns in (N4,N8):
            cs=[at(p[0]+dx,p[1]+dy) for dx,dy in ns]; cs=[c for c in cs if c not in '.#']
            if cs: return max(set(cs),key=lambda c:(cs.count(c),c))
        return None
    im=Image.new('RGBA',(32,32))
    for p,c in g.items():
        x,y=p; head=y<=chin
        if c!='#':
            col=tone(c,x,y,g,ramp,seed,chin+1) or pal[c]
            if c=='S' and head and at(x,y-1) in 'HhWw': col=mul(pal['s'],1.04)        # 머리카락 그늘
            elif c=='S' and head and y==chin-1: col=mul(pal['S'],.97)
            side=any(at(x+dx,y)=='#' and (x+dx,y) in outer for dx in (-1,1)); under=(x,y+1) in outer
            if head:
                if c in 'Ss': col=pal['s'] if side and y>=chin-3 else col
                elif side: col=mul(col,.84)
            elif y<legs and (side or under) and c not in 'Ss': col=mul(col,.78)
            elif y>=legs and side: col=mul(col,.72)
        else:
            m=mat(p)
            if p in outer:
                if m is None: col=BLACK
                elif head:
                    if m in 'Ss': col=SKIN_EDGE if y>=chin-1 else mul(pal['s'],.95 if y<chin-2 else .82)   # 이마·볼은 살색, 턱만 짙게
                    else:
                        top=at(x,y-1)=='.' and at(x,y+1) not in '.'
                        col=mul(tone(m,x,y,g,ramp,seed,chin+1) or pal[m],.9 if top else .7)
                elif y>=legs or m in 'SsFfPp': col=BLACK
                else: col=mul(hx(ramp[DARKER.get(m,LIGHTER.get(m,m))][1]) if DARKER.get(m,LIGHTER.get(m,m)) in ramp else pal[m],.62)
            elif head and not any(at(x+dx,y+dy) in 'Ss' for dx,dy in N8): col=mul(pal[m],.5) if m else BLACK
            elif head and at(x,y-1)=='#' and at(x,y+1) in 'Ss': col=(58,32,28,255)   # 눈 아래칸 갈색
            elif head: col=BLACK                    # 눈·눈썹
            elif y>=legs or m is None or m in 'PpFf': col=BLACK
            else: col=mul(pal['M' if m in 'Ss' and 'M' in pal else m],.36)
        im.putpixel(p,col)
    return im
RAMP={   # 색은 원래 마을 사람 그림(Assets/Assets/person)에서 뽑음
 '마을주민-남자':{'H':['302628','42343a','54423e','664e46','7a5e50'],'C':['2c3246','363e54','424b62','505a72','66718a'],'k':['1a1c28','222634','2c3244','384056','465068'],
   'M':['282e40','323a50','404860','4e5870','667088'],'W':['8c7e80','b4a098','d6c2b0','ead8c6','f8ecdc'],'P':['3a2a2a','503a36','684a42','80604e','987662']},
 '마을주민-여자':{'H':['2e2428','403438','544444','685450','7e665c'],'W':['94888a','b8aaa4','d8cac0','e8dace','f8eee2'],
   'M':['282c3e','32384c','404858','4e586c','667084'],'A':['9c9090','c0b2a8','dccec2','ecdfd2','f8efe4']},
 '마을주민-여자아이':{'H':['302628','443436','584242','6c504c','846458'],'W':['90868e','b8acb0','d8ccc8','ece0da','faf2ec'],'R':['623840','804850','a05a58','b86c66','d08880']},
 '나쁜어부':{'H':['1c1618','2a2022','3c2e2e','4e3c3a','644e48'],'W':['8c8084','b4a6a2','d8cabc','eadccc','f8eee0'],'M':['7c7074','a4968e','ccbcac','e4d4c4','f4e8da'],'O':['8a3c28','ac502e','cc683a','e0804c','f09c68'],'P':['2a2020','3c2e2a','52403a','68524a','80665a']},
}
DARKER={'c':'C','h':'H','w':'W','m':'M','a':'A','r':'R','p':'P'}; LIGHTER={'L':'H','N':'M'}
def noise(seed,x,y):
    n=(x*374761393+y*668265263+seed*2147483647)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; return ((n^(n>>16))&0xffff)/65535
def tone(ch,x,y,g,ramp,seed,body0):
    """재질별 질감: 0(어두움)~4(밝음)"""
    base=ch; k=2.0
    if ch in DARKER and DARKER[ch] in ramp: base=DARKER[ch]; k=1.0
    elif ch=='L': base='C' if 'C' in ramp else 'H'; k=3.2
    elif ch=='N': base='M'; k=3.0
    if base not in ramp: return None
    R=ramp[base]
    if base=='H':                                   # 머릿결: 가로로 긴 결 + 비스듬한 윤기
        k+=(noise(seed,(x+y//2)//3,y)-.5)*2.6
        if (x+2*y)%11 in (0,1): k+=.7
    elif base in 'CW' and y<16:                     # 모자·두건: 접힌 주름
        k+=(noise(seed+3,(x+y)//3,y//3)-.5)*(1.1 if base=='W' else 2.0)+(.45 if x<15 else -.25)-(.5 if base=='W' and (x*2+y)%9==0 else 0)-(y-6)*.06
    elif base=='P':                                 # 바지: 위는 어둡고 무릎이 밝음
        k+={25:-.6,26:.3,27:.9,24:-1}.get(y,0)+(noise(seed+5,x//2,y)-.5)*2.0
    else:                                           # 천: 세로 주름 + 얼룩
        k+=(noise(seed+7,x//2,y//2)-.5)*2.2+(noise(seed+9,x,y)-.5)*1.3+(.4 if x<16 else -.35)-(y-body0-3)*.09
    return hx(R[max(0,min(4,int(round(k))))])
SEED={'마을주민-남자':11,'마을주민-여자':23,'마을주민-여자아이':37,'나쁜어부':41}
OUT=sys.argv[1] if len(sys.argv)>1 else 'out'; os.makedirs(OUT,exist_ok=True)
for name,c in C.items():
    pal={k:hx(v) for k,v in {**BASE,**c['pal']}.items()}; kid='아이' in name
    for d in ('앞','오른쪽','뒤'):
        g={}
        for y,row in c[d].items():
            assert len(row)==21,(name,d,y,len(row),row)
            for x,ch in enumerate(row):
                if ch!='.': g[(x+6,y)]=ch
        im=finish(g,pal,19 if kid else 16,27 if kid or name.endswith('여자') else 24,RAMP[name],SEED[name])
        im.save(f'{OUT}/{name}_{d}.png')
        if d=='오른쪽': im.transpose(Image.FLIP_LEFT_RIGHT).save(f'{OUT}/{name}_왼쪽.png')
