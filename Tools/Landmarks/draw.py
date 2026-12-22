"""독도 바위 5개 + 사철나무 도트 그림 (32px = 1칸)
빛은 왼쪽 위에서. 섬 현무암 색에 맞춤."""
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

OUT = (26, 24, 28)
BAS = [(122, 115, 120), (101, 95, 101), (86, 80, 87), (70, 65, 72), (55, 50, 57), (42, 38, 45)]
WET = [(58, 62, 72), (46, 50, 60)]
FOAM = (196, 222, 214)
rng = np.random.RandomState(5)

def shade(mask, light=(-0.6, -0.8), extra=None, levels=BAS, noise=0.18, seed=0):
    """mask: bool HxW (row 0 = 위). 왼쪽 위 빛 + 덩어리 무늬로 몇 단계 색칠 (도트 느낌)"""
    H, W = mask.shape
    r = np.random.RandomState(seed)
    m = mask.astype(float)
    sm = ndi.gaussian_filter(m, 4.0)
    gy, gx = np.gradient(sm)
    lit = -(gx * light[0] + gy * light[1]); lit = lit / (np.abs(lit[mask]).max() + 1e-6)
    d_in = ndi.distance_transform_edt(mask)
    body = np.clip(d_in / 10.0, 0, 1)                # 가운데는 조금 밝게(볼륨)
    blob = ndi.gaussian_filter(r.randn(H, W), 1.6); blob /= (blob.std() + 1e-6)
    ys, xs = np.where(mask)
    xn = (np.arange(W)[None, :] - xs.min()) / max(1, xs.max() - xs.min()); yn = (np.arange(H)[:, None] - ys.min()) / max(1, ys.max() - ys.min())
    pos = 0.32 - 0.42 * xn - 0.30 * yn
    v = 0.40 + 0.45 * lit + 0.12 * body + pos + noise * 0.5 * blob
    if extra is not None: v = v + extra
    v = np.clip(v, 0, 0.999)
    idx = np.clip((((1 - v) * (len(levels) - 1)) + 0.5).astype(int), 0, len(levels) - 1)
    img = np.zeros((H, W, 4), np.uint8)
    for i, c in enumerate(levels):
        k = mask & (idx == i)
        img[k, :3] = c; img[k, 3] = 255
    # 왼쪽 위 가장자리 1px 밝은 테, 오른쪽 아래 1px 어두운 테
    inner = mask & ~ndi.binary_erosion(mask)
    ero = ndi.binary_erosion(mask)
    rim = ero & ~ndi.binary_erosion(ero)
    tl = rim & (np.roll(~mask, 1, 0) | np.roll(~mask, 1, 1) | np.roll(~ero, 1, 0) | np.roll(~ero, 1, 1))
    br = rim & (np.roll(~ero, -1, 0) | np.roll(~ero, -1, 1)) & ~tl
    img[tl, :3] = levels[0]; img[br, :3] = levels[-2]
    return img

def outline(img, mask, col=OUT):
    edge = mask & ~ndi.binary_erosion(mask)
    img[edge, :3] = col; img[edge, 3] = 255
    return img

def waterline(img, mask, rows):
    """아래쪽 rows 줄은 젖은 색, 맨 아래 바깥은 거품"""
    H, W = mask.shape
    ys = np.where(mask.any(1))[0]; bot = ys.max()
    for y in range(bot - rows + 1, bot + 1):
        m = mask[y]
        k = 0 if y < bot - 1 else 1
        sel = m & (img[y, :, :3].sum(1) > sum(OUT))
        img[y, sel, :3] = WET[k]
    # 거품: 바닥 테두리 바로 아래/옆 1px 들쭉날쭉
    foam = ndi.binary_dilation(mask, np.ones((3, 3), bool)) & ~mask
    yy = np.arange(H)[:, None] * np.ones((1, W))
    foam &= yy >= bot - 1
    foam &= rng.rand(H, W) > 0.25
    img[foam, :3] = FOAM; img[foam, 3] = 255
    return img

def grid(w, h):
    yy, xx = np.mgrid[0:h, 0:w]
    return xx.astype(float), yy.astype(float)

def save(img, name):
    Image.fromarray(img, 'RGBA').save(name)

