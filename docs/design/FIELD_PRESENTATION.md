# 원정 장면에 에셋 붙이기

17장 물레방의 파일은 `Content/media/spinning-workshop.png`다. 콘솔은 현재 장소와 인물을 글자로 표시하고 **P**에서만 그림을 읽는 브라우저 카드를 연다. 카드에서 선택지를 읽은 뒤 게임 터미널에 번호를 입력한다. 환경음은 카드의 재생 버튼으로 듣는다.

## 같은 그림 교체

같은 파일명으로 그림을 교체한 뒤 카드를 다시 연다. 경로 또는 인물 구성을 바꾸려면 JSON을 수정하고 게임을 다시 시작한다. 이미 빌드한 개발판의 `Content`에서도 적용할 수 있다. 그림이나 녹음이 없어도 장소와 인물 이름, 목표와 선택지를 읽을 수 있다.

## 새 배경·초상·환경음

1. 파일을 `Content/media/` 아래에 둔다. 이미지에는 PNG·JPEG·WebP, 소리에는 WAV·MP3·Ogg를 쓸 수 있다.
2. `Content/presentation/assets.json`에 고유 ID와 `kind`, 표시할 `label`, media 기준 상대 경로 `file`을 적는다. `kind`는 `background`, `portrait`, `ambience` 중 하나다. 제작 전에는 `file`을 생략할 수 있다.
3. `Content/presentation/ch17.json`처럼 장별 기본 배경·인물·환경음을 지정한다. `nodes`의 키는 이야기 원고의 노드 ID다. 지정한 속성만 기본값을 덮어쓴다. `portraits: []`는 그 장소에 표시할 인물이 없다는 뜻이다.
4. `signals`에 이전 장 사실 조건과 표시할 한 줄을 작성한다. 위에서부터 첫 번째로 맞는 줄을 사용한다. 장별 표시 파일을 생략한 후속 장은 기본 콘솔 화면을 쓴다.

예를 들어 태온의 초상을 준비하면 매핑에 아래 항목을 넣는다. 서쪽 수리대는 이미 `taeon`을 사용하므로 이야기나 저장 형식을 수정할 필요가 없다.

```json
"taeon": {
  "kind": "portrait",
  "label": "태온 · 목선반공",
  "file": "people/taeon.webp"
}
```

## 실제 세이브로 확인

```powershell
.\TeamRpg.exe --field-card .\save.json .\field-preview.html
```

후속 원정이 시작된 저장 파일과 아직 쓰지 않은 HTML 파일명을 전달한다. 현재 장소에서 플레이어에게 보이는 선택지와 대사만 담긴다. HTML의 미디어 경로는 이 컴퓨터의 개발판을 가리킨다. 다른 사람에게 전달할 때에는 그 사람의 개발판에서 다시 생성한다. 문서 서체·색·배치는 `Content/presentation/field-card.html`에 있다. 본편 대사와 결말 조건은 장 원고가 관리한다.

## 물레방 배경 제작 기록

내장 ImageGen으로 이 프로젝트를 위해 생성했다. 원본 PNG의 SHA-256은 `02421824c7ea6cd0e9867e38b7cd70719b704d905c4debc3d3dd09d74a844d2c`다.

> Original environment illustration for the Korean river-settlement RPG, chapter 17 “The Seventh Treadle”. Wide landscape 3:2 composition, tactile hand-painted gouache on paper, restrained indigo river blue, straw, pale timber and warm late afternoon light. Inside a modest preindustrial riverside spinning workshop, the large wooden wheel of a treadle-operated spinning wheel, its simple foot pedal and worn bench clearly visible, spools of undyed thread and a narrow woven band; river landing glimpsed through an open doorway. Quiet working space in use, modest lived-in details. No people, lettering, logos, borders or interface. Made as a directly usable background painting, visually readable at small sizes.
