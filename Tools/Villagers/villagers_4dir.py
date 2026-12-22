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
 앞={**cap,10:"....#kkkkkkkkkkk#....",11:"....#HHsssssssHH#....",12:"....#HSSSSSSSSSH#....",13:"....SSSS#SSS#SSSS....",14:"....sSSS#SSS#SSSs....",15:".....#sSSSSSSSs#.....",16:"......#sSSSSSs#......",
   **body_front(["wSSSw","MwWwM","MMWMM","mmmwmmm","mmmmmmmmm"]+LONG)},
 뒤={**cap,10:"....#kkkkkkkkkkk#....",11:"....#HHHHHHHHHHH#....",12:"....#HHHHHHHHHHH#....",13:"....SHHHHHHHHHHHS....",14:"....s#HHHHHHHHH#s....",15:".....#hHHHHHHHh#.....",16:"......##hsSsh##......",
   **body_front(["mmmmm","MMMMM","MMmMM","MMMmMMM","mmmmmmmmm"]+LONG)},
 오른쪽={4:".....########........",5:"...##LLCCCCCC##......",6:"..#CLLCCCCCCCCC#.....",7:"..#CLCCCCCCCCCC#.....",8:"..#cCCCCCCCCCCC#.....",9:"..##cccccccccccc##...",10:"...#kkkkkkkkkkkkkk#..",11:"...#HHHHHssssss###...",
   12:"...#HHHHHSSSSSS#.....",13:"...#HHsSHSSS#SS#.....",14:"...#HHsSSSSS#SS#.....",15:"....##SSSSSSSSs#.....",16:".....##sSSSSSs#......",**side_pants("wwWm",["NM","NMMM","NMMM","MMMM","mMMm"])})
# ---------------- 여자 ----------------
scarf={3:".......#######.......",4:".....##WWWWWWW##.....",5:"....#WWWWWWWWWWW#...."}
def body_skirt(b):
    return {17:"....##MM%sMM##...."%b[0],18:"...#NMM#%s#MMN#..."%b[1],19:"..#NMMM#%s#MMMN#.."%b[2],20:"..#MMMM#%s#MMMM#.."%b[2],21:".#MMMMm#%s#mMMMM#."%b[2],22:".#mMMm##%s##mMMm#."%b[3],
     23:".#SSs##%s##sSS#."%b[4],24:"..####%s####.."%b[5],25:"....#%s#...."%b[6],26:"....#%s#...."%b[6],27:"....##%s##...."%b[7],28:"......#FF#.#FF#......",29:".......##...##......."}
C['마을주민-여자']=dict(pal={'H':'5c4a48','h':'443638','W':'ece0d2','w':'c4b4a8','M':'424b64','m':'333a50','N':'566078','A':'ece0d2','a':'bcaca0'},
 앞={**scarf,6:"...#WWWHHHHHHHWWW#...",7:"...#WWHHHHHHHHHWW#...",8:"...#WWHHHHhHHHHWW#...",9:"...#WHHHHsSsHHHHW#...",10:"...#wHHsSSSSSsHHw#...",11:"...#wHsSSSSSSSsHw#...",12:"...#wHSSSSSSSSSHw#...",13:"...#wSSS#SSS#SSSw#...",14:"....#SSS#SSS#SSS#....",15:".....#sSSSSSSSs#.....",16:"......#wsSSSsw#......",
   **body_skirt(["mSSSm","AMMMA","AAAAA","aaaaa","MAAAAAM","MMAAAAAMM","MMMAAAAAMMM","mmmaaammm"])},
 뒤={**scarf,6:"...#WWWWWWWWWWWWW#...",7:"...#WWWWWWWWWWWWW#...",8:"...#WWWWWWWWWWWWW#...",9:"...#WWWwWWWWWwWWW#...",10:"...#WWWwWWWWWwWWW#...",11:"...#wWWWwWWWwWWWw#...",12:"...#wwWWWWWWWWWww#...",13:"....#wwwwwwwwwww#....",14:"....#HHHHHHHHHHH#....",15:".....#hHHHHHHHh#.....",16:"......##hsSsh##......",
   **body_skirt(["mmmmm","AMMMA","MAMAM","AAAAA","MMAaAMM","MMMAMAMMM","MMMMmMmMMMM","mmmmmmmmm"])},
 오른쪽={3:"......######.........",4:"....##WWWWWW##.......",5:"...#WWWWWWWWWW#......",6:"..#WWWWWWWWHHHH#.....",7:"..#WWWWWWWHHHHH#.....",8:"..#WWWWWWwHHHHH#.....",9:"..#WWWWWWwHHHss#.....",10:"..#WWWWWWwHHSSS#.....",11:"..#wWWWWWwHSSSS#.....",12:"..#wWWWWWwSSSSS#.....",
   13:"...#wWWWWwSS#SS#.....",14:"...##wWWwSSS#SS#.....",15:"..#WW#wSSSSSSs#......",16:"...###.#sSSSs#.......",17:"......#MmSSs#........",18:".....#MMMMMAA#.......",19:".....#M#NM#AA#.......",20:".....##NMMM#A#.......",21:".....##NMMM#A#.......",22:".....##MMMM#a#.......",23:".....##mMMm#A#.......",
   24:".....##SSs#AA#.......",25:"....#MM###MMAA#......",26:"....#MMMMMMMAA#......",27:"....##mmmmmmaa#......",28:"......#FFF#f#........",29:".......###.#........."})
