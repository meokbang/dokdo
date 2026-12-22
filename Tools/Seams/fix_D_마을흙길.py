# 마을 흙길 마감(x -34..-3, y 26..57): 네모난 모서리·끝을 둥글게, 길 가장자리를 풀이 덮이는 물결 모양으로. 현무암 윗선의 한 칸 턱도 완만하게.
import numpy as np, json, sys
from PIL import Image
from scipy import ndimage as nd
import bump as B
P = sys.argv[1]                      # 프로젝트 폴더(또는 받아 둔 복사본)
OX, TOP = -34, 57
im = np.asarray(Image.open(P + '/Temp/Claude/clean_D2.png').convert('RGB')).astype(np.int32)
atlas = np.asarray(Image.open(P + '/Assets/Art/Terrain/Seams/연결타일_마감.png').convert('RGBA'))
J = json.load(open(P + '/Tools/Seams/연결타일_배치.json'))
H, W = im.shape[:2]
r, g, b = im[..., 0], im[..., 1], im[..., 2]
sea = (r > 230) & (b > 230) & (g < 60)
yy, xx = np.mgrid[0:H, 0:W]
def field(s, a, seed):
    f = nd.gaussian_filter(np.random.default_rng(seed).standard_normal((H, W)), s); return f / f.std() * a
