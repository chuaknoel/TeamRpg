# TeamRpg · Into the Abyss

팀 텍스트 알피지 과제에서 시작한 한국어 C# 콘솔 RPG다. 실종된 선발대를 조사하라는 국왕의 칙서를 받은 주인공이 심연의 정착지에서 던전을 탐사한다.

[원본 팀 저장소](https://github.com/choijiho0925/TeamRpg) · [개인 개발 Fork](https://github.com/chuaknoel/TeamRpg) · [최초 상태와 기여 내역](docs/BASELINE.md) · [최초 인수 보고](docs/INTAKE_REPORT.md)

## Windows에서 기준 버전 실행

Windows x64 대화형 터미널과 .NET 8 SDK가 필요하다. 검증에는 SDK 8.0.428과 NAudio 2.2.1을 사용했다. 아래 명령은 저장소 루트 기준 PowerShell 명령이다.

```powershell
dotnet restore .\TeamRpg.csproj
dotnet build .\TeamRpg.csproj -c Release --no-restore
Expand-Archive -LiteralPath .\Audio.zip -DestinationPath .\bin\Release\net8.0 -Force
Copy-Item -LiteralPath .\HighNoon.mp3 -Destination .\bin\Release\net8.0\Audio\HighNoon.mp3
```

군 테마를 사용할 경우 Git LFS로 `armytiger.wav` 실물을 체크아웃한 뒤 `bin/Release/net8.0/Audio/`에 복사한다. Git 포인터 텍스트는 WAV로 재생할 수 없다. 원본 프로젝트 파일은 음원을 출력 폴더에 자동으로 배치하지 않는다. Windows 오디오 출력 장치가 필요하며, 리소스를 수동 배치한 조건별 실제 결과는 [기능 QA](docs/qa/FUNCTIONAL_TEST.md)와 [플레이 QA](docs/qa/PLAYTEST_REPORT.md)를 참조한다.

```powershell
.\bin\Release\net8.0\TeamRpg.exe
```

이름·마을 메뉴는 문자 입력과 Enter, 이야기 진행과 전투 대상 선택은 즉시 키 입력을 사용한다. 기준 버전에서 표준 입출력 리디렉션은 예외가 발생한다.

## 개발과 운영

`main`은 팀의 마지막 커밋을 보존한다. 인수 문서와 이후 변경은 개인 Fork의 역할 브랜치에서 PR로 검토한다. [작업 규칙](AGENTS.md), [작업 보드](docs/TASK_BOARD.md), [로드맵](docs/ROADMAP.md), [출시 기준](docs/release/RELEASE_CRITERIA.md)을 따른다. 기존 코드와 음원의 수정·재배포 권한은 [기준 기록](docs/BASELINE.md)에서 추적한다.
