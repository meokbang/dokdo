"""독도 바위 5개 + 사철나무 — 탑뷰(3/4 시점) 도트 그림, 32px = 1칸
바닥 모양(위에서 본 모양) + 높이 지도 → 위에서 비스듬히 본 그림으로 세움.
북쪽(위) 칸부터 그려서 남쪽 칸이 앞을 가림. 빛은 왼쪽 위."""
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

OUT = (24, 22, 27)
TOP = [(150, 143, 146), (132, 125, 130), (116, 109, 115), (100, 94, 101)]          # 윗면 (밝음)
FACE = [(108, 101, 107), (92, 86, 92), (76, 70, 77), (61, 56, 63), (47, 43, 51)]   # 옆면 (어두움)
WET = (44, 50, 60)
FOAM = (196, 222, 214)

def build(foot, hmap, top_pat=None, face_pat=None, seed=0, wet_rows=3, foam=True):
    """foot: 바닥 bool (H x W, 그림 좌표), hmap: 각 바닥 칸의 높이(px)"""
    H, W = foot.shape
    r = np.random.RandomState(seed)
    blob = ndi.gaussian_filter(r.randn(H, W), 1.4); blob /= blob.std() + 1e-6
    # 윗면 빛: 높이 지도의 기울기 (왼쪽 위가 밝음)
    hs = ndi.gaussian_filter(np.where(foot, hmap, 0).astype(float), 1.5)
    gy, gx = np.gradient(hs)
    lit = (-gx - gy * 0.8) * 0.35
    img = np.zeros((H, W, 4), np.uint8)
    kind = np.zeros((H, W), np.int8)        # 1 윗면, 2 옆면
    depth = np.zeros((H, W))                # 옆면에서 윗면 가장자리부터 거리
    top_src = np.zeros((H, W, 2), int)      # 윗면 픽셀이 어느 바닥 칸에서 왔나
    for y in range(H):
        for x in range(W):
            if not foot[y, x]: continue
            h = int(round(hmap[y, x]))
            for k in range(h, 0, -1):       # 옆면 (아래에서 위로)
                yy = y - k + 1
                if yy < 0: continue
                if kind[yy, x] == 1 and k > 0 and False: pass
                kind[yy, x] = 2; depth[yy, x] = (h - k) / max(1, h); top_src[yy, x] = (y, x)
            yt = y - h
            if 0 <= yt < H:
                kind[yt, x] = 1; top_src[yt, x] = (y, x)
    solid = kind > 0
    for y in range(H):
        for x in range(W):
            if kind[y, x] == 1:
                gy0, gx0 = top_src[y, x]
                v = 0.45 + lit[gy0, gx0] + 0.22 * blob[y, x]
                if top_pat is not None: v += top_pat[gy0, gx0]
                i = int(np.clip((1 - np.clip(v, 0, 1)) * (len(TOP) - 1) + 0.5, 0, len(TOP) - 1))
                img[y, x, :3] = TOP[i]; img[y, x, 3] = 255
            elif kind[y, x] == 2 and top_src[y, x][0] + 1 < H and foot[top_src[y, x][0] + 1, x]:
                # 남쪽에 땅이 이어지는데 보이는 옆면 = 완만한 비탈 → 윗면 색
                gy0, gx0 = top_src[y, x]
                v = 0.30 + lit[gy0, gx0] + 0.22 * blob[y, x]
                i = int(np.clip((1 - np.clip(v, 0, 1)) * (len(TOP) - 1) + 0.5, 0, len(TOP) - 1))
                img[y, x, :3] = TOP[i]; img[y, x, 3] = 255; kind[y, x] = 1
            elif kind[y, x] == 2:
                gy0, gx0 = top_src[y, x]
                v = 0.72 - 0.30 * depth[y, x] + 0.16 * blob[y, x] - 0.25 * (x / W)
                if face_pat is not None: v += face_pat[y, x]
                i = int(np.clip((1 - np.clip(v, 0, 1)) * (len(FACE) - 1) + 0.5, 0, len(FACE) - 1))
                img[y, x, :3] = FACE[i]; img[y, x, 3] = 255
    # 윗면과 옆면 경계: 윗면 쪽 1px 밝게 (모서리 빛)
    edge_top = (kind == 1) & np.roll(kind == 2, -1, 0)
    img[edge_top, :3] = TOP[0]
    # 물에 닿는 아래쪽 젖은 띠
    if wet_rows:
        bot = foot & ~np.roll(foot, -1, 0)
        wet = np.zeros((H, W), bool)
        for k in range(wet_rows):
            wet |= np.roll(bot, -k, 0)
        wet &= kind == 2
        img[wet, :3] = WET
    # 바깥 테두리
    e = solid & ~ndi.binary_erosion(solid)
    img[e, :3] = OUT; img[e, 3] = 255
    # 거품: 바닥 둘레 바깥 1px (남쪽·옆), 들쭉날쭉
    if foam:
        ring = ndi.binary_dilation(foot, np.ones((3, 3), bool)) & ~solid
        ring &= np.random.RandomState(seed + 9).rand(H, W) > 0.3
        img[ring, :3] = FOAM; img[ring, 3] = 255
    return img

