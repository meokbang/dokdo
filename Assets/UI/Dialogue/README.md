# 대화와 선택지 편집

Project > Assets/UI/Dialogue/DialogueDatabase.asset을 선택하고 Entries를 편집합니다.
기존 대사와 진행도 설정은 그대로 사용할 수 있습니다.

## 기본 대화
- Object Name: 상호작용할 오브젝트 이름과 정확히 일치 (예: NPC(girl)).
- Required Progress: 공유 진행도와 일치하는 항목 사용. -1은 기본 대사.
- Speaker Name: 이름판에 표시. 비우면 상호작용 오브젝트 이름.
- Lines: 표시할 대사를 순서대로 입력. 긴 대사는 페이지로 나뉩니다.
- Change Progress On Finish / Progress After Finish: 이 대화를 완료할 때 진행도를 변경.
- Branch Only: 선택지로만 들어갈 대화라면 켭니다. 최초 상호작용의 이름/진행도 검색에서 제외됩니다.
- Dialogue Id: 선택지에서 연결할 고유 ID (예: girl_about_dokdo). 중복 없이 입력합니다.

## 선택지 만들기
1. 선택지를 넣을 대화의 Choice Points에 항목을 추가합니다.
2. After Line에 몇 번째 줄을 모두 표시한 뒤 선택지를 띄울지 입력합니다. 첫 줄은 1입니다.
   한 줄이 여러 페이지라면 마지막 페이지까지 모두 표시한 뒤 나타납니다.
   같은 줄에는 Choice Point 하나만 사용합니다.
3. Choices에 원하는 개수의 항목을 추가합니다.
4. Text에 선택지 문구를 입력합니다.
5. Next Dialogue Id에 연결할 다음 Entry의 Dialogue Id를 입력합니다.
   비우면 현재 Entry의 다음 줄로 진행합니다. 마지막 줄이라면 대화가 끝납니다.
6. 선택 결과로 진행도를 바꾸려면 Change Progress를 켜고 Progress After Choice를 입력합니다.

다음 Entry를 만들 때 Branch Only를 켜고 Dialogue Id, Speaker Name, Lines를 입력하면 됩니다.
선택지에서 다른 Entry로 넘어갈 때는 현재 Entry의 완료 진행도가 적용된 뒤 선택지의 진행도 변경이 적용됩니다.
다음 줄로 진행하는 선택지가 대화를 끝내는 경우에도 선택지의 진행도 값이 최종 적용됩니다.
잘못된 Next Dialogue Id는 경고를 출력하고 현재 선택창을 유지합니다.

## 예시 (현재 NPC(girl)의 진행도 0 대화에 연결됨)
기존 대사 끝 → 선택지:
1. 독도에 대해 알려주세요. → girl_about_dokdo
2. 다음에 이야기할게요. → girl_goodbye

예시 문구와 분기 대사는 자유롭게 바꾸거나 삭제해도 됩니다.
선택지 없이 기존처럼 대화하려면 해당 Choice Points를 비우세요.

## 조작
- 대화 시작: 대상을 바라보고 Z.
- 대사: Z 또는 대화창 클릭으로 표시 완료 / 다음 페이지 / 다음 줄.
- 글자 표시 중 X를 누르면 가속. DialogueSystem의 Characters Per Second / Fast Forward Multiplier로 조절.
- 선택지: 숫자 1~9 (상단 숫자 또는 숫자패드)로 즉시 확정.
- 방향키: 위/왼쪽은 이전, 아래/오른쪽은 다음. Z로 확정.
- 마우스: 선택창 위로 움직이면 강조, 클릭하면 확정.
- 키보드로 옮긴 강조는 마우스를 다시 움직이기 전까지 유지됩니다.
- 선택지가 열린 동안 일반 대사 넘기기는 멈추며 플레이어 이동도 계속 잠깁니다.
- 선택창이 처음 뜬 프레임의 입력은 무시하여 대사 완료 입력이 선택까지 실행되지 않습니다.

## UI와 연결
DialogueCanvas.prefab 및 현재 씬의 DialogueCanvas에 DialogueChoiceView가 연결되어 있습니다.
PSD/대화 - 선택창.png의 일반 창, 밝은 창, 화살표 스프라이트를 사용합니다.
선택창은 실행 중 대화 패널 바로 위에 생성됩니다.
DialogueChoiceView에서 Width / Row Height / Spacing / Font Size / Text Color를 조절할 수 있습니다.
폰트는 기존 대화창의 한글 폰트를 공유합니다.
대상에는 Collider2D와 NPC, npc 또는 Interactable 태그가 필요합니다.
진행도는 현재 플레이 세션에서 공유하며 저장 파일 기능은 포함하지 않습니다.

## 선택한 문구를 플레이어 대사로 표시
선택지를 확정하면 선택한 Text가 먼저 대화창에 출력됩니다. 이름은 기본적으로 플레이어입니다.
DialogueCanvas의 DialogueSystem > Player Speaker Name으로 이름을 바꿀 수 있습니다.
기존 글자 표시 속도와 X 가속, Z/클릭으로 표시 완료 및 다음 페이지 조작을 그대로 사용합니다.
선택한 문구를 끝까지 읽고 Z/클릭하면 지정한 다음 대화로 이동합니다.
이때 진행도가 적용되며, 중간에 대화를 취소하면 대기 중인 분기와 진행도 변경을 취소합니다.
