#requires -Version 7.4
param([Parameter(Mandatory)][string] $PublishDir)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$PublishDir = (Resolve-Path -LiteralPath $PublishDir).Path
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $PublishDir 'TeamRpg.dll'))
$results = [Collections.Generic.List[object]]::new()

function Check([string]$CaseLabel, [scriptblock]$Body) {
    try {
        & $Body
        $results.Add([pscustomobject]@{ Test = $CaseLabel; Passed = $true; Error = '' })
    } catch {
        $results.Add([pscustomobject]@{ Test = $CaseLabel; Passed = $false; Error = $_.Exception.Message })
    }
}

function Expect([bool]$Condition, [string]$Reason) {
    if (!$Condition) { throw $Reason }
}

function Capture-Console([string[]]$Lines, [scriptblock]$Run) {
    $previousInput = [Console]::In
    $previousOutput = [Console]::Out
    $reader = [IO.StringReader]::new(($Lines -join "`n") + "`n")
    $writer = [IO.StringWriter]::new()
    try {
        [Console]::SetIn($reader)
        [Console]::SetOut($writer)
        & $Run | Out-Null
        return $writer.ToString()
    } finally {
        [Console]::SetIn($previousInput)
        [Console]::SetOut($previousOutput)
        $reader.Dispose()
        $writer.Dispose()
    }
}

function Expect-Campaign($Campaign, [int]$Stage, $Recipient, [int]$Permits) {
    Expect ([int]$Campaign.Stage -eq $Stage) "진행 단계 불일치: $($Campaign.Stage)"
    Expect ($Campaign.Recipient -eq $Recipient) "보고처 불일치: $($Campaign.Recipient)"
    Expect ($Campaign.PermitCount -eq $Permits) "열람증 수량 불일치: $($Campaign.PermitCount)"
}

foreach ($target in [TeamRpg.ReportTarget]::Crown, [TeamRpg.ReportTarget]::Family) {
    Check "원정대 의뢰 · $target 보고 및 재방문" {
        $campaign = [TeamRpg.CampaignProgress]::new()
        Expect-Campaign $campaign 0 $null 0
        Expect (!$campaign.ReadLedger() -and !$campaign.InspectSite($true) -and !$campaign.Report($target)) '선행 의뢰 없이 진행됨'
        Expect-Campaign $campaign 0 $null 0
        Expect ($campaign.Accept() -and !$campaign.Accept()) '수락 또는 중복 수락 판정'
        Expect (!$campaign.InspectSite($true)) '장부 확인 전 승리가 인정됨'
        Expect-Campaign $campaign 1 $null 0
        Expect ($campaign.ReadLedger() -and !$campaign.ReadLedger()) '장부 처리 횟수'
        Expect (!$campaign.InspectSite($false) -and !$campaign.Report($target)) '쉬운 승리·관측패 조건 생략됨'
        Expect-Campaign $campaign 2 $null 0
        Expect ($campaign.InspectSite($true) -and !$campaign.InspectSite($true)) '관측패 중복 회수'
        $invalid = [Enum]::ToObject([TeamRpg.ReportTarget], 9)
        Expect (!$campaign.Report($invalid)) '정의되지 않은 보고처가 허용됨'
        Expect-Campaign $campaign 3 $null 0
        Expect ($campaign.Report($target)) '첫 보고 실패'
        Expect (!$campaign.Report([TeamRpg.ReportTarget]::Crown) -and !$campaign.Report([TeamRpg.ReportTarget]::Family)) '중복 보고 허용됨'
        Expect-Campaign $campaign 4 $target 1
    }
}