# ---------------- 여자아이 ----------------
gh={8:".......#######.......",9:".....##HHHHHHH##.....",10:"....#HHLLHHHHHHH#....",11:"....#HLLHHHHHHHH#....",12:"....#HHHHHHHHHHH#....",13:"....#HHHHHHHHHHH#...."}
def gb(n,t): return {20:".....#WW%sWW#....."%n,21:"....#WWW#%s#WWW#...."%t,22:"....#WWw#RRR#wWW#....",23:"....#Ss#RRRRR#sS#....",24:".....##RRRRRRR##.....",25:".....#RRRRRRRRR#.....",26:".....#rrrrrrrrr#.....",27:"......#SS#.#SS#......",28:"......#FF#.#FF#......",29:".......##...##......."}
C['마을주민-여자아이']=dict(pal={'H':'5e4644','h':'463436','L':'745a56','W':'eadcd2','w':'c4aca6','R':'b45e60','r':'8c464c'},
 앞={**gh,14:"....#HhsSSSSSshH#....",15:"..##HHSSSSSSSSSHH##..",16:".#hH#HSS#SSS#SSH#Hh#.",17:"..##.#SS#SSS#SS#.##..",18:".....#sSSSSSSSs#.....",19:"......#sSSSSSs#......",**gb("RSSSR","RRR")},
 뒤={**gh,14:"....#HHHHHHHHHHH#....",15:"..##HHHHHHHHHHHHH##..",16:".#hH#HHHHHHHHHHH#Hh#.",17:"..##.#HHHHHHHHH#.##..",18:".....#hHHHHHHHh#.....",19:"......##hhhhh##......",**gb("RsSsR","RrR")},
 오른쪽={8:"......#######........",9:"....##HHHHHHH##......",10:"...#HHLLHHHHHHH#.....",11:"...#HLLHHHHHHHH#.....",12:"...#HHHHHHHHHHH#.....",13:"...#HHHHHHHHHHh#.....",14:"...#HHHHHHhsSSS#.....",15:"..##HHHHHhSSSSS#.....",16:".#hHHHHHHhSS#SS#.....",17:"..#hHHHHhSSS#SS#.....",18:"...###sSSSSSSs#......",19:"......#sSSSs#........",
   20:"......#RSSRR#........",21:"......#WW#RR#........",22:".....##WWW#R#........",23:".....#RWWw#R#........",24:".....#R#Ss#RR#.......",25:".....#RR##RRR#.......",26:".....#rrrrrrr#.......",27:"......#SSS#s#........",28:"......#FFF#f#........",29:".......###.#........."})
