# 물레에서 안개 나루까지 · 콘솔 플레이 회귀

Windows에서 Python 3.10 이상, 제품용 .NET 8 런타임과 게시한 `TeamRpg.exe`를 사용한다. 앞 시즌 `tests/aftertide`의 ConPTY 및 경로 검사기를 재사용한다. 플레이 원본과 분리된 새 증거 폴더를 실행마다 지정한다. 녹화는 실제 콘솔 입력·출력이며, 기본 대기 없이 재현하기 위해 `--fast --mute`를 적용한다.

```powershell
foreach ($loan in 'token','witness','turn') {
    python tests/lantern/campaign.py C:/qa/published/TeamRpg.exe C:/qa/verified/$loan $loan --with-board
}
python tests/lantern/campaign.py C:/qa/published/TeamRpg.exe C:/qa/verified/postgame turn --with-board --extras
python tests/lantern/board.py C:/qa/published/TeamRpg.exe tests/lantern/fixtures/token.json C:/qa/verified/other-token 17 1
python tests/lantern/resume_board.py C:/qa/published/TeamRpg.exe C:/qa/verified/other-token/accepted.json C:/qa/verified/reconnect split-token pocket
```

`campaign.py`는 M16에서 저장한 세 파일의 SHA-256을 확인하고 각각 동일한 캐릭터·슬롯·프로세스로 17~20장을 완주한다. `--last`로 중간 마일스톤까지 검사할 수 있고, `--source`에는 앞 마일스톤에서 실제로 만든 완료 저장을 지정한다. 세 파일은 마지막 대여 규칙 외에도 공개 범위·이전 부탁·캐릭터 구성이 다르다. 출처는 `fixtures/README.md`에 있다.

각 현장에서 실제로 표시된 선택과 조건 대사를 자료와 대조한다. 표시 신호 및 목표가 본문보다 앞서는지, 장을 닫는 선택에 `[장 마침]`이 붙는지, V와 오입력에서 저장이 유지되는지 확인한다. 완료 뒤에는 N과 이름을 함께 입력해 해당 결정에 응답하는 주민을 직접 만나고 0으로 원위치에 돌아온다. 이후 N을 단독으로 사용해 이번 결정에 조건이 붙은 질문의 대사를 확인한다. 미래 주민이 있으면 이름으로 불러도 차단되는지 검사한다. 장 회고의 실제 문장과 해금 범위도 대조한다.

R 바로가기는 `--with-board`에서 실제로 사용한다. 표시된 부탁 목록을 장 완료도, 대여 규칙, 참여 주민과 기존 완료 기록에 대조한다. 수락을 보류해 돌아온 뒤 다시 수락하고 해결법을 실행하여 전달하며, 관계된 주민의 후일담을 읽는다. 이때 본편 현장·기존 단서·다른 부탁·캐릭터와 소지품 보존을 확인한다. `board.py`로 같은 정책의 다른 방법을 따로 시험하고, `resume_board.py`로 수락과 준비 저장에서 R을 다시 눌러 진행 중인 부탁이 첫 번째에 뜨는지 재현할 수 있다.

`--extras`는 네 장의 선택 후일담까지 읽고 기록을 남긴다. 분기 중 상태를 바꾸지 않고 같은 자리에서 다시 고를 수 있는 오답이 있으면 직접 입력한다. 보고서에서 첫 완료까지 결정 수와 이후 선택, QA용 조작을 구분한다. 상태 수는 원고에서 탐색한 가능한 상태 수이며 실제 플레이한 경로는 `result.json`의 `decisions`와 입력 시각이 있는 `terminal.json`에서 확인한다.
