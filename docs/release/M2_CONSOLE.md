# M2 · 두 가지 필체 콘솔 판정 기록

2026-12-05 KST. 제1장 보고를 보존하고 제2장을 끝까지 조사할 수 있는 Windows 개인 테스트 빌드다. 플레이어는 1장 보고처에 따라 서로 다른 증인과 첫 증거를 만나고, 증언을 공개할지 밀봉할지 결정한다. 3·4장은 [대사와 플롯 원고](../design/M2_STORY_TREATMENT.md)가 준비됐다.

| 검증 대상 | 실행 결과 |
| --- | --- |
| 기준 빌드 | [제품 Test 8a5b7ae](https://github.com/chuaknoel/TeamRpg/commit/8a5b7ae3098923459c5fcd9c2dbf50c587ebb255)에서 00:26:29~00:26:34 복원·새 Release 빌드·publish. 오류 0개, 경고 34개. DLL SHA-256 `6E08612A3A95CBF46FAAE00FD91FB3B99A296B6B2A92ED33CF00437E17BA9B15`. |
| 회귀 | 기존 15/15, M2 21/21. 저장 파일·손상 백업, 같은 슬롯을 쓰는 세션, 장비·포션·성장 왕복, 보고처와 증언 처리의 네 조합, 재방문 보상을 검사했다. [기능 QA](../qa/M2_FUNCTIONAL.md) · [회귀 PR](https://github.com/chuaknoel/TeamRpg/pull/33) |
| 왕실 회차 | 수렵꾼 Gale이 서고 첫 증거 직후 프로세스를 중단했다. 새 프로세스에서 같은 슬롯을 열어 수로 조사·증언 공개·전멸 공고 정정 완료. 레벨 2, 누적 30 XP, 기본 공격 20. |
| 가족 회차 | 육군 이등별 Star가 수로 첫 증거 이후 정상 종료·재개했다. 서고 조사·증언 밀봉·전멸 공고 정정 완료. 레벨 1, XP 0, HP 15,000, 기본 공격 2,000. [독립 플레이 QA](../qa/M2_PLAYTEST.md) |
| 개인 전달 ZIP | 원본 음원·QA 러너·디버그 심벌 없이 EXE, DLL, 1·2장 JSON, NAudio 고지, 시작 안내를 포함한다. 실제 ZIP을 다시 풀어 15+21건과 DLL 해시를 확인했다. ZIP SHA-256 `398E16B6185721370AC629906ACB102FE27745282AC18D3504F2A25854AC46A4`. |
| 승격 조건 | 기능·플레이 QA의 증거와 제품 변경을 선별해 Develop에서 Windows CI를 재실행한다. 디렉터가 Main 반영을 승인한다. [개인 Fork Actions](https://github.com/chuaknoel/TeamRpg/actions?query=branch%3Adevelop) |

기본 경로는 1슬롯·1백업이다. 전투 도중 종료하면 살아서 기록된 최근 체크포인트에서 이어진다. 전 난이도 장시간 플레이, 실제 음원, 타 OS, 팀 원본의 외부 배포 권리는 이번 판정의 범위 밖이다. [잔여 항목](../qa/KNOWN_ISSUES.md)
