"""해변 새로 그리기 (2026-12-21, 하윤: '해변 모양을 구불구불하게')
- 자갈 해변 그림(32px/칸), 해변 둘레 얕은 물 그림(8px/칸), 걷는 경계선(EdgeCollider용) 만들기
- 좌표는 모두 월드 좌표. 그림 왼쪽 아래 = (X0, Y0)
"""
import json
import numpy as np, cv2
from PIL import Image
from scipy import ndimage as ndi

X0, Y0, WU, HU = -46, -34, 40, 34        # 그림 범위 (월드)
P = 32                                    # 해변 그림 픽셀/칸
rng = np.random.RandomState(12)

def grid(ppu):
    xs = X0 + (np.arange(WU * ppu) + 0.5) / ppu
    ys = Y0 + (np.arange(HU * ppu) + 0.5) / ppu
    return np.meshgrid(xs, ys)   # 아래->위 (row 0 = 아래)

def shape_field(X, Y):
    """양수 = 해변 안. 타원 + 절벽 밑 만(灣) + 내려오는 길 끝 + 구불구불 노이즈"""
    f = 1 - np.sqrt(((X + 26.5) / 11.5) ** 2 + ((Y + 18.8) / 7.2) ** 2)          # 큰 둥근 해변
    f = np.maximum(f, 1 - np.sqrt(((X + 28.5) / 7.5) ** 2 + ((Y + 7.5) / 7.5) ** 2))  # 절벽 밑으로 이어지는 만
    f = np.maximum(f, 1 - np.sqrt(((X + 18.5) / 3.2) ** 2 + ((Y + 14.5) / 3.0) ** 2))  # 하행길 끝
    return f

def noise(shape, sig, seed):
    r = np.random.RandomState(seed).randn(*shape)
    n = ndi.gaussian_filter(r, sig, mode='wrap'); return n / n.std()

# ---------- 모양 (8px/칸에서 계산 후 키움) ----------
Q = 8
Xq, Yq = grid(Q)
F = shape_field(Xq, Yq)
# 절벽 밑은 빈틈없이 (위쪽 절벽 아래 전체)
Rf = np.minimum.reduce([(Yq + 7.5) / 4.0, (Xq + 36.4 - 1.2 * np.clip((-1 - Yq) / 6, 0, 1) - 0.9 * np.sin(Yq * 0.75 + 1.3) - 0.5 * np.sin(Yq * 1.9)) / 4.0, (-17.8 - Xq) / 4.0])
F = np.maximum(F, Rf)
F = F + 0.075 * noise(F.shape, 2.2 * Q, 3) + 0.03 * noise(F.shape, 0.8 * Q, 4)
beach_q = F > 0
beach_q |= (Xq > -23.0) & (Xq < -18.6) & (Yq > -12.6) & (Yq < -1.0)   # 하행길 절벽 밑 빈틈 메우기
beach_q &= Yq < -0.6           # 절벽 밑까지만 (위는 절벽 타일이 덮음)
beach_q &= ~((Yq > -12.3) & (Xq > -18.6))   # 오른쪽 절벽 안쪽은 아님
beach_q &= Xq > -39.5
lab, n = ndi.label(beach_q); sizes = ndi.sum(beach_q, lab, range(1, n + 1)); beach_q = lab == (1 + int(np.argmax(sizes)))
beach_q = ndi.binary_fill_holes(beach_q)

