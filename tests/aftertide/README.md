# 후속 원정의 실제 콘솔 회귀

Windows에서 Python 3.10 이상과 게임이 요구하는 .NET 8 런타임으로 실행한다. 외부 파이썬 패키지는 필요 없다. 모든 플레이를 별도 `TEAMRPG_SAVE_DIR`에서 실행한다. 새 증거 폴더를 지정하면 각 입력의 실제 시각, 터미널 출력, 저장, 검증 결과가 남는다. 이전 기록을 재현할 때마다 새 폴더를 쓴다.

```powershell
python tests/aftertide/opening.py C:/qa/published/TeamRpg.exe C:/qa/evidence/opening --key q --samples 3
python tests/aftertide/play.py C:/qa/published/TeamRpg.exe C:/qa/slots/M10-private.json C:/qa/evidence/ch11-private 11 --target c11.lane=hinge --mistake floor
python tests/aftertide/play.py C:/qa/published/TeamRpg.exe C:/qa/evidence/ch11-private/slot/save.json C:/qa/evidence/ch12-private 12 --target c12.supper=swap --target c12.gift=cloth --mistake first --town-next
python tests/aftertide/hub.py C:/qa/published/TeamRpg.exe C:/qa/evidence/new-town
python tests/aftertide/hub.py C:/qa/published/TeamRpg.exe C:/qa/evidence/field --source C:/qa/evidence/ch12-private/slot/save.json --field
python tests/aftertide/requests_play.py C:/qa/published/TeamRpg.exe C:/qa/slots/M15.json C:/qa/evidence/wheel quiet-wheel wrap
python tests/aftertide/legacy.py C:/qa/published/TeamRpg.exe tests/m3/fixtures/crown-v1.json C:/qa/evidence/from-m2 --last 16
python tests/aftertide/play.py C:/qa/published/TeamRpg.exe C:/qa/slots/M15.json C:/qa/evidence/pier 16 --target c16.loan=token --target c16.pier=disperse
python tests/aftertide/test_routes.py
```

`opening.py`는 매번 새 슬롯에 같은 이름·수렵꾼을 입력한다. 실행부터 타이틀·첫 정착지 메뉴·첫 상태 보기까지를 기본 대사 속도로 잰다. 기존 G, 새 Q, 일반 입력 X를 각각 선택할 수 있다. 측정에는 게임 초기화와 터미널 응답이 포함된다. 사람이 읽거나 생각하는 시간을 재는 실험은 아니다. 화면을 25ms 간격으로 관찰하므로 25ms 부근의 값은 그 간격 안에서 응답이 나타났다는 뜻이다.

`play.py`에는 직전 장을 실제로 완료한 저장을 입력한다. 저장된 선택과 공개 범위로 가능한 모든 상태의 다음 선택을 열거한 뒤 역방향으로 종결에 도달 가능한지 검사한다. 본편을 마치고 다시 방문한 장면도 이 검사에 포함된다. 이 중 지정한 결과에 이르는 경로를 실제 게임에서 플레이한다. 입력 오류 뒤 저장 불변, 프로그램 종료 뒤 같은 중간 지점 복구, 이전 장 사실·동의 범위·장비 보존, 이번 결과에 맞는 회고와 다음 장 개방을 확인한다. `--mistake`는 같은 화면으로 돌아오는 극중 오답의 선택 ID다. 최단 경로 길이의 기본 상한은 3결정이다. 프로그램이 자료에서 계산한 상태 수와 실제 플레이한 경로 수는 결과에 각각 기록한다.

`hub.py`는 80×24 창에서 현재 장까지 열린 주민만 목록에 표시되는지 확인한다. 새 플레이에서는 정착지 15번, 후속 장 현장에서는 N 한 번의 입력으로 목록에 도달하는지 센다. 주민을 이름·번호로 선택해 질문을 전부 묻고 조건부 답변을 저장값과 비교한다. 잘못된 이름·질문, L로 목록 이동, 0으로 원위치 복귀, 전후 저장 불변을 검사한다.

`requests_play.py`는 선택한 주민 부탁 한 가지를 실제로 보류한 뒤 수락한다. 수락·준비 각각의 저장에서 프로그램을 재기동하고 전달을 마친다. 선택한 방법의 주민별 후일담을 확인하고 각 단계의 저장을 남긴다. 부탁 외의 장 기록, 골드·경험치, 소지품과 장비는 원본과 대조한다.

`legacy.py`는 M2의 v1 완성 기록에서 시작해 3장의 길잡이 구조와 면담을 수행한다. 그 뒤 같은 실행·슬롯에서 지정한 마지막 장까지 플레이한다. 왕실 공개와 가족 밀봉에 대해 각각 실행하면 서로 다른 3장 진입, 4장 보고, 10장 운항·보관 방식과 마지막 장 회고를 확인할 수 있다.

부두에서 `c16.pier=watch`를 선택하면 빛을 관찰하고 `disperse`를 고르면 실제 전투를 조작한다. 두 경우 모두 장부로 돌아갔다가 다시 부두를 열어 전투 선택지가 사라졌는지, 보상이 중복되는지 확인한다. `test_routes.py`는 자유 왕복 경로와 끝이 없는 선택 분기를 각각 작은 자료로 구성해 경로 검사기 자체를 확인한다.

`terminal.py`와 `console_host.py`는 이전 시즌 검증에서 사용한 Windows ConPTY 드라이버다. 제품 파일과 저장 원본을 수정하지 않는다. 테스트에서 빠른 출력·무음을 쓸 때도 진행 결과는 게임의 키보드 입력과 게임 자체의 저장으로 생성한다.

`field_save.py <실행파일> <5장 repair 세이브> <새 증거 폴더>`는 부잔교 수리와 바로 다음 장 진입 직전에 각각 Windows 파일 잠금을 건다. 저장 거절 사유가 같은 현장에 표시되는지, 잠금을 풀면 한 번의 입력으로 진행되고 기존 기록이 보존되는지 검사한다.
