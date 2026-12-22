# 언덕길 두 곳 + 왼쪽 큰 절벽 (x -24..2, y 0..20) 직각 경계 마감
import numpy as np
from PIL import Image
from scipy import ndimage
U = '/mnt/user-data/uploads/dokdo/Temp/Claude/'
c = np.asarray(Image.open(U + 'clean_A.png').convert('RGBA')).astype(np.int32)
land = np.asarray(Image.open(U + 'land_A.png').convert('RGBA'))[..., 3] > 0
H, W = c.shape[:2]
orig = c[..., :3].copy()
water = ~land
grass = (orig[..., 1] - orig[..., 2] > 40) & (orig[..., 1] > 80) & (orig[..., 1] >= orig[..., 0] - 4) & ~water
yy, xx = np.mgrid[0:H, 0:W]

GRASS, RAMP, ROCKG, ROCKD, WALL, WATER = 0, 1, 2, 3, 4, 5
lab = np.full((H, W), ROCKG)
grass_big = ndimage.binary_opening(grass, iterations=2)
lab[grass_big] = GRASS
ramps = [(508, 580, 64, 576), (636, 708, 672, 832)]            # 언덕길 안쪽 (x0,x1,y0,y1)
walls = [(480, 508, 64, 576), (580, 608, 64, 576), (608, 636, 672, 832), (708, 736, 672, 832)]
for x0, x1, y0, y1 in ramps:
    m = (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1); lab[m] = RAMP
for x0, x1, y0, y1 in walls:
    m = (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1) & ~grass_big; lab[m] = WALL
# 기둥 모양 어두운 절벽: 왼쪽 큰 절벽(x<192) 과 아래 언덕길 왼쪽 (530..608, 392..500)
dark = ((xx < 192) & (yy >= 520)) | ((xx >= 520) & (xx < 608) & (yy >= 712) & (yy < 832))
lab[(lab == ROCKG) & dark] = ROCKD
lab[water] = WATER
conv = np.zeros((H, W), bool)
# 벽이 바깥 땅보다 높이 솟은 부분(바깥이 잔디)은 잔디로 — 벽 꼭대기가 탑처럼 튀어나오지 않게
for i, (x0, x1, y0, y1) in enumerate(walls):
    side = -1 if i % 2 == 0 else 1
    for y in range(y0, y1):
        ox = x0 - 20 if side < 0 else x1 + 20
        if 0 <= ox < W and grass_big[y, ox] and (y < 140 or 660 <= y < 740):
            conv[y, x0:x1] = True
lab0 = lab.copy()

# 벽은 회색 절벽으로 합침
new = lab.copy()
new[new == WALL] = ROCKG
new[conv] = GRASS

# --- 작업 구역 (경계 주변만 손댐) ---
zone = np.zeros((H, W), float)
def zrect(x0, x1, y0, y1, a):
    m = (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)
    zone[m] = np.maximum(zone[m], a)
B = 14
zrect(466, 622, 64 - B, 92 + B, 1)        # 위 언덕길 윗 끝 (마을 잔디)
zrect(466, 716, 576 - B, 576 + B, 1)      # 위 언덕길 아래 끝 + 오른쪽 절벽 아래
zrect(596, 716, 557 - B, 557 + B, 1)
zrect(596, 748, 672 - B, 672 + B, 1)      # 아래 언덕길 윗 끝
zrect(596, 748, 832 - B, 832 + B, 1)      # 아래 언덕길 아래 끝
zrect(608 - B, 608 + B, 660, 844, 1)      # 아래 언덕길 바깥 벽
zrect(736 - B, 736 + B, 660, 844, 1)
for x in (508, 580): zrect(x - 3, x + 3, 90, 570, 0.3)
for x in (480, 508, 580, 608): zrect(x - 8, x + 8, 50, 140, 0.8)
for x in (608, 636, 708, 736): zrect(x - 8, x + 8, 660, 740, 0.8)     # 언덕길 안쪽 가장자리는 아주 살짝
for x in (636, 708): zrect(x - 3, x + 3, 680, 826, 0.3)
zone = ndimage.gaussian_filter(zone, 3)

