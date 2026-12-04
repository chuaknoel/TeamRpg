# 원본 기준 상태

| 항목 | 확인 결과 |
| --- | --- |
| 원본 | [choijiho0925/TeamRpg](https://github.com/choijiho0925/TeamRpg), 개인 소유, 공개 |
| 작업용 Fork | [chuaknoel/TeamRpg](https://github.com/chuaknoel/TeamRpg), 공개, GitHub가 표시하는 parent는 위 원본 |
| 최초 커밋 | `645220268d99c2229ead3df8bacd0e4ef16e120d`, 2025-04-21 18:02:19 KST, choijiho0925, Initial commit |
| 인수 기준 | [9720e0f24ee356996700a78ca082e3b07acc1e53](https://github.com/choijiho0925/TeamRpg/commit/9720e0f24ee356996700a78ca082e3b07acc1e53), 2025-04-28 09:13:12 KST, chuaknoel, 미사용 Scene 클래스 삭제 |
| 기존 브랜치 | 인수 시 원본 refs/heads에는 `main` 1개. 과거 합쳐진 브랜치의 흔적은 커밋 기록에 남아 있음 |
| 식별 근거 | README의 ‘팀 텍스트 알피지 과제’, TeamRpg.sln, TeamRpg.csproj, Program.Main → Game.Instance.Start(), 복수 팀원 커밋, 육군 이등별 코드 일치 |
| 비교한 후보 | chuaknoel/TextRpgproject의 기본 브랜치에는 README와 .gitignore만 존재. chuaknoel/SpartaDungeon은 단일 SpartaDungeon.cs 중심의 다른 저장소 |

## 기존 팀의 기여

`git shortlog -sn main`으로 인수 기준에서 도달하는 115개 커밋을 Git 작성자 이름으로 집계했다. 병합 커밋도 포함한다. 예시는 커밋 제목과 변경 파일에 근거하며 작업량이나 공동 저작권 지분을 의미하지 않는다.

| Git 작성자 | 커밋 수 | 기록에서 확인한 작업 예 |
| --- | ---: | --- |
| chuaknoel | 69 | 플레이어·게임 루프 연결, 직업 프롤로그 및 이등별 시나리오, 스토리 스킵 |
| choijiho0925 | 24 | 프로젝트 생성, 인벤토리·아이템·전투 초기 구조와 통합 |
| dote | 16 | 상점, 오디오, 666 숨은 콘텐츠 |
| Ddomyam | 6 | 몬스터 난수·대상 선택 및 전투 흐름 수정 |

## 기술 기준

원본 트리는 18개 파일이다. 루트의 단일 실행 프로젝트가 `Microsoft.NET.Sdk`, `OutputType=Exe`, `net8.0`, nullable 및 implicit usings를 사용한다. 언어 버전을 고정한 항목이나 global.json은 없다. 시작 전 .csproj, 솔루션, C# 진입점, 오디오 파일/경로, 기존 스크립트를 점검했다. 별도 실행·설치 스크립트, 테스트 프로젝트, CI 워크플로는 기준 트리에 없다.

Windows x64 시스템에는 최초 조사 때 .NET 런타임 6.0.11, 8.0.23, 10.0.14가 있었고 시스템 dotnet에서 SDK가 조회되지 않았다. 작업 공간에 받은 SDK 8.0.428은 공식 릴리스 SHA-512를 확인했다. 기능 QA는 net8.0 Release를 실제로 빌드했다. 경고 51개, 오류 0개였다. 원본 출력과 오디오를 수동 배치한 출력은 [실행 증거](qa/FUNCTIONAL_TEST.md)에 따로 기록했다.

## 구현 범위

| 상태 | 내용 |
| --- | --- |
| 코드에서 확인 | 세 일반 직업과 군 직업, 프롤로그·칙서, 마을 메뉴, 인벤토리·장비·포션, 상점, 여관, 난이도별 적 목록·전투, 패배·종료와 숨은 결말 |
| 부분 연결 | 레벨·경험치 필드/메서드, 선발대 조사 서사, 상점의 전단지 단서. 전투 승리에서 실제 레벨 상승이나 의뢰 상태로 이어지는 호출이 없음 |
| 기준 트리에 미구현 | 저장·불러오기, 진행 가능한 일반 메인 퀘스트와 보고 결말, 영속 분기·평판, 독립 자동 테스트 |
| 실제 검증 | 원본 및 수동 구성의 실행 결과는 [기능 검증](qa/FUNCTIONAL_TEST.md) 및 [플레이 검증](qa/PLAYTEST_REPORT.md)에서 입력 단위로 추적한다. 도달하지 못한 경로는 코드 확인으로만 분류한다. |

## 리소스 및 권리

프로젝트 자체의 LICENSE 파일·README 이용 조건이 없고 GitHub 메타데이터의 license는 null이다. 공개 Fork는 생성했다. 원 팀 코드의 추가 수정·재배포·상업적 이용을 허용하는 별도 합의는 확인되지 않았다. 실제 이용 범위는 디렉터가 권리자와 확인할 항목이다. [GitHub 라이선스 안내](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository)

NAudio 2.2.1의 NuGet 패키지는 `license.txt`에 Mark Heath의 MIT 조건을 포함한다. 배포 시 해당 고지를 보존한다. 이 조건은 팀 코드나 음원의 라이선스 근거가 아니다. `Audio.zip`에는 5개의 WAV, 루트에는 `HighNoon.mp3`와 Git LFS로 관리하는 `armytiger.wav`가 있다. 이 음악의 제작자·출처·허가 문서는 기준 트리에서 확인되지 않았다. 상용 배포 전 사용 권한 확인 또는 권리 확보한 대체 음원 선택이 필요하다.
