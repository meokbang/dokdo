# 플레이어 달리기와 스프라이트 연결

## 달리기
Player의 Move 컴포넌트에서 Run Speed Multiplier를 조절합니다. 기본값은 2입니다.
왼쪽 또는 오른쪽 Shift를 누른 채 이동하면 현재 지형의 걷기 속도에 이 배율을 곱합니다.
Shift를 떼면 걷기로 돌아옵니다. 정지, 대화, 돌 밀기, 쥐 상호작용 중에는 달리지 않습니다.

## 나중에 에셋 연결하기
1. Player를 선택하고 Player Sprite Animation 컴포넌트를 펼칩니다.
2. Target Renderer에 플레이어의 SpriteRenderer가 연결돼 있는지 확인합니다.
3. Run Frames의 Down / Up / Left / Right 배열에 해당 방향 달리기 스프라이트를 순서대로 넣습니다.
4. 한 장만 넣으면 달리는 동안 그 이미지로 바뀌고, 여러 장이면 반복 애니메이션이 됩니다.
5. Run Frames Per Second로 재생 속도를 조절합니다.
6. Idle Frames와 Walk Frames도 같은 방식으로 정지/걷기 에셋을 넣을 수 있습니다.

아직 에셋을 넣지 않은 방향은 달리기 → 걷기 → 정지 → 현재 기본 이미지 순으로 대체됩니다.
모든 배열이 비어 있으면 현재 외형은 유지되고 이동 속도만 달라집니다.
정지/걷기/달리기 애니메이션은 Move의 방향과 이동 상태를 사용하므로 별도의 Animator Controller는 필요 없습니다.
