# 브랜치 및 승격 절차

개인 작업 원격은 `chuaknoel/TeamRpg`다. `upstream`은 원본을 읽기 위한 주소다. PR을 만들 때 GitHub가 선택한 **base repository**를 확인한다. 현재 기본 브랜치는 `main`이다. Git 이름의 대소문자는 실제 저장소 표기를 따른다.

| 브랜치 | 시작점 | 통합 조건 |
| --- | --- | --- |
| `main` | 원본 기준 SHA | PM 완료 판정, Develop에서 PR, 디렉터 출시 승인 |
| `test` | 최초 원본 SHA | 기획·제품·QA 브랜치에서 PR, 검증 대상 SHA 기록 |
| `develop` | 최초 원본 SHA | Test 검증 증거와 승인 제품 변경만 PR, CI·회귀 재실행 |
| `management/<task-id>` | 기준 또는 현 스펙 | PM 문서·인수 통합 |
| `design/system/<task-id>`, `design/content/<task-id>` | 기준 또는 현 스펙 | 규칙·콘텐츠 스펙 PM 검토 |
| `feature/core/<task-id>`, `feature/content/<task-id>` | 승인된 스펙의 기준 | 자체 테스트 및 연관 QA 확인 |
| `qa/functional/<task-id>`, `qa/playtest/<task-id>` | 검증할 Test SHA | 실제 재현 기록·QA 도구 구분 |

역할당 Git worktree 하나를 할당한다. 같은 컴퓨터의 worktree는 Git 객체와 설정을 공유하며 파일과 인덱스는 별개다. 다른 worktree 파일에 쓰려면 PM을 통해 소유권부터 정한다. 인수 브랜치 접미사는 모두 `intake`다.

## Test에서 Develop으로

1. 입력·출력·저장 등 적용 스펙, 검증한 Test SHA, 제품 커밋 목록, 제외할 QA 도구 커밋을 PR 본문에 적는다.
2. 검증된 제품 브랜치 또는 Develop 기반 통합 브랜치에서 제품 커밋만 반영한다. 선택 이식 시 `git cherry-pick -x`로 출처를 남긴다.
3. 제품 경로 diff와 Release 출력물 목록을 대조한다. QA 명령·임시 도구가 없고 정식 이스터에그가 살아 있는지 각각 확인한다.
4. Develop PR CI 및 필수 회귀를 같은 제품 상태로 다시 실행한다. 이후 제품 코드가 달라졌으면 영향 범위에 맞게 Test로 되돌려 재검증한다.

GitHub 권한 및 보호 규칙의 서버 강제 여부와 팀의 운영 규칙은 별도로 관리한다. 이번에 생성한 브랜치만으로 보호 규칙이 적용되지는 않는다.
