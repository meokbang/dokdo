# 섬괴불나무와 열매 증거품

- 메인게임씬 첫 계단 위 오른쪽: X=-1.5, Y=11.
- 이미지 32×32, 32 PPU, Point 필터, 비압축, 밑동 기준 피벗.
- 기존 덤불처럼 그림 크기 절반의 비트리거 BoxCollider2D와 BushDepth 사용.
- 상호작용: 플레이어 「열매가 맛있어 보인다」 → 이름 없는 나레이션 「열매 하나를 삼켰다...」 → 플레이어 「우엑 맛없어」 → 이름 없는 나레이션 「섬괴불나무의 열매를 획득했다」.
- 재상호작용하면 플레이어가 「(다시 먹고 싶지 않다)」라고 말합니다.
- 마지막 획득 나레이션 완료 후 증거품 「섬괴불나무의 열매」를 획득. 나무는 사라지지 않음.
- 표시 순서 10번. 기존 저장된 증거품 ID와 태극기 3번 표시는 유지.
- 설명: 울릉도와 독도에 분포하는 우리나라 고유 식물인 섬괴불나무의 열매다. 섬괴불나무는 인동과의 낙엽 관목으로, 타원형 잎이 마주나고 초여름에는 흰 꽃이 핀다. 여름이 되면 작고 둥근 열매가 붉게 익는다.

설명 참고: [국립생물자원관 독도의 생물다양성 39쪽](https://www.nibr.go.kr/aiibook/catImage/78/Dokdo.pdf#page=39).

## 이미지 제작

나무는 앞서 만든 섬괴불나무 열매 버전을 사용. 열매 아이콘은 내장 이미지 생성 도구로 아래 프롬프트를 사용한 뒤 Unity에서 투명 배경 32×32로 변환했다.

Create a single tiny inventory item icon for the RED FRUITS of the island honeysuckle shrub in the reference. Reference is style and palette only. Output ONLY two small round red berries on a very short brown-green forked stem, with one tiny olive-green oval leaf, on actual transparent alpha. Native intended resolution exactly 32x32 pixels, effective sprite fills about 22x22 pixels centered. Match a simple 32-pixel top-down RPG item: large deliberate square pixel clusters, about 8-10 flat colors, dark red shadow on lower-right of each berry, restrained coral-red highlight upper-left, minimal brown stems, muted olive leaf. Two equally small berries side by side, not apples, no star calyx, no bowl, no bush, no background, no text, no outline box. Crisp pixel-art with no antialiasing, no gradients and no high-resolution texture. This icon is the collectible fruit of 섬괴불나무, and should visually match the small berries in the reference.
