# 해변 내리막길(x -30..-10, y -18..0) 계단 경계를 매끈한 대각선으로 다시 그림
import numpy as np
from PIL import Image
U = '/mnt/user-data/uploads/dokdo/Temp/Claude/'
c = np.asarray(Image.open(U + 'clean_B.png').convert('RGBA')).astype(np.int32)
land = np.asarray(Image.open(U + 'land_B.png').convert('RGBA'))[..., 3] > 0
H, W = c.shape[:2]
rng = np.random.default_rng(3)
water = ~land

def tile(y0, x0):
    return c[y0:y0 + 32, x0:x0 + 32, :3]
T_cliff = tile(192, 576)      # 어두운 현무암 절벽 (32칸 반복)
T_path = tile(224, 416)       # 내리막 자갈 타일
yy, xx = np.mgrid[0:H, 0:W]

def periodic(T):
    return T[yy % 32, xx % 32]

def smooth_noise(n, scale, amp, seed):
    r = np.random.default_rng(seed)
    k = np.arange(n) / scale
    pts = r.uniform(-1, 1, int(n / scale) + 3)
    i = np.floor(k).astype(int); f = k - i; f = f * f * (3 - 2 * f)
    return (pts[i] * (1 - f) + pts[i + 1] * f) * amp

# --- 원래 재질 구분 ---
col = c[..., :3]
lum = (col[..., 0] * 3 + col[..., 1] * 6 + col[..., 2]) / 10
grass0 = (col[..., 1] > col[..., 2] + 45) & ~water

# --- 새 모양 ---
cx = lambda py: 496 - 0.4167 * (py - 48)
nL = smooth_noise(H, 18, 3.0, 1) + smooth_noise(H, 5, 1.2, 2)
nR = smooth_noise(H, 18, 3.0, 3) + smooth_noise(H, 5, 1.2, 4)
pyv = np.arange(H)
pathL = cx(pyv) - 48 + nL
pathR = cx(pyv) + 48 + nR
# 왼쪽 옹벽 두께: 위(py 190) 30px → 아래(py 445) 3px
wallW = np.clip(np.interp(pyv, [190, 445], [30, 3]), 0, 40) + smooth_noise(H, 12, 2.0, 5)
# 해변 위쪽 절벽 경계 곡선 (왼쪽 절벽 아래 끝)
bx = np.array([0, 60, 150, 240, 290, 318, 335, 352])
by = np.array([30, 31, 37, 49, 71, 104, 150, 192])
beachTop = np.interp(xx[0], bx, by) + smooth_noise(W, 14, 2.5, 6) + smooth_noise(W, 4, 1.0, 7)

P = xx.astype(float); Q = yy.astype(float)
L = pathL[yy]; R = pathR[yy]
inPath = (P >= L) & (P <= R) & (Q >= 30)
wallOuter = L - wallW[yy]
inWall = (P < L) & (P >= wallOuter) & (Q >= 190) & (Q <= 452)
# 왼쪽 절벽: 해변 곡선 위쪽, 길 왼쪽
leftCliff = (((P < L) & ~inWall & (Q < beachTop[xx]) & (Q < 200)) | (Q < 30)) & ~grass0
rcb = 392 + smooth_noise(W, 12, 4.0, 8)[xx] + smooth_noise(W, 4, 1.2, 9)[xx]
rightCliff = (P > R) & ~grass0 & (Q >= 30) & (Q < rcb) & ~water
beach = ~(inPath | inWall | leftCliff | rightCliff) & ~grass0
# 길 맨 아래는 해변과 합쳐짐
mergeN = rng.random((H, W)) * 0.6 + smooth_noise(W, 6, 0.4, 10)[xx]
merge = inPath & (((Q - 440) / 44.0) > mergeN)
beach |= merge; inPath &= ~merge

gb = 30 + smooth_noise(W, 7, 3.0, 11)[xx] + rng.integers(-1, 2, (H, W))
extraGrass = (Q < gb) & (Q >= 28) & inPath & ~grass0
cutGrass = grass0 & (Q >= gb) & (Q < 40) & (P >= L) & (P <= R)
grass0 = (grass0 & ~cutGrass) | extraGrass
T_grass = tile(0, 576)
out = col.copy()
gravel_src = col.copy()
# 해변 자갈: 원래 자갈이 아니던 곳은 왼쪽 자갈에서 64px씩 옮겨 가져옴
from scipy import ndimage
blum = ndimage.uniform_filter(lum.astype(float), 11)
isGravel0 = (blum > 100) & ~water & ~grass0
need = beach & (blum < 100) & ~water
ys, xs = np.nonzero(need)
for y, x in zip(ys, xs):
    for dx in (-64, -96, -128, -160, -192, -224, 64):
        sx = x + dx
        if 0 <= sx < W and isGravel0[y, sx] and not need[y, sx]:
            out[y, x] = col[y, sx]; break