def grid(w, h):
    yy, xx = np.mgrid[0:h, 0:w]; return xx.astype(float), yy.astype(float)

def wobble(x, y, s, a, seed):
    n = ndi.gaussian_filter(np.random.RandomState(seed).randn(*x.shape), s); return n / (n.std() + 1e-6) * a

# 1. 숫돌바위 — 낮고 길쭉한 덩어리, 옆으로 누운 기둥(주상절리)이라 옆면에 가로 줄, 윗면엔 기둥 끝 줄무늬
def sutdol():
    W, H = 96, 72
    x, y = grid(W, H)
    foot = ((x - 48) / 40) ** 2 + ((y - 54) / 12) ** 2 + wobble(x, y, 3, 0.08, 1) < 1
    hmap = np.where(foot, 20 + 3 * np.sin(x / 9), 0)
    face_pat = np.where((y.astype(int) % 5) == 0, -0.45, 0.0)            # 가로 판 줄
    top_pat = np.where((x.astype(int) % 7) == 0, -0.35, 0.0)             # 윗면 판 끝
    return build(foot, hmap, top_pat, face_pat, seed=1)

# 2. 부채바위 — 위에서 보면 얇게 휜 벽, 앞에서 보면 높이 펼친 부채 (높음)
def buchae():
    W, H = 128, 136
    x, y = grid(W, H)
    cx = 64
    arc = 118 - 0.010 * (x - cx) ** 2                                    # 남쪽으로 볼록한 얇은 호
    foot = (np.abs(y - arc) < 6 + 0.04 * np.abs(x - cx)) & (np.abs(x - cx) < 54)
    # 가운데가 가장 높고 양끝은 낮게 → 부채꼴 실루엣
    hmap = np.where(foot, 96 - 0.022 * (x - cx) ** 2 + 6 * np.cos((x - cx) / 6.0), 0)
    ang = np.arctan2(x - cx, 132 - y)
    face_pat = np.where(np.abs(((ang + 1.2) / 0.16) % 1 - 0.5) < 0.12, -0.5, 0.0)   # 부채 살
    return build(foot, hmap, None, face_pat, seed=2)

# 3. 해녀바위 — 넓고 평평한 윗면, 아주 낮음
def haenyeo():
    W, H = 104, 60
    x, y = grid(W, H)
    foot = ((x - 52) / 44) ** 2 + ((y - 36) / 16) ** 2 + wobble(x, y, 3, 0.07, 3) < 1
    hmap = np.where(foot, 9, 0)
    top_pat = 0.12 + wobble(x, y, 4, 0.08, 4)                            # 평평하고 고른 윗면
    return build(foot, hmap, top_pat, None, seed=3, wet_rows=3)

# 4. 춧발바위 — 곶처럼 오른쪽으로 길게 튀어나옴, 끝으로 갈수록 낮아짐
def chutbal():
    W, H = 72, 104
    x, y = grid(W, H)
    t = np.clip((y - 20) / 76, 0, 1)                 # 0 = 북쪽(절벽 쪽), 1 = 남쪽 끝(곶 끝)
    half = 22 * (1 - t) ** 0.7 + 3
    foot = (np.abs(x - 36 - 5 * np.sin(t * 3)) < half + wobble(x, y, 3, 1.5, 5)) & (y > 20) & (y < 98)
    hmap = np.where(foot, np.where(t < 0.72, 26.0, 26.0 - (t - 0.72) / 0.28 * 20), 0)
    face_pat = np.where(((y + x * 0.4).astype(int) % 8) == 0, -0.35, 0.0)
    return build(foot, hmap, None, face_pat, seed=4)

