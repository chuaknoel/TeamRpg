# Into the Abyss · 돌아오지 않은 열세 번째

한국어 C# 콘솔 RPG. 사라진 선발대를 뒤쫓는 첫 장 **마지막 점호**에서 정착지의 여관 장부와 심연의 흔적을 대조한다. 첫 증거를 누구에게 보여 줄지는 플레이어가 결정한다. 검투사·수렵꾼·암살자와 숨은 네 번째 직업은 같은 사건을 다른 경험으로 읽는다.

## 시작하기

Windows x64와 .NET 8 SDK에서 개인 Fork의 `test` 또는 검증된 `develop`을 체크아웃한 뒤 저장소 루트에서 실행한다. 실제 키 입력을 받는 터미널을 사용한다.

```powershell
dotnet run --project .\TeamRpg.csproj -c Release -- --fast --mute
```

`--fast`는 글자가 나타나는 시간을 줄인다. `--mute`는 음악을 끈다. 두 옵션 모두 일반 플레이에 사용할 수 있다. 기본 빌드에는 이용 범위가 확인되지 않은 원본 음악을 넣지 않는다. 필수 이야기 데이터는 빌드할 때 `Content/campaign.ko.json`으로 함께 배치된다.

| 정착지에서 | 할 수 있는 일 |
| --- | --- |
| 1 상태 · 2 인벤토리 | 현재 체력과 마나, 공격·방어, 소지품과 착용 장비 확인 |
| 3 상점 | 무기·방어구·회복품 거래. 4번 연락 창구에서 첫 의뢰 수락·보고 |
| 4 던전 · 5 여관 | 난이도 선택·전투, 휴식·장부 조사. 현장에서 무엇을 회수할지 선택 |
| 6 야전수첩 | 현재 목표, 직업 단서, 진행에 따라 열리는 기록과 선택형 사건철 |
| 0 종료 | 종료 확인. 이 버전의 의뢰·사건 기록은 현재 플레이 세션 동안 유지 |

시작 이름과 메뉴 번호는 입력 뒤 Enter를 누른다. 전투 대상 선택은 방향키와 Enter를 사용한다. 첫 장이 끝난 뒤에도 정착지를 다시 방문하거나 열린 사건을 조사할 수 있다.

## 개발 기록

[원본 팀 프로젝트](https://github.com/choijiho0925/TeamRpg) · [개인 개발 Fork](https://github.com/chuaknoel/TeamRpg) · [인수 당시의 보고서](https://github.com/chuaknoel/TeamRpg/blob/b5a619fec0cf5404cf05b59510e574940f011e10/docs/INTAKE_REPORT.md) · [인수용 Test 재검증](docs/qa/INTAKE_CHECKPOINT.md) · [작업 보드](docs/TASK_BOARD.md) · [장편 로드맵](docs/ROADMAP.md)

원본의 기본 브랜치와 기존 팀원 이력은 `9720e0f`에 보존한다. 개인 Fork의 역할별 PR과 두 QA 판정을 거쳐 제품 변경을 통합한다. 정식 출시와 외부 배포의 권리는 [기준 기록](docs/BASELINE.md)과 [출시 기준](docs/release/RELEASE_CRITERIA.md)에서 관리한다.
