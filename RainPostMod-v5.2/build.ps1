param(
    [string]$GameRoot = $env:RAINPOST_GAME_ROOT,
    [string]$CscDll = $env:RAINPOST_CSC_DLL
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($GameRoot)) {
    $GameRoot = 'D:\GameProjectPractice-修改工作区\雨停前-剧情换装试玩版'
}

$GameRoot = [System.IO.Path]::GetFullPath($GameRoot)
$Managed = Join-Path $GameRoot '雨停前_Data\Managed'
$Core = Join-Path $GameRoot 'BepInEx\core'
$Source = Join-Path $PSScriptRoot 'src\RainPostTweaks.cs'
$Output = Join-Path $PSScriptRoot 'plugins\RainPostTweaks.dll'
$Response = Join-Path $PSScriptRoot 'scripts\compile.generated.rsp'

if (-not (Test-Path -LiteralPath $Managed)) {
    throw "Managed directory not found: $Managed. Pass -GameRoot or set RAINPOST_GAME_ROOT."
}
if (-not (Test-Path -LiteralPath $Core)) {
    throw "BepInEx core directory not found: $Core."
}
if (-not (Test-Path -LiteralPath $Source)) {
    throw "Source file not found: $Source."
}

if ([string]::IsNullOrWhiteSpace($CscDll)) {
    $CscDll = 'D:\GameProjectPractice-修改工作区\tools\roslyn-4.8.0\tasks\netcore\bincore\csc.dll'
}
if (-not (Test-Path -LiteralPath $CscDll)) {
    throw "Roslyn csc.dll not found: $CscDll. Pass -CscDll or set RAINPOST_CSC_DLL."
}

$lines = [System.Collections.Generic.List[string]]::new()
$lines.Add('/nologo')
$lines.Add('/target:library')
$lines.Add('/langversion:latest')
$lines.Add('/optimize+')
$lines.Add('/out:"' + $Output + '"')

Get-ChildItem -LiteralPath $Managed -Filter '*.dll' |
    Where-Object { $_.Name -ne '0Harmony20.dll' } |
    ForEach-Object { $lines.Add('/reference:"' + $_.FullName + '"') }

Get-ChildItem -LiteralPath $Core -Filter '*.dll' |
    Where-Object { $_.Name -in @('0Harmony.dll', 'BepInEx.dll') } |
    ForEach-Object { $lines.Add('/reference:"' + $_.FullName + '"') }

$lines.Add('"' + $Source + '"')

[System.IO.File]::WriteAllLines($Response, $lines, [System.Text.UTF8Encoding]::new($false))
$env:DOTNET_ROLL_FORWARD = 'Major'

& dotnet $CscDll "@$Response"
if ($LASTEXITCODE -ne 0) {
    throw "compile failed: $LASTEXITCODE"
}

Get-Item -LiteralPath $Output | Select-Object FullName, Length, LastWriteTime
