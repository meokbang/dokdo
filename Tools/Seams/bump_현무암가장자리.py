# 현무암 가장자리 울퉁불퉁: 바위와 잔디·흙이 만나는 선을 따라 크고 작은 바위 돌기를 붙이고, 군데군데 오목하게 패이게 함
import numpy as np
from PIL import Image
from scipy import ndimage

GRASS, DIRT, ROCK, GRAVEL, SEA = 0, 1, 2, 3, 4

def labels(rgb, land):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    lab = np.full(rgb.shape[:2], ROCK)
    mx = rgb.max(2); mn = rgb.min(2); lum = (r * 3 + g * 6 + b) / 10
    lab[(lum > 95) & (lum < 210) & (mx - mn < 34)] = GRAVEL
    lab[(r - b > 35) & (r > g + 4) & (r > 110)] = DIRT
    lab[(g - b > 40) & (g > 80) & (g >= r - 4)] = GRASS
    # 작은 점(장식 무늬)은 주변 재질로
    for L in (GRASS, DIRT, GRAVEL):
        m = lab == L
        lab[m & ~ndimage.binary_opening(m, iterations=1)] = ROCK
    rk = lab == ROCK
    small = rk & ~ndimage.binary_opening(rk, iterations=2)
    lab[small] = GRASS
    lab[~land] = SEA
    return lab

