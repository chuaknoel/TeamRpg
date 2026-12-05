# 원정 장면에 에셋 붙이기

17장 물레방의 파일은 `Content/media/spinning-workshop.png`다. 콘솔은 현재 장소와 인물을 글자로 표시하고 **P**에서만 그림을 읽는 브라우저 카드를 연다. 카드에서 선택지를 읽은 뒤 게임 터미널에 번호를 입력한다. 환경음은 카드의 재생 버튼으로 듣는다.

정착지에서 **P**를 누르면 현재 기록으로 이어 갈 원정 장면을 볼 수 있다. 1~3장의 조사 선택에서 누르면 눈앞에 나온 장부, 문제, 보고 확인 또는 길잡이의 대화를 다시 읽는다. 길잡이가 아직 답하지 않았다면 카드에도 답이 없다. 4~26장의 원정 현장에서는 현재 노드와 실제 선택 기록을 사용한다. 장을 마친 뒤에는 다음 장과 이곳에 남아서 할 일을 함께 표시한다.

`TeamRpg --field-card save.json 현장.html`은 같은 저장을 기준으로 새 HTML을 만든다. 1~3장 저장은 다음 조사 단계부터, 3장을 마쳤지만 아직 4장 현장 기록이 없는 저장은 4장 첫 식탁부터 보여 준다. 초반 장소와 인물은 `Content/presentation/opening.json`, 4~26장의 배치는 `ch04.json`부터 `ch26.json`까지에서 찾을 수 있다.

## 같은 그림 교체

같은 파일명으로 그림을 교체한 뒤 카드를 다시 연다. 경로 또는 인물 구성을 바꾸려면 JSON을 수정하고 게임을 다시 시작한다. 이미 빌드한 개발판의 `Content`에서도 적용할 수 있다. 그림이나 녹음이 없어도 장소와 인물 이름, 목표와 선택지를 읽을 수 있다.

## 새 배경·초상·환경음

1. 파일을 `Content/media/` 아래에 둔다. 이미지에는 PNG·JPEG·WebP, 소리에는 WAV·MP3·Ogg를 쓸 수 있다.
2. `Content/presentation/assets.json`에 고유 ID와 `kind`, 표시할 `label`, media 기준 상대 경로 `file`을 적는다. `kind`는 `background`, `portrait`, `ambience` 중 하나다. 제작 전에는 `file`을 생략할 수 있다.
3. `Content/presentation/ch17.json`처럼 장별 기본 배경·인물·환경음을 지정한다. `nodes`의 키는 이야기 원고의 노드 ID다. 지정한 속성만 기본값을 덮어쓴다. `portraits: []`는 그 장소에 표시할 인물이 없다는 뜻이다.
4. `signals`에 이전 장 사실 조건과 표시할 한 줄을 작성한다. 위에서부터 첫 번째로 맞는 줄을 사용한다. 장별 표시 파일을 생략한 후속 장은 기본 콘솔 화면을 쓴다.

## 완결편의 현장 카드

21~26장에서는 콘솔에서 **P**를 눌러 현재 장면을 열 수 있다. 카드는 현재 장소의 목표, 인물과 대사, 선택지를 표시한다. 초상은 원래 비율로 표시한다. 환경음은 재생 버튼을 누르면 시작하고 소리 설명은 항상 읽을 수 있다. 녹음이 없는 실내 장면은 글로 그 장소의 소리를 전달한다.

| 20장의 결정 | 21장 시작 장소와 인물 | 재생할 수 있는 소리 |
| --- | --- | --- |
| 나루에 불을 건다 | 고정 부두 · 느티 | 부두의 잔물과 작은 물방울 |
| 뗏목에 불을 싣는다 | 뗏목 짐칸 · 채록 | 널과 이음매의 낮은 나무 울림 |
| 불을 건네며 교대한다 | 두 물길의 매듭 · 느티와 채록 | 높낮이가 다른 인계종 |

사발 멜빵을 시험하는 장면에는 도기 수리공 겨리가 등장한다. 26장 마지막 카드의 장소는 정정 사본을 맡긴 곳에 따라 여관, 서고, 첫 배로 바뀐다. `variants`는 같은 노드에서 사실에 맞는 첫 항목을 택한다. `set`에 적은 속성을 먼저 적용하고 나머지는 해당 노드와 장의 기본값을 사용한다. 다음은 21장의 한 항목이다.

```json
{"node":"start","when":{"c20.light":"raft"},"set":{"background":"raft","portraits":["chaerok"],"ambience":"raft-timber"}}
```

에셋의 `description`은 초상의 대체 텍스트 또는 소리 자막이다. 미디어 파일을 비워 두어도 인물 이름과 소리 자막을 표시한다. 그림·재생 버튼을 열람하는 동안 진행도·보상·저장은 변하지 않는다.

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
