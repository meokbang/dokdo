"""기존 섬(MainGameScene) 북쪽 확장: 하윤 스케치를 칸 단위로 읽은 sketch_grid.json -> 타일/충돌/장소 데이터
level: 0 바다, 3 땅(걷기), 4 바위(못 걷기), 5 꼭대기(걷기, 등반으로만 도착), S = 계단 통로"""
import json, random, math
import numpy as np
from scipy import ndimage as ndi
from PIL import Image

ST = np.ones((3, 3), bool)
sg = json.load(open('/home/claude/ext/sketch_grid.json'))
X0, Y0 = -100, 58
W, H = 113, 115           # x -100..12, y 58..172
raw = np.full((H, W), 'void', object)
SHIFT = 5
for k, v in sg['g'].items():
    x, y = map(int, k.split(',')); x += SHIFT
    if X0 <= x < X0 + W and Y0 <= y < Y0 + H:
        raw[y - Y0][x - X0] = v
def wx(i): return i + X0
def wy(j): return j + Y0
yy, xx = np.mgrid[0:H, 0:W]
WX, WY = xx + X0, yy + Y0

# 7번(서쪽 가로 등반 줄) 제외
cut7 = (WX <= -52 + SHIFT) & (WY >= 78) & (WY <= 96)
raw[cut7] = 'void'

summit_zone = (WY >= 146) & (WX >= -57 + SHIFT) & (WX <= -14 + SHIFT)
level = np.zeros((H, W), int)
is_rock = np.isin(raw, ['rock', 'climb'])
is_ground = np.isin(raw, ['green', 'slope'])
is_stair = raw == 'stair'
is_climb = raw == 'climb'
level[is_rock] = 4
level[is_ground] = 3
level[summit_zone & np.isin(raw, ['blue', 'beach', 'stair', 'rock', 'climb'])] = 5
level[summit_zone & is_climb] = 4
S = is_stair & ~summit_zone

# 작은 잡티 제거
lab, n = ndi.label(level > 0)
for i in range(1, n + 1):
    if (lab == i).sum() < 8: level[lab == i] = 0
lab, n = ndi.label(S)
for i in range(1, n + 1):
    if (lab == i).sum() < 6: S[lab == i] = False
# 마을 바로 위(y58~60)는 바위 면이 내려올 자리 -> 바다
low = (WY <= 60) & (level == 4) & False
level[low] = 0
# 땅/바위 다듬기
rock = clean = None
def clean_mask(m, it=1):
    return ndi.binary_closing(ndi.binary_opening(m, ST, iterations=it), ST, iterations=it)
g = clean_mask(level == 3) | ((level == 3) & S)
r = clean_mask(level == 4) & ~g & ~S
s5 = clean_mask(level == 5)
level[:] = 0
level[r] = 4; level[g] = 3; level[s5] = 5
S &= ~(level == 5)
# 마을과 맞닿는 맨 아랫줄(y58)까지 바위를 내림
for i in range(W):
    if level[1][i] == 4 and not S[0][i]: level[0][i] = 4

M3 = (level >= 3) | S
M4 = level >= 4
M5 = level >= 5

face = np.zeros((H, W), int); face_row = np.zeros((H, W), int); face_depth = np.zeros((H, W), int)
def add_faces(M, lv, depth):
    for x in range(W):
        for y in range(H - 1, 0, -1):
            if M[y][x] and not M[y - 1][x]:
                d_ = depth if (lv != 4 or level[y - 1][x] <= 0) else 2
                for k in range(1, d_ + 1):
                    yy_ = y - k
                    if yy_ < 0 or M[yy_][x]: break
                    if face[yy_][x] < lv:
                        face[yy_][x] = lv; face_row[yy_][x] = k; face_depth[yy_][x] = d_
add_faces(M3, 3, 3)
add_faces(M4, 4, 3)
add_faces(M5, 5, 2)
climb_cells = is_climb
for y in range(H):
    for x in range(W):
        if S[y][x] and face[y][x]:
            below_climb = any(0 <= y + k < H and climb_cells[y + k][x - dx] for k in range(1, 5) for dx in (-2, -1, 0, 1, 2) if 0 <= x - dx < W)
            if not below_climb:
                face[y][x] = 0; face_row[y][x] = 0