# ---------------- 나쁜어부 ----------------
fh={3:".....#.##.##.##......",4:"....#H#HH#HH#HH#.....",5:"....#HHHHHHHHHHH#....",6:"...#HHLHHLHHHHHHH#...",7:"...#HHHHHHHHHHHHH#...",8:"....#HHHHHHHHHHH#...."}
C['나쁜어부']=dict(pal={'S':'f4a470','s':'d08458','H':'443234','h':'302426','L':'5a4442','W':'ece0d2','w':'c0b0a4','M':'e4d6c6','m':'b8a698','N':'f4eade','O':'d8703c','P':'5a4438','p':'42302a','F':'3a2a26','f':'261c1a'},
 앞={**fh,9:"....#WWWWWWWWWWW#....",10:"....#wWWWWWWWWWw#....",11:"....#hsssssssssh#....",12:"....#S##SSSSS##S#....",13:"....SSSS#SSS#SSSS....",14:"....sSSS#SSS#SSSs....",15:".....#sSSSSSSSs#.....",16:"......#sSSSSSs#......",
   **body_front(["mSSSm","MOOOM","MMOMM","MMMmMMM","ppppppppp"]+SHORT)},
 뒤={**fh,9:"....#WWWWWWWWWWW#....",10:"....#wWWWW#WWWWw#....",11:"....#HHHHWwWHHHH#....",12:"....#HHHWwHwWHHH#....",13:"....SHHHwHHHwHHHS....",14:"....s#HHHHHHHHH#s....",15:".....#hHHHHHHHh#.....",16:"......##hsSsh##......",
   **body_front(["mmmmm","MMMMM","MMmMM","MMMmMMM","ppppppppp"]+SHORT)},
 오른쪽={3:"....#.##.##.##.......",4:"...#H#HH#HH#HH#......",5:"...#HHHHHHHHHHH#.....",6:"..#HHLHHLHHHHHH#.....",7:"..#HHHHHHHHHHHH#.....",8:"...#HHHHHHHHHHH#.....",9:"..#WWWWWWWWWWWW#.....",10:".#WW#wWWWWWWWWw#.....",11:"..##HHHHhssssss#.....",12:"...#HHHHhSS##SS#.....",13:"...#HHsSHSSS#SS#.....",14:"...#HHsSSSSS#SS#.....",
   15:"....##SSSSSSSSs#.....",16:".....##sSSSSSs#......",**side_pants("mOMm",["NM","NMMM","mMMm","SSSs","SSSs"])})
# ---------------- 주인공식 테두리 ----------------
# 머리: 검은 테두리 없음(색이 끝까지, 옆·아래로 갈수록 짙게) / 팔·몸: 옷 색이 바깥으로 점점 짙어짐 / 바지·신발·손 아래: 거의 검정
def mul(c,f): return tuple(max(0,min(255,int(round(v*f)))) for v in c[:3])+(255,)
SKIN_EDGE=(140,78,56,255); BLACK=(12,10,14,255)
def finish(g,pal,chin,legs):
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
            col=pal[c]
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
                        col=mul(pal[m],.92 if top else .66)
                elif y>=legs or m in 'SsFfPp': col=BLACK
                else: col=mul(pal[m],.34)
            elif head and not any(at(x+dx,y+dy) in 'Ss' for dx,dy in N8): col=mul(pal[m],.5) if m else BLACK
            elif head: col=BLACK                    # 눈·눈썹
            elif y>=legs or m is None or m in 'PpFf': col=BLACK
            else: col=mul(pal['M' if m in 'Ss' and 'M' in pal else m],.36)
        im.putpixel(p,col)
    return im
OUT=sys.argv[1] if len(sys.argv)>1 else 'out'; os.makedirs(OUT,exist_ok=True)
for name,c in C.items():
    pal={k:hx(v) for k,v in {**BASE,**c['pal']}.items()}; kid='아이' in name
    for d in ('앞','오른쪽','뒤'):
        g={}
        for y,row in c[d].items():
            assert len(row)==21,(name,d,y,len(row),row)
            for x,ch in enumerate(row):
                if ch!='.': g[(x+6,y)]=ch
        im=finish(g,pal,19 if kid else 16,27 if kid or name.endswith('여자') else 24)
        im.save(f'{OUT}/{name}_{d}.png')
        if d=='오른쪽': im.transpose(Image.FLIP_LEFT_RIGHT).save(f'{OUT}/{name}_왼쪽.png')
