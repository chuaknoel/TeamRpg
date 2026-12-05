#requires -Version 7.4
[CmdletBinding()]
param([string]$Launcher = (Join-Path $PSScriptRoot '../tools/Play.bat'))
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (!$IsWindows) { throw 'Windows BAT 검증은 Windows에서 실행하세요.' }
$launcherPath = (Resolve-Path -LiteralPath $Launcher).Path
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$caseName = 'teamrpg-bat-' + [guid]::NewGuid().ToString('N')
$workspace = Join-Path $tempRoot $caseName
$null = [IO.Directory]::CreateDirectory($workspace)

function Write-TestFile([string]$Path, [string]$Value) {
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
    [IO.File]::WriteAllText($Path, $Value)
}

function Get-ProfileTree([string]$Directory) {
    @(Get-ChildItem -LiteralPath $Directory -Recurse -Force | Sort-Object FullName | ForEach-Object {
        $relative = [IO.Path]::GetRelativePath($Directory, $_.FullName)
        if ($_.PSIsContainer) { "[dir]$relative" }
        else { "$relative $((Get-FileHash -LiteralPath $_.FullName).Hash)" }
    }) -join "`n"
}

try {
    $game = Join-Path $workspace '게임 폴더 & 실행!'
    $runtime = Join-Path $game 'Runtime'
    $null = [IO.Directory]::CreateDirectory($runtime)
    $bat = Join-Path $game 'Play.bat'
    Copy-Item -LiteralPath $launcherPath -Destination $bat
    $dll = Join-Path $game 'TeamRpg.dll'
    Write-TestFile $dll '게임 어셈블리 위치 표본'
    # Compile the production player profile code into an offline stand-in for the packaged host.
    $compiler = @('Framework64','Framework') | ForEach-Object {
        Join-Path $env:WINDIR "Microsoft.NET/$_/v4.0.30319/csc.exe"
    } | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    if (!$compiler) { throw 'Windows .NET Framework C# 컴파일러를 찾지 못했습니다.' }
    & $compiler /nologo /target:exe /define:PLAYER_EDITION "/out:$(Join-Path $runtime 'dotnet.exe')" (Join-Path $PSScriptRoot 'launcher/Probe.cs') (Join-Path $PSScriptRoot '../PlayerProfile.cs')
    if ($LASTEXITCODE) { throw '시험용 런타임을 컴파일하지 못했습니다.' }

    $slots = @('save.json','save.json.bak','dispatch/save.json','dispatch/save.json.bak')
    $cases = @(
        @{ Id='fresh'; Want='release' }
        @{ Id='rc-settings-only'; Rc=@('read.json','settings.json'); Want='release' }
        @{ Id='rc-directory-only'; Directories=@('Aftertide-Dev/save.json','Aftertide-Dev/dispatch/save.json.bak'); Want='release' }
        @{ Id='explicit-first'; Release=$slots; Rc=$slots; Explicit=$true; Want='explicit' }
        @{ Id='directory-in-release'; Directories=@('IntoTheAbyss/save.json'); Rc=@('save.json'); Want='rc' }
    )
    for ($i=0; $i -lt $slots.Count; $i++) {
        $cases += @{ Id="only-rc-$i"; Release=@('read.json','settings.json'); Rc=@($slots[$i]); Want='rc' }
        $cases += @{ Id="both-release-$i"; Release=@($slots[$i]); Rc=$slots; Want='release' }
    }
    foreach ($case in $cases) {
        $local = Join-Path $workspace "$($case.Id)/로컬 앱 & 저장!"
        $base = Join-Path $local 'TeamRpg'
        $null = [IO.Directory]::CreateDirectory($base)
        $release = Join-Path $base 'IntoTheAbyss'
        $rc = Join-Path $base 'Aftertide-Dev'
        $explicit = Join-Path $local '나의 별도 슬롯 & 설정!'
        foreach ($entry in $case['Release']) { Write-TestFile (Join-Path $release $entry) "release $entry" }
        foreach ($entry in $case['Rc']) { Write-TestFile (Join-Path $rc $entry) "rc $entry" }
        foreach ($entry in $case['Directories']) { $null=[IO.Directory]::CreateDirectory((Join-Path $base $entry)) }
        $expected = @{release=$release;rc=$rc;explicit=$explicit}[$case.Want]
        $before = Get-ProfileTree $local
        $result = Join-Path $workspace "$($case.Id).txt"
        $start = [Diagnostics.ProcessStartInfo]::new($env:ComSpec)
        $start.WorkingDirectory = $workspace
        $start.Arguments = '/d /v:off /s /c ""%TEAMRPG_TEST_BAT%" --field-card "옛 저장 A & B!.json" "카드 결과.html" --mute"'
        $start.UseShellExecute = $false
        $start.CreateNoWindow = $true
        $start.Environment['LOCALAPPDATA'] = $local
        $start.Environment['TEAMRPG_TEST_BAT'] = $bat
        $start.Environment['TEAMRPG_LAUNCH_RESULT'] = $result
        $null = $start.Environment.Remove('TEAMRPG_SAVE_DIR')
        if ($case['Explicit']) { $start.Environment['TEAMRPG_SAVE_DIR'] = $explicit }
        $proc = [Diagnostics.Process]::Start($start)
        try {
            if (!$proc.WaitForExit(10000)) { $proc.Kill($true); throw "실행 시간 초과 · $($case.Id)" }
            if ($proc.ExitCode -ne 37) { throw "종료 코드 · $($case.Id) / $($proc.ExitCode)" }
        } finally { $proc.Dispose() }
        $received = [IO.File]::ReadAllLines($result)
        $wantArgs = @('--field-card','옛 저장 A & B!.json','카드 결과.html','--mute')
        if ($received.Length -ne 6 -or $received[0] -ine $expected -or $received[1] -ine $dll -or
            ($received[2..5] -join "`n") -cne ($wantArgs -join "`n")) {
            throw "저장 경로 또는 인수 전달 불일치 · $($case.Id): $($received -join ' / ')"
        }
        if ((Get-ProfileTree $local) -cne $before) { throw "기존 프로필 변경 · $($case.Id)" }
        Write-Output "통과 · $($case.Id)"
    }
    Write-Output "Windows BAT 프로필·인수·종료 코드·기존 파일 보존 $($cases.Count)/$($cases.Count)"
} finally {
    $resolved = [IO.Path]::GetFullPath($workspace)
    if ((Split-Path -Leaf $resolved) -ceq $caseName -and
        [IO.Path]::GetFullPath((Split-Path -Parent $resolved)).TrimEnd('\') -ieq $tempRoot.TrimEnd('\')) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