out[inPath] = periodic(T_path)[inPath]
cliffTex = periodic(T_cliff)
out[leftCliff | rightCliff] = cliffTex[leftCliff | rightCliff]
# 옹벽: 절벽 무늬를 조금 어둡게, 길 쪽 1px 밝은 모서리
wallTex = (cliffTex * 0.82).astype(np.int32)
out[inWall] = wallTex[inWall]
edgeTop = inWall & ((P >= L - 1.5))
out[edgeTop] = np.clip(cliffTex[edgeTop] * 1.18 + 8, 0, 255)
# 잔디: 원래 잔디는 그대로, 새로 덮는 곳은 잔디 무늬
out[grass0] = col[grass0]
out[extraGrass] = periodic(T_grass)[extraGrass]
out[cutGrass] = periodic(T_path)[cutGrass]
inPath |= cutGrass

def shade(mask, f):
    out[mask] = np.clip(out[mask] * f, 0, 255)

def near(mask, d):
    m = mask.copy()
    for _ in range(d):
        m = m | np.roll(m, 1, 0) | np.roll(m, -1, 0) | np.roll(m, 1, 1) | np.roll(m, -1, 1)
    return m

cliffAll = leftCliff | rightCliff | inWall
dark = np.array([34, 30, 36])
# 절벽/옹벽 가장자리 1px 진한 윤곽
outline = cliffAll & near(inPath | beach, 1) & ~edgeTop
out[outline] = dark
# 낮은 쪽(길·해변) 절벽 아래 그림자 2~3px
sh1 = (inPath | beach) & near(cliffAll, 1); shade(sh1, 0.72)
sh2 = (inPath | beach) & near(cliffAll, 3) & ~sh1; shade(sh2, 0.88)
# 길과 잔디가 만나는 위쪽: 잔디 끝을 들쭉날쭉하게 (잔디 아래 1px 진한 선)
gEdge = grass0 & near(inPath, 1) & (Q > 20)
out[gEdge] = np.clip(out[gEdge] * 0.78, 0, 255)
# 경계 위에 작은 돌 몇 개 (선이 너무 곧게 보이지 않게)
stones = [(int(cx(py) - 48 + rng.uniform(-4, 4)), py) for py in range(220, 440, 37)] + \
         [(int(cx(py) + 48 + rng.uniform(-4, 4)), py) for py in range(70, 400, 41)]
for sx, sy in stones:
    r = rng.integers(2, 4)
    for oy in range(-r, r + 1):
        for ox in range(-r - 1, r + 2):
            if (ox / (r + 1)) ** 2 + (oy / r) ** 2 <= 1 and 0 <= sy + oy < H and 0 <= sx + ox < W:
                v = 150 - 25 * (oy + r) / r
                out[sy + oy, sx + ox] = [v, v * 0.95, v * 0.92]
        if 0 <= sy + r + 1 < H: out[sy + r + 1, sx - r:sx + r + 1] = np.clip(out[sy + r + 1, sx - r:sx + r + 1] * 0.6, 0, 255)

# 작업 구역 가장자리 4px은 원래 그림 그대로 (바깥 타일과 이어지게, np.roll 끝 넘김 방지)
_o = orig if 'orig' in dir() else col
out[:4] = _o[:4]; out[-4:] = _o[-4:]; out[:, :4] = _o[:, :4]; out[:, -4:] = _o[:, -4:]
res = np.zeros((H, W, 4), np.uint8)
res[..., :3] = np.clip(out, 0, 255)
res[..., 3] = np.where(water, 0, 255)
Image.fromarray(res).save('fixed_B.png')
# 전/후 비교
cmp = Image.new('RGB', (W * 2 + 8, H), (30, 30, 30))
cmp.paste(Image.fromarray(col.astype(np.uint8)), (0, 0)); cmp.paste(Image.fromarray(res[..., :3]), (W + 8, 0))
cmp.save('cmp_B.png')
