# 업무 보드

## 2026-12-05 · M3 작업

콘텐츠 기획이 두 구조로와 세 동의 응답을 작성했고, 시스템 기획이 진입 조건·저장 이행·면담 취소와 재개의 수락 기준을 대조했다. 코어 개발이 v1→v2 복원과 구조 상태를, 콘솔 개발이 탐색과 면담 UI를, PM이 마을·수첩·기존 저장을 연결했다. 기능 QA는 보고처와 판결 네 조합을 검사하고 플레이 QA는 M2에서 완주한 두 실제 슬롯으로 진행한다. [작업 이슈](https://github.com/chuaknoel/TeamRpg/issues/38) · [3장 원고](design/M3_STORY.md)

## 2026-12-05 · M2 진행과 인계

| 작업 | 담당과 결과 |
| --- | --- |
| 원고 | 콘텐츠 기획이 4장 트리트먼트와 실제 2장 대사를 작성했다. [기획 PR](https://github.com/chuaknoel/TeamRpg/pull/27) |
| 저장·성장 | 코어 개발이 단일 슬롯과 백업, 이어하기 데이터, 장비·포션·성장을 구현했다. 시스템 기획이 수락 조건을 독립 검토했다. [코어 PR](https://github.com/chuaknoel/TeamRpg/pull/28) · [시스템 규격 PR](https://github.com/chuaknoel/TeamRpg/pull/30) |
| 콘솔·조사 | 콘솔 개발이 조사와 증언을, PM이 실제 메뉴·저장·XP 지급을 연결했다. [콘솔 PR](https://github.com/chuaknoel/TeamRpg/pull/26) · [게임 통합 PR](https://github.com/chuaknoel/TeamRpg/pull/31) |
| 검증 | 예행 플레이에서 발견한 군 저장 대사 반복을 코어에서 수정했다. 기능 QA가 M1 종료 측정과 M2 전용 회귀를 추가했다. [대사 수정](https://github.com/chuaknoel/TeamRpg/pull/32) · [M2 회귀](https://github.com/chuaknoel/TeamRpg/pull/33) |

다음 장은 구조 경로와 생존자의 신원 공개 범위를 다룬다. [작가용 3장·4장](design/M2_STORY_TREATMENT.md)

## 2026-12-04 · M1 작업 결과

| 담당 | 완료한 일 | 검토 기록 |
| --- | --- | --- |
| 시스템 기획 | 행동 수락·반격·장착·보고 보상 조건 확정 | [#13](https://github.com/chuaknoel/TeamRpg/pull/13) |
| 콘텐츠 기획 | 네 장의 시나리오를 설계하고 1장의 대사와 직업 단서를 작성 | [#14](https://github.com/chuaknoel/TeamRpg/pull/14) |
| PM · 사건철 개발 | 첫 장 진행에 맞춰 열리는 세 사건과 여섯 후일담 연결 | [#15](https://github.com/chuaknoel/TeamRpg/pull/15) |
| 코어 개발 | 전투·장비·구매 상태와 의뢰 진행 규칙 구현 | [#16](https://github.com/chuaknoel/TeamRpg/pull/16) |
| 콘솔 개발 | 의뢰·수첩·현장 조사를 정착지에 연결하고 무음 실행 복원 | [#17](https://github.com/chuaknoel/TeamRpg/pull/17) |
| 기술·기능 QA | Windows Release 빌드와 실제 키 입력, 15개 회귀 묶음 검증 | [#18](https://github.com/chuaknoel/TeamRpg/pull/18) |
| 플레이 QA | 두 직업군으로 제1장 완주, 사건철 여섯 결정과 기존 비밀 결말 확인 | [#19](https://github.com/chuaknoel/TeamRpg/pull/19) |

후속 작업은 M2의 저장·재개·성장과 각 장의 진행 상태 복원이다. 담당과 검증 기준은 [로드맵](ROADMAP.md)에 정리했다.

## 인수 당시의 업무 보드

최초 인수에는 PM 한 명과 독립 실무 에이전트 여섯 명이 참여했다. 각 담당자는 전용 브랜치에서 조사 문서를 커밋했고, 기능 QA와 플레이 QA는 서로 다른 실행에서 결과를 관측했다. 후속 작업은 디렉터의 제품 착수 승인 대기 상태다.

| 작업 ID · 담당 | 인수 산출물 | 기준 작업 공간 · 브랜치 | M1 첫 인계와 완료 기준 |
| --- | --- | --- | --- |
| INT-00 / M1-PM · 00 PM | 원본·Fork·이력, 운영 규칙, 통합 판정 | `work/team-repo` · `management/intake` | 권리 확인 상태·승인 범위를 기록하고 아래 Test PR에 소유자와 판정 기준 연결 |
| INT-01 / M1-SYS · 01 시스템 | 직업·전투·상점·특수 규칙 조사 | `work/roles/system` · `design/system/intake` | 턴 수락·소모, 개체별 피해, 장착 상태, 의뢰 보상 1회에 대한 예시 스펙 확정 |
| INT-02 / M1-STORY · 02 콘텐츠 | 세 직업의 서장과 칙서·숨은 결말, 1장 제안 | `work/roles/story` · `design/content/intake` | 전단지·장부·현장 조사·두 보고처의 대사/상태표를 개발·QA에 전달 |
| INT-03 / M1-CORE · 03 코어 | 의존 관계·데이터·전투 결과 계약 | `work/roles/core` · `feature/core/intake` | SYS/스토리 합의 후 전투 결과 1회 발행, 장착·보상 상태와 무관한 UI 수식 제거 |
| INT-04 / M1-CLIENT · 04 클라이언트 | 입출력·메뉴·텍스트·오디오 경로와 재현 | `work/roles/content` · `feature/content/intake` | 먼저 무음으로 기동 가능하게 복원. 이후 공통 계약에 의뢰 1개·마을 귀환·취소 UI 연결 |
| INT-05 / M1-FQA · 05 기능 QA | Release 빌드, PTY·리디렉션·DLL 모델 관측 | `work/roles/functional` · `qa/functional/intake` | Test의 정확한 SHA에서 무음 배포·오디오 포함·MP 경계·쌍방 직업 보상·CLI 종료를 자동 검증 |
| INT-06 / M1-PQA · 06 플레이 QA | 일반·군 직업 실제 플레이와 UI 발견 사항 | `work/roles/playtest` · `qa/playtest/intake` | 같은 Test SHA의 새 캐릭터로 수락·취소·두 보고처·재방문, 보상 중복과 다음 행동 가독성 검증 |

## 실제 협업 방식

이번 실행 환경은 PM 포함 동시 실행 4개까지였다. 6개 직무에 독립 작업 세션을 순차 배치했고, 시스템·콘텐츠 기획자는 의뢰 조건을 직접 조율했다. 기능 QA는 원본 및 오디오 배치본의 경로를 플레이 QA에게 직접 전달했다. 브랜치·worktree는 세션 종료 후에도 남는다. 다음 작업은 역할 지침과 최신 Test SHA, 이 보드, 인수 PR을 읽고 새 작업 ID를 발급해 이어간다. 에이전트가 상시 백그라운드에서 실행되는 구성은 아니다.

## 인계·의존성

인계에 작업 ID, 담당, 관련 스펙, 목적, 범위, 선행 작업, 기대 결과, 검증 기준, 브랜치·SHA, 발생 문제와 후속 작업을 기록한다. 기획 확인 → PM 스펙 고정 → 코어·콘솔 구현 → Test PR → 독립 QA → 검증 제품만 Develop PR 순서로 진행한다. 공통 문서를 쓰는 역할끼리는 PM이 소유 파일을 지정한다.

| 추적 | 현재 상태 | 다음 행동 |
| --- | --- | --- |
| [기본 배포 진행 차단](https://github.com/chuaknoel/TeamRpg/issues/1) | Critical/P0 · 독립 재현 | 착수 승인 후 무음 fallback 또는 권리 확인한 자산 배치, 빈 출력 폴더에서 재검증 |
| [입출력 예외](https://github.com/chuaknoel/TeamRpg/issues/2) | 2차 예외 재현 | 터미널/EOF/파이프 정책 확정, 상태와 종료값 검사 |
| [몬스터 공격](https://github.com/chuaknoel/TeamRpg/issues/7) · [장착 표시](https://github.com/chuaknoel/TeamRpg/issues/8) | 기준 DLL·정상 플레이에서 각각 재현 | 이전 상태를 고정하고 최신 승인 스펙으로 수정·검증 |
| 외부 자산·팀 코드 권리 | 원본 라이선스 및 음원 출처 확인 대기 | 디렉터와 PM이 사용 가능한 범위를 기록. 확인되지 않은 음원은 출시 묶음에서 보류 |
| 출시 | 후보 없음 | [출시 기준](release/RELEASE_CRITERIA.md) 충족 후 별도 승인 |