$caseType = $assembly.GetType('TeamRpg.FieldCasebook', $true)
$openCasebook = $assembly.GetType('TeamRpg.FieldCaseConsole', $true).GetMethod('Open')
foreach ($choice in 0, 1) {
    Check "사건철 · 세 사건의 판결 $($choice + 1), 해금·취소·재방문" {
        $book = [Activator]::CreateInstance($caseType, $true)
        $cases = @($book.Cases)
        Expect ($cases.Count -eq 3) '사건 수가 3개여야 함'
        for ($i = 0; $i -lt $cases.Count; $i++) {
            $case = $cases[$i]
            $stage = @(0, 2, 4)[$i]
            $menu = [string]($i + 1)
            Expect ($case.OpeningStage -eq $stage -and $case.Witnesses.Count -eq 2 -and $case.Verdicts.Count -eq 2) '사건의 해금 단계/증언/판결 수 불일치'
            if ($stage -gt 0) {
                $log = Capture-Console @($menu, '0') { $openCasebook.Invoke($null, @($book, [int]($stage - 1))) }
                Expect ($log.Contains('더 진행') -and $null -eq $book.GetVerdict($case.Id)) '잠긴 사건이 열림'
            }
            $cancel = Capture-Console @($menu, '3', '1', '3', '0', '0', '0') { $openCasebook.Invoke($null, @($book, $stage)) }
            Expect (!$cancel.Contains('[사건 종결]') -and $book.ClosedCount -eq $i) '증언 전 판결 또는 취소 시 종결'
            $flow = @($menu, '1', '2', '3', [string]($choice + 1), $menu, '0')
            $log = Capture-Console $flow { $openCasebook.Invoke($null, @($book, $stage)) }
            $verdict = $case.Verdicts[$choice]
            Expect ($log.Contains($case.Witnesses[0].Testimony) -and $log.Contains($case.Witnesses[1].Testimony)) '증언 미출력'
            Expect ($log.Contains($verdict.Outcome) -and $log.Contains($verdict.Echo)) '판결 결과 또는 재방문 대사 누락'
            Expect ($book.ClosedCount -eq ($i + 1) -and $book.GetVerdict($case.Id).Label -eq $verdict.Label) '판결 결과·횟수 불일치'
            Expect (!$book.Conclude($case.Id, $stage, 1 - $choice)) '두 번째 판결 허용'
        }
    }
}

$jobs = @(
    @('검투사',150,50,15,10,20,30),
    @('수렵꾼',120,80,18,6,15,27),
    @('암살자',100,70,20,4,10,36),
    @('육군 이등별',15000,8000,2000,1000,50,10000)
)
foreach ($job in $jobs) {
    Check "직업 · $($job[0]) 기본 능력·MP 경계" {
        $name, $hp, $mp, $attack, $defense, $cost, $damage = $job
        $player = [TeamRpg.Player]::new('QA', $name)
        Expect ($player.Health -eq $hp -and $player.Mana -eq $mp -and $player.BaseAttack -eq $attack -and $player.BaseDefense -eq $defense) '초기 직업 능력치 불일치'
        $enemy = [TeamRpg.Monster]::new('표적', 1, 0, 4, 0, 0)
        $player.Mana = $cost - 1
        Expect ($player.UseSpecialSkill($enemy) -eq 0 -and $player.Mana -eq ($cost - 1) -and $enemy.Health -eq 1) 'MP 부족 시 상태 변경'
        $player.Mana = $cost
        Expect ($player.UseSpecialSkill($enemy) -eq $damage -and $player.Mana -eq 0 -and $enemy.Health -eq 0) 'MP 정확히 충족 또는 HP 하한 오류'
    }
}

Check '전투 · 적별 독립 공격, 사망하면 행동 생략' {
    $player = [TeamRpg.Player]::new('QA', '검투사')
    $player.BaseDefense = 5
    $rng = [Random]::new(3177)
    $expectedRng = [Random]::new(3177)
    foreach ($strength in 4, 29) {
        $enemy = [TeamRpg.Monster]::new('서로 다른 적', 100, 0, $strength, 0, 0)
        $before = $player.Health
        $expected = [Math]::Max(1, [Math]::Floor($strength * (0.9 + 0.2 * $expectedRng.NextDouble())) - 5)
        $enemy.EnemyAttack($player, $rng)
        Expect ($before - $player.Health -eq $expected) "공격력 $strength 적의 순차 난수 피해 불일치"
    }
    $enemy.Health = 0
    $before = $player.Health
    $enemy.EnemyAttack($player, $rng)
    Expect ($player.Health -eq $before) '죽은 적이 반격함'
    $enemy.Health = 100
    $player.Health = 0
    $enemy.EnemyAttack($player, $rng)
    Expect ($rng.NextDouble() -eq $expectedRng.NextDouble()) '사망 후 공격 굴림이 발생함'
}

