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

for _ in range(2):
    add = [(x, y) for y in range(H) for x in range(W) if not path[y][x] and walk[y][x] == 3 and grass_fill(path, x, y) == 'PATH']
    for (x, y) in add: path[y][x] = 1

layers = {}
def put(layer, x, y, t): layers.setdefault(layer, {})[(x, y)] = t
M3 = [[level[y][x] >= 3 or S[y][x] for x in range(W)] for y in range(H)]
M4 = [[level[y][x] >= 4 for x in range(W)] for y in range(H)]
M5 = [[level[y][x] >= 5 for x in range(W)] for y in range(H)]

for (M, upper, pre, deco) in ((M3, M4, '확장_땅', G_DECO), (M4, M5, '확장_바위', G_STONE), (M5, None, '확장_꼭대기', G_DECO)):
    for y in range(H):
        for x in range(W):
            if not M[y][x]: continue
            if upper is not None and upper[y][x] and plateau_tile(upper, x, y) is None: continue
            edge = plateau_tile(M, x, y)
            if edge: put(pre + '_잔디', x, y, edge); continue
            own = upper is None or not upper[y][x]
            if pre == '확장_땅' and own and path[y][x]:
                put(pre + '_흙길', x, y, 'TX Tileset Dirt_%d' % rng.choice([29, 29, 29, 24, 25, 26, 27, 16, 17, 18, 19])); continue
            gf = grass_fill(path, x, y) if (pre == '확장_땅' and own) else None
            if gf and gf != 'PATH':
                put(pre + '_흙길', x, y, 'TX Tileset Dirt_29'); put(pre + '_잔디', x, y, gf)
            else:
                rate = 0.45 if pre == '확장_바위' else 0.05
                t = rng.choice(deco) if rng.random() < rate else rng.choice(G_PLAIN)
                put(pre + '_잔디', x, y, 'TX Tileset Grass_%d' % t)

FACE_LAYER = {3: '확장_땅_절벽', 4: '확장_바위_절벽', 5: '확장_꼭대기_절벽'}
for y in range(H):
    for x in range(W):
        lv = face[y][x]
        if not lv: continue
        lft = inside(x - 1, y) and face[y][x - 1] == lv; rgt = inside(x + 1, y) and face[y][x + 1] == lv
        side = 'Center' if (lft and rgt) else ('Left' if rgt else ('Right' if lft else 'Center'))
        if frow[y][x] == fdep[y][x]:
            base = {'Left': 129, 'Center': 130, 'Right': 131}[side]
            if side == 'Center' and rng.random() < 0.3: base = rng.choice([137, 138, 139])
            t = 'BasaltTerrain_%d' % base
        else:
            t = 'CliffExtension_' + side
        put(FACE_LAYER[lv], x, y, t)

# 계단: 가로로 이어진 계단 칸 묶음의 왼쪽/가운데/오른쪽, 위/중간/아래
def col_run(x, y):
    a = y
    while inside(x, a - 1) and walk[a - 1][x] == 13: a -= 1
    b = y
    while inside(x, b + 1) and walk[b + 1][x] == 13: b += 1
    return b - a + 1
def row_run(x, y):
    a = x
    while inside(a - 1, y) and walk[y][a - 1] == 13: a -= 1
    b = x
    while inside(b + 1, y) and walk[y][b + 1] == 13: b += 1
    return a, b
straight = [[False] * W for _ in range(H)]
for y in range(H):
    for x in range(W):
        if walk[y][x] != 13: continue
        a, b = row_run(x, y)
        same_up = inside(x, y + 1) and walk[y + 1][x] == 13 and row_run(x, y + 1) == (a, b)
        same_dn = inside(x, y - 1) and walk[y - 1][x] == 13 and row_run(x, y - 1) == (a, b)
        if (same_up or same_dn) and col_run(x, y) >= 4 and 3 <= b - a + 1 <= 6: straight[y][x] = True
for y in range(H):
    for x in range(W):
        if walk[y][x] == 13 and not straight[y][x]:
            put('확장_땅_흙길', x, y, 'TX Tileset Dirt_%d' % rng.choice([29, 29, 24, 25]))
            layers.get('확장_땅_잔디', {}).pop((x, y), None)
for y in range(H):
    for x in range(W):
        if walk[y][x] != 13 or not straight[y][x]: continue
        L = inside(x - 1, y) and straight[y][x - 1]; R = inside(x + 1, y) and straight[y][x + 1]
        up = inside(x, y + 1) and straight[y + 1][x]; dn = inside(x, y - 1) and straight[y - 1][x]
        col = 1 if (L and R) else (0 if R else (2 if L else 1))
        row = 1 if (up and dn) else (0 if dn else (2 if up else 1))
        if y == 0: row = 2 if not up else 1
        put('확장_계단', x, y, 'stairs_%d' % (row * 3 + col))

ORDER = [('확장_땅_흙길', -19), ('확장_땅_잔디', -18), ('확장_땅_절벽', -17), ('확장_바위_잔디', -16), ('확장_바위_절벽', -15),
         ('확장_꼭대기_잔디', -14), ('확장_꼭대기_절벽', -13), ('확장_계단', -12)]

# ---------- 바다 (깊은 곳은 투명 -> 기존 바다 배경이 보임) ----------
R = 8
lv = np.array(level); fc = np.array(face); Sm = np.array(S)
solid = (lv > 0) | (fc > 0) | (Sm > 0)
big = np.kron(solid, np.ones((R, R), bool))
big = ndi.gaussian_filter(big.astype(float), R * 0.45) > 0.5
dist = ndi.distance_transform_edt(~big) / R
def lin2s(c): return tuple(int(255 * ((v / 255) ** (1 / 2.2))) for v in c)
MID, SHAL, FOAM = lin2s((3, 21, 36)), lin2s((6, 41, 50)), (122, 167, 154)
water = np.zeros((H * R, W * R, 4), np.uint8)
water[(dist > 0) & (dist <= 4.5)] = MID + (255,)
water[(dist > 0) & (dist <= 1.8)] = SHAL + (255,)
water[(dist > 0) & (dist <= 0.4)] = FOAM + (255,)
# 아래쪽(기존 섬과 맞닿는 줄) 부드럽게 사라지게
fade = np.clip(np.arange(H * R) / (3.0 * R), 0, 1)[:, None]
water[..., 3] = (water[..., 3] * fade).astype(np.uint8)
Image.fromarray(np.flipud(water), 'RGBA').save('/home/claude/ext/확장_바다.png')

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
open('/home/claude/ext/ext_build.txt', 'w').write('\n'.join(L))

# ---------- 미리보기 ----------
SZ = 32
img = Image.new('RGBA', (W * SZ, H * SZ), lin2s((2, 11, 24)) + (255,))
wimg = Image.fromarray(np.flipud(water), 'RGBA').resize((W * SZ, H * SZ), Image.NEAREST)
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
crop.resize((crop.width // 4, crop.height // 4), Image.NEAREST).save('/home/claude/ext/ext_preview.png')
crop.save('/home/claude/ext/ext_preview_full.png')
print({k: len(v) for k, v in layers.items()}, 'chains', len(chains))
