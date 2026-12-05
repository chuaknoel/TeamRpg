#requires -Version 7.4
param([Parameter(Mandatory)][string]$PublishDir)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $PublishDir).Path
[void][Reflection.Assembly]::LoadFrom((Join-Path $root 'TeamRpg.dll'))
$catalog=[TeamRpg.EncounterCatalog]::Load((Join-Path $root 'Content/monsters.json'))
$hero=[TeamRpg.Player]::new('QA','수렵꾼')
$facts=[Collections.Generic.Dictionary[string,string]]::new()
function Expect([bool]$ok,[string]$why) { if (!$ok) { throw $why } }
function Damage($forecast) {
    $hero.Health=$hero.MaxHealth
    $forecast.Resolve($hero,$false,$facts)
    return $hero.MaxHealth - $hero.Health
}
$first=$catalog.ForecastFor('flood-drift')
$second=$catalog.ForecastFor('flood-chain')
$boss=$catalog.ForecastFor('flood-boss')
$rope=$catalog.NextForecastFor('flood-boss')
Expect ($null -ne $rope -and $boss.Tell -ne $rope.Tell) '우두머리 두 번째 예고'
foreach ($id in 'flood-drift','flood-chain','bell-boss','ferry-otter','recordEcho','easy') {
    Expect ($null -eq $catalog.NextForecastFor($id)) "$id 잘못된 연속 반격"
}
$facts['c8.wheel']='yes'; $facts['c8.float']='yes'; $facts['c8.blanket']='yes'
$facts['c7.facility']='cart'
Expect ((Damage $first) -eq 0 -and (Damage $second) -gt 0) '우편차·고정 수레가 첫 물살을 막는 조합'
$facts['c7.facility']='buoy'
Expect ((Damage $second) -eq 0 -and (Damage $first) -gt 0) '부표함·물눈금이 둘째 닻줄을 막는 조합'
$facts['c6.specialty']='guard'
Expect ((Damage $boss) -eq 0 -and (Damage $rope) -gt 0) '첫 물살 방어가 두 번째 줄까지 중복됨'
$facts['c6.companion']='quarry'
Expect ((Damage $rope) -eq 0) '벼리·부표함의 밧줄 대응'
$facts['c7.facility']='cart'
Expect ((Damage $rope) -gt 0) '다른 경로의 전용 대응이 섞임'
$facts['c6.companion']='porter'
Expect ((Damage $rope) -eq 0) '해란·우편차의 밧줄 대응'
$facts['c7.facility']='buoy'; $facts['c6.role']='cover'
$guarded=Damage $rope
$facts['c6.role']='observe'; $facts['c8.trial']='yes'
Expect ($guarded -lt (Damage $rope) -and $null -ne $rope.FirstSupport('preview',$facts)) '대피소 준비·엄호와 관측 역할'
$before=$hero.Health
$rope.Resolve($hero,$true,$facts)
Expect ($hero.Health -eq $before) '능동 대응 HP 보존'
$army=[TeamRpg.Player]::new('QA','육군 이등별')
$attack=[TeamRpg.Player].GetMethod('Attack')
foreach($id in 'flood-drift','flood-chain','flood-boss') {
    $mob=$catalog.Roll($id,[Random]::new(17))[0]
    [void]$attack.Invoke($army,@($mob))
    Expect ($mob.Health -eq 0) "$id 군인 선제 해결"
}
Write-Output 'PASS 큰물 3조우·준비 3종·이전 설비 2종·동료/특기·두 번째 예고·군인'
