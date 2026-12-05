#requires -Version 7.4
param([Parameter(Mandatory)][string] $PublishDir)

$ErrorActionPreference = 'Stop'
$published = (Resolve-Path -LiteralPath $PublishDir).Path
[void][Reflection.Assembly]::LoadFrom((Join-Path $published 'TeamRpg.dll'))
$file = Join-Path $published 'Content/monsters.json'
$catalog = [TeamRpg.EncounterCatalog]::Load($file)
$data = Get-Content -LiteralPath $file -Raw -Encoding utf8 | ConvertFrom-Json
function Expect([bool]$result, [string]$label) {
    if (!$result) { throw $label }
}

# Published M3 inclusive bounds and names. Changing the new data cannot silently change these expectations.
$baselines = @(
    @{ Id='easy'; Names=@('심연의 웅덩이','그림자 손길','메아리치는 공포','부유하는 안광','저주받은 잔해'); Stats=@(15,30,5,15,3,8,1,4,5000,7000) },
    @{ Id='normal'; Names=@('길 잃은 선발대원','공허의 추적자','악몽의 형체','비명 지르는 벽','부서진 파수꾼'); Stats=@(30,50,15,30,8,15,4,8,10000,20000) },
    @{ Id='hard'; Names=@('나락의 거수','만져선 안될 것','울부짖는 심연','첫 번째 악몽','무형의 공포 군주'); Stats=@(50,80,30,50,15,25,8,12,60000,100000) }
)
foreach ($baseline in $baselines) {
    $seen = [Collections.Generic.HashSet[string]]::new()
    $counts = [Collections.Generic.HashSet[int]]::new()
    for ($seed=0; $seed -lt 40; $seed++) {
        $expected=[Random]::new($seed)
        $actual=$catalog.Roll($baseline.Id, [Random]::new($seed))
        Expect ($actual.Count -eq $expected.Next(1,5)) '개체 수 추첨이 바뀜'
        [void]$counts.Add($actual.Count)
        foreach ($monster in $actual) {
            Expect ($monster.Name -eq $baseline.Names[$expected.Next(5)]) '종 선택 순서가 바뀜'
            [void]$seen.Add($monster.Name)
            $offset=0
            foreach ($value in $monster.Health,$monster.Mana,$monster.Attack,$monster.Defense,$monster.RewardGold) {
                Expect ($value -eq $expected.Next($baseline.Stats[$offset],$baseline.Stats[$offset+1])) '개체 수치가 바뀜'
                $offset+=2
            }
        }
    }
    Expect ($counts.Count -eq 4 -and $seen.Count -eq 5) '조우 표본 커버리지 부족'
}
Write-Output 'PASS 기존 15종 / 3난도 × 40개 고정 시드의 개체 수·출현·능력치·보상'

$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ("teamrpg-catalog-" + [Guid]::NewGuid())
[void][IO.Directory]::CreateDirectory($tempRoot)
$fixture = Join-Path $tempRoot 'monsters.json'
try {
    $data.species += @{id='test-spark'; name='검증용 형광등'}
    $room = $data.encounters | Where-Object id -eq 'recordEcho'
    $room.count.min = $room.count.max = 2
    $room.pool = @(@{species='test-spark'; weight=1})
    $data | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $fixture -Encoding utf8
    $res = [TeamRpg.EncounterCatalog]::Load($fixture).Roll('recordEcho',[Random]::new(42))
    $saved = $res[1].Health
    $res[0].TakeDamage($res[0].Health)
    Expect ($res.Count -eq 2 -and $res[1].Name -eq '검증용 형광등' -and $res[0].Health -eq 0 -and $res[1].Health -eq $saved) '데이터 추가 또는 개체 독립성 실패'
    Write-Output 'PASS JSON만 변경한 추가종 / 같은 종 두 개체의 HP 분리'
    $room.pool[0].species = 'missing'
    $data | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $fixture -Encoding utf8
    $rejected = $false
    try { [void][TeamRpg.EncounterCatalog]::Load($fixture) } catch { $rejected = $_.Exception.ToString().Contains('recordEcho.missing') }
    Expect $rejected '잘못된 참조가 조우와 ID로 진단되지 않음'
} finally {
    if (Test-Path -LiteralPath $fixture) { [IO.File]::Delete($fixture) }
    [IO.Directory]::Delete($tempRoot)
}
$hero = [TeamRpg.Player]::new('QA','검투사')
foreach ($typo in '?','4','이등별','군인','') {
    Expect (!$hero.SetJob($typo) -and $hero.Job -eq '검투사') '오타로 직업이 바뀜'
}
Write-Output 'PASS 잘못된 참조 거부 / 오타·빈칸·별칭 보존'
