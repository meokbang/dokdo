"""dongdo.json -> 타일 이름 배치(tiles.json) + 미리보기(preview.png)
Unity에 옮길 때도 tiles.json을 그대로 쓴다."""
import json, random
from PIL import Image

U = '/mnt/user-data/uploads/dokdo/'
d = json.load(open('/home/claude/gen/dongdo.json'))
W, H = d['W'], d['H']
level, face, frow, fdep, walk = d['level'], d['face'], d['face_row'], d['face_depth'], d['walk']
lowp, highp = d['low_paths'], d['high_paths']
rng = random.Random(11)

# ---------- 타일 그림 ----------
grass = Image.open(U + 'Assets/Assets/Texture/TX Tileset Grass.png').convert('RGBA')
dirt = Image.open(U + 'Temp/Claude/dirt_sheet.png').convert('RGBA')
peb = Image.open(U + 'Assets/Assets/PSD/자갈 최종본 -1.png').convert('RGBA')
stairs_img = Image.open(U + 'Assets/Assets/PSD/stairs.png').convert('RGBA')
def B(n): return Image.open(U + 'Assets/Art/Terrain/BasaltTiles/BasaltTerrain_%d.png' % n).convert('RGBA')
def CE(n): return Image.open(U + 'Assets/Art/Terrain/CliffExtensions/CliffExtension_%s.png' % n).convert('RGBA')
IMG = {}
for i in range(256):
    IMG['TX Tileset Grass_%d' % i] = grass.crop(((i % 16) * 32, (i // 16) * 32, (i % 16) * 32 + 32, (i // 16) * 32 + 32))
DIRT_RECT = {29: (160, 0), 24: (0, 0), 25: (32, 0), 26: (64, 0), 27: (96, 0), 16: (0, 32), 17: (32, 32), 18: (64, 32), 19: (96, 32)}
for k, (x, y) in DIRT_RECT.items():
    IMG['TX Tileset Dirt_%d' % k] = dirt.crop((x, 128 - y - 32, x + 32, 128 - y))
for n in [33, 34, 35, 65, 67, 97, 98, 99, 129, 130, 131, 137, 138, 139]:
    IMG['BasaltTerrain_%d' % n] = B(n)
for n in ['Left', 'Center', 'Right']:
    IMG['CliffExtension_' + n] = CE(n)
IMG['CoastPebbles'] = peb.crop((32, 32, 64, 64))
STAIR = {}
for i, (x, y) in enumerate([(0, 86), (32, 86), (64, 86), (0, 44), (32, 44), (64, 44), (0, 2), (32, 2), (64, 2)]):
    IMG['stairs_%d' % i] = stairs_img.crop((x, 128 - y - 42, x + 32, 128 - y))

# ---------- 배치 규칙 ----------
G_PLAIN = [17] * 10 + [12, 13, 14, 15, 28, 29, 30, 31, 44, 45, 46, 47, 60, 61, 62, 63]
G_DECO = [92, 93, 94, 95, 108, 109, 110, 111, 124, 125, 126, 127, 140, 141, 142, 143]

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
    return None  # 안쪽 칸

def grass_fill(P, x, y):
    """P = 길 마스크. 길 옆 잔디칸에 맞는 테두리 타일."""
    def p(dx, dy): return inside(x + dx, y + dy) and P[y + dy][x + dx]
    N, S, E, Wd = p(0, 1), p(0, -1), p(1, 0), p(-1, 0)
    if N and S or E and Wd: return 'PATH'
    if N and Wd: return 'TX Tileset Grass_0'
    if N and E: return 'TX Tileset Grass_2'
    if S and Wd: return 'TX Tileset Grass_32'
    if S and E: return 'TX Tileset Grass_34'
    if N: return 'TX Tileset Grass_1'
    if S: return 'TX Tileset Grass_33'
    if E: return 'TX Tileset Grass_18'
    if Wd: return 'TX Tileset Grass_16'
    diag = [(p(1, -1), 48), (p(-1, -1), 50), (p(1, 1), 80), (p(-1, 1), 82)]
    on = [t for (b, t) in diag if b]
    if len(on) == 1: return 'TX Tileset Grass_%d' % on[0]
    if len(on) > 1: return 'PATH'
    return None

layers = {}   # name -> {(x,y): tile}
def put(layer, x, y, t): layers.setdefault(layer, {})[(x, y)] = t

M2 = [[level[y][x] >= 2 for x in range(W)] for y in range(H)]
M3 = [[level[y][x] >= 3 for x in range(W)] for y in range(H)]

# 길 마스크 다듬기: 길 옆이 애매하면 길로 넓힘(2번 반복)
for P in (lowp, highp):
    for _ in range(2):
        add = []
        for y in range(H):
            for x in range(W):
                if not P[y][x] and walk[y][x] > 0 and grass_fill(P, x, y) == 'PATH':
                    add.append((x, y))
        for (x, y) in add: P[y][x] = 1

for (M, lv, P, pre) in ((M2, 2, lowp, '아랫땅'), (M3, 3, highp, '윗땅')):
    for y in range(H):
        for x in range(W):
            if not M[y][x]: continue
            if lv == 2 and M3[y][x] and plateau_tile(M3, x, y) is None:
                continue  # 윗땅에 완전히 덮이는 칸은 생략
            edge = plateau_tile(M, x, y)
            if edge:
                put(pre + '_잔디', x, y, edge); continue
            on_this = (lv == 3) or not M3[y][x]
            if on_this and P[y][x]:
                put(pre + '_흙길', x, y, 'TX Tileset Dirt_%d' % rng.choice([29, 29, 29, 24, 25, 26, 27, 16, 17, 18, 19]))
                continue
            gf = grass_fill(P, x, y) if on_this else None
            if gf and gf != 'PATH':
                put(pre + '_흙길', x, y, 'TX Tileset Dirt_29')
                put(pre + '_잔디', x, y, gf)
            else:
                t = rng.choice(G_DECO) if rng.random() < 0.05 else rng.choice(G_PLAIN)
                put(pre + '_잔디', x, y, 'TX Tileset Grass_%d' % t)

# 절벽 면
for y in range(H):
    for x in range(W):
        lv = face[y][x]
        if not lv: continue
        lft = inside(x - 1, y) and face[y][x - 1] == lv
        rgt = inside(x + 1, y) and face[y][x + 1] == lv
        side = 'Center' if (lft and rgt) else ('Left' if not lft and rgt else ('Right' if lft and not rgt else 'Center'))
        if frow[y][x] == fdep[y][x]:
            base = {'Left': 129, 'Center': 130, 'Right': 131}[side]
            if side == 'Center' and rng.random() < 0.3: base = rng.choice([137, 138, 139])
            t = 'BasaltTerrain_%d' % base
        else:
            t = 'CliffExtension_' + side
        put(('아랫땅' if lv == 2 else '윗땅') + '_절벽', x, y, t)

# 작은 바위 언덕
rockm = d['rock']; rface = d['rock_face']
for y in range(H):
    for x in range(W):
        if rockm[y][x]:
            lvl_here = level[y][x]
            t = plateau_tile(rockm, x, y) or 'TX Tileset Grass_%d' % rng.choice(G_PLAIN)
            put('바위언덕_%d' % lvl_here, x, y, t)
        if rface[y][x]:
            lft = inside(x - 1, y) and rface[y][x - 1]; rgt = inside(x + 1, y) and rface[y][x + 1]
            t = 'BasaltTerrain_%d' % (130 if lft and rgt else 129 if rgt else 131 if lft else 130)
            put('바위언덕_%d' % level[y + 1][x], x, y, t)

# 해변 자갈
for y in range(H):
    for x in range(W):
        if level[y][x] == 1: put('해변_자갈', x, y, 'CoastPebbles')

# 계단
for (cx, yt, length, lv) in d['stairs']:
    rows = [yt] + [yt - k for k in range(1, length + 1)]
    for i, yy in enumerate(rows):
        r = 0 if i == 0 else (2 if i == len(rows) - 1 else 1)
        for j, xx in enumerate((cx - 1, cx, cx + 1)):
            put('계단', xx, yy, 'stairs_%d' % (r * 3 + j))

ORDER = ['해변_자갈', '아랫땅_흙길', '아랫땅_잔디', '아랫땅_절벽', '바위언덕_2', '윗땅_흙길', '윗땅_잔디', '윗땅_절벽', '바위언덕_3', '계단']
json.dump({k: [[x, y, t] for (x, y), t in v.items()] for k, v in layers.items()},
          open('/home/claude/gen/tiles.json', 'w'), ensure_ascii=False)

# ---------- 미리보기 ----------
import numpy as np
from scipy import ndimage as ndi
S = 32
R = 8  # 바다 해상도: 칸당 8칸
lvl = np.array(level); fc = np.array(face)
solid = ((lvl != 0) & (lvl != -1)) | (fc > 0)
big = np.kron(solid, np.ones((R, R), bool))
big = ndi.gaussian_filter(big.astype(float), R * 0.45) > 0.5
dist = ndi.distance_transform_edt(~big) / R
crat = np.kron(lvl == -1, np.ones((R, R), bool))
def lin2s(c): return tuple(int(255 * ((v / 255) ** (1 / 2.2))) for v in c)
DEEP, MID, SHAL, FOAM = lin2s((2, 11, 24)), lin2s((3, 21, 36)), lin2s((6, 41, 50)), (122, 167, 154)
CDEEP, CMID = lin2s((1, 6, 14)), lin2s((3, 21, 36))
water = np.zeros((H * R, W * R, 3), np.uint8)
water[:] = DEEP
water[dist <= 4.5] = MID
water[dist <= 1.8] = SHAL
water[(dist > 0) & (dist <= 0.4)] = FOAM
cd = ndi.distance_transform_edt(crat) / R
water[crat] = CDEEP
water[crat & (cd <= 1.2)] = CMID
water_img = Image.fromarray(np.flipud(water), 'RGB')
water_img.save('/home/claude/gen/water.png')
img = water_img.resize((W * S, H * S), Image.NEAREST).convert('RGBA')
for name in ORDER:
    for (x, y), t in sorted(layers.get(name, {}).items(), key=lambda a: -a[0][1]):
        tile = IMG[t]
        img.alpha_composite(tile, (x * S, (H - 1 - y) * S + S - tile.height))
# 장소 표시
from PIL import ImageDraw
dr = ImageDraw.Draw(img)
for k, (mx, my) in d['markers'].items():
    cx, cy = mx * S, (H - my) * S
    dr.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], outline=(255, 60, 60, 255), width=3)
crop = img.crop((0, 2 * S, W * S, (H - 2) * S))
crop.save('/home/claude/gen/preview_full.png')
crop.resize((crop.width // 2, crop.height // 2), Image.NEAREST).save('/home/claude/gen/preview.png')
print('layers', {k: len(v) for k, v in layers.items()})
