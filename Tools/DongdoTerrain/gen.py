"""동도 지형 생성기: 높이 격자 -> dongdo.json
level: 0 바다, 1 해변(몽돌), 2 아랫땅, 3 윗땅, -1 천장굴 물
rock: 잔디 위 작은 현무암 바위(못 지나감)"""
import json, math
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

W, H = 84, 72
OX, OY = -42, -36
ST = np.ones((3, 3), bool)

def poly_mask(pts, jitter=0.0, seed=1):
    cx = sum(p[0] for p in pts) / len(pts); cy = sum(p[1] for p in pts) / len(pts)
    dense = []
    for i in range(len(pts)):
        x0, y0 = pts[i]; x1, y1 = pts[(i + 1) % len(pts)]
        n = max(2, int(math.hypot(x1 - x0, y1 - y0) / 0.7))
        for k in range(n):
            t = k / n
            x = x0 + (x1 - x0) * t; y = y0 + (y1 - y0) * t
            if jitter:
                ang = math.atan2(y - cy, x - cx)
                r = (math.sin(ang * 3 + seed) * 0.5 + math.sin(ang * 7 + seed * 1.7) * 0.35 +
                     math.sin(ang * 13 + seed * 0.3) * 0.25 + math.sin(ang * 23 + seed) * 0.15)
                dx, dy = x - cx, y - cy; L = math.hypot(dx, dy) or 1
                x += dx / L * r * jitter; y += dy / L * r * jitter
            dense.append((x * 4, (H - y) * 4))
    im = Image.new('L', (W * 4, H * 4), 0)
    ImageDraw.Draw(im).polygon(dense, fill=255)
    return np.flipud(np.array(im.resize((W, H), Image.BOX)) > 127)

def ellipse_mask(cx, cy, rx, ry):
    yy, xx = np.mgrid[0:H, 0:W]
    return ((xx + 0.5 - cx) / rx) ** 2 + ((yy + 0.5 - cy) / ry) ** 2 <= 1.0

def clean(m, it=1):
    return ndi.binary_closing(ndi.binary_opening(m, ST, iterations=it), ST, iterations=it)

# ---------------- 구역 (크기가 정해진 곳) ----------------
def rect(x0, y0, x1, y1):
    m = np.zeros((H, W), bool); m[y0:y1 + 1, x0:x1 + 1] = True; return m
R_village = rect(11, 31, 36, 57)      # 마을 26x27
R_plaza   = rect(20, 15, 33, 21) | rect(19, 15, 28, 30)   # 퍼즐 앞 광장 + 마을/해변 연결
R_puzzle  = rect(34, 15, 58, 21)      # 바위밀기·쥐 퍼즐 25x7
R_east    = rect(59, 15, 68, 21)      # 전차바위 + 암벽 타기 입구
ZONES = R_village | R_plaza | R_puzzle | R_east

# ---------------- 모양 ----------------
land = poly_mask([(13,24),(10,30),(9,37),(8,44),(10,50),(14,56),(19,60),(27,62),(35,61),(41,64),(49,63),(56,64),
                  (62,61),(67,57),(70,51),(72,45),(71,39),(73,33),(71,27),(71,21),(69,15),(62,13),(54,13),(46,13),
                  (38,13),(31,12),(26,12),(22,14),(18,17),(15,20)], jitter=2.0, seed=3)
land |= ZONES
# 퍼즐 남쪽은 곧은 바다 절벽 (조금만 흔들림)
for x in range(34, 69):
    cut = 15 - (1 if (x * 7) % 5 == 0 else 0)
    land[:cut, x] = False
land = clean(land, 1) | ZONES
islets = np.zeros((H, W), bool)
for (cx, cy, rx, ry) in [(76, 40, 1.6, 1.4), (77, 34, 1.2, 1.1), (50, 8.5, 1.6, 1.2), (5, 40, 1.3, 1.2), (60, 67, 1.4, 1.1), (75, 18, 1.2, 1.0)]:
    islets |= ellipse_mask(cx, cy, rx, ry)
islets &= ~ndi.binary_dilation(land, ST, iterations=2)
beach = poly_mask([(4,13),(5,20),(9,24),(13,21),(17,15),(25,12),(27,7),(19,3),(9,3),(5,7)], jitter=1.0, seed=5)
high = poly_mask([(37,57),(40,62),(48,63),(56,63),(62,60),(67,56),(70,50),(71,42),(72,33),(70,26),(62,25.5),
                  (29,25.5),(28.5,30),(37,30.5)], jitter=0.0, seed=9)