# ---------- 걷는 곳 (해변 안쪽으로 0.55칸 + 절벽 밑 2칸 띄움) ----------
dist_in = ndi.distance_transform_edt(beach_q) / Q
walk = (dist_in > 0.55) & (Yq < -2.1) & ~((Yq > -12.75) & (Xq > -21.0))
walk |= (Xq > -20.75) & (Xq < -18.35) & (Yq > -13.4) & (Yq < -12.5)   # 하행길과 이어지는 입구
walk = ndi.binary_opening(walk, np.ones((3, 3), bool))
lab, n = ndi.label(walk); sizes = ndi.sum(walk, lab, range(1, n + 1)); walk = lab == (1 + int(np.argmax(sizes)))
cs, _ = cv2.findContours(walk.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
c = max(cs, key=len)[:, 0, :].astype(float)
c = cv2.approxPolyDP(c.astype(np.float32).reshape(-1, 1, 2), 0.9, True)[:, 0, :]
pts = [(round(float(X0 + (px + 0.5) / Q), 3), round(float(Y0 + (py + 0.5) / Q), 3)) for px, py in c]
# 하행길 입구(위쪽 짧은 변)는 열어 둠: 입구 위 점들을 빼고 고리를 끊음
def is_gap(p): return -20.9 < p[0] < -18.2 and p[1] > -12.75
k = [i for i, p in enumerate(pts) if is_gap(p)]
if not k: raise SystemExit('입구 못 찾음')
# 고리를 입구 다음 점부터 시작하도록 돌림
start = (max(k) + 1) % len(pts)
ring = pts[start:] + pts[:start]
ring = [p for p in ring if not is_gap(p)]
# 동쪽 끝(-18.4 근처)에서 시작해 서쪽 끝(-20.7 근처)에서 끝나도록
if abs(ring[0][0] + 18.4) > abs(ring[-1][0] + 18.4): ring = ring[::-1]
json.dump({'chain': ring}, open('beach_walk.json', 'w'))
print('walk chain', len(ring), ring[0], ring[-1])

# ---------- 자갈 그림 ----------
peb = np.array(Image.open('/mnt/user-data/uploads/dokdo/Assets/Assets/PSD/자갈 최종본 -1.png').convert('RGBA')).astype(float)
src = peb[0:96, 0:96, :3]          # 왼쪽 위 자갈 부분
Wp, Hp = WU * P, HU * P
img = np.zeros((Hp, Wp, 4), float)
for ty in range(0, Hp, 32):
    for tx in range(0, Wp, 32):
        sx, sy = rng.randint(0, 3) * 32, rng.randint(0, 3) * 32
        patch = src[sy:sy + 32, sx:sx + 32]
        if rng.rand() < 0.5: patch = patch[:, ::-1]
        img[ty:ty + 32, tx:tx + 32, :3] = patch
img = img[::-1]   # 아래->위 순서로 (row 0 = 아래)
beach = cv2.resize(beach_q.astype(np.uint8), (Wp, Hp), interpolation=cv2.INTER_NEAREST).astype(bool)
d_in = ndi.distance_transform_edt(beach) / P
Xp, Yp = grid(P)
tone = 1 + 0.05 * noise((Hp // 8, Wp // 8), 3, 9)
tone = cv2.resize(tone, (Wp, Hp), interpolation=cv2.INTER_NEAREST)
dry = np.array([0.78, 0.79, 0.80]); wet = np.array([0.50, 0.54, 0.58])
wet_w = np.clip((1.35 - d_in) / 0.9, 0, 1)            # 물가 1.3칸은 젖은 자갈
wet_w = np.round(wet_w * 3) / 3                         # 도트 느낌으로 3단계
tint = dry[None, None, :] * (1 - wet_w[..., None]) + wet[None, None, :] * wet_w[..., None]
img[..., :3] = img[..., :3] * tint * tone[..., None]
img[..., 3] = np.where(beach, 255, 0)
edge = beach & (d_in <= 1.0 / P + 1e-6)
img[edge, :3] = (38, 40, 46)
# 절벽 밑(위쪽 가장자리)은 바다가 아니라 절벽이라 젖은 색/테두리 없이 그대로 두기
top = beach & (Yp > -3.0)
img[top & edge, :3] = img[top & edge, :3]
out = np.flipud(img).clip(0, 255).astype(np.uint8)
Image.fromarray(out, 'RGBA').save('해변_자갈.png')

# ---------- 둘레 얕은 물 (8px/칸, 북쪽확장 바다와 같은 색) ----------
def lin2s(c): return tuple(int(255 * ((v / 255) ** (1 / 2.2))) for v in c)
MID, SHAL, FOAM = lin2s((3, 21, 36)), lin2s((6, 41, 50)), (122, 167, 154)
dist = ndi.distance_transform_edt(~beach_q) / Q
water = np.zeros(beach_q.shape + (4,), np.uint8)
water[(dist > 0) & (dist <= 3.6)] = MID + (255,)
water[(dist > 0) & (dist <= 1.6)] = SHAL + (255,)
water[(dist > 0) & (dist <= 0.38)] = FOAM + (255,)
Image.fromarray(np.flipud(water), 'RGBA').save('해변_물빛.png')

# 미리보기
prev = Image.new('RGBA', (Wp, Hp), lin2s((2, 11, 24)) + (255,))
prev.alpha_composite(Image.fromarray(np.flipud(water), 'RGBA').resize((Wp, Hp), Image.NEAREST))
prev.alpha_composite(Image.fromarray(out, 'RGBA'))
from PIL import ImageDraw
dr = ImageDraw.Draw(prev)
xy = [((x - X0) * P, (HU - (y - Y0)) * P) for x, y in ring]
dr.line(xy, fill=(255, 60, 60, 255), width=3)
for name, (x, y) in {'seal': (-30, -23), 'evidence': (-25, -18.5)}.items():
    cx, cy = (x - X0) * P, (HU - (y - Y0)) * P; dr.ellipse([cx - 8, cy - 8, cx + 8, cy + 8], outline=(255, 255, 0, 255), width=3)
prev.resize((Wp // 2, Hp // 2), Image.NEAREST).save('beach_preview.png')
