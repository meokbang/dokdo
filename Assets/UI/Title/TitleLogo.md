# 타이틀 글자 이미지

내장 이미지 생성 도구로 기존 시안에서 글자 위의 섬 그림만 제거했습니다. 제목은 `독도 이야기`이며 글자와 물결을 유지합니다. 투명 여백을 정리한 최종 해상도는 1855×509입니다.

프로젝트 에셋: `Assets/UI/Title/DokdoTitleLogo.png`

기존 `Canvas/TitlePanel/gameTitle` 위치의 자식 `TitleArtwork`에 표시합니다. 원래 제목 텍스트는 삭제하지 않고 표시만 끄며, 배경·버튼 배치는 유지합니다. 변경 전 씬은 작업 공간 `.tmp/title-logo-before/StartScene.unity`에 있습니다.

최종 프롬프트:

```text
Edit target: the supplied Korean game title logo. Make ONE change only: remove the small rocky island illustrations ABOVE the lettering, replacing those island areas with true transparent alpha. Keep ALL lettering exactly intact, including the word '독도'. The complete title must still read exactly '독도 이야기'. Preserve the same letter shapes, layout, ivory fill, ocean-navy outline and the blue wave underline. Do not remove or redraw the word 독도; only delete the pictorial island silhouettes sitting above it. Do not add anything. Keep a genuinely transparent background with clean edges, no glow, no black rectangle, no new shadow or decoration. Output only the finished isolated logo, trimmed to a reasonable transparent margin.
```