# ---------------- 1. 숫돌바위: 옆으로 누운 주상절리 (가로 판이 켜켜이) 3x2칸 ----------------
def sutdol():
    W, H = 96, 64
    x, y = grid(W, H)
    top = 14 + 4 * np.sin(x / 13.0) + 2 * np.sin(x / 5.0 + 1)
    left = 6 + 0.12 * (H - y); right = W - 6 - 0.10 * (H - y)
    mask = (y > top) & (x > left) & (x < right) & (y < H - 6)
    # 가로 판 줄무늬: 5px마다 어두운 줄, 판마다 끝이 조금씩 들쭉
    extra = np.zeros((H, W))
    band = ((y - top) % 7 < 1.2)
    extra[band] -= 0.55
    extra[((y - top) % 7 >= 1.2) & ((y - top) % 7 < 2.4)] += 0.25
    # 세로 틈 몇 개
    for cx in (28, 51, 74):
        extra[(np.abs(x - cx - 2 * np.sin(y / 6)) < 0.8) & (y > top + 2)] -= 0.4
    img = shade(mask, extra=extra, seed=1)
    img = outline(img, mask)
    return waterline(img, mask, 5)

# ---------------- 2. 부채바위: 아래는 좁고 위로 펼쳐진 부채, 세로 골이 방사형 4x4칸 ----------------
def buchae():
    W, H = 128, 128
    x, y = grid(W, H)
    cx, base = 64, 122
    ang = np.arctan2(x - cx, base - y)          # 0 = 위
    rad = np.hypot(x - cx, base - y)
    edge = 104 + 6 * np.cos(ang * 9) + 4 * np.sin(ang * 3.3)
    mask = (np.abs(ang) < 0.78) & (rad < edge) & (rad > 4)
    mask |= (np.abs(x - cx) < 16 + (base - y) * 0.15) & (y > 96) & (y < base)   # 받침
    mask &= y < base
    extra = np.zeros((H, W))
    groove = np.abs(((ang + 0.78) / (1.56 / 9)) % 1 - 0.5) < 0.09    # 부채 살
    extra[groove & (rad > 24)] -= 0.6
    extra[(np.abs(((ang + 0.78) / (1.56 / 9)) % 1 - 0.38) < 0.08) & (rad > 24)] += 0.3
    img = shade(mask, extra=extra, seed=2)
    img = outline(img, mask)
    return waterline(img, mask, 7)

# ---------------- 3. 해녀바위: 낮고 평평한 윗면 (해녀가 쉬던 곳) 3x1.5칸 ----------------
def haenyeo():
    W, H = 96, 48
    x, y = grid(W, H)
    top = 18 + 1.5 * np.sin(x / 9.0)
    sides = np.minimum(x - 4, W - 4 - x)
    mask = (y > top) & (sides > (y - top) * -0.2 + 2 - 0.25 * (y - top)) & (y < H - 6)
    mask &= sides > 6 - (y - top) * 0.6
    extra = np.zeros((H, W))
    flat = (y > top) & (y < top + 5)
    extra[flat] += 0.35                       # 밝은 평평한 윗면
    extra[(y >= top + 5) & (y < top + 6.2)] -= 0.5   # 윗면과 옆면 경계
    img = shade(mask, extra=extra, seed=3)
    img = outline(img, mask)
    return waterline(img, mask, 6)

# ---------------- 4. 춧발바위: 곶처럼 옆으로 툭 튀어나온 바위 (오른쪽으로) 3x2.5칸 ----------------
def chutbal():
    W, H = 96, 80
    x, y = grid(W, H)
    # 왼쪽이 절벽에 붙은 굵은 몸통, 오른쪽으로 갈수록 낮고 뾰족해짐
    t = x / W
    topy = 10 + 40 * t ** 1.6 + 3 * np.sin(x / 7)
    mask = (y > topy) & (x > 2) & (x < W - 4 + 0 * y) & (y < H - 6)
    mask &= (x < 88 - 0.25 * (H - 6 - y)) | (y > H - 16)
    extra = np.zeros((H, W))
    # 비스듬한 층리
    extra[((y + x * 0.35) % 9) < 1.2] -= 0.45
    img = shade(mask, extra=extra, seed=4)
    img = outline(img, mask)
    return waterline(img, mask, 6)

