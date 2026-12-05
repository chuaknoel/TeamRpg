# 콘솔 버전 판정 기록

Windows 플레이어판의 최신 검증 기록은 [M27 최종 QA와 배포 인수 검사](M27_WINDOWS.md)에 있다. [M3 · 이름 없는 길잡이](M3_CONSOLE.md)와 [M2 · 두 가지 필체](M2_CONSOLE.md)는 해당 빌드의 검증 기록이다. 아래는 최초 개인 테스트 빌드의 당시 기록이다.

## M1 · 마지막 점호

2026-12-04 KST. 개인 Fork용 Windows 콘솔 개발 후보. [인수 기준](../qa/INTAKE_CHECKPOINT.md)의 기본 출력은 직업 서장에서 멈췄다. 이번 후보는 원본 음원을 동봉하지 않고 새 캐릭터로 첫 장과 기존 비밀 결말에 도달한다.

| 판정 항목 | 결과와 근거 |
| --- | --- |
| 범위 | [1장 및 후속 세 장의 기획](../design/MAIN_SCENARIO.md). 이번 구현은 1장, 독립 사건 3편, 직업 단서 4개, 수첩 기록 10개. |
| 소스 | 제품 [Test b921849](https://github.com/chuaknoel/TeamRpg/commit/b921849624cf014fb9368a02c184de7fc7049132). 기획·사건철·코어·클라이언트 PR #13~17. |
| 기능 QA | 새 Windows Release 복원·빌드·publish 성공, 오류 0·경고 35. 자동 15/15. 필수 JSON 누락은 종료 1, 파이프는 종료 2. [독립 기능 검사](../qa/M1_FUNCTIONAL.md) · [Windows CI](https://github.com/chuaknoel/TeamRpg/actions/runs/47356173457) |
| 플레이 QA | 암살자 왕실 보고, 육군 이등별 가족 보고로 각각 완주. 진행 취소·재방문, 서고 열람증 1개, 포병 피해 10,000, 사건 3편 각 두 결말, 기존 비밀 결말 Y/N 확인. [독립 플레이 기록](../qa/M1_PLAYTEST.md) |
| 패키지 | Windows x64, .NET 8 런타임 필요. 캠페인 JSON·실행 파일·NAudio DLL과 라이선스 안내를 포함한 개인용 ZIP. QA 스크립트·디버그 심벌·원본 음원 제외. DLL SHA-256 `4A46F0E9BBFDD0B79AC99FCD7DA0767B33103887A41C547D97BB3695D684C402`. |
| 미해결 | 검증 범위 내 Critical/High 0건. 4번 직업의 연출 문구, 컴파일 경고, 장시간·타 OS·실제 음원 청취, 저장·재개를 [잔여 목록](../qa/KNOWN_ISSUES.md)에서 관리한다. |
| 통합과 출시 | 검증한 기획·제품·영구 회귀·보고서만 선별 승격한다. [Develop의 검증 실행](https://github.com/chuaknoel/TeamRpg/actions?query=branch%3Adevelop)과 PR 이력에서 최종 통합 시점과 SHA를 확인할 수 있다. Main 머지는 총괄 디렉터 승인 사항이다. 팀 코드의 외부 배포와 음원 이용은 별도로 권리를 확인해야 한다. |

게임은 현재 세션 안에서 선택과 보상을 기억한다. 2~4장의 사건을 구현하고 이어 플레이하려면 M2에서 저장 및 재개 규격을 먼저 확정한다. [로드맵](../ROADMAP.md)
