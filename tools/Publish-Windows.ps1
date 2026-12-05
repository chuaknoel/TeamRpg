#requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$Dotnet = 'dotnet',
    [string]$ZipPath,
    [string]$NuGetConfig,
    [string]$ObfuscarPackage,
    [string]$RuntimeArchive
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (-not $IsWindows -or [Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne 'X64') {
    throw 'Windows x64 환경에서 실행하세요.'
}
$repo = Split-Path $PSScriptRoot -Parent
$project = Join-Path $repo 'TeamRpg.csproj'
$dotnetExe = (Get-Command $Dotnet -CommandType Application).Source
$dotnetRoot = Split-Path $dotnetExe -Parent
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if (Test-Path -LiteralPath $output) {
    if (!(Test-Path -LiteralPath $output -PathType Container) -or (Get-ChildItem -LiteralPath $output -Force)) {
        throw "배포할 새 폴더 또는 빈 폴더를 지정하세요 · $output"
    }
}
if ($ZipPath) {
    $zip = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ZipPath)
    if ((Test-Path -LiteralPath $zip) -or [IO.Path]::GetExtension($zip) -ne '.zip' -or
        $zip.StartsWith($output.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw '배포 폴더 밖에 새 ZIP 파일 경로를 지정하세요.'
    }
}

# 맵, 심벌 사전, 원고 중간 파일 및 빌드 도구는 개발 프로젝트의 obj 아래에만 둔다.
$stage = Join-Path $repo ('obj/WindowsPlayer/' + [Guid]::NewGuid().ToString('N'))
$inputDir = Join-Path $stage 'input'
$protected = Join-Path $stage 'protected'
$payload = Join-Path $stage 'payload'
New-Item -ItemType Directory $inputDir, $protected, $payload | Out-Null
$toolVersion = '2.2.50'
$toolHash = 'D20AEE4F26A2A81D1348F687D0D069DDC8346F8ECDDEE04C7FCBBA89A29B6904'
if (!$ObfuscarPackage) {
    $ObfuscarPackage = Join-Path $stage "obfuscar.globaltool.$toolVersion.nupkg"
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/obfuscar.globaltool/$toolVersion/obfuscar.globaltool.$toolVersion.nupkg" -OutFile $ObfuscarPackage
}
$toolPackage = (Resolve-Path -LiteralPath $ObfuscarPackage).Path
if ((Get-FileHash -LiteralPath $toolPackage).Hash -ne $toolHash) { throw 'Obfuscar 패키지 SHA-256이 일치하지 않습니다.' }
$tool = Join-Path $stage 'obfuscar'
[IO.Compression.ZipFile]::ExtractToDirectory($toolPackage, $tool)

$restore = @('restore', $project, '-p:NuGetAudit=false')
if ($NuGetConfig) { $restore += @('--configfile', (Resolve-Path -LiteralPath $NuGetConfig).Path) }
& $dotnetExe @restore
if ($LASTEXITCODE) { throw '게임 의존성 복원 실패' }
& $dotnetExe publish $project -c PlayerRelease --no-restore -p:PlayerEdition=true -p:Optimize=true -p:UseSharedCompilation=false -o $inputDir -v:q
if ($LASTEXITCODE) { throw '출시판 컴파일 실패' }

# 컴파일과 난독화의 참조 집합은 게임의 net8.0 대상과 일치시킨다.
$runtimeBase = Join-Path $dotnetRoot 'shared/Microsoft.NETCore.App'
$runtime = Get-ChildItem -LiteralPath $runtimeBase -Directory |
    Where-Object { $_.Name -match '^8\.0\.\d+$' } |
    Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
if (!$runtime) { throw '지정한 SDK에 Windows x64 .NET 8 런타임이 없습니다.' }
$runtimeManifest = Get-Content -Raw -LiteralPath (Join-Path $runtime.FullName 'Microsoft.NETCore.App.deps.json') | ConvertFrom-Json
if ($runtimeManifest.runtimeTarget.name -notlike '*/win-x64') { throw 'Windows x64 .NET 8 런타임을 지정하세요.' }
$fxr = Join-Path $dotnetRoot ("host/fxr/" + $runtime.Name)
if (!(Test-Path -LiteralPath (Join-Path $fxr 'hostfxr.dll'))) { throw ".NET 호스트를 찾을 수 없습니다 · $fxr" }
$config = [xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot 'WindowsPlayer.obfuscar.xml') -Raw -Encoding UTF8)
($config.Obfuscator.Var | Where-Object name -eq InPath).value = $inputDir
($config.Obfuscator.Var | Where-Object name -eq OutPath).value = $protected
$config.Obfuscator.AssemblySearchPath.path = $runtime.FullName
$configPath = Join-Path $stage 'obfuscar.xml'
$config.Save($configPath)
& $dotnetExe (Join-Path $tool 'tools/net8.0/any/GlobalTools.dll') $configPath
if ($LASTEXITCODE) { throw '출시판 심벌 보호 실패' }
$releaseAssembly = Join-Path $protected 'TeamRpg.dll'
$symbolText = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($releaseAssembly))
$mapping = Get-Content -Raw -LiteralPath (Join-Path $protected 'Mapping.txt')
foreach ($name in 'UseSpecialAction', 'WeaponSell', 'haberdasherySell') {
    if ($symbolText.Contains($name) -or !$mapping.Contains("::$name[")) { throw "내부 메서드 이름 검증 실패 · $name" }
}

