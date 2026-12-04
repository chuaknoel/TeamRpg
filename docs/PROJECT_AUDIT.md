# 원본 프로젝트 감사

기준 SHA는 `9720e0f24ee356996700a78ca082e3b07acc1e53`다. 검증 환경과 계층에 따라 결과를 구분한다. 동일한 문제는 Fork의 기존 Issue에서 추적한다.

| ID | 관측 방식 | 발견 사항 및 영향 | 분류·담당 |
| --- | --- | --- | --- |
| A01 | Windows 대화형 Release | 새 빌드에서 검투사 생성 후 프롤로그 음원 누락으로 오류 화면, 키 입력 후 코드 0 종료. 수동 리소스 배치에 의존 | Bug, Critical, P0 · 콘텐츠 개발 [Issue 1](https://github.com/chuaknoel/TeamRpg/issues/1) |
| A02 | 프로세스 표준 입출력 리디렉션 | 콘솔 핸들 오류 후 catch의 ReadKey도 예외, 프로세스 코드 -532462766. 종료 코드만 이용하는 CI가 실제 진행 상태를 판별하기 어려움 | 2차 예외 Bug, Medium, P1 · 콘텐츠 개발 [Issue 2](https://github.com/chuaknoel/TeamRpg/issues/2) |
| A03 | 기준 DLL 모델 실행 + 소스 | 서로 다른 공격력의 적들이 최종 생성 개체의 수치에서 한 번 굴린 같은 공격을 적용. 기준 보상도 마지막으로 지정한 한 건을 참조 | 공격력은 기능 QA 재현 [Issue 7](https://github.com/chuaknoel/TeamRpg/issues/7), 보상 의도는 Specification Check · 코어/시스템 |
| A04 | 실제 플레이 + 소스 | 인벤토리 장착 경로와 플레이어의 장착 목록·판매 가능 상태가 별개. 같은 소모품 구매본의 참조·구매 플래그도 공유 가능 | 상태창의 장착 누락은 플레이에서 재현 [Issue 8](https://github.com/chuaknoel/TeamRpg/issues/8). 포션 참조는 재현 대기 · 코어/콘텐츠 |
| A05 | 소스 | 레벨은 1에서 시작하고 전투 승리의 경험치·레벨업 경로 없음. 칙서와 전단지는 있지만 선발대 조사 및 보고 진행 상태 없음 | 미연결/확장 후보 · 기획 |
| A06 | 소스 | 잘못된 직업 입력이 이등별을 선택. G 안내 뒤에도 칙서 진행. 군 직업의 무료 보급·특수 출력과 별개로 입력 의도 확인 필요 | Specification Check / Improvement · 기획/클라이언트 |
| A07 | 소스·구성 | 싱글턴에서 플레이 상태·UI·오디오가 결합. 저장·테스트·CI 없음. 고정 지연과 ReadKey 혼용으로 입력 재현이 어려움 | Technical Debt · 코어/기능 QA |
| A08 | 원본 트리·패키지 내용 | 팀 코드 라이선스 및 음원 이용권 미확인. 원본은 압축 WAV·루트 MP3·LFS WAV와 실행 시 기대 디렉터리가 다름 | 출시 리스크 · PM/디렉터 |

군 직업의 높은 공격력·무료 서비스는 By Design으로 기록한다. 기준 결함의 수정 커밋은 이번 인수 범위 밖이다. 추가 실측과 상세 분류는 [알려진 이슈](qa/KNOWN_ISSUES.md), [플레이 보고](qa/PLAYTEST_REPORT.md), [시스템 명세](design/SYSTEM_SPEC.md)에 있다.
