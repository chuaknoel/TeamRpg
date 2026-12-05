#requires -Version 7.4
param(
    [Parameter(Mandatory)][string]$PublishDir,
    [string]$Dotnet = 'dotnet'
)
$ErrorActionPreference = 'Stop'
$published = (Resolve-Path -LiteralPath $PublishDir).Path
$files = @('TeamRpg.dll','Content/campaign.ko.json','Content/chapter2.ko.json','Content/chapter3.ko.json')
foreach ($file in $files) {
    if (!(Test-Path -LiteralPath (Join-Path $published $file))) { throw "배포 파일 누락: $file" }
}
foreach ($file in Get-ChildItem -LiteralPath $published -Recurse -File) {
    $name = [IO.Path]::GetRelativePath($published, $file.FullName).Replace('\', '/')
    if ($name -match '(?i)(^|/)(tests?|fixtures)/|(^|/)(crown-v1|family-v1)\.json$|(^|/)M[23]Regression\.') {
        throw "개발 전용 검사 자료가 배포본에 포함되었습니다: $name"
    }
}
& $Dotnet build (Join-Path $PSScriptRoot 'm3/M3Regression.csproj') -c Release --verbosity quiet "-p:GamePublishDir=$published"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$output = Join-Path $PSScriptRoot 'm3/bin/Release/net8.0'
foreach ($file in $files) {
    if ((Get-FileHash (Join-Path $published $file)).Hash -ne (Get-FileHash (Join-Path $output $file)).Hash) {
        throw "검사본과 배포본의 $file 내용이 다릅니다."
    }
}
& $Dotnet (Join-Path $output 'M3Regression.dll')
exit $LASTEXITCODE
