# 마을 안 언덕길(x -36..-16, y 36..56): 언덕길 벽을 옆 절벽과 합치고, 흙길·잔디·절벽 경계를 물결 모양으로: 타일 칸 선과 겹치는 곧은 경계(잔디·흙길·바위)를 찾아 물결 모양으로 다듬음
import numpy as np
from PIL import Image
from scipy import ndimage
U = '/mnt/user-data/uploads/dokdo/Temp/Claude/'
c = np.asarray(Image.open(U + 'clean_C.png').convert('RGBA')).astype(np.int32)
land = np.asarray(Image.open(U + 'land_C.png').convert('RGBA'))[..., 3] > 0
H, W = c.shape[:2]
orig = c[..., :3].copy()
r, g, b = orig[..., 0], orig[..., 1], orig[..., 2]
GRASS, DIRT, ROCK, SEA = 0, 1, 2, 3
grass = (g - b > 40) & (g > 80) & (g >= r - 4)
dirt = (r - b > 35) & (r > g + 4) & (r > 110)
lab = np.full((H, W), ROCK)
lab[ndimage.binary_opening(dirt, iterations=2)] = DIRT
lab[ndimage.binary_opening(grass, iterations=2)] = GRASS
WALLS = [(186, 222), (290, 326)]
WY0, WY1 = 256, 418
wallmask = np.zeros((H, W), bool)
for x0, x1 in WALLS: wallmask[WY0:WY1, x0:x1] = True
lab[wallmask & (lab == GRASS) & ~ndimage.binary_opening(grass, iterations=3)] = ROCK
lab[wallmask & (lab != GRASS)] = ROCK
lab[~land] = SEA
lab0 = lab.copy()
# 바다 가까운 땅(해안선·포말)은 건드리지 않음
coast = ndimage.binary_dilation(~land, iterations=6)

# --- 곧은 경계 찾기: 타일 칸 선 위에서 재질이 바뀌는 곳이 20px 이상 이어짐 ---
seam = np.zeros((H, W), bool)
# 가로: y와 y+1 재질이 다른 곳이 28px 이상 곧게 이어짐 / 세로도 같게
dh = (lab[:-1] != lab[1:]) & (lab[:-1] != SEA) & (lab[1:] != SEA)
for y in range(H - 1):
    lbl, n = ndimage.label(dh[y])
    for s in ndimage.find_objects(lbl):
        if s[0].stop - s[0].start >= 28: seam[y:y + 2, s[0]] = True
dv = (lab[:, :-1] != lab[:, 1:]) & (lab[:, :-1] != SEA) & (lab[:, 1:] != SEA)
for x in range(W - 1):
    lbl, n = ndimage.label(dv[:, x])
    for s in ndimage.find_objects(lbl):
        if s[0].stop - s[0].start >= 28: seam[s[0], x:x + 2] = True
# 칸 단위: 32px 칸마다 가장 많은 재질, 옆 칸과 다르면 그 칸 선 전체가 경계
ch_, cw_ = H // 32, W // 32
cell = np.zeros((ch_, cw_), int); full = np.zeros((ch_, cw_), bool)
for j in range(ch_):
    for i in range(cw_):
        blk = lab[j*32:j*32+32, i*32:i*32+32]
        cnt = np.bincount(blk.ravel(), minlength=4); cell[j, i] = cnt.argmax(); full[j, i] = cnt[SEA] == 0
for j in range(ch_):
    for i in range(cw_):
        if not full[j, i]: continue
        if i + 1 < cw_ and full[j, i+1] and cell[j, i] != cell[j, i+1]: seam[j*32:j*32+32, i*32+31:i*32+33] = True
        if j + 1 < ch_ and full[j+1, i] and cell[j, i] != cell[j+1, i]: seam[j*32+31:j*32+33, i*32:i*32+32] = True
seam &= ~coast
zone = ndimage.gaussian_filter(ndimage.binary_dilation(seam, iterations=16).astype(float), 3)
zone[coast] = 0
dcoast = ndimage.distance_transform_edt(~coast)
zone *= np.clip(dcoast / 14.0, 0, 1)
keep = np.zeros((H, W), bool)
keep[266:408, 206:236] = True; keep[266:408, 276:306] = True
zone[ndimage.gaussian_filter(keep.astype(float), 3) > 0.5] = 0
inz = zone > 0.05
print('seam px', seam.sum(), 'zone px', inz.sum())

# --- 경계 비틀기 ---
def field(scale, amp, seed):
    f = ndimage.gaussian_filter(np.random.default_rng(seed).standard_normal((H, W)), scale)
    return f / f.std() * amp
dxf = field(8, 4.0, 1) + field(26, 7.0, 5); dyf = field(8, 4.0, 2) + field(26, 7.0, 6)
yy, xx = np.mgrid[0:H, 0:W]
sx = np.clip(np.round(xx + dxf * zone), 0, W - 1).astype(int)
sy = np.clip(np.round(yy + dyf * zone), 0, H - 1).astype(int)
new = np.where(inz, lab[sy, sx], lab)
new[new == SEA] = np.where(lab0 == SEA, SEA, lab0)[new == SEA]   # 바다로는 안 바뀜
new[lab0 == SEA] = SEA
# 작은 조각 정리 (재질별 열고 닫기)
for L in (GRASS, DIRT, ROCK):
    m = new == L
    m2 = ndimage.binary_opening(ndimage.binary_closing(m, iterations=2), iterations=2)
    add = inz & m2 & ~m & (new != SEA); new[add] = L
    rem = inz & m & ~m2
    if rem.any():
        # 빠진 칸은 주변에서 가장 많은 재질로
        for L2 in (GRASS, DIRT, ROCK):
            if L2 == L: continue
            near = ndimage.binary_dilation(new == L2, iterations=3)
            take = rem & near; new[take] = L2; rem &= ~take