Check '전투 · MP/포션 부족과 잘못된 대상은 턴을 쓰지 않는다' {
    $game = [TeamRpg.Game]::Instance
    $player = [TeamRpg.Player]::new('QA', '검투사')
    $game.player = $player
    $enemy = [TeamRpg.Monster]::new('전투 참가', 100, 0, 4, 0, 0)
    $outside = [TeamRpg.Monster]::new('전투 외부', 100, 0, 4, 0, 0)
    $game.monstersInBattle.Clear()
    $game.monstersInBattle.Add($enemy)
    $battle = [TeamRpg.Battle]::new()
    $player.Mana = 19
    foreach ($action in [TeamRpg.BattleAction]::Skill, [TeamRpg.BattleAction]::HealthPotion, [TeamRpg.BattleAction]::ManaPotion) {
        Expect (!$battle.TryPlayerAction($enemy, $action)) "거절 대상 행동 확정: $action"
    }
    Expect (!$battle.TryPlayerAction($outside, [TeamRpg.BattleAction]::Attack)) '전투 외부 대상 공격 허용'
    Expect ($enemy.Health -eq 100 -and $outside.Health -eq 100 -and $player.Health -eq 150 -and $player.Mana -eq 19) '실패 행동이 전투 상태를 바꿈'
    $player.Mana = 20
    Expect ($battle.TryPlayerAction($enemy, [TeamRpg.BattleAction]::Skill) -and $enemy.Health -eq 70 -and $player.Mana -eq 0) '정상 행동 확정 또는 피해·MP 중복'
}

Check '장비 · 슬롯 교체, 상태 출력, 장착품 판매 거부' {
    $player = [TeamRpg.Player]::new('QA', '검투사')
    $a = [TeamRpg.Item]::new([TeamRpg.JobOption]::Gladiator, '검투사', 'QA 훈련검', '', 3, 0, 100, $true, $false)
    $b = [TeamRpg.Item]::new([TeamRpg.JobOption]::Gladiator, '검투사', 'QA 정예검', '', 6, 0, 200, $true, $false)
    $catalog = [Collections.Generic.List[TeamRpg.Item]]::new()
    $catalog.Add($a)
    $catalog.Add($b)
    $shop = [TeamRpg.Shop]::new($catalog, $player)
    Expect (!$player.EquipItem($a)) '소유하지 않은 장비 착용'
    $player.inventory.Add($a)
    $player.inventory.Add($b)
    Expect ($player.EquipItem($a) -and $player.EquipItem($b)) '소유 장비 교체 실패'
    $attack = [TeamRpg.Player].GetProperty('attack').GetValue($player)
    Expect ($attack -eq 21 -and !$player.IsEquipped($a) -and $player.IsEquipped($b)) '능력치 또는 슬롯 중복'
    $status = Capture-Console @() { $player.DisplayStatus() }
    Expect ($status.Contains($b.Name) -and !$status.Contains($a.Name)) '상태창과 슬롯 불일치'
    Expect (!$shop.TrySellItem($b) -and $player.Gold -eq 0 -and $player.inventory.Count -eq 2) '착용품 판매 허용 또는 상태 변경'
    Expect ($shop.TrySellItem($a) -and $player.Gold -eq 50 -and $player.UnequipItem($b)) '이전 무기 판매 또는 현재 장비 해제 실패'
    Expect (![bool]$player.IsEquipped($b) -and [TeamRpg.Player].GetProperty('attack').GetValue($player) -eq 15) '해제 후 보너스 잔존'
}

