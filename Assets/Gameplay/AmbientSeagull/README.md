# 측면 환경 갈매기

기존 탑뷰 그림을 약간 위에서 측면을 바라보는 도트 그림으로 교체했습니다.

- `SeagullFlight.png`: 투명 배경 128×32, 32×32 프레임 4개. Point 필터, 32 PPU.
- 기존 스프라이트 GUID와 프레임 번호를 유지해 프리팹과 8 FPS 반복 애니메이션의 연결을 보존합니다.
- 화면 네 방향에서 진입하는 경로, 약 2초 통과를 기준으로 한 비행 속도와 무리 출현 확률은 기존과 같습니다.
- 비행 시간이 끝나도 화면 안에 있으면 계속 날고, 카메라 이동 후 날개 끝까지 화면 밖으로 나간 경우에만 정리합니다. 둥지에서 도망가는 갈매기와 등반을 마친 갈매기도 같은 기준을 사용합니다.
- 측면 그림을 360도 돌리지 않습니다. 진행 방향으로 좌우 반전하고 최대 22도 기울여 뒤집히지 않게 합니다.
- 둥지에 가까워지면 기울기가 줄어들고, 착지 후 수평인 상태로 날아온 방향을 바라봅니다.
- 화면에 들어온 둥지 방문, 접근 시 도주, 앉아 있는 동안 반짝임 숨기기를 유지합니다.
- `Assets/Resources/SideViewSeagull.prefab`은 원본 갈매기 프리팹의 변형입니다. 등반 연출에서도 같은 그림과 애니메이션을 사용합니다.

## 제작

내장 이미지 생성 도구로 승인된 측면 갈매기 미리보기를 투명한 3열×2행 그림으로 준비했습니다. Unity Texture2D API로 각 칸을 32픽셀에 맞추고 눈의 위치를 정렬했습니다. 첫 네 칸은 비행, 다섯째 칸은 오른쪽으로 앉은 모습입니다. 왼쪽은 좌우 반전을 사용합니다. 배경의 약한 잔여 알파를 제거하고 제한된 색상으로 정리했습니다.

최종 생성 프롬프트:

```text
Edit target: the supplied APPROVED seagull pixel-art preview. Convert it to a usable transparent sprite sheet. Preserve the EXACT approved gull designs, colors, chunky pixel clusters, side-view perspective and six existing poses. Remove ALL gray background and ALL text completely, genuine transparent alpha, no shadows or checkerboard painted in. Re-arrange into a clean THREE COLUMN by TWO ROW sheet with SIX equally sized square cells and transparent margins. Row 1: flight frame 1 wings fully up facing right; flight frame 2 wings half down facing right; flight frame 3 wings fully down facing right. Row 2: flight frame 4 wings half up facing right; resting facing right; resting facing left. All birds have the SAME head/body size, with head/body pivot precisely at the same relative position inside every cell. Wings may extend around that body center; no cropping of wing tips. This is not a redesign: the birds must look identical to the approved preview. Clean unfiltered blocky low-resolution pixel art, nearest-neighbor look, no antialiasing, no new detail, no lettering, no dividers, no numbers, no scenery or nesting material.
```

변경 전 원본과 스크립트는 작업 공간의 `.tmp/seagull-before-side-view`에 보관했습니다.
