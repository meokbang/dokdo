# 갈매기 둥지

기존 둥지 5개를 제거하고, 메인게임씬의 마을로 올라가는 긴 계단 왼쪽 잔디에 3개와 마을 중앙 아래쪽 잔디에 1개를 새로 배치했습니다. 총 4개이며 이동을 막는 충돌판정은 없습니다. 통과 가능한 CircleCollider2D 트리거로 상호작용을 감지합니다. 실제 타일과 장애물, 렌더링 화면을 확인했습니다.

| 둥지 | X | Y |
| --- | --- | --- |
| 마을길 왼쪽 1 | -11.5 | 16.5 |
| 마을길 왼쪽 2 | -12 | 19.5 |
| 마을길 왼쪽 3 | -11.5 | 22 |
| 마을 중앙 아래 | -17 | 29.5 |

- `SeagullNest.png`: 32×32, 32 PPU의 빈 둥지.
- `SeagullResting.png`: 같은 중심점에 겹쳐 사용하는 날개를 접은 갈매기.
- `SeagullNest.prefab`: 둥지 이미지와 방문 동작. 기존 `../Seagull.prefab`의 4프레임 비행 애니메이션을 재사용합니다.
- `Assets/Scripts/SeagullNest.cs`: 둥지별 방문 대기 → 감속하며 착지 → 장시간 휴식 → 평소 이륙 또는 접근 시 빠른 도주.

각 둥지가 자기 방문 타이머와 갈매기를 따로 관리합니다. 첫 확인은 각각 4~24초 뒤이며, 이후 둥지가 화면 안에 있을 때 8~14초 간격으로 45% 확률을 확인합니다. 다른 둥지가 방문·휴식 중이어도 방문할 수 있습니다.

착지에는 2.5초, 평소 휴식에는 300~600초(5~10분), 평소 이륙에는 2초를 사용합니다. 착지 후에도 날아오던 방향을 유지합니다. 플레이어가 갈매기의 1.8 유닛 이내로 다가오면 플레이어 반대 방향으로 도망가며 약 0.65초 안에 화면을 벗어납니다. 착지 중에도 놀라서 도망갈 수 있으며 현재 위치에서 출발해 순간이동하지 않습니다. 플레이어가 둥지의 2.7 유닛 이내에 있으면 새 갈매기가 방문하지 않습니다.

각 값은 Inspector에서 조절할 수 있습니다. 게임 일시정지·메뉴·대화 등으로 플레이어 입력이 막히면 방문·도주 동작도 멈춥니다. 기존 배경 갈매기 설정은 유지합니다.

Unity 플레이 모드에서 개별 첫 방문 시간, 독립 방문·휴식, 동시 방문, 장시간 체류, 착지 방향 유지, 접근 반대 방향 도주, 착지 중 도주, 근접 시 재방문 방지, 플레이어가 떠난 뒤 재방문 및 일시정지를 확인했습니다.

설정된 상호작용 키로 둥지를 처음 조사하면 알 발견 대사가 나오며, 대화를 완료할 때 ‘괭이갈매기의 알’(유물 번호 5)을 획득합니다. 이후에는 이름칸 없이 ‘아무것도 없다’라는 나레이션이 나옵니다. 모든 둥지가 같은 유물 보유 기록을 사용하므로 중복 지급하지 않으며, 기존 저장/불러오기에 획득 상태가 포함됩니다. 대사는 `SeagullNestDialogue.asset`의 `seagull_nest_egg`와 `seagull_nest_empty`에서 수정합니다. 둥지 자체는 획득 후에도 남습니다.

마을 아래 둥지에만 PaperSparkle 반짝임 효과가 붙어 있습니다. 접근할 수 없는 왼쪽 둥지 3개는 빛나지 않으며, 긴 계단 중간에서 3개가 모두 보이도록 배치했습니다. 16:9와 4:3 카메라 범위에서 확인했습니다.

### 알 아이콘

내장 `image_gen` 도구로 새로 생성한 아이콘을 `Assets/ItemImages/item5.png`에 교체했습니다. 원본 참조 GUID와 32×32 해상도를 유지하고 최근접 축소, Point 필터, 무압축, 밉맵 없음으로 적용합니다.

생성 프롬프트: “Single white egg with black scattered spots, crisp retro pixel art on a 32×32 grid, transparent background, no nest or scenery.” 색상 보정 프롬프트: “Preserve the exact egg silhouette and speckle locations; apply a gentle muted warm ochre filter, pale ivory shell, tan-gray shadows and dark warm charcoal spots; lower contrast slightly, preserve crisp pixels and transparency.”

## 이미지 생성 기록

내장 `image_gen` 도구로 투명 배경의 이미지 시트를 새로 생성했습니다. 기존 탑뷰 갈매기 이미지는 스타일 참고로 사용했습니다. 생성된 각 셀을 Unity Texture2D API로 잘라 중심 정렬하고, 최근접 샘플링으로 32×32에 맞췄습니다. 둥지 폭은 약 26픽셀, 쉬는 갈매기 폭은 약 16픽셀입니다. Point 필터, 무압축, 밉맵 없음으로 임포트했습니다.

최종 프롬프트:

```text
Create a TWO-CELL horizontal pixel-art game asset sheet with actual transparent alpha. Exactly two equal square cells, each intended to become 32x32 pixels. Existing reference is flying SEAGULL appearance/style ONLY, not a target to edit. STRICT TOP-DOWN OVERHEAD VIEW matching a top-down island RPG, NOT side view or isometric. LEFT CELL: ONE EMPTY seagull ground nest seen directly from above, a small circular/oval woven ring of dry tan-brown twigs and straw, darker hollow center, natural restrained olive/tan palette matching retro coastal grass terrain. Nest diameter about 25 pixels in the 32pixel cell, broad hollow enough for one adult bird. No bird, no eggs, no rocks, no grass patch or ground tile. RIGHT CELL: ONE SAME SEAGULL seen DIRECTLY FROM ABOVE, resting with BOTH wings fully folded against its back. White/ivory compact horizontal body, head and tiny yellow-orange beak point RIGHT/east, short tail left, cool gray folded wing panels and dark charcoal wingtips. NO visible side eye, no legs, no chest underside. Same body scale and palette as the overhead reference, but wings tucked. Bird should occupy only about 16pixels width and 10pixels height inside its 32pixel cell, centered at the same point as the nest center so the sprites can overlay without resizing. Empty transparent margins. Crisp simple low-resolution native-pixel clusters with 8-12 flat colors each, no antialiasing, no soft lighting, no photorealism, no gradients. Single nest and single bird only, separate cells. NO text, labels, frame borders, scenery or shadows outside the assets. Final aspect ratio 2:1. Important: OVERHEAD view with back and top of wings visible, never a side-profile seagull.
```
