#requires -Version 7.4
param([Parameter(Mandatory)][string]$PublishDir)
$ErrorActionPreference = 'Stop'
$published = (Resolve-Path -LiteralPath $PublishDir).Path
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $published 'TeamRpg.dll'))
$dialogue = $assembly.GetType('TeamRpg.Dialogue', $true)
$profile = Join-Path ([IO.Path]::GetTempPath()) ('TeamRpg-dialogue-' + [Guid]::NewGuid().ToString('N'))
$originalPath = $env:TEAMRPG_SAVE_DIR
$env:TEAMRPG_SAVE_DIR = $profile
$oldOutput = [Console]::Out
$captured = [IO.StringWriter]::new()
try {
    $dialogue.GetMethod('Validate',[Reflection.BindingFlags]'Static, NonPublic').Invoke($null,@())
    $show = $dialogue.GetMethod('Show')
    [Console]::SetOut($captured)
    function AssertLine($Id, $Body, [int]$Revision, [bool]$Fresh) {
        $actual = $show.Invoke($null,@($Id,$Body,0,$Revision))
        if ($actual -ne $Fresh) { throw "읽음 불일치 $Id v$Revision" }
    }
    AssertLine 'family.a' '같은 자리' 1 $true
    AssertLine 'family.b' '처음 보는 답' 1 $true
    AssertLine 'family.a' '같은 자리' 1 $false
    AssertLine 'family.a' '고친 답' 1 $true
    AssertLine 'family.a' '고친 답' 2 $true
    AssertLine 'private.a' '같은 자리' 1 $true
    $lines = $captured.ToString().TrimEnd() -split '\r?\n'
    if ($lines.Length -ne 6 -or $lines[2] -ne '같은 자리') { throw '재독 전문 누락' }
    $file = Join-Path $profile 'read-lines.v1'
    $saved = @(Get-Content -LiteralPath $file)
    if ($saved.Count -ne 5 -or @($saved | Where-Object { $_ -notmatch '^[0-9A-F]{64}$' }).Count) {
        throw '읽음 파일의 줄 수/익명 키 불일치'
    }
    $history = $assembly.GetType('TeamRpg.ReadHistory',$true)
    $reopened = $history.GetConstructor([type[]]@([string])).Invoke([object[]]@([string]$profile))
    if (!$history.GetMethod('Contains').Invoke($reopened,@([string]$saved[0]))) { throw '재개 후 읽음 누락' }
    Add-Content -LiteralPath $file '손상된 줄'
    $reopened = $history.GetConstructor([type[]]@([string])).Invoke([object[]]@([string]$profile))
    if (!$history.GetMethod('Contains').Invoke($reopened,@([string]$saved[0]))) { throw '부분 손상 시 유효 이력 누락' }
    if (Test-Path (Join-Path $profile 'save.json')) { throw '읽음이 퀘스트 슬롯을 생성함' }
} finally {
    [Console]::SetOut($oldOutput)
    $captured.Dispose()
    $env:TEAMRPG_SAVE_DIR = $originalPath
    if (Test-Path (Join-Path $profile 'read-lines.v1')) { [IO.File]::Delete((Join-Path $profile 'read-lines.v1')) }
    if ([IO.Directory]::Exists($profile)) { [IO.Directory]::Delete($profile) }
}
Write-Host '대사 데이터·재독·개정·분기·부분 손상 회귀 통과'
