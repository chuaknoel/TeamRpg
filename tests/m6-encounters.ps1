#requires -Version 7.4
param([Parameter(Mandatory)][string]$PublishDir)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $PublishDir).Path
[void][Reflection.Assembly]::LoadFrom((Join-Path $root 'TeamRpg.dll'))
$catalog=[TeamRpg.EncounterCatalog]::Load((Join-Path $root 'Content/monsters.json'))
$hero=[TeamRpg.Player]::new('QA','수렵꾼')
$target=$catalog.ForecastFor('bell-boss')
$facts=[Collections.Generic.Dictionary[string,string]]::new()
function Expect($ok,$why) { if (!$ok) { throw $why } }
function Damage {
    $hero.Health=$hero.MaxHealth
    $target.Resolve($hero,$false,$facts)
    return $hero.MaxHealth-$hero.Health
}
$seen=[Collections.Generic.HashSet[string]]::new()
foreach($seed in 1..40) {
    foreach($mob in $catalog.Roll('mill-guard',[Random]::new($seed))) {
        [void]$seen.Add($mob.Name)
        if ($mob.Name -eq '잔물결 도마뱀') { Expect ($mob.Attack -ge 13) '도마뱀 공격' }
        if ($mob.Name -eq '갈대바구미') { Expect ($mob.Defense -ge 5) '바구미 방어' }
    }
}
Expect ($seen.Count -eq 3 -and $catalog.Roll('bell-boss',[Random]::new(2))[0].Name -eq '벼락등') '창고 3종·우두머리 1종'
$alone=Damage
$facts['c6.companion']='porter'
$porter=Damage
$facts['c6.role']='lure'
$lure=Damage
Expect ($porter -eq $alone-3 -and $lure -eq $alone-11) '동료와 유인 역할'
$facts['c6.role']='observe'
Expect ($null -ne $target.FirstSupport('preview',$facts)) '관측 예측'
$facts['c6.role']='cover'
$facts['c6.companion']='quarry'
Expect ((Damage) -eq 0) '엄호 첫 피해'
$facts['c6.role']='lure'
Expect ((Damage) -eq $alone-5) '동료 교대 후 이전 전용 역할 자동 해제'
$facts['c6.specialty']='guard'
Expect ((Damage) -eq 0) '짐 지키기 첫 피해'
$facts['c6.specialty']='scout'
Expect ($null -ne $target.FirstSupport('preview',$facts) -and (Damage) -gt 0) '특기 교체 후 예측과 이전 방어 해제'
Write-Output 'PASS 창고 3종·우두머리 / 동료 2명·역할·특기별 첫 반격'
