# Into the Abyss · 최초 인수 보고서

**판정. 개인 Fork와 개발 조직 인수를 마쳤다.** 기준 버전은 빌드되며, 원본 음원을 수동 배치한 Windows 터미널에서 일반 직업과 숨은 직업으로 전투·귀환·상점·숨은 결말을 확인했다. 새 Release 출력만 실행하면 첫 직업 프롤로그에서 중단된다. 첫 제품 개발과 출시는 승인 대기 상태다.

| 원본 및 인수 항목 | 확인 결과 |
| --- | --- |
| 원본 / 개인 Fork | [choijiho0925/TeamRpg](https://github.com/choijiho0925/TeamRpg) / [chuaknoel/TeamRpg](https://github.com/chuaknoel/TeamRpg), 모두 공개 |
| 원본 SHA | `9720e0f24ee356996700a78ca082e3b07acc1e53` · 2025-04-28 09:13 KST · 원본과 Fork의 main 기준 |
| 이력 | 최초 커밋 `645220268d99c2229ead3df8bacd0e4ef16e120d` · 작성자 4명 · main에서 도달하는 115개 커밋 [기여 내역](BASELINE.md) |
| 개발 환경 | C# 단일 콘솔 프로젝트, net8.0, NAudio 2.2.1. Windows x64에서 작업 폴더 SDK 8.0.428을 공식 체크섬으로 검증 후 사용 |
| 개발·검증 공간 | 기존 main, 새 test/develop 및 역할 브랜치 7개. 로컬 PM 작업본 1개와 독립 실무 worktree 6개. 인수 문서는 개인 Fork의 [test](https://github.com/chuaknoel/TeamRpg/tree/test)에서 열람 |
| 변경 범위 | 운영·기획·분석·검증 Markdown. 원본과 Fork의 main은 기준 상태를 보존하고 develop의 제품 승격은 대기한다. |

## 실제 플레이와 기준 결함

| 조건 | 실제 결과 |
| --- | --- |
| 새 Release, 대화형 콘솔 | 오류 0·경고 51로 빌드. 검투사 생성 성공. `Audio/jobstory.wav` 누락으로 첫 프롤로그 중단. 오류 화면 뒤 종료 코드 0. 두 QA가 독립 재현. [Issue 1](https://github.com/chuaknoel/TeamRpg/issues/1) |
| 수동 WAV 5개, 호스트 PTY | 검투사로 쉬운 던전에서 스킬 2회, 각 30 피해. 6,498G 획득 후 귀환, 롱소드 구매 후 4,998G. 마을의 숨은 결말 거절 분기까지 완료. |
| 수동 오디오 7개, 호스트 PTY | 메뉴 4로 육군 이등별 정식 해금. 포병 지원 요청 10,000 피해, MP 50 소모. 전투 승리·6,899G 보상·귀환·무료 무기 보급·숨은 결말 수락 분기까지 완료. |
| 파이프 및 제한된 PTY | 표준 입출력 리디렉션은 오류 처리기의 ReadKey에서 2차 예외 후 종료. 제한된 PTY는 5개 WAV 배치 후 두 직업의 던전 메뉴에서 외부 구성 요소 예외. 호스트 검투사로 같은 구간은 통과. 장치별 원인은 미확정. [Issue 2](https://github.com/chuaknoel/TeamRpg/issues/2) |
| 기준 DLL 직접 호출 / 실제 장비 메뉴 | 서로 다른 적이 같은 공격값을 사용하는 현상을 DLL에서 확인했다. 실제 장착 후 상태창에 총 공격력 18과 빈 장착 목록이 동시에 표시됐다. [전투 이슈](https://github.com/chuaknoel/TeamRpg/issues/7) · [장비 이슈](https://github.com/chuaknoel/TeamRpg/issues/8) |

기능 QA는 네 직업의 기본 능력과 MP 부족도 직접 검사했다. 플레이 QA는 PT-01~09의 실제 입력과 결과를 기록했다. 수렵꾼·암살자의 전체 콘솔 플레이, 중·상 난도, 장시간 플레이, 음향 청취 품질은 미검증이다. 저장·불러오기와 진행 가능한 일반 메인 퀘스트는 기준 버전에서 확인된 사용 경로가 없다. [기능 QA](qa/FUNCTIONAL_TEST.md) · [플레이 QA](qa/PLAYTEST_REPORT.md)

## 남길 게임과 확장할 부분

원본에는 국왕 라인헬름2세가 왕도 지하의 심연과 사라진 선발대를 조사하라는 칙서, 검투사·수렵꾼·암살자의 서로 다른 과거, 상점과 여관이 있는 제1원정대 정착지가 있다. 세 난이도의 던전과 전투·거래·장착·휴식은 코드에 구현돼 있다. 일반 경로에서 조사 증거를 모아 왕에게 보고하는 중간 사건과 결말, 전투 경험치를 실제 성장으로 잇는 경로가 비어 있다. [원본 시나리오](design/LEGACY_SCENARIO.md) · [시스템 분석](design/SYSTEM_SPEC.md)

**육군 이등별**은 직업 선택에서 `4`, `육군 이등별`, `이등별`, `군인`으로 징집된다. 원본 코드의 기본 분기는 그 밖의 잘못된 입력에도 같은 직업을 준다. 시작 HP 15,000, MP 8,000, 공격 2,000, 방어 1,000, 지원금 100만G다. K2소총·패디드 아머, 무료 보급·숙박, 군용 명령과 전진기지 연출이 있다. 포병 지원 요청은 총 공격력의 5배를 단일 대상에 적용한다. 마을에서 모든 직업이 `666`을 6회 연속 입력해 보는 결말은 별도 이스터에그다. 군 직업의 압도적인 능력은 By Design으로 보존한다. [이스터에그 스펙](design/EASTER_EGG_SPEC.md)

## 실무 조직과 제안

| 실제 담당 | 이번에 낸 결과 | 승인 후 첫 작업 |
| --- | --- | --- |
| 00 PM | 원본 식별, Fork·브랜치·격리 및 운영, 근거·권리·이슈 추적 | M1 범위 고정, Test 검증과 Develop 승격 관리 |
| 01 시스템 기획 | 직업별 피해·장비·군 보급 예외를 대조. 전투 보상과 상점 가격 관계 분석 | 행동 수락/거절 시 턴 소비, 적 개체별 계산, 의뢰 보상 일회성 정의 |
| 02 콘텐츠 기획 | 원본의 칙서·전단지·관찰자에서 ‘돌아오지 않은 열세 번째’ 4장 구상 | 첫 의뢰 ‘마지막 점호’의 다섯 장면과 왕실/가족 보고 대사 확정 |
| 03 코어 개발 | 공유 상태·중복 장착 경로·싱글턴 의존·미사용 메서드 분석 | 전투의 행동·대상·상태 변화·승패를 한 번 반환하고 장착 상태를 한 곳에서 관리 |
| 04 클라이언트 개발 | 터미널의 키·줄 입력 혼용, 버퍼 소거·지연, 오디오와 메뉴 연결 분석 | 무음 진행, 범위가 명확한 스킵, 현재 목표와 장비 표시, 공통 전투 결과 사용 |
| 05 기능 QA | 원본 빌드·실행·DLL 검증, 재현 절차와 CI·도구 계획 | 빌드/Release 파일 목록, 클린 실행, 턴·MP 경계 및 비밀 직업 검사 자동화 |
| 06 플레이 QA | 별도 프로세스로 일반·군 직업 정상 해금, 두 결말·상점·장비 확인 | 첫 의뢰 정상 수락·취소·재방문, 보고 분기와 보상 중복 독립 확인 |

동시 실행 한도는 PM을 포함해 4개였다. 6개 실무 세션을 교대로 실행했으며 각자 자신의 브랜치와 디렉터리에서 커밋했다. 기획자 간 직접 인계 및 QA 간 실행 환경 공유가 실제 이루어졌다. PM이 명세를 대조해 **던전 승리 뒤 현장 조사를 선택할 때만 관측패를 얻는 조건**으로 통일했다. 후속 세션은 역할별 문서와 기준 SHA에서 재개한다. [역할별 브랜치·작업 보드](TASK_BOARD.md)

## 첫 마일스톤 승인 요청

**M1은 오디오가 없어도 기동·귀환할 수 있는 콘솔 빌드와, 끝까지 완료 가능한 의뢰 한 건**으로 제안한다. 상점의 전단지(군 직업은 첩보)를 수락하고 여관 장부를 읽는다. 쉬운 던전 승리 뒤 현장을 조사하면 관측패를 얻는다. 왕실과 가족 중 한 곳에 먼저 보여 주면 서고 열람증을 한 번 받고 마을로 돌아온다. 한 번에 적을 처치해도 조사 기회가 열리고, 현장을 넘기면 다음 승리 뒤 다시 조사할 수 있어야 한다. [첫 의뢰의 상태 전이](design/QUEST_DESIGN.md) · [장편 로드맵](ROADMAP.md)

전투 결과·캐릭터 상태·의뢰 조건과 콘텐츠 ID는 순수 C#으로 분리할 후보이고, 현재는 콘솔 메뉴·텍스트·키 처리와 NAudio가 상태 변화에 직접 연결되어 있다. 향후 Unity는 화면, 입력, 텍스트·음향 재생, 플랫폼별 저장 경로를 새로 연결해야 한다. .NET 타깃과 라이브러리 호환성은 이식 시 검증한다. 이번 구현 후보는 모두 기존 콘솔에서 실행 가능하다. [아키텍처](development/ARCHITECTURE.md) · [Unity 재사용 검토](development/UNITY_PORTABILITY.md)

QA는 우선 시드 지정, 상태 스냅샷, 프롬프트 기반 PTY 입력과 오류 검출을 제안한다. 정식 해금 플레이와 QA 강제 진입을 따로 기록하고, 테스트 도구는 제품과 별도 커밋으로 관리한다. CI는 Windows에서 지정 SDK 복원·빌드 → 순수 규칙 테스트 → 클린 Release와 PTY 시나리오 → QA 도구 제외 검사 순서다. 이번 인수에는 CI 계획까지 포함하며 원격 CI 통과 실적은 없다. [QA 도구](qa/DEBUG_TOOLS.md) · [CI 계획](qa/AUTOMATION_GUIDE.md)

**디렉터 결정은 두 가지다.** ① M1의 복원·첫 의뢰 범위로 제품 개발에 착수할지 결정한다. ② 원 팀 코드의 확장·재배포 허용 범위와 음원 이용 근거를 확인한다. 이용 근거를 확보하기 전에는 무음 빌드를 기준으로 삼는 방안을 제안한다. NAudio 2.2.1의 패키지 라이선스는 확인했으나 팀 코드와 음원에는 별도 라이선스 문서가 없었다. [권리 확인 기록](BASELINE.md)

## 인수 문서 목록

운영용 README는 원본의 간단한 소개에 실측 실행 방법을 추가했다. 경로를 누르면 상세 문서로 이동한다.

| 영역 | 파일 |
| --- | --- |
| 프로젝트 운영 | [README](../README.md) · [AGENTS](../AGENTS.md) · [PROJECT_OVERVIEW](PROJECT_OVERVIEW.md) · [BASELINE](BASELINE.md) · [PROJECT_AUDIT](PROJECT_AUDIT.md) · [ROADMAP](ROADMAP.md) · [TASK_BOARD](TASK_BOARD.md) · [DECISIONS](DECISIONS.md) · [BRANCH_POLICY](BRANCH_POLICY.md) · [DESIGN_PRINCIPLES](DESIGN_PRINCIPLES.md) |
| 기획 | [GAME_DESIGN](design/GAME_DESIGN.md) · [SYSTEM_SPEC](design/SYSTEM_SPEC.md) · [WORLD_SETTING](design/WORLD_SETTING.md) · [CONTENT_SPEC](design/CONTENT_SPEC.md) · [BALANCE_SPEC](design/BALANCE_SPEC.md) · [LEGACY_SCENARIO](design/LEGACY_SCENARIO.md) · [EASTER_EGG_SPEC](design/EASTER_EGG_SPEC.md) · [MAIN_SCENARIO](design/MAIN_SCENARIO.md) · [QUEST_DESIGN](design/QUEST_DESIGN.md) |
| 개발 | [ARCHITECTURE](development/ARCHITECTURE.md) · [INTERFACE_SPEC](development/INTERFACE_SPEC.md) · [DATA_STRUCTURE](development/DATA_STRUCTURE.md) · [DEVELOPMENT_GUIDE](development/DEVELOPMENT_GUIDE.md) · [CONSOLE_CLIENT](development/CONSOLE_CLIENT.md) · [UNITY_PORTABILITY](development/UNITY_PORTABILITY.md) |
| QA | [TEST_PLAN](qa/TEST_PLAN.md) · [FUNCTIONAL_TEST](qa/FUNCTIONAL_TEST.md) · [PLAYTEST_REPORT](qa/PLAYTEST_REPORT.md) · [REGRESSION_TEST](qa/REGRESSION_TEST.md) · [DEBUG_TOOLS](qa/DEBUG_TOOLS.md) · [KNOWN_ISSUES](qa/KNOWN_ISSUES.md) · [EASTER_EGG_TEST](qa/EASTER_EGG_TEST.md) · [AUTOMATION_GUIDE](qa/AUTOMATION_GUIDE.md) |
| 출시 | [CHANGELOG](../CHANGELOG.md) · [RELEASE_CRITERIA](release/RELEASE_CRITERIA.md) · [RELEASE_REPORT](release/RELEASE_REPORT.md) |
| 역할 지침 | [PM](agents/PM.md) · [SYSTEM_DESIGNER](agents/SYSTEM_DESIGNER.md) · [CONTENT_DESIGNER](agents/CONTENT_DESIGNER.md) · [CORE_DEVELOPER](agents/CORE_DEVELOPER.md) · [CONTENT_DEVELOPER](agents/CONTENT_DEVELOPER.md) · [FUNCTIONAL_QA](agents/FUNCTIONAL_QA.md) · [PLAYTEST_QA](agents/PLAYTEST_QA.md) |
| 인수 보고 및 이슈 양식 | [INTAKE_REPORT](INTAKE_REPORT.md) · [qa-report](../.github/ISSUE_TEMPLATE/qa-report.md) |
