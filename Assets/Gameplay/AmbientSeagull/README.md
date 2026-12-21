# 탑뷰 환경 갈매기

메인게임씬의 `Ambient Seagulls` 오브젝트에서 출현을 조절합니다.

- 6~12초 간격으로 40% 확률 판정. 출현에 성공하면 85%는 한 마리, 15%는 2~4마리 무리입니다.
- 무리는 같은 방향과 속도로 간격을 유지하며 지나가고, 동시에 다른 무리가 겹쳐 생기지 않습니다.
- `flockChance`: 출현 시 무리 확률, `flockSize`: 무리 마릿수 범위, `flockSpacing`: 개체 사이 간격.
- 처음 판정은 일반 플레이 가능 시점부터 3~6초 뒤입니다.
- 화면 위·아래·왼쪽·오른쪽 바깥에서 등장해 2초 동안 월드 좌표로 날아갑니다.
- 비행 방향은 네 기준 방향에서 좌우 90도 범위로 고르며, 해당 진행 방향으로 갈매기를 회전시킵니다. 화면 안의 지점을 통과하고 무리 전체가 화면 밖에서 생성·제거되도록 경로를 연장합니다.
- `checkInterval`: 확률 판정 간격, `spawnChance`: 출현 확률, `flightSeconds`: 화면을 지나는 시간.
- 메뉴·대화 등으로 플레이어 입력이 막혀 있거나 로딩 중이면 출현 판정과 비행을 잠시 멈춥니다.
- SpriteRenderer와 Animator만 사용하며 Canvas·콜라이더·Rigidbody는 없습니다.

## 에셋

- `SeagullFlight.png`: 투명 배경 128×32 스프라이트시트, 32×32 프레임 4개, 32 PPU, Point, 비압축.
- `SeagullFlight.anim`: 8 FPS, 4프레임, 0.5초 반복.
- `SeagullFlight.controller`: 날갯짓 애니메이션 상태.
- `Seagull.prefab`: 탑뷰 월드 갈매기.

## 제작 기록

내장 이미지 생성 도구로 **등과 양쪽 날개가 보이는 직상방 탑뷰** 이미지를 생성했습니다. Unity에서 원본의 투명도를 보존하며 프레임을 동일 중심으로 정렬하고 32픽셀 크기로 변환했습니다. 처음 생성한 측면 이미지는 사용하지 않았습니다.

사용한 최종 프롬프트:

STRICT TOP-DOWN OVERHEAD ORTHOGRAPHIC PIXEL-ART SPRITE SHEET. The game camera looks STRAIGHT DOWN from above at the ground. Draw exactly FOUR frames of the SAME small flying SEAGULL, viewed DIRECTLY FROM ABOVE so ONLY its BACK, TOP OF HEAD, and the TOP SURFACES OF BOTH WINGS are visible. Absolutely NOT a side profile, NOT isometric, NOT three-quarter, NO visible eye, NO visible chest or underside, NO legs. Bird's beak points RIGHT (east) in EVERY frame, tail points left, its narrow spine runs horizontally across each cell, one wing projects toward top of canvas and the other toward bottom. From above a bird looks like a small horizontal white body crossing a pair of long symmetric wings. Four visibly different phases of a wingbeat: frame1 wings long wide spread, frame2 wings partly folded close, frame3 wings tightly swept close to body, frame4 wings partly spread outward again; the bird is always viewed from directly overhead, never rotate into a side view to convey wingbeat. Exactly ONE bird per cell. Four equally sized SQUARE cells in ONE HORIZONTAL ROW, sprite sheet aspect ratio FOUR TO ONE, use actual transparent alpha background. Intended final size 128x32 pixels with four 32x32 frames, chunky crisp pixel art and a limited palette: white and ivory back, pale cool-gray wing shading, charcoal wingtip feathers, tiny yellow-orange beak on right. Body/head/beak center aligned in identical positions and same size across frames for smooth loop, about 26 pixels tip-to-tip. Simple subtle dark outline matching a retro top-down island RPG. Clean native-pixel style, no antialiasing, no blur, no realistic texture, no 3D. No cast shadows, NO scenery, NO text, NO cell borders. Camera directly overhead is the single most important requirement.