crater = ellipse_mask(56, 45, 6.5, 5.0)

high = high & land & ~R_village & ~R_plaza.__and__(rect(0, 0, W - 1, 24)) & ~rect(0, 0, W - 1, 24)
high = clean(high, 1) & ~R_village & ~R_plaza & ~rect(0, 0, W - 1, 24)
crater = clean(crater & ndi.binary_erosion(high, ST, iterations=3))
high &= ~crater
beach = clean(beach & ~land, 1)

level = np.zeros((H, W), int)
level[beach] = 1
level[land | islets] = 2
level[high] = 3
level[crater] = -1
L = (level == 2) & ~ZONES
thin = L & ~ndi.binary_opening(level == 2, ST, iterations=2) & ndi.binary_dilation(level == 3, ST, iterations=2)
level[thin] = 3
level[(level == 3) & ~ndi.binary_opening(level == 3, ST, iterations=1) & ~ndi.binary_dilation(crater, ST)] = 2

rock = np.zeros((H, W), bool)
for (cx, cy, rx, ry) in [(16, 25, 1.2, 0.9), (51, 33, 1.3, 1.0), (66, 33, 1.3, 1.0), (45, 56, 1.2, 0.9),
                         (66, 52, 1.0, 0.9), (40, 37, 1.1, 0.9), (9, 47, 1.0, 0.8)]:
    m = ellipse_mask(cx, cy, rx, ry)
    lv = level[int(cy)][int(cx)]
    if lv >= 2:
        rock |= m & ndi.binary_erosion(level == lv, ST, iterations=2)
rock &= ~ndi.binary_dilation(ZONES, ST, iterations=1)

M2 = level >= 2
M3 = level >= 3

# ---------------- 절벽 면 ----------------
face = np.zeros((H, W), int); face_row = np.zeros((H, W), int); face_depth = np.zeros((H, W), int)
def add_faces(M, lv, depth_fn):
    for x in range(W):
        for y in range(H - 1, 0, -1):
            if M[y][x] and not M[y - 1][x]:
                depth = depth_fn(level[y - 1][x])
                for k in range(1, depth + 1):
                    yy = y - k
                    if yy < 0 or M[yy][x]: break
                    if face[yy][x] < lv:
                        face[yy][x] = lv; face_row[yy][x] = k; face_depth[yy][x] = depth
add_faces(M2, 2, lambda below: 2 if below == 1 else 3)
add_faces(M3, 3, lambda below: 3)
rock_face = np.zeros((H, W), bool)
for x in range(W):
    for y in range(H - 1, 0, -1):
        if rock[y][x] and not rock[y - 1][x] and not face[y - 1][x]:
            rock_face[y - 1][x] = True

# ---------------- 계단 ----------------
stairs = []
def find_stair(M, lv, below_level, target_x):
    best = None
    for cx in range(2, W - 2):
        ys = []
        for x in (cx - 1, cx, cx + 1):
            yy = None
            for y in range(H - 1, 0, -1):
                if M[y][x] and not M[y - 1][x]: yy = y; break
            ys.append(yy)
        if None in ys or len(set(ys)) != 1: continue
        y = ys[0]
        if not all(face[y - 1][x] == lv for x in (cx - 1, cx, cx + 1)): continue
        if not all(level[y][x] == lv for x in (cx - 1, cx, cx + 1)): continue
        length = 0
        while face[y - 1 - length][cx] == lv: length += 1
        yb = y - 1 - length
        if not all(level[yb][x] == below_level and face[yb][x] == 0 and not rock[yb][x] for x in (cx - 1, cx, cx + 1)): continue
        if not all(level[yb - 1][x] == below_level for x in (cx - 1, cx, cx + 1)): continue
        score = abs(cx - target_x)
        if best is None or score < best[0]: best = (score, cx, y, length)
    assert best, ('계단 자리 없음', lv)
    stairs.append((best[1], best[2], best[3], lv))
find_stair(M2, 2, 1, 20)
find_stair(M3, 3, 2, 31)

# ---------------- 걷기 ----------------
walk = np.full((H, W), -9, int)
for y in range(H):
    for x in range(W):
        if face[y][x] or rock[y][x] or rock_face[y][x] or islets[y][x]: continue
        if level[y][x] >= 1: walk[y][x] = level[y][x]
for (cx, yt, length, lv) in stairs:
    for k in range(1, length + 1):
        for x in (cx - 1, cx, cx + 1): walk[yt - k][x] = 10 + lv
