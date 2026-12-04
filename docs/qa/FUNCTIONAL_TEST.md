# 최초 기능 검증 기록

원본 `9720e0f24ee356996700a78ca082e3b07acc1e53` · Agent 05 · Windows x64 · Release · 제품 소스 변경 0. 프로그램 진입점을 사용한 터미널 실행과 DLL의 메서드를 직접 호출한 실험을 구별한다.

## 빌드와 실행

| ID | 실제 수행 | 관찰값과 판정 |
|---|---|---|
| F01 | Microsoft 공식 8.0 릴리스 메타데이터의 win-x64 ZIP SHA-512 대조, 로컬 SDK 기동 | 8.0.428, 체크섬 일치. 기본 시스템 dotnet에는 SDK가 없고 .NET 8 런타임 8.0.23이 설치되어 있었다. |
| F02 | NuGet.org에서 `dotnet restore TeamRpg.csproj` 후 `dotnet build TeamRpg.csproj -c Release --no-restore` | 복원·빌드 성공. NAudio 2.2.1, net8.0. 경고 51, 오류 0. nullable 초기화·대입 및 미사용 필드 등. 기존 자동 테스트 프로젝트와 CI 워크플로는 발견되지 않았다. |
| F03 | 원본 Release EXE를 Windows PTY에서 실행. 시작 키 → 이름 QA → 1 → 일반 키 | 타이틀, 검투사, HP 150/150·MP 50/50, 무딘 강철검/패디드 아머 지급. 서장 진입 시 오류 화면에 `Audio/jobstory.wav` 경로 누락. 종료 키 후 프로세스 코드 0. 첫 메뉴 도달 실패. 1회 실행. |
| F04 | F03 출력 디렉터리를 복사한 뒤 원본 `Audio.zip`을 **사본에만** 해제. 같은 EXE, 이름 AudioQA, 같은 직업·일반 키 | ‘검투사: 모래 위의 투혼’과 서장 첫 대사·계속 키 안내 도달. 관측 후 QA가 중단. 일반 서장 진입만 통과. 음원이 실제 들렸는지는 미검증. |
| F05 | 수정하지 않은 기본 EXE에 stdin/stdout/stderr 파이프를 연결하고 stdin을 닫음 | ‘핸들이 잘못되었습니다.’ → 예외 처리기의 `Console.ReadKey`에서 InvalidOperationException → 종료 -532462766. 이 조건의 자동 입력 실패 1회. |

F03의 경로는 실행 파일 기준 `Audio/jobstory.wav`다. 프로젝트 파일에는 음원 배치 설정이 없었다. F04의 ZIP에는 `battlemain.wav`, `battlestart.wav`, `hotelshop.wav`, `jobstory.wav`, `Main.wav`가 들어있다. 두 실행에 사용한 TeamRpg.dll의 사본 SHA-256은 `90FB84B7D35C3C32C598E4AB7EBA7F409AC9104C8E41AAD181D515702335B412`이다. 컴파일 환경에 따라 빌드 해시는 달라질 수 있다.

## 동일 Release DLL의 상태 확인

PowerShell 7.6.9/.NET 10.0.14 프로세스에서 `Assembly.LoadFrom`으로 같은 DLL을 읽어 직업별 `new Player("QA", job)`를 생성했다. 대상은 HP 12,000, 방어력 0의 `Monster`다. 각 행은 초기 스탯 → 첫 `UseSpecialSkill(target)`의 관측값이다.

| 직업 | HP / MP / 기본 공격 / 방어 | 피해 | 남은 MP | 남은 대상 HP |
|---|---|---:|---:|---:|
| 검투사 | 150 / 50 / 15 / 10 | 30 | 30 | 11,970 |
| 수렵꾼 | 120 / 80 / 18 / 6 | 27 | 65 | 11,973 |
| 암살자 | 100 / 70 / 20 / 4 | 36 | 60 | 11,964 |
| 육군 이등별 | 15,000 / 8,000 / 2,000 / 1,000 | 10,000 | 7,950 | 2,000 |

네 직업 모두 MP를 0으로 설정하고 다시 시전했을 때 반환 피해 0, 대상 HP 유지. 검투사에게 `EarnExperience(1000)` 호출 후 경험치 1000, 레벨 1. HP 1에서 `TakeDamage(999)` 후 HP 0, `IsAlive() == false`였다. 직접 호출로는 메뉴를 통한 해금을 검증할 수 없다.

서로 공격력이 1,000과 10인 생존 몬스터를 전투 목록에 넣고 마지막 생성값인 `Game.monsterAttack = 10`으로 맞췄다. 마지막 적의 `EnemyAttack` 호출 결과 두 적 모두 피해 9로 출력되었다. 방어 10 검투사에게 1씩 적용되어 HP 150 → 148. 원본 RNG 사용이므로 절대 난수는 달라져도 동일 턴 두 적이 같은 공유 수치를 쓰는지 대조할 수 있다.

상점·여관·모든 스토리 분기, 무음 장치, 다른 OS, 장시간 플레이는 Agent 05의 이 검증에서 미수행이다. 플레이 QA의 독립 관찰과 합산할 때 같은 실행을 중복 집계하지 않는다.