# ---------------- 5. 얼굴바위: 투구 쓴 사람의 옆얼굴 (오른쪽을 봄) 3x4칸 ----------------
def eolgul():
    W, H = 96, 128
    x, y = grid(W, H)
    # 얼굴 앞선(오른쪽 윤곽): 이마-눈썹-코-입-턱
    prof = np.interp(y, [8, 20, 40, 48, 56, 68, 76, 84, 92, 104, 122],
                        [62, 70, 72, 64, 79, 71, 72, 66, 68, 74, 80])
    back = np.interp(y, [8, 30, 70, 122], [26, 12, 14, 8])
    helmet_top = 6 + 0.012 * (x - 46) ** 2
    mask = (x < prof) & (x > back) & (y > helmet_top) & (y < 122)
    extra = np.zeros((H, W))
    # 투구 테두리 (이마 위 가로선)
    extra[(np.abs(y - 30 - 0.05 * (x - 40)) < 1.3) & mask] -= 0.6
    # 눈 (움푹)
    extra[(np.abs(x - 60) < 4) & (np.abs(y - 46) < 2.5)] -= 0.8
    # 입 꼬리
    extra[(np.abs(x - 66) < 5) & (np.abs(y - 79) < 1.0)] -= 0.7
    # 볼 아래 그늘
    extra[(x > 40) & (x < 58) & (y > 84) & (y < 96)] -= 0.25
    img = shade(mask, extra=extra, seed=5)
    img = outline(img, mask)
    return waterline(img, mask, 7)

# ---------------- 6. 사철나무: 절벽 틈에서 비스듬히 자란 늘푸른 나무 2.5x2.5칸 ----------------
def sacheol():
    W, H = 80, 80
    x, y = grid(W, H)
    img = np.zeros((H, W, 4), np.uint8)
    # 줄기: 왼쪽 아래 절벽 틈에서 오른쪽 위로 휘어 올라감
    trunk = np.zeros((H, W), bool)
    for t in np.linspace(0, 1, 120):
        cx = 18 + 26 * t + 6 * np.sin(t * 3.4); cy = 74 - 40 * t
        rr = 4.2 - 2.2 * t
        trunk |= (x - cx) ** 2 + (y - cy) ** 2 < rr ** 2
    tr = shade(trunk, levels=[(140, 104, 74), (116, 84, 58), (92, 66, 46), (70, 50, 36)], noise=0.1, seed=6)
    tr = outline(tr, trunk, (36, 26, 20))
    # 잎 덩어리 3개 (윤기 나는 짙은 초록)
    leaves = np.zeros((H, W), bool)
    for cx, cy, r in ((46, 26, 17), (28, 36, 13), (60, 40, 12), (44, 12, 9)):
        n = ndi.gaussian_filter(np.random.RandomState(cx).randn(H, W), 2.2) * 9
        leaves |= ((x - cx) ** 2 + (y - cy) ** 2) < (r + n) ** 2
    lv = shade(leaves, levels=[(126, 160, 70), (92, 132, 56), (66, 108, 50), (48, 86, 44), (34, 64, 36), (24, 46, 30)], noise=0.32, seed=7)
    # 잎 사이 작은 반짝임 (윤기)
    spark = leaves & (np.random.RandomState(9).rand(H, W) > 0.965) & (y < 40)
    lv[spark, :3] = (170, 196, 104)
    lv = outline(lv, leaves, (18, 34, 22))
    img[trunk] = tr[trunk]
    img[leaves] = lv[leaves]
    return img

if __name__ == '__main__':
    import os
    os.makedirs('out', exist_ok=True)
    arts = {'숫돌바위': sutdol(), '부채바위': buchae(), '해녀바위': haenyeo(), '춧발바위': chutbal(), '얼굴바위': eolgul(), '사철나무': sacheol()}
    for k, v in arts.items(): save(v, 'out/%s.png' % k)
    # 미리보기: 바다/절벽 배경 위 2배
    from PIL import ImageDraw, ImageFont
    f = ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-DemiLight.ttc', 16)
    S = 3; pad = 20
    Wt = sum(v.shape[1] * S + pad for v in arts.values()) + pad
    Ht = max(v.shape[0] for v in arts.values()) * S + 60
    sheet = Image.new('RGBA', (Wt, Ht), (20, 47, 70, 255)); d = ImageDraw.Draw(sheet); X = pad
    for k, v in arts.items():
        im = Image.fromarray(v, 'RGBA'); im = im.resize((im.width * S, im.height * S), Image.NEAREST)
        sheet.alpha_composite(im, (X, Ht - 20 - im.height)); d.text((X, 6), k, fill='white', font=f); X += im.width + pad
    sheet.save('preview.png')