# 걷기: 3 땅, 5 꼭대기, 13 = 계단(마을(2)과 땅(3) 연결)
walk = np.full((H, W), -9, int)
walk[(level == 3) & (face == 0)] = 3
walk[S & (face == 0)] = 13
walk[(level == 5) & (face == 0)] = 5
def connected(a, b):
    if a == b: return True
    pair = {a, b}
    return pair <= {2, 3, 13}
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
        # 맨 아래(y=58) 줄의 남쪽 경계는 기존 마을 벽이 맡음 -> 만들지 않음

# 계단 통로 아래쪽 입구 (기존 마을과 닿는 칸)
entrance = [wx(x) for x in range(W) if walk[0][x] == 13]

# 길 (땅 위 흙길): 연두(언덕길) 칸 + 갈림길에서 능선 서쪽 끝까지, 북동 계단까지
path = np.isin(raw, ['slope']) & (walk == 3)
def line(a, b):
    (x0, y0), (x1, y1) = a, b
    n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
    for t in np.linspace(0, 1, n):
        x = x0 + (x1 - x0) * t; y = y0 + (y1 - y0) * t
        for dx in (0, 1):
            for dy in (0, 1):
                i, j = int(x - X0 + dx - 0.5), int(y - Y0 + dy - 0.5)
                if 0 <= i < W and 0 <= j < H and walk[j][i] == 3: path[j][i] = True
for a, b in [((-42, 104), (-42, 110)), ((-42, 110), (-55, 110)), ((-55, 110), (-75, 111)), ((-75, 111), (-88, 109)),
             ((-42, 108), (-36, 112))]:
    line((a[0] + SHIFT, a[1]), (b[0] + SHIFT, b[1]))

# 장소 표시
def find(cls_mask, x, y):
    best = None
    for j in range(H):
        for i in range(W):
            if cls_mask[j][i]:
                d = (wx(i) + .5 - x) ** 2 + (wy(j) + .5 - y) ** 2
                if best is None or d < best[0]: best = (d, wx(i) + .5, wy(j) + .5)
    return [best[1], best[2]]
B = SHIFT
markers = {
    '등반_8_아래(시작)': find(walk == 13, -42 + B, 69),
    '등반_8_위(도착)': find(walk == 13, -42 + B, 79),
    '갈림길_2': find(walk == 3, -42 + B, 107),
    '능선_3_언덕길': find(walk == 3, -60 + B, 112),
    '능선_4_서쪽끝_등반': find(walk == 3, -90 + B, 109),
    '등반_5_아래(시작)': find(walk == 13, -30 + B, 117),
    '등반_5_위(도착)': find(walk == 5, -28 + B, 148),
    '꼭대기_6_동굴입구_왼쪽': find(walk == 5, -48 + B, 149),
    '꼭대기_6_동굴입구_오른쪽': find(walk == 5, -28 + B, 151),
}
json.dump(dict(W=W, H=H, OX=X0, OY=Y0, level=level.tolist(), S=S.astype(int).tolist(), face=face.tolist(),
               face_row=face_row.tolist(), face_depth=face_depth.tolist(), walk=walk.tolist(), segs=segs,
               path=path.astype(int).tolist(), markers=markers, entrance=entrance),
          open('/home/claude/ext/ext.json', 'w'), ensure_ascii=False)
print('입구 x', entrance, '선분', len(segs), '걷기칸', int((walk > 0).sum()))
lab, n = ndi.label(walk > 0, structure=[[0,1,0],[1,1,1],[0,1,0]])
sizes = sorted([(int((lab == i).sum()), i) for i in range(1, n + 1)], reverse=True)
print('걷기 덩어리', [(s, (int(np.argwhere(lab == i)[0][1] + X0), int(np.argwhere(lab == i)[0][0] + Y0))) for s, i in sizes[:8]])
