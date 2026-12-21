"""ext.json -> 타일 배치 + 바다(투명 배경) + 미리보기 + Unity용 build 텍스트"""
import json, random, collections
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

U = '/mnt/user-data/uploads/dokdo/'
d = json.load(open('/home/claude/ext/ext.json'))
W, H, OX, OY = d['W'], d['H'], d['OX'], d['OY']
level = d['level']; S = d['S']; face = d['face']; frow = d['face_row']; fdep = d['face_depth']; walk = d['walk']; path = d['path']
rng = random.Random(21)

grass = Image.open(U + 'Assets/Assets/Texture/TX Tileset Grass.png').convert('RGBA')
dirt = Image.open(U + 'Temp/Claude/dirt_sheet.png').convert('RGBA')
stairs_img = Image.open(U + 'Assets/Assets/PSD/stairs.png').convert('RGBA')
IMG = {}
for i in range(256):
    IMG['TX Tileset Grass_%d' % i] = grass.crop(((i % 16) * 32, (i // 16) * 32, (i % 16) * 32 + 32, (i // 16) * 32 + 32))
for k, (x, y) in {29: (160, 0), 24: (0, 0), 25: (32, 0), 26: (64, 0), 27: (96, 0), 16: (0, 32), 17: (32, 32), 18: (64, 32), 19: (96, 32)}.items():
    IMG['TX Tileset Dirt_%d' % k] = dirt.crop((x, 128 - y - 32, x + 32, 128 - y))
for n in [33, 34, 35, 65, 67, 97, 98, 99, 129, 130, 131, 137, 138, 139]:
    IMG['BasaltTerrain_%d' % n] = Image.open(U + 'Assets/Art/Terrain/BasaltTiles/BasaltTerrain_%d.png' % n).convert('RGBA')
for n in ['Left', 'Center', 'Right']:
    IMG['CliffExtension_' + n] = Image.open(U + 'Assets/Art/Terrain/CliffExtensions/CliffExtension_%s.png' % n).convert('RGBA')
for i, (x, y) in enumerate([(0, 86), (32, 86), (64, 86), (0, 44), (32, 44), (64, 44), (0, 2), (32, 2), (64, 2)]):
    IMG['stairs_%d' % i] = stairs_img.crop((x, 128 - y - 42, x + 32, 128 - y))

G_PLAIN = [17] * 10 + [12, 13, 14, 15, 28, 29, 30, 31, 44, 45, 46, 47, 60, 61, 62, 63]
G_DECO = [92, 93, 94, 95, 124, 125, 126, 127]
G_STONE = [108, 109, 110, 111, 140, 141, 142, 143, 92, 94]
def inside(x, y): return 0 <= x < W and 0 <= y < H

def plateau_tile(M, x, y):
    n = inside(x, y + 1) and M[y + 1][x]; s = inside(x, y - 1) and M[y - 1][x]
    e = inside(x + 1, y) and M[y][x + 1]; w = inside(x - 1, y) and M[y][x - 1]
    if not n and not w: return 'BasaltTerrain_33'
    if not n and not e: return 'BasaltTerrain_35'
    if not s and not w: return 'BasaltTerrain_97'
    if not s and not e: return 'BasaltTerrain_99'
    if not n: return 'BasaltTerrain_34'
    if not s: return 'BasaltTerrain_98'
    if not w: return 'BasaltTerrain_65'
    if not e: return 'BasaltTerrain_67'
    return None

def grass_fill(P, x, y):
    def p(dx, dy): return inside(x + dx, y + dy) and P[y + dy][x + dx]
    N, Sd, E, Wd = p(0, 1), p(0, -1), p(1, 0), p(-1, 0)
    if N and Sd or E and Wd: return 'PATH'
    if N and Wd: return 'TX Tileset Grass_0'
    if N and E: return 'TX Tileset Grass_2'
    if Sd and Wd: return 'TX Tileset Grass_32'
    if Sd and E: return 'TX Tileset Grass_34'
    if N: return 'TX Tileset Grass_1'
    if Sd: return 'TX Tileset Grass_33'
    if E: return 'TX Tileset Grass_18'
    if Wd: return 'TX Tileset Grass_16'
    on = [t for (b, t) in [(p(1, -1), 48), (p(-1, -1), 50), (p(1, 1), 80), (p(-1, 1), 82)] if b]
    if len(on) == 1: return 'TX Tileset Grass_%d' % on[0]
    if len(on) > 1: return 'PATH'
    return None


# ================= 2판: 튀어나온 등줄기 =================
lv = np.array(level); Sm = np.array(S).astype(bool)
GRAY = lv == 4
WALK_SURF = (lv == 3) | Sm | (lv == 5)
SUMMIT = lv == 5
LAND = ndi.binary_fill_holes(GRAY | WALK_SURF)
GRAY = LAND & ~WALK_SURF
for y in range(H):
    x = 0
    while x < W:
        if Sm[y][x]:
            a = x
            while x < W and Sm[y][x]: x += 1
            b = x - 1
            if b - a + 1 == 5: Sm[y][b] = False
        else: x += 1
WALK_SURF = (lv == 3) | Sm | (lv == 5)
GRAY = LAND & ~WALK_SURF
clean = lambda m: m
# ---- 3-2단계: 바위 해안선을 자연스럽게 (걷는 곳에서 4칸 이상 떨어진 바위 가장자리만) ----
_ws = (lv == 3) | (lv == 5) | np.array(S).astype(bool)
_dws = ndi.distance_transform_edt(~_ws)
_yy = np.arange(H)[:, None] * np.ones((1, W))
_xx = np.arange(W)[None, :] * np.ones((H, 1)) + OX
_protect = (_dws < 4) | (_yy < 3) | ((_yy < 6) & (_xx > -50) & (_xx < -25))
_sd = ndi.distance_transform_edt(LAND) - ndi.distance_transform_edt(~LAND)
_nr = np.random.RandomState(7)
_n1 = ndi.gaussian_filter(_nr.randn(H, W), 4.0); _n1 /= _n1.std()
_n2 = ndi.gaussian_filter(_nr.randn(H, W), 1.5); _n2 /= _n2.std()
_noise = _n1 * 1.6 + _n2 * 0.6
_new = (_sd + _noise) > 0.5
_new = ndi.binary_opening(_new, ST3 := np.ones((3, 3), bool))
_new = ndi.binary_closing(_new, ST3)
_new = np.where(_protect, LAND, _new)
_lab, _n = ndi.label(_new)
_keep = _lab == _lab[_ws][0] if _n else _new
for _i in range(1, _n + 1):
    if (_lab == _i).sum() > 60: _keep |= _lab == _i
_new = ndi.binary_fill_holes(_keep)
LAND = _new | (LAND & _protect)
GRAY = LAND & ~WALK_SURF
# ---- 4단계(12-21): 옆 바위 없애기 — 탑뷰라 절벽은 걷는 땅 아래(남쪽)에만 ----
_GRAY_ORIG = GRAY.copy()
_yw = np.arange(H)[:, None] * np.ones((1, W)) + OY
_xw = np.arange(W)[None, :] * np.ones((H, 1)) + OX
# 가로로 걷는 땅 사이에 낀 바위(4번 서쪽 끝 같은 곳)는 남김
WS_ = WALK_SURF
KEEP = np.zeros((H, W), bool)
for y in range(H):
    for x in range(W):
        if not _GRAY_ORIG[y][x]: continue
        l = any(inside(x - k, y) and WS_[y][x - k] for k in range(1, 5))
        r = any(inside(x + k, y) and WS_[y][x + k] for k in range(1, 5))
        if l and r: KEEP[y][x] = True
LAND = WALK_SURF | KEEP
GRAY = LAND & ~WALK_SURF
TOP = WALK_SURF | KEEP
def face_depth(x, y):
    if SUMMIT[y][x]: return 8
    return int(np.clip(round(3 + (y + OY - 58) / 50.0 * 3), 3, 7))
face = np.zeros((H, W), int); frow = np.zeros((H, W), int); fdep = np.zeros((H, W), int)
for x in range(W):
    for y in range(H - 1, 0, -1):
        if TOP[y][x] and not TOP[y - 1][x]:
            depth = face_depth(x, y)
            # 아래로 바위(원래 회색)만 지나서 걷는 땅에 닿으면 그 땅까지 절벽면(등반 벽)으로 이어 줌
            hit = None
            for k in range(1, 40):
                yy = y - k
                if yy < 0: break
                if WALK_SURF[yy][x]: hit = k; break
                if not (_GRAY_ORIG[yy][x] or (-34 <= x + OX <= -18 and 116 <= yy + OY <= 150 and _GRAY_ORIG[max(0, 140 - OY)][x])): break
            if hit is not None: n = hit - 1; full = True
            else: n = depth; full = False
            for k in range(1, n + 1):
                yy = y - k
                if yy < 0 or WALK_SURF[yy][x]: break
                if face[yy][x] == 0 or frow[yy][x] > k:
                    face[yy][x] = 1; frow[yy][x] = k; fdep[yy][x] = 999 if full else n
# 걷기 칸
walk2 = np.full((H, W), -9, int)
walk2[(lv == 3) & (face == 0)] = 3
walk2[Sm & (face == 0)] = 13
walk2[SUMMIT & (face == 0)] = 5
# ---- 7단계(12-21): 곧은 돌길 -> 잔디 언덕 (양옆 바위벽, 가운데 2칸 잔디) ----
HILL = {}
HILL_ROWS = list(range(62, 73)) + list(range(78, 103))
for yw in HILL_ROWS:
    y = yw - OY
    top = (yw == 102) or (yw == 72 and False)
    for xw, kind in ((-40, 'L'), (-39, 'C'), (-38, 'C'), (-37, 'R')):
        x = xw - OX
        if not Sm[y][x]: raise SystemExit('언덕 칸이 돌길이 아님 %d,%d' % (xw, yw))
        HILL[(x, y)] = (kind, top, (102 - yw) % 2 == 0 if yw >= 78 else (72 - yw) % 2 == 0)
        if kind in 'LR': walk2[y][x] = -9
layers = {}
def put(layer, x, y, t): layers.setdefault(layer, {})[(x, y)] = t
WS = WALK_SURF.tolist()
ENT = set(x for x in range(W) if walk2[0][x] == 13)
# 1) 바위 비탈 (회색 + 걷는 면 아래 + 절벽면 아래 전부)
ROCK_BASE = LAND | (face > 0)
RB = ROCK_BASE.tolist()
for y in range(H):
    for x in range(W):
        if not RB[y][x]: continue
        lft = inside(x - 1, y) and RB[y][x - 1]; rgt = inside(x + 1, y) and RB[y][x + 1]
        side = 'Center' if (lft and rgt) else ('Left' if rgt else ('Right' if lft else 'Center'))
        south_open = not (inside(x, y - 1) and RB[y - 1][x])
        if y == 0 and -39 <= x + OX <= -2:   # 기존 마을과 맞닿는 줄: 아래가 꽉 찬 타일 + 마을 잔디 밑에 한 줄 더
            south_open = False
            if x in ENT: put('확장_윗면_길', x, -1, 'TX Tileset Grass_17')
            else: put('확장_바위비탈', x, -1, 'CliffExtension_' + side)
        if south_open:
            base = {'Left': 129, 'Center': 130, 'Right': 131}[side]
            if side == 'Center' and rng.random() < 0.35: base = rng.choice([137, 138, 139])
            put('확장_바위비탈', x, y, 'BasaltTerrain_%d' % base)
        else:
            put('확장_바위비탈', x, y, 'CliffExtension_' + side)
_pt = plateau_tile
def plateau_tile(M, x, y):
    if y == 0 and x in ENT:
        n = inside(x, y + 1) and M[y + 1][x]; e = inside(x + 1, y) and M[y][x + 1]; w = inside(x - 1, y) and M[y][x - 1]
        if not n and not w: return 'BasaltTerrain_33'
        if not n and not e: return 'BasaltTerrain_35'
        if not n: return 'BasaltTerrain_34'
        if not w: return 'BasaltTerrain_65'
        if not e: return 'BasaltTerrain_67'
        return None
    return _pt(M, x, y)
# 2) 걷는 윗면 (잔디/돌길/언덕), 꼭대기는 따로 위 레이어
def runs_vertical(x, y):
    a = y
    while inside(x, a - 1) and Sm[a - 1][x]: a -= 1
    return y - a   # 이 칸 아래로 이어진 계단길 칸 수
straight = np.zeros((H, W), bool)
for y in range(H):
    for x in range(W):
        if not Sm[y][x]: continue
        a = x
        while inside(a - 1, y) and Sm[y][a - 1]: a -= 1
        b = x
        while inside(b + 1, y) and Sm[y][b + 1]: b += 1
        straight[y][x] = 3 <= (b - a + 1) <= 7
for (mask, pre) in ((WALK_SURF & ~SUMMIT, '확장_윗면'), (SUMMIT, '확장_꼭대기')):
    M = mask.tolist()
    for y in range(H):
        for x in range(W):
            if not M[y][x]: continue
            if (x, y) in HILL: continue
            edge = plateau_tile(M, x, y)
            if edge: put(pre + '_잔디', x, y, edge); continue
            if Sm[y][x]:
                from_bottom = runs_vertical(x, y)
                Lc = inside(x - 1, y) and M[y][x - 1] and plateau_tile(M, x - 1, y) is None
                Rc = inside(x + 1, y) and M[y][x + 1] and plateau_tile(M, x + 1, y) is None
                col = 'C' if (Lc and Rc) else ('L' if not Lc else 'R')
                # 가운데 2칸: 5줄마다 돌계단(아래 238/239, 위 206/207), 나머지는 자갈 돌길
                left_center = not Lc
                k = from_bottom % 5
                if y + OY <= 61:
                    t = 'TX Tileset Grass_%d' % rng.choice(G_PLAIN)   # 언덕 아래 잔디 마당
                elif straight[y][x]:
                    if k == 0: t = 'TX Tileset Terrain_%d' % (238 if left_center else 239)
                    elif k == 1: t = 'TX Tileset Terrain_%d' % (206 if left_center else 207)
                    else: t = 'TX Tileset Dirt_20'
                else:
                    t = 'TX Tileset Dirt_20'
                put(pre + '_길', x, y, t)
                continue
            if path[y][x]:
                put(pre + '_흙길', x, y, 'TX Tileset Dirt_%d' % rng.choice([29, 29, 29, 24, 25, 26, 27, 16, 17, 18, 19])); continue
            gf = grass_fill(path, x, y)
            if gf and gf != 'PATH':
                put(pre + '_흙길', x, y, 'TX Tileset Dirt_29'); put(pre + '_잔디', x, y, gf)
            else:
                t = rng.choice(G_DECO) if rng.random() < 0.05 else rng.choice(G_PLAIN)
                put(pre + '_잔디', x, y, 'TX Tileset Grass_%d' % t)
for (x, y), (kind, top, line) in HILL.items():
    if kind == 'L': n = 1 if top else 8
    elif kind == 'R': n = 3 if top else 10
    else: n = 2 if (top or line) else 9
    put('확장_언덕', x, y, '언덕_%d' % n)
# 3) 절벽면 (걷는 면 -> 바다, 꼭대기 -> 아래)
for y in range(H):
    for x in range(W):
        if not face[y][x]: continue
        lft = inside(x - 1, y) and face[y][x - 1]; rgt = inside(x + 1, y) and face[y][x + 1]
        side = 'Center' if (lft and rgt) else ('Left' if rgt else ('Right' if lft else 'Center'))
        if frow[y][x] == fdep[y][x]: t = 'BasaltTerrain_%d' % {'Left': 129, 'Center': 130, 'Right': 131}[side]
        else: t = 'CliffExtension_' + side
        put('확장_절벽면', x, y, t)

for k, (xx, yy) in enumerate([(0, 64), (32, 64), (64, 64), (96, 64), (128, 64), (160, 64), (192, 64), (0, 32), (32, 32), (64, 32), (96, 32), (128, 32), (160, 32), (192, 32)]):
    pass
hill = Image.open(U + 'Assets/Assets/PSD/hill.png').convert('RGBA')
_hd = Image.open('/home/claude/fx/hill_dokdo.png').convert('RGBA')
for n, (xx, yy) in {1: (32, 64), 2: (64, 64), 3: (96, 64), 8: (32, 32), 9: (64, 32), 10: (96, 32)}.items():
    IMG['언덕_%d' % n] = _hd.crop((xx, 96 - yy - 32, xx + 32, 96 - yy))
terrain_sheet = Image.open(U + 'Assets/Assets/Texture/TX Tileset Terrain.png').convert('RGBA')
for n, (xx, yy) in {1: (32, 64), 2: (64, 64), 3: (96, 64), 8: (32, 32), 10: (96, 32)}.items():
    IMG['hill_%d' % n] = hill.crop((xx, 96 - yy - 32, xx + 32, 96 - yy))
for i_ in (206, 207, 238, 239):
    IMG['TX Tileset Terrain_%d' % i_] = terrain_sheet.crop(((i_ % 32) * 32, (i_ // 32) * 32, (i_ % 32) * 32 + 32, (i_ // 32) * 32 + 32))
for n in (12, 20, 28, 4):
    r, c = divmod(n, 8); IMG['TX Tileset Dirt_%d' % n] = dirt.crop((c * 32, r * 32, c * 32 + 32, r * 32 + 32))

ORDER = [('확장_바위비탈', -19), ('확장_윗면_흙길', -18), ('확장_윗면_잔디', -17), ('확장_윗면_길', -16), ('확장_언덕', -16), ('확장_절벽면', -15),
         ('확장_꼭대기_흙길', -14), ('확장_꼭대기_잔디', -13), ('확장_꼭대기_길', -12)]
TINT = {}
# 충돌 다시 계산
def connected(a, b):
    if a == b: return True
    return {a, b} <= {2, 3, 13}
segs = []
for y in range(H):
    for x in range(W):
        a = walk2[y][x]
        if x + 1 < W:
            b = walk2[y][x + 1]
            if (a > 0 or b > 0) and not connected(a, b): segs.append(((x + 1, y), (x + 1, y + 1)))
        if y + 1 < H:
            b = walk2[y + 1][x]
            if (a > 0 or b > 0) and not connected(a, b): segs.append(((x, y + 1), (x + 1, y + 1)))
d['segs'] = segs
face_for_water = face
# ---------- 바다 (깊은 곳은 투명 -> 기존 바다 배경이 보임) ----------
R = 8
solid = LAND | (face_for_water > 0)
PAD = 6   # 3-2단계: 바다 그림을 아래로 6칸 늘림 (모서리 물빛이 잘리지 않게)
solid = np.vstack([np.zeros((PAD, W), bool), solid])
big = np.kron(solid, np.ones((R, R), bool))
big = ndi.gaussian_filter(big.astype(float), R * 0.45) > 0.5
dist = ndi.distance_transform_edt(~big) / R
def lin2s(c): return tuple(int(255 * ((v / 255) ** (1 / 2.2))) for v in c)
MID, SHAL, FOAM = lin2s((3, 21, 36)), lin2s((6, 41, 50)), (122, 167, 154)
water = np.zeros(((H + PAD) * R, W * R, 4), np.uint8)
water[(dist > 0) & (dist <= 4.5)] = MID + (255,)
water[(dist > 0) & (dist <= 1.8)] = SHAL + (255,)
water[(dist > 0) & (dist <= 0.4)] = FOAM + (255,)
# 아래쪽(기존 섬과 맞닿는 줄) 부드럽게 사라지게

Image.fromarray(np.flipud(water), 'RGBA').save('/home/claude/ext/확장_바다5.png')

# ---------- 충돌 사슬 ----------
segs = [(tuple(a), tuple(b)) for a, b in d['segs']]
adj = collections.defaultdict(list)
for i, (a, b) in enumerate(segs): adj[a].append(i); adj[b].append(i)
used = [False] * len(segs); chains = []
def walk_from(p, i):
    pts = [p]; cur = p
    while i is not None:
        used[i] = True; a, b = segs[i]; nxt = b if a == cur else a; pts.append(nxt); cur = nxt
        cand = [j for j in adj[cur] if not used[j]]
        i = cand[0] if len(adj[cur]) == 2 and cand else None
    return pts
for p, ls in adj.items():
    if len(ls) != 2:
        for i in ls:
            if not used[i]: chains.append(walk_from(p, i))
for i in range(len(segs)):
    if not used[i]: chains.append(walk_from(segs[i][0], i))
def simplify(pts):
    out = [pts[0]]
    for k in range(1, len(pts) - 1):
        a, b, c = out[-1], pts[k], pts[k + 1]
        if (b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0]) != 0: out.append(b)
    out.append(pts[-1]); return out
chains = [[(x + OX, y + OY) for x, y in simplify(c)] for c in chains]

names = sorted({t for v in layers.values() for t in v.values()}); idx = {n: i for i, n in enumerate(names)}
L = ['GRID %d %d %d %d' % (W, H, OX, OY), 'NAMES ' + '|'.join(names)]
for name, order in ORDER:
    L.append('LAYER %s %d %s' % (name, order, ';'.join('%d,%d,%d' % (x, y, idx[t]) for (x, y), t in layers.get(name, {}).items())))
for c in chains: L.append('CHAIN ' + ' '.join('%g' % v for xy in c for v in xy))
for k, v in d['markers'].items(): L.append('MARKER %s %g %g' % (k.replace(' ', '_'), v[0], v[1]))
L.append('ENTRANCE ' + ' '.join(str(x) for x in d['entrance']))
open('/home/claude/ext/ext_build5.txt', 'w').write('\n'.join(L))

# ---------- 미리보기 ----------
SZ = 32
img = Image.new('RGBA', (W * SZ, H * SZ), lin2s((2, 11, 24)) + (255,))
wimg = Image.fromarray(np.flipud(water[PAD * R:]), 'RGBA').resize((W * SZ, H * SZ), Image.NEAREST)
img.alpha_composite(wimg)
TINT = {'확장_바위_잔디': (0.62, 0.68, 0.62)}
def tinted(tile, t):
    a = np.array(tile).astype(float); a[..., :3] *= t; return Image.fromarray(a.clip(0, 255).astype(np.uint8), 'RGBA')
for name, _ in ORDER:
    for (x, y), t in sorted(layers.get(name, {}).items(), key=lambda a: -a[0][1]):
        tile = IMG[t]
        if name in TINT: tile = tinted(tile, TINT[name])
        img.alpha_composite(tile, (x * SZ, (H - 1 - y) * SZ + SZ - tile.height))
from PIL import ImageDraw
dr = ImageDraw.Draw(img)
for k, (mx, my) in d['markers'].items():
    cx, cy = (mx - OX) * SZ, (H - (my - OY)) * SZ
    dr.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], outline=(255, 60, 60, 255), width=4)
crop = img.crop((8 * SZ, 0, 90 * SZ, H * SZ))
crop.resize((crop.width // 4, crop.height // 4), Image.NEAREST).save('/home/claude/ext/ext5_preview.png')
crop.save('/home/claude/ext/ext5_preview_full.png')
print({k: len(v) for k, v in layers.items()}, 'chains', len(chains))