def bump(img, land, seed=1, density=0.45, protect=None):
    """img: HxWx4 uint8, land: bool. protect: 건드리지 말 곳(bool)"""
    H, W = img.shape[:2]
    rgb = img[..., :3].astype(np.int32)
    out = rgb.copy()
    lab = labels(rgb, land)
    rock = lab == ROCK
    lblr, nr = ndimage.label(rock)
    sizes = ndimage.sum(np.ones_like(lblr), lblr, range(1, nr + 1))
    bigrock = np.isin(lblr, np.nonzero(sizes >= 300)[0] + 1)
    low = (lab == GRASS) | (lab == DIRT)
    coast = ndimage.binary_dilation(~land, iterations=8)
    ok = ~coast if protect is None else (~coast & ~protect)
    # 가장자리: 바위 쪽 테두리 (아래·옆·위에 잔디/흙)
    edge = bigrock & ndimage.binary_dilation(low, iterations=1) & ok
    # 바깥쪽 방향 = 바위 덩어리 흐림의 기울기 반대
    soft = ndimage.gaussian_filter(rock.astype(float), 3)
    gy, gx = np.gradient(soft)
    rng = np.random.default_rng(seed)
    ys, xs = np.nonzero(edge)
    order = rng.permutation(len(ys))
    taken = np.zeros((H, W), bool)
    newrock = np.zeros((H, W), bool); newlow = np.zeros((H, W), bool)
    shade = np.ones((H, W)); outline = np.zeros((H, W), bool)
    yy, xx = np.mgrid[-8:9, -8:9]
    for k in order:
        y, x = ys[k], xs[k]
        if taken[y, x] or rng.random() > density: continue
        n = np.array([-gy[y, x], -gx[y, x]]); ln = np.hypot(*n)
        if ln < 1e-4: continue
        n /= ln
        r = rng.choice([2, 3, 3, 4, 5, 6])
        y0, x0 = max(0, y - 8), max(0, x - 8); y1, x1 = min(H, y + 9), min(W, x + 9)
        sy, sx = yy[y0 - y + 8:y1 - y + 8, x0 - x + 8:x1 - x + 8], xx[y0 - y + 8:y1 - y + 8, x0 - x + 8:x1 - x + 8]
        if rng.random() < 0.8:
            # 돌기: 경계 밖으로 r*0.5 만큼 나온 타원
            cy, cx = n[0] * r * 0.45, n[1] * r * 0.45
            d = ((sy - cy) / (r * 0.85)) ** 2 + ((sx - cx) / r) ** 2
            m = (d <= 1.0)
            reg = (slice(y0, y1), slice(x0, x1))
            add = m & low[reg] & ok[reg]
            newrock[reg] |= add
            # 돌기 명암: 빛은 왼쪽 위에서
            lit = -(sy - cy) * 0.6 - (sx - cx) * 0.4
            sh = np.where(lit > r * 0.35, 1.22, np.where(lit < -r * 0.3, 0.78, 1.0))
            shade[reg] = np.where(m & (rock[reg] | add), np.minimum(shade[reg], 1.0) * sh, shade[reg])
        else:
            # 오목: 바위 안쪽으로 조금 패임 (잔디가 파고듦)
            cy, cx = -n[0] * r * 0.35, -n[1] * r * 0.35
            d = ((sy - cy) / (r * 0.7)) ** 2 + ((sx - cx) / (r * 0.9)) ** 2
            reg = (slice(y0, y1), slice(x0, x1))
            newlow[reg] |= (d <= 1.0) & rock[reg] & ok[reg]
        taken[max(0, y - r - 3):y + r + 4, max(0, x - r - 3):x + r + 4] = True

    new = lab.copy()
    new[newrock] = ROCK
    new[newlow & ~newrock] = GRASS
    # 새 칸 무늬: 같은 재질에서 32칸 단위로 가져옴
    src_rock = rock & ndimage.binary_erosion(rock, iterations=4)
    src_low = {L: (lab == L) & ndimage.binary_erosion(lab == L, iterations=4) for L in (GRASS, DIRT)}
    offs = sorted([(dy, dx) for dy in range(-3, 4) for dx in range(-3, 4) if (dy, dx) != (0, 0)], key=lambda o: o[0] ** 2 + o[1] ** 2)
    for (ys2, xs2), L in ((np.nonzero(newrock), ROCK), (np.nonzero(newlow & ~newrock), None)):
        for y, x in zip(ys2, xs2):
            if L == ROCK: src = src_rock
            else:
                # 패인 곳은 바로 옆 낮은 땅 재질(잔디/흙) 중 많은 쪽
                win = lab[max(0, y - 6):y + 7, max(0, x - 6):x + 7]
                Lw = DIRT if (win == DIRT).sum() > (win == GRASS).sum() else GRASS
                new[y, x] = Lw; src = src_low[Lw]
            for dy, dx in offs:
                y2, x2 = y + dy * 32, x + dx * 32
                if 0 <= y2 < H and 0 <= x2 < W and src[y2, x2]:
                    out[y, x] = rgb[y2, x2]; break
    changed = newrock | newlow
    out = np.clip(out * shade[..., None], 0, 255).astype(np.int32)
    # 윤곽·그림자 (바뀐 곳 주변만)
    zone = ndimage.binary_dilation(changed, iterations=2)
    rk = new == ROCK; lw = (new == GRASS) | (new == DIRT)
    nb = lambda m: np.roll(m, 1, 0) | np.roll(m, -1, 0) | np.roll(m, 1, 1) | np.roll(m, -1, 1)
    line = rk & nb(lw) & zone
    out[line] = [36, 32, 38]
    sh = lw & np.roll(rk, 1, 0) & zone; out[sh] = (out[sh] * 0.7).astype(np.int32)
    sh2 = lw & np.roll(rk, 2, 0) & ~sh & zone; out[sh2] = (out[sh2] * 0.86).astype(np.int32)
    # 가장자리 4px 은 원래대로
    out[:4] = rgb[:4]; out[-4:] = rgb[-4:]; out[:, :4] = rgb[:, :4]; out[:, -4:] = rgb[:, -4:]
    res = img.copy(); res[..., :3] = np.clip(out, 0, 255)
    return res, changed.sum()

if __name__ == '__main__':
    import sys
    src, landp, dst = sys.argv[1], sys.argv[2], sys.argv[3]
    img = np.asarray(Image.open(src).convert('RGBA')).copy()
    land = np.asarray(Image.open(landp).convert('RGBA'))[..., 3] > 0
    res, n = bump(img, land, seed=int(sys.argv[4]) if len(sys.argv) > 4 else 1)
    res[..., 3] = np.where(land, 255, 0)
    Image.fromarray(res).save(dst)
    print('bumped px', n)