# 도메인 비틀기: 경계를 물결처럼
rng = np.random.default_rng(21)
def field(scale, amp, seed):
    r = np.random.default_rng(seed).standard_normal((H, W))
    f = ndimage.gaussian_filter(r, scale); return f / f.std() * amp
dxf = field(8, 4.0, 1)
dyf = field(8, 4.0, 3)
sx = np.clip(np.round(xx + dxf * zone), 0, W - 1).astype(int)
sy = np.clip(np.round(yy + dyf * zone), 0, H - 1).astype(int)
warped = new[sy, sx]
inz = zone > 0.05
new = np.where(inz, warped, new)
# 작은 섬·구멍 없애기
rk = np.isin(new, (ROCKG, ROCKD, WALL))
rk2 = ndimage.binary_opening(ndimage.binary_closing(rk, iterations=2), iterations=2)
fix = inz & (rk2 != rk)
near_rock = np.where(new == ROCKD, ROCKD, ROCKG)
new = np.where(fix & rk2, ndimage.maximum_filter(np.where(rk, new, 0), 5).clip(ROCKG, ROCKD), new)
new = np.where(fix & ~rk2, np.where(np.isin(lab0, (GRASS, RAMP)), lab0, GRASS), new)
new[conv & (lab0 != RAMP)] = GRASS
new[(new == RAMP) & (lab0 != RAMP)] = GRASS
new[water] = WATER
# 절벽 아래 끝에 들쭉날쭉한 이빨 (6px 간격 삼각형 + 흔들림)
for (y0, x0, x1) in [(576, 470, 610), (557, 606, 712), (832, 598, 746)]:
    for x in range(x0, x1):
        col = new[:, x]
        # 이 열에서 y0 근처 바위→잔디 경계 찾기
        for y in range(y0 - 12, y0 + 14):
            if col[y] in (ROCKG, ROCKD) and col[y + 1] in (GRASS, RAMP):
                t = abs(((x + rng.integers(0, 2)) % 6) - 3)       # 0..3
                for k in range(1, t + 1):
                    if col[y + k] in (GRASS, RAMP): new[y + k, x] = col[y]
                break

# 바위끼리(기둥 절벽 | 회색 절벽) 세로 경계 x=192 물결
nz = ndimage.gaussian_filter1d(np.random.default_rng(9).standard_normal(H), 6)
nz = nz / nz.std() * 4 + ndimage.gaussian_filter1d(np.random.default_rng(10).standard_normal(H), 1.5) * 1.5
for y in range(604, H):
    b = int(round(192 + nz[y] * min(1, (y - 604) / 8)))
    for x in range(176, 210):
        if new[y, x] in (ROCKG, ROCKD):
            new[y, x] = ROCKD if x < b else ROCKG

changed = (new != lab0) | (lab0 == WALL)
# 원래 경계선(진한 윤곽) 자국이 남지 않도록 경계 근처 2px도 다시 칠함
def edges(l):
    e = np.zeros_like(l, bool)
    for d in ((0, 1), (1, 0), (0, -1), (-1, 0)):
        e |= l != np.roll(l, d, (0, 1))
    return e
redo = changed | (ndimage.binary_dilation(edges(lab0), iterations=2) & inz) | (ndimage.binary_dilation(edges(lab0), iterations=2) & (np.abs(xx - 192) < 18) & (yy > 600))
redo |= conv
redo &= new != WATER

out = orig.copy()
# 같은 재질 무늬를 32칸 단위로 옮겨 가져옴 (무늬가 끊기지 않게)
src_ok = ~redo
for Lc in (GRASS, RAMP, ROCKG, ROCKD):
    pass
interior = np.zeros((H, W), bool)
for Lc in (GRASS, RAMP, ROCKG, ROCKD):
    interior |= ndimage.binary_erosion(lab0 == Lc, iterations=5)