new[lab0 == SEA] = SEA
# 작업 구역 안에 생긴 작은 조각(60px 미만)은 둘레 재질로 메움
for L in (ROCK, DIRT, GRASS):
    m = (new == L) & inz
    lbl, n = ndimage.label(new == L)
    sizes = ndimage.sum(np.ones_like(lbl), lbl, range(1, n + 1))
    small = np.isin(lbl, np.nonzero(sizes < 60)[0] + 1) & inz
    if small.any():
        ring = ndimage.binary_dilation(small, iterations=2) & ~small
        vals = new[ring]; vals = vals[vals != L]
        if len(vals): new[small] = np.bincount(vals, minlength=4).argmax()

changed = (new != lab0)
def edges(l):
    e = np.zeros_like(l, bool)
    for d in ((0, 1), (1, 0)):
        e |= l != np.roll(l, d, (0, 1))
    return e
redo = (changed | (ndimage.binary_dilation(edges(lab0), iterations=2) & inz)) & (new != SEA) & ~coast
print('redo', redo.sum())

# --- 같은 재질 무늬를 32칸 단위로 가져오기 ---
interior = np.zeros((H, W), bool)
for L in (GRASS, DIRT, ROCK):
    interior |= ndimage.binary_erosion(lab0 == L, iterations=5) & (lab0 == L)
src_ok = interior & ~redo
out = orig.copy()
offs = sorted([(dy, dx) for dy in range(-5, 6) for dx in range(-5, 6) if (dy, dx) != (0, 0)], key=lambda o: o[0] ** 2 + o[1] ** 2)
ys, xs = np.nonzero(redo)
for y, x in zip(ys, xs):
    L = new[y, x]
    for dy, dx in offs:
        y2, x2 = y + dy * 32, x + dx * 32
        if 0 <= y2 < H and 0 <= x2 < W and src_ok[y2, x2] and lab0[y2, x2] == L:
            out[y, x] = orig[y2, x2]; break

# 언덕길 벽: 바깥 절벽 무늬로 (왼쪽 벽은 왼쪽에서, 오른쪽 벽은 오른쪽에서 32칸씩)
for (x0, x1), sgn in zip(WALLS, (-1, 1)):
    for y in range(WY0, WY1):
        for x in range(x0, x1):
            if new[y, x] != ROCK: continue
            for k in (1, 2, 3, 4):
                x2 = x + sgn * 32 * k
                if 0 <= x2 < W and lab0[y, x2] == ROCK and not wallmask[y, x2] and not redo[y, x2]:
                    out[y, x] = orig[y, x2]; break
# 언덕길 안쪽 가장자리 그늘 (벽 옆 잔디)
rockm = new == ROCK
ramp_edge = (new == GRASS) & (np.roll(rockm, 1, 1) | np.roll(rockm, -1, 1))
ramp_edge &= (yy >= WY0) & (yy < WY1) & (xx > 190) & (xx < 322)
out[ramp_edge] = np.clip(out[ramp_edge] * 0.72, 0, 255)

# --- 경계 꾸미기 (작업 구역만) ---
DARKC = np.array([36, 32, 38])
deco = (inz | wallmask) & (new != SEA) & ~coast
rock = new == ROCK
low = (new == GRASS) | (new == DIRT)
up = np.roll(new, 1, 0); dn = np.roll(new, -1, 0); lf = np.roll(new, 1, 1); rt = np.roll(new, -1, 1)
isl = lambda a: (a == GRASS) | (a == DIRT)
out[rock & (isl(dn) | isl(up) | isl(lf) | isl(rt)) & deco] = DARKC        # 바위 가장자리 윤곽
sh = low & np.roll(rock, 1, 0) & deco; out[sh] = np.clip(out[sh] * 0.7, 0, 255)   # 바위 아래 그림자
sh2 = low & np.roll(rock, 2, 0) & ~sh & deco; out[sh2] = np.clip(out[sh2] * 0.86, 0, 255)
gt = low & np.roll(rock, -1, 0) & deco; out[gt] = np.clip(out[gt] * 0.8, 0, 255)  # 절벽 위 잔디 끝
de = (new == DIRT) & ((up == GRASS) | (dn == GRASS) | (lf == GRASS) | (rt == GRASS)) & deco
out[de] = np.clip(out[de] * 0.88, 0, 255)                                         # 흙길 가장자리

# 작업 구역 가장자리 4px은 원래 그림 그대로 (바깥 타일과 이어지게, np.roll 끝 넘김 방지)
_o = orig if 'orig' in dir() else col
out[:4] = _o[:4]; out[-4:] = _o[-4:]; out[:, :4] = _o[:, :4]; out[:, -4:] = _o[:, -4:]
res = np.zeros((H, W, 4), np.uint8)
res[..., :3] = np.clip(out, 0, 255)
res[..., 3] = np.where(land, 255, 0)
Image.fromarray(res).save('fixed_C.png')
Image.fromarray((seam * 255).astype(np.uint8)).save('/tmp/seamC.png')