foreach ($name in '검투사','육군 이등별') {
    Check "포션 · $name 2개 구매→1개 판매→나머지 사용" {
        $army = $name -eq '육군 이등별'
        $player = [TeamRpg.Player]::new('QA', $name)
        $catalog = [Collections.Generic.List[TeamRpg.Item]]::new()
        $potion = [TeamRpg.Item]::new([TeamRpg.JobOption]::Potion,'포션','엘릭서','',0,0,1000,$false,$false)
        $catalog.Add($potion)
        $shop = [TeamRpg.Shop]::new($catalog, $player)
        if (!$army) {
            $player.Gold = 999
            Expect (!$shop.TryBuyPotion($potion) -and $player.Gold -eq 999 -and $player.inventory.Count -eq 0) '잔액 부족 구매가 상태를 바꿈'
        }
        $player.Gold = 2000
        Expect ($shop.TryBuyPotion($potion) -and $shop.TryBuyPotion($potion)) '연속 구매 거절'
        $expectedGold = if ($army) { 2000 } else { 0 }
        Expect ($player.Gold -eq $expectedGold -and $player.GetPotionCount('HP') -eq 2) '구매 수량·골드 불일치'
        Expect ($shop.TrySellItem($player.inventory[0])) '포션 1개 판매 실패'
        $expectedGold = if ($army) { 2000 } else { 500 }
        Expect ($player.GetPotionCount('HP') -eq 1 -and $player.Gold -eq $expectedGold) '판매 후 수량/골드 불일치'
        $player.Health = 1
        Expect ($player.UsePotion('HP') -and $player.Health -eq 51 -and $player.GetPotionCount('HP') -eq 0) '남은 포션 사용 실패'
    }
}

Check '배포 데이터 · 장면, 직업, 누적 세계관 및 QA 자산 제외' {
    $data = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $PublishDir 'Content/campaign.ko.json') | ConvertFrom-Json -AsHashtable
    foreach ($scene in 'notice','ledger','site','crown','family','epilogueCrown','epilogueFamily') {
        Expect (![string]::IsNullOrWhiteSpace($data.scenes[$scene].normal) -and ![string]::IsNullOrWhiteSpace($data.scenes[$scene].army)) "$scene 일반/군인 대사 누락"
    }
    foreach ($job in $jobs) { Expect (![string]::IsNullOrWhiteSpace($data.origins[$job[0]])) "$($job[0]) 직업 단서 누락" }
    for ($stage = 0; $stage -le 4; $stage++ ) {
        Expect (@($data.lore | Where-Object { $_.minStage -le $stage }).Count -eq (($stage + 1) * 2)) "단계 $stage 세계관 수 불일치"
    }
    foreach ($file in Get-ChildItem -LiteralPath $PublishDir -Recurse -File) {
        $path = [IO.Path]::GetRelativePath($PublishDir, $file.FullName).Replace('\', '/')
        Expect ($path -notmatch '(?i)(^|/)(tests?|qa|docs|\.github|\.git)(/|$)|\.(ps1|bat|log|cs|md)$|(^|/)[^/]*(cheat|qa[-.]|regression)[^/]*$') "배포본에 개발·검증 자산 포함: $path"
    }
}

Check '콘솔 · 리디렉션과 EOF에서 종료 코드 2' {
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.FileName = Join-Path $PublishDir 'TeamRpg.exe'
    $start.WorkingDirectory = $PublishDir
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = [Text.Encoding]::UTF8
    $start.StandardErrorEncoding = [Text.Encoding]::UTF8
    $process = [Diagnostics.Process]::Start($start)
    try {
        $outTask = $process.StandardOutput.ReadToEndAsync()
        $firstLineTask = $process.StandardError.ReadLineAsync()
        if (!$firstLineTask.Wait(45000)) {
            throw '시작 단계 실패: 45초 동안 대화형 터미널 안내가 도착하지 않음'
        }
        $firstLine = [string]$firstLineTask.GetAwaiter().GetResult()
        Expect ($firstLine.Contains('대화형 터미널')) "시작 단계 실패: stderr 첫 줄 [$firstLine]"
        $errTail = $process.StandardError.ReadToEndAsync()
        $process.StandardInput.Close()
        if (!$process.WaitForExit(5000)) {
            throw '종료 단계 실패: 안내 확인 및 입력 종료 후 5초 안에 프로세스가 종료되지 않음'
        }
        $message = $firstLine + $errTail.Result + $outTask.Result
        Expect ($process.ExitCode -eq 2 -and $message.Contains('대화형 터미널') -and $message -notmatch 'Unhandled exception') "종료 코드 $($process.ExitCode), 출력 $message"
    } finally {
        if (!$process.HasExited) { $process.Kill($true) }
        $process.Dispose()
    }
}

$results | Format-Table -AutoSize -Wrap
$failed = @($results | Where-Object { !$_.Passed })
Write-Host ("M1 회귀: {0}/{1} 통과" -f ($results.Count - $failed.Count), $results.Count)
if ($failed.Count) { exit 1 }
