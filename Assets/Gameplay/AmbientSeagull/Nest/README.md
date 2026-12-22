# 갈매기 둥지

둥지 그림과 배치는 유지하고 쉬는 갈매기만 승인된 측면 그림으로 교체했습니다.

- `SeagullResting.png`: 투명 배경 32×32. 비행 그림과 같은 머리·몸통 크기, Point 필터, 32 PPU.
- 새로 앉은 갈매기는 날아온 방향에 따라 좌우를 바라보고 몸은 수평으로 놓입니다.
- 둥지가 화면에 들어오면 찾아옵니다. 비행 도중에는 플레이어를 지나쳐도 경로를 유지하고, 둥지 근처에서 착지하려는 때와 앉아 있는 동안에만 플레이어 접근에 놀라 도망갑니다.
- 도주 시간이 끝나도 카메라에 보이면 계속 날아가고, 완전히 화면 밖으로 나간 뒤 제거됩니다.
- 갈매기가 앉은 동안 둥지의 반짝임이 숨겨집니다.
- 비행과 앉은 모습의 제작 내용 및 프롬프트는 상위 README를 참고하세요.

## 둥지 조사와 알 획득

설정된 상호작용 키로 둥지를 처음 조사하면 알 발견 대사가 나오며, 대화를 완료할 때 ‘괭이갈매기의 알’(증거품 번호 5)을 획득합니다. 이후에는 이름칸 없이 ‘아무것도 없다’라는 나레이션이 나옵니다. 모든 둥지가 같은 증거품 보유 기록을 사용하므로 중복 지급하지 않으며, 기존 저장/불러오기에 획득 상태가 포함됩니다. 대사는 `SeagullNestDialogue.asset`의 `seagull_nest_egg`와 `seagull_nest_empty`에서 수정합니다. 둥지 자체는 획득 후에도 남습니다.

마을 아래 둥지에만 PaperSparkle 반짝임 효과가 붙어 있습니다. 접근할 수 없는 왼쪽 둥지 3개는 빛나지 않으며, 긴 계단 중간에서 3개가 모두 보이도록 배치했습니다. 16:9와 4:3 카메라 범위에서 확인했습니다.

### 알 아이콘

내장 `image_gen` 도구로 새로 생성한 아이콘을 `Assets/ItemImages/item5.png`에 교체했습니다. 원본 참조 GUID와 32×32 해상도를 유지하고 최근접 축소, Point 필터, 무압축, 밉맵 없음으로 적용합니다.

생성 프롬프트: “Single white egg with black scattered spots, crisp retro pixel art on a 32×32 grid, transparent background, no nest or scenery.” 색상 보정 프롬프트: “Preserve the exact egg silhouette and speckle locations; apply a gentle muted warm ochre filter, pale ivory shell, tan-gray shadows and dark warm charcoal spots; lower contrast slightly, preserve crisp pixels and transparency.”