# 흙길 모양
d0 = (r - b > 35) & (r > g + 4) & (r > 95)
d0 = nd.binary_opening(nd.binary_closing(d0, iterations=3), iterations=5)
lbl, n = nd.label(d0); sz = nd.sum(d0, lbl, range(1, n + 1)); d0 = np.isin(lbl, np.nonzero(sz > 3000)[0] + 1)
pad = 60
q = nd.gaussian_filter(np.pad(d0.astype(float), pad, mode='edge'), 21)[pad:-pad, pad:-pad]
wav = field(16, .06, 3) + field(5, .025, 4)
kk = np.clip((yy - 215) / 50, 0, 1) * np.clip((500 - yy) / 40, 0, 1)   # 언덕길 쪽으로 갈수록 예전 모양에 맞춤
q = q * (1 - kk) + nd.gaussian_filter(d0.astype(float), 2.5) * kk
new = q + wav * (1 - kk) > .455
# 언덕길 안쪽(양옆이 절벽)은 예전 마감 그대로
keep = np.clip((yy - 262) / 14, 0, 1) * np.clip((462 - yy) / 14, 0, 1) > .5
new[keep] = d0[keep]
# 풀잎이 길 위로 삐죽 나온 가장자리 (2~4px)
rng = np.random.default_rng(9)
blade = np.repeat(rng.integers(0, 4, (H, W // 2 + 1)), 2, 1)[:, :W]
blade = np.where((xx // 2 + yy // 40) % 3 == 0, 0, blade[(yy // 24) * 24, xx])
for k in range(1, 4):
    up_grass = ~np.roll(new, k, 0)          # 위쪽이 잔디 → 아래로 늘어진 풀
    if k == 1: base = new.copy(); fringe = np.zeros_like(new)
    fringe |= base & up_grass & (blade >= k) & ~keep
new = base & ~fringe
new = nd.binary_opening(new, iterations=1)
rockish = ~d0 & ~((g - b > 40) & (g > 70) & (g >= r - 4))
rockish = nd.binary_opening(rockish, iterations=3)
new &= ~nd.binary_dilation(rockish, iterations=3)
out = im.copy()
grass = ~d0 & ~nd.binary_dilation(rockish, iterations=5) & ~nd.binary_dilation(sea, iterations=8)
sg = grass & ~nd.binary_dilation(d0, iterations=12)
sd = nd.binary_erosion(d0, iterations=7)
dark = nd.binary_dilation(im.sum(2) < 200, iterations=2)       # 바위 부스러기 점이 무늬에 섞이지 않게
sg &= ~dark; sd &= ~dark
band = nd.binary_dilation(d0 ^ nd.binary_erosion(d0), iterations=10) & ~keep   # 예전 가장자리 선 지우기
speck = dark & ~nd.binary_dilation(rockish, iterations=5) & ~sea & ~keep
redo = ((new != d0) | band | speck) & ~nd.binary_dilation(rockish, iterations=2)
offs = sorted([(y, x) for y in range(-6, 7) for x in range(-6, 7) if (y, x) != (0, 0)], key=lambda o: o[0] ** 2 + o[1] ** 2)
def fill(mask, src):
    left = mask.copy()
    for dy, dx in offs:
        ys, xs = np.nonzero(left); y2, x2 = ys + dy * 32, xs + dx * 32
        ok = (y2 >= 0) & (y2 < H) & (x2 >= 0) & (x2 < W); ys, xs, y2, x2 = ys[ok], xs[ok], y2[ok], x2[ok]
        s = src[y2, x2]; out[ys[s], xs[s]] = im[y2[s], x2[s]]; left[ys[s], xs[s]] = False
    return left.sum()
print('빈칸', fill(redo & new, sd), fill(redo & ~new, sg))
# 가장자리 명암: 풀 아래 그늘 → 흙 , 풀 끝은 살짝 짙게
def shade(m, k): out[m] = np.clip(out[m] * k, 0, 255).astype(np.int32)
work = ~keep
under = new & ~np.roll(new, 1, 0) & work; under2 = new & np.roll(new, 1, 0) & ~np.roll(new, 2, 0) & work
side = new & (~np.roll(new, 1, 1) | ~np.roll(new, -1, 1) | ~np.roll(new, -1, 0)) & ~under & work
shade(under, .72); shade(under2, .88); shade(side, .86)
tip = ~new & np.roll(new, -1, 0) & work; shade(tip, .84)
# 현무암 윗선: x 572에서 20px 튀어나온 턱을 완만하게
rock0 = rockish.copy()
sl = np.zeros((H, W), bool)
for x in range(560, 720):
    t = np.clip((x - 566) / 140, 0, 1); t = t * t * (3 - 2 * t)
    yb = 264 - 20 * t + 2.5 * np.sin(x / 9.0) * (1 - t)
    sl[225:int(yb), x] = True
cut = sl & nd.binary_dilation(rockish, iterations=4) & ~nd.binary_dilation(sea, iterations=8)
g_ok = ~d0 & ~nd.binary_dilation(rockish, iterations=6) & ~nd.binary_dilation(d0, iterations=7) & ~dark
print('바위턱', cut.sum(), fill(cut, g_ok))
rgba = np.dstack([np.clip(out, 0, 255), np.full((H, W), 255)]).astype(np.uint8)
prot = np.ones((H, W), bool); prot[225:300, 556:724] = False
rgba, _ = B.bump(rgba, ~sea, seed=5, density=.9, protect=prot)
out = rgba[..., :3].astype(np.int32)
out[:4] = im[:4]; out[-4:] = im[-4:]; out[:, :4] = im[:, :4]; out[:, -4:] = im[:, -4:]
Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save('fixed_D.png')
# 타일: 기존 모음 뒤에 덧붙이고 배치만 교체
cols, cnt = J['cols'], max(c[2] for c in J['cells']) + 1
pos = {(c[0], c[1]): c[2] for c in J['cells']}
def tile(k): R, C = divmod(k, cols); return atlas[R*34+1:R*34+33, C*34+1:C*34+33]
tiles, keys, ch = [], {}, 0
for j in range(H // 32):
    for i in range(W // 32):
        s = (slice(j*32, j*32+32), slice(i*32, i*32+32))
        if (out[s] == im[s]).all() or sea[s].any(): continue
        a = np.dstack([out[s], np.full((32, 32), 255)]).astype(np.uint8); k = a.tobytes()
        if k not in keys: keys[k] = cnt + len(tiles); tiles.append(a)
        pos[(OX + i, TOP - 1 - j)] = keys[k]; ch += 1
# 더는 쓰지 않는 번호를 먼저 재사용
used = set(pos.values()); free = [k for k in range(cnt) if k not in used]
remap = {}
for idx in range(len(tiles)):
    remap[cnt + idx] = free.pop(0) if free else None
nx = cnt
for k, v in remap.items():
    if v is None: remap[k] = nx; nx += 1
rows = (nx + cols - 1) // cols
A = np.zeros((rows * 34, cols * 34, 4), np.uint8); A[:atlas.shape[0]] = atlas[:rows * 34]
for idx, t in enumerate(tiles):
    R, C = divmod(remap[cnt + idx], cols); A[R*34:R*34+34, C*34:C*34+34] = np.pad(t, ((1, 1), (1, 1), (0, 0)), mode='edge')
cells = [[x, y, remap.get(k, k)] for (x, y), k in pos.items()]
O = sys.argv[2]
Image.fromarray(A).save(O + '/연결타일_마감.png')
json.dump({'cols': cols, 'rows': rows, 'pad': 1, 'cell': 34, 'cells': cells}, open(O + '/연결타일_배치.json', 'w'))
print('바뀐 칸', ch, '타일', nx, '전체 칸', len(cells), '재사용', len(tiles) - (nx - cnt))
