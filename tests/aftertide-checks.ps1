param([Parameter(Mandatory)][string]$PublishDir, [string]$NuGetConfig)
$ErrorActionPreference = 'Stop'
$publish = (Resolve-Path -LiteralPath $PublishDir).Path
$restoreOptions = @()
if ($NuGetConfig) { $restoreOptions = @('--configfile', (Resolve-Path $NuGetConfig).Path) }
foreach ($name in @('fieldbench/FieldBench', 'requests/RequestsRegression')) {
    $project = Join-Path $PSScriptRoot "$name.csproj"
    dotnet build $project -c Release "-p:GamePublishDir=$publish" @restoreOptions
    if ($LASTEXITCODE) { throw "$name 빌드 실패" }
    $assembly = [IO.Path]::GetFileName($name) + '.dll'
    dotnet (Join-Path (Split-Path $project) "bin/Release/net8.0/$assembly")
    if ($LASTEXITCODE) { throw "$name 회귀 실패" }
}
