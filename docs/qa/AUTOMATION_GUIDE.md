# 빌드 재현과 CI 구축안

기준 커밋에는 자동 테스트 프로젝트, GitHub Actions, global.json 및 NuGet 잠금 파일이 없다. 아래 로컬 명령은 Windows x64와 .NET SDK 8.0.428에서 실행한 복원·Release 빌드 순서다. NuGet 원본은 nuget.org, 직접 종속성은 NAudio 2.2.1이다.

```powershell
dotnet --info
dotnet restore TeamRpg.csproj
dotnet build TeamRpg.csproj -c Release --no-restore
.\bin\Release\net8.0\TeamRpg.exe
```

이번 인수는 같은 SDK의 작업 폴더 설치본과 전용 NuGet 캐시를 사용했다. 첫 실행은 추가 에셋 없이 검증한다. 음원 배치 효과를 비교하려면 원본 Release 디렉터리를 별도 장소에 복사하고 저장소 루트에서 다음을 수행한다. 사본 경로는 실제 위치로 설정한다.

```powershell
$copy = Join-Path $env:TEMP ([Guid]::NewGuid().ToString())
Copy-Item -Recurse -LiteralPath 'bin/Release/net8.0' -Destination $copy
tar.exe -xf Audio.zip -C $copy
& (Join-Path $copy 'TeamRpg.exe')
```

일반 입력 `아무 키 → QA Enter → 1 Enter → 일반 키`로 서장 첫 화면을 확인한다. 텍스트가 길어지는 지점은 다음 프롬프트를 기다린다. 입력 리디렉션은 기준 빌드에서 실패했다. 종료 코드 0만으로 통과 판정하면 F03을 놓친다.

## 승인 후 도입 순서

1. **복원·빌드.** Windows 러너에 검증된 8.0 SDK를 명시하고 `test`, `develop` 대상 PR에서 restore/build한다. 실제 테스트 수, 경고, 툴체인, SHA를 저장한다. 패키지 잠금 파일 도입 후 locked mode를 적용한다.
2. **규칙 테스트.** 별도 .NET 테스트 프로젝트에서 일반/특수 직업별 초기 상태·MP 경계·다중 적 공격·장비/골드 변화량을 확인한다. 테스트가 없거나 실행 개수가 0인 경우를 별도 상태로 표시한다.
3. **콘솔 통합.** Windows PTY에서 프롬프트마다 입력을 보내고 오류 화면·예외·타임아웃을 검사한다. 무음/클린 배포와 실제 장치/음원 포함 검증을 분리한다. 파이프 입력과 EOF는 지원 정책이 정해진 뒤 전용 케이스로 검증한다.
4. **제품 산출물 점검.** Develop에서 Release publish → 빈 디렉터리에 배치 → smoke 및 핵심 회귀 재실행. WAV/MP3 라이선스와 빌드 포함 목록은 명시 승인 뒤 반영한다. QA 프로젝트·치트 명령이 들어있지 않고 정식 숨은 직업이 남는지 확인한다.
5. **추가 기능.** 저장·불러오기 추가 후 버전 호환·손상 파일·쓰기 실패, 퀘스트 추가 후 분기/보상 중복·숨은 직업 진행을 검사한다. 승인된 스펙 버전과 결과를 연결한다.

실패 증거에는 명령, 반환 코드, 누락 파일명, 예상 프롬프트, 마지막 화면, 대상 SHA를 남긴다. 로컬 절대경로·개인정보는 제거한다. 이 문서는 CI 제안이며 이 인수 단계에서 원격 워크플로 실행 실적은 없다.
