#requires -Version 7.4
param(
    [Parameter(Mandatory)][string]$PublishDir,
    [string]$Dotnet = 'dotnet'
)
$ErrorActionPreference = 'Stop'
$published = (Resolve-Path -LiteralPath $PublishDir).Path
if (!(Test-Path -LiteralPath (Join-Path $published 'TeamRpg.dll'))) { throw '배포된 TeamRpg.dll이 없습니다.' }
if (!(Test-Path -LiteralPath (Join-Path $published 'Content/chapter2.ko.json'))) { throw '배포된 제2장 데이터가 없습니다.' }
$project = Join-Path $PSScriptRoot 'm2/M2Regression.csproj'
& $Dotnet build $project --configuration Release --verbosity quiet "-p:GamePublishDir=$published"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$testOutput = Join-Path $PSScriptRoot 'm2/bin/Release/net8.0'
foreach ($file in 'TeamRpg.dll','Content/campaign.ko.json','Content/chapter2.ko.json') {
    $original = Get-FileHash -LiteralPath (Join-Path $published $file)
    $tested = Get-FileHash -LiteralPath (Join-Path $testOutput $file)
    if ($original.Hash -ne $tested.Hash) { throw "검증 프로그램이 읽는 $file 내용이 배포본과 다릅니다." }
}
& $Dotnet (Join-Path $testOutput 'M2Regression.dll')
exit $LASTEXITCODE