Copy-Item -LiteralPath $releaseAssembly -Destination $payload
foreach ($name in 'TeamRpg.deps.json','TeamRpg.runtimeconfig.json') {
    Copy-Item -LiteralPath (Join-Path $inputDir $name) -Destination $payload
}
Get-ChildItem -LiteralPath $inputDir -Filter 'NAudio*.dll' -File | Copy-Item -Destination $payload
$content = New-Item -ItemType Directory (Join-Path $payload 'Content')
Copy-Item -LiteralPath (Join-Path $inputDir 'Content/media') -Destination $content.FullName -Recurse
$runtimeDir = Join-Path $payload 'Runtime'
$runtimeVersion = '10.0.15'
$runtimeHash = '06f0bedd59ae4ac722ada805a6d6bbf605bcdc790c71f59b7003878072902b5cde5dec8c40c0baa81192660d4748e9d79afdbdcb0c0ea9d6b821d0a044c4c6dd'
if (!$RuntimeArchive) {
    $archiveName = "dotnet-runtime-$runtimeVersion-win-x64.zip"
    $RuntimeArchive = Join-Path $stage $archiveName
    Invoke-WebRequest "https://builds.dotnet.microsoft.com/dotnet/Runtime/$runtimeVersion/$archiveName" -OutFile $RuntimeArchive
}
$archivePath = (Resolve-Path -LiteralPath $RuntimeArchive).Path
if ((Get-FileHash -LiteralPath $archivePath -Algorithm SHA512).Hash -ne $runtimeHash) {
    throw '.NET 런타임 배포본 SHA-512가 일치하지 않습니다.'
}
[IO.Compression.ZipFile]::ExtractToDirectory($archivePath, $runtimeDir)
$hostConfig = Join-Path $payload 'TeamRpg.runtimeconfig.json'
$appRuntime = Get-Content -Raw -LiteralPath $hostConfig | ConvertFrom-Json -AsHashtable
$appRuntime.runtimeOptions.framework.version = $runtimeVersion
$appRuntime.runtimeOptions.rollForward = 'Disable'
[IO.File]::WriteAllText($hostConfig, (ConvertTo-Json $appRuntime -Depth 10))
$launcherCompiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
& $launcherCompiler /nologo /optimize+ /debug- /platform:x64 /target:exe ("/out:" + (Join-Path $payload 'TeamRpg.exe')) (Join-Path $PSScriptRoot 'WindowsLauncher.cs')
if ($LASTEXITCODE) { throw 'Windows EXE 런처 빌드 실패' }

$licenses = New-Item -ItemType Directory (Join-Path $payload 'Licenses')
Copy-Item -LiteralPath (Join-Path $runtimeDir 'LICENSE.txt') -Destination (Join-Path $licenses.FullName 'dotnet-LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $runtimeDir 'ThirdPartyNotices.txt') -Destination (Join-Path $licenses.FullName 'dotnet-ThirdPartyNotices.txt')
$assets = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $repo 'obj/project.assets.json') | ConvertFrom-Json -AsHashtable
$naudio = $assets.libraries.GetEnumerator() | Where-Object Key -like 'NAudio/*' | Select-Object -First 1
$notice = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ ($naudio.Value.path + '/license.txt') } |
    Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
if (!$notice) { throw 'NAudio MIT 라이선스 파일을 찾을 수 없습니다.' }
Copy-Item -LiteralPath $notice -Destination (Join-Path $licenses.FullName 'NAudio-LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'licenses/Obfuscar-LICENSE.txt') -Destination $licenses.FullName
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Play.bat') -Destination $payload

if (Get-ChildItem -LiteralPath $payload -File -Recurse -Force | Where-Object {
    $_.Extension -in '.cs','.pdb','.csproj','.sln' -or $_.Name -in '.gitattributes','Mapping.txt'
}) { throw '출시 폴더에 개발 전용 파일이 있습니다.' }
if (Get-ChildItem -LiteralPath $content.FullName -Recurse -File | Where-Object Extension -in '.json','.html') {
    throw '출시 폴더에 원고 파일이 노출되었습니다.'
}
New-Item -ItemType Directory -Force $output | Out-Null
Get-ChildItem -LiteralPath $payload -Force | Copy-Item -Destination $output -Recurse
if ($ZipPath) {
    New-Item -ItemType Directory -Force (Split-Path $zip -Parent) | Out-Null
    [IO.Compression.ZipFile]::CreateFromDirectory($payload, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
    Write-Output ("ZIP SHA-256 · " + (Get-FileHash -LiteralPath $zip).Hash)
}
Write-Output "Windows x64 출시판 · $output"