foam = (orig[..., 2] > orig[..., 0] + 25)
src_ok &= interior & ~foam
offs = sorted([(dy, dx) for dy in range(-4, 5) for dx in range(-4, 5) if (dy, dx) != (0, 0)], key=lambda o: o[0] ** 2 + o[1] ** 2)
want = {GRASS: [GRASS], RAMP: [RAMP], ROCKG: [ROCKG], ROCKD: [ROCKD]}
ys, xs = np.nonzero(redo)
for y, x in zip(ys, xs):
    L = new[y, x]
    if L == WATER: continue
    ok = False
    cand = offs
    if L == RAMP: cand = [o for o in offs if o[1] == 0]         # 언덕길은 같은 줄 위아래에서만
    for dy, dx in cand:
        y2, x2 = y + dy * 32, x + dx * 32
        if 0 <= y2 < H and 0 <= x2 < W and src_ok[y2, x2] and lab0[y2, x2] in want[L]:
            out[y, x] = orig[y2, x2]; ok = True; break
    if not ok:
        out[y, x] = orig[y, x]

# --- 경계 꾸미기 (작업 구역 + 벽 자리) ---
DARKC = np.array([36, 32, 38])
deco = (inz | (lab0 == WALL) | ((np.abs(xx - 192) < 18) & (yy > 600))) & (new != WATER)
rock = (new == ROCKG) | (new == ROCKD)
low = (new == GRASS) | (new == RAMP)
up = np.roll(new, 1, 0); dn = np.roll(new, -1, 0); lf = np.roll(new, 1, 1); rt = np.roll(new, -1, 1)
def isl(a): return (a == GRASS) | (a == RAMP)
bottom = rock & isl(dn) & deco                    # 바위 아래 끝
side = rock & (isl(lf) | isl(rt)) & deco          # 바위 옆
top = rock & isl(up) & deco                       # 바위 윗 끝 (잔디가 위에 있음)
out[bottom | side | top] = DARKC
sh = low & (np.roll(rock, 1, 0)) & deco           # 바위 바로 아래 잔디 그림자
out[sh] = np.clip(out[sh] * 0.7, 0, 255)
sh2 = low & np.roll(rock, 2, 0) & ~sh & deco
out[sh2] = np.clip(out[sh2] * 0.86, 0, 255)
gt = low & isl(new) & np.roll(rock, -1, 0) & deco  # 바위 위 잔디 끝 살짝 진하게
out[gt] = np.clip(out[gt] * 0.8, 0, 255)
crev = (new == ROCKD) & (rt == ROCKG) & deco      # 두 절벽 사이 틈
out[crev] = np.clip(out[crev] * 0.45, 0, 255)
# 언덕길 안쪽 가장자리: 언덕길 쪽 1px 그늘
rampedge = (new == RAMP) & (np.roll(rock, 1, 1) | np.roll(rock, -1, 1))
out[rampedge] = np.clip(out[rampedge] * 0.75, 0, 255)

# 작업 구역 가장자리 4px은 원래 그림 그대로 (바깥 타일과 이어지게, np.roll 끝 넘김 방지)
_o = orig if 'orig' in dir() else col
out[:4] = _o[:4]; out[-4:] = _o[-4:]; out[:, :4] = _o[:, :4]; out[:, -4:] = _o[:, -4:]
res = np.zeros((H, W, 4), np.uint8)
res[..., :3] = np.clip(out, 0, 255)
res[..., 3] = np.where(water, 0, 255)
Image.fromarray(res).save('fixed_A.png')
cmp = Image.new('RGB', (W * 2 + 8, H), (30, 30, 30))
cmp.paste(Image.fromarray(orig.astype(np.uint8)), (0, 0)); cmp.paste(Image.fromarray(res[..., :3]), (W + 8, 0))
cmp.save('cmp_A.png')
print('redo', redo.sum())