# 5. 얼굴바위 — 높은 바위 기둥, 남쪽 면에 얼굴(눈썹·눈·코·입), 윗면은 투구처럼 둥글게
def eolgul():
    W, H = 96, 140
    x, y = grid(W, H)
    foot = ((x - 48) / 30) ** 2 + ((y - 118) / 14) ** 2 + wobble(x, y, 3, 0.06, 6) < 1
    dome = 1 - ((x - 48) / 30) ** 2 - ((y - 118) / 14) ** 2
    hmap = np.where(foot, 88 + 3 * (dome > 0.5), 0)
    fp = np.zeros((H, W))
    def rect(x0, x1, y0, y1, v): fp[(x >= x0) & (x < x1) & (y >= y0) & (y < y1)] += v
    rect(26, 70, 46, 49, -0.55)                     # 투구 테두리
    rect(32, 42, 58, 62, -0.6); rect(54, 64, 58, 62, -0.6)    # 눈썹 아래 그늘(눈)
    rect(29, 45, 54, 56, 0.35); rect(51, 67, 54, 56, 0.35)    # 눈썹 (튀어나와 밝음)
    rect(45, 51, 60, 78, 0.4); rect(51, 53, 64, 80, -0.5)     # 코 (밝은 콧등 + 오른쪽 그늘)
    rect(43, 55, 80, 82, -0.6)                       # 코 밑 그늘
    rect(38, 60, 88, 91, -0.65)                      # 입
    rect(40, 58, 98, 101, -0.3)                      # 턱 아래
    return build(foot, hmap, None, fp, seed=6)

# 6. 사철나무 — 위에서 본 둥근 잎 덩어리, 아래로 그림자, 절벽 틈에서 나온 줄기 끝만 보임
def sacheol():
    W, H = 80, 80
    x, y = grid(W, H)
    img = np.zeros((H, W, 4), np.uint8)
    # 줄기 (아래 절벽 쪽으로)
    trunk = (np.abs(x - 34 - (y - 50) * 0.35) < 3.2) & (y > 46) & (y < 76)
    img[trunk, :3] = (96, 70, 48); img[trunk, 3] = 255
    img[trunk & (x > 34 + (y - 50) * 0.35), :3] = (70, 50, 36)
    # 그림자 (잎 덩어리 아래 비스듬히)
    sh = ((x - 44) / 30) ** 2 + ((y - 50) / 15) ** 2 + wobble(x, y, 2.5, 0.1, 7) < 1
    img[sh & (img[..., 3] == 0), :] = (20, 20, 24, 110)
    # 잎 덩어리: 여러 개 둥근 송이를 위에서 본 모양
    leaves = np.zeros((H, W), bool); hm = np.zeros((H, W))
    for cx, cy, rr in ((40, 30, 20), (24, 38, 13), (58, 36, 14), (44, 16, 11), (30, 22, 10), (56, 22, 10)):
        d = 1 - ((x - cx) ** 2 + (y - cy) ** 2) / rr ** 2
        leaves |= d + wobble(x, y, 1.5, 0.12, cx) > 0
        hm = np.maximum(hm, np.clip(d, 0, 1))
    gy, gx = np.gradient(ndi.gaussian_filter(hm, 1.2))
    lit = 0.45 + (-gx - gy) * 6 + 0.25 * wobble(x, y, 1.0, 1, 8)
    LV = [(150, 186, 84), (112, 154, 62), (80, 126, 52), (56, 100, 46), (38, 74, 38), (26, 52, 32)]
    idx = np.clip(((1 - np.clip(lit, 0, 1)) * (len(LV) - 1) + 0.5).astype(int), 0, len(LV) - 1)
    for i, c in enumerate(LV):
        k = leaves & (idx == i); img[k, :3] = c; img[k, 3] = 255
    spark = leaves & (np.random.RandomState(11).rand(H, W) > 0.97) & (lit > 0.5)
    img[spark, :3] = (186, 210, 120)
    e = leaves & ~ndi.binary_erosion(leaves)
    img[e, :3] = (16, 32, 22); img[e, 3] = 255
    return img

if __name__ == '__main__':
    import os
    os.makedirs('out_top', exist_ok=True)
    arts = {'숫돌바위': sutdol(), '부채바위': buchae(), '해녀바위': haenyeo(), '춧발바위': chutbal(), '얼굴바위': eolgul(), '사철나무': sacheol()}
    for k, v in arts.items(): Image.fromarray(v, 'RGBA').save('out_top/%s.png' % k)
    from PIL import ImageDraw, ImageFont
    f = ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-DemiLight.ttc', 16)
    S = 3; pad = 20
    Wt = sum(v.shape[1] * S + pad for v in arts.values()) + pad
    Ht = max(v.shape[0] for v in arts.values()) * S + 50
    sheet = Image.new('RGBA', (Wt, Ht), (20, 47, 70, 255)); d = ImageDraw.Draw(sheet); X = pad
    for k, v in arts.items():
        im = Image.fromarray(v, 'RGBA'); im = im.resize((im.width * S, im.height * S), Image.NEAREST)
        sheet.alpha_composite(im, (X, Ht - 10 - im.height)); d.text((X, 6), k, fill='white', font=f); X += im.width + pad
    sheet.save('preview_top.png')