lab, n = ndi.label(walk > 0)
s0 = stairs[0]
main = lab[s0[1]][s0[0]]
walk[(lab != main) & (walk > 0)] = -9

def connected(a, b):
    if a == b: return True
    if a >= 10: return b in (a - 10, a - 11)
    if b >= 10: return a in (b - 10, b - 11)
    return False
segs = []
for y in range(H):
    for x in range(W):
        a = walk[y][x]
        if x + 1 < W:
            b = walk[y][x + 1]
            if (a > 0 or b > 0) and not connected(a, b): segs.append(((x + 1, y), (x + 1, y + 1)))
        if y + 1 < H:
            b = walk[y + 1][x]
            if (a > 0 or b > 0) and not connected(a, b): segs.append(((x, y + 1), (x + 1, y + 1)))

# ---------------- 길 ----------------
def path_mask(polylines, width=2.0):
    im = Image.new('L', (W * 4, H * 4), 0); d = ImageDraw.Draw(im)
    for pl in polylines:
        pts = [(x * 4, (H - y) * 4) for (x, y) in pl]
        d.line(pts, fill=255, width=int(width * 4))
        for p in pts:
            r = width * 2
            d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=255)
    return np.flipud(np.array(im.resize((W, H), Image.BOX)) > 110)

def manhattan(pts):
    out = [pts[0]]
    for (x, y) in pts[1:]:
        px, py = out[-1]; out.append((x, py)); out.append((x, y))
    return out
s1, s2 = stairs[0], stairs[1]
b1 = (s1[0] + 0.5, s1[1] + 0.5); b2 = (s2[0] + 0.5, s2[1] - s2[2] - 0.5); t2 = (s2[0] + 0.5, s2[1] + 0.5)
low_paths = path_mask([
    manhattan([b1, (b1[0], 19.5), (27.5, 19.5)]),                       # 해변 계단 -> 광장
    manhattan([(24.5, 19.5), (24.5, 33.5), (23.5, 44.5)]),               # 광장 -> 마을 큰길
    manhattan([(15.5, 44.5), (33.5, 44.5)]),                              # 마을 가로길
    manhattan([(b2[0], b2[1]), (b2[0], 19.5), (33.5, 18.5)]),            # 윗땅 계단 아래 -> 퍼즐 입구
], width=1.6)
low_paths &= ~R_puzzle
high_paths = path_mask([
    manhattan([t2, (t2[0], 27.5), (40.5, 28.5), (42.5, 36.5), (44.5, 51.5), (49.5, 58.5), (58.5, 58.5), (65.5, 52.5), (67.5, 45.5), (66.5, 36.5)]),
], width=1.6)
low_paths &= (walk == 2); high_paths &= (walk == 3)

def near_walk(x, y, lv):
    best = None
    for yy in range(H):
        for xx in range(W):
            if walk[yy][xx] == lv:
                dd = (xx + 0.5 - x) ** 2 + (yy + 0.5 - y) ** 2
                if best is None or dd < best[0]: best = (dd, xx + 0.5, yy + 0.5)
    return (best[1], best[2])
markers = {
    '장소_몽돌해변_강치': near_walk(12, 9, 1),
    '장소_나루터': near_walk(7, 17, 1),
    '구역_마을_가운데': (24.0, 44.5),
    '구역_퍼즐_왼쪽아래': (34.0, 15.0),
    '구역_퍼즐_오른쪽위': (59.0, 22.0),
    '장소_전차바위': (61.0, 18.5),
    '장소_암벽타기_입구': near_walk(66, 21, 2),
    '장소_천장굴': (56.5, 45.5),
    '장소_정상능선_사철나무': near_walk(46, 58, 3),
    '장소_한반도바위_전망': near_walk(56, 62, 3),
    '장소_독립문바위_전망': near_walk(70, 42, 3),
    '시작_위치': (b1[0], b1[1] - s1[2] - 1),
}
json.dump(dict(W=W, H=H, OX=OX, OY=OY, level=level.tolist(), face=face.tolist(), face_row=face_row.tolist(),
               face_depth=face_depth.tolist(), rock=rock.astype(int).tolist(), rock_face=rock_face.astype(int).tolist(),
               islets=islets.astype(int).tolist(), walk=walk.tolist(), stairs=stairs, segs=segs,
               low_paths=low_paths.astype(int).tolist(), high_paths=high_paths.astype(int).tolist(), markers=markers),
          open('/home/claude/gen/dongdo.json', 'w'), ensure_ascii=False)
print('stairs', stairs, 'segs', len(segs), 'walkable', int((walk > 0).sum()))
