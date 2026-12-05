#requires -Version 7.4
param([Parameter(Mandatory)][string]$PublishDir)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $PublishDir).Path
[void][Reflection.Assembly]::LoadFrom((Join-Path $root 'TeamRpg.dll'))
$catalog = [TeamRpg.EncounterCatalog]::Load((Join-Path $root 'Content/monsters.json'))
$hero = [TeamRpg.Player]::new('짐꾼','수렵꾼')
$gear = [Collections.Generic.Dictionary[string,string]]::new()
function Expect([bool]$condition, [string]$errorLabel) { if (!$condition) { throw $errorLabel } }

foreach ($id in @('ferry-puffer','ferry-otter','ferry-skater','ferry-eel')) {
    $forecast = $catalog.ForecastFor($id)
    $mob = $catalog.Roll($id,[Random]::new(1))
    Expect ($mob.Count -eq 1 -and $forecast.Tell -and $forecast.Response) "$id 예고와 대응"
    $hero.Health = $hero.MaxHealth
    $forecast.Resolve($hero,$true,$null)
    Expect ($hero.Health -eq $hero.MaxHealth) "$id 현장 대응으로 첫 공격 방어"
    $forecast.Resolve($hero,$false,$null)
    Expect ($hero.Health -lt $hero.MaxHealth) "$id 첫 공격의 실제 HP 피해"
}
$gear['c5.tide']='low'
$gear['c5.gear']='cloth'
$puffer = $catalog.ForecastFor('ferry-puffer')
Expect (!$puffer.IsSheltered($gear)) '밀물 전 방수 효과가 잘못 적용됨'
$gear['c5.tide']='high'
$hero.Health = $hero.MaxHealth
$puffer.Resolve($hero,$false,$gear)
Expect ($hero.Health -eq $hero.MaxHealth) '밀물·방수천에서 실제 방어 실패'
Expect ($catalog.ForecastFor('ferry-eel').IsSheltered($gear)) '왁스 천으로 실패를 가리지 못함'
$gear['c5.gear']='cart'
Expect ($catalog.ForecastFor('ferry-otter').IsSheltered($gear) -and !$puffer.IsSheltered($gear)) '수레와 방수천의 구분'
Expect ($null -eq $catalog.ForecastFor('easy') -and $null -eq $catalog.ForecastFor('recordEcho')) '기존 조우에 예고가 생김'
Write-Output 'PASS 4종 현장 대응·실제 HP·기어/물때·기존 조우'
