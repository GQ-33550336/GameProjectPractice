$ErrorActionPreference = 'Stop'

$root = 'D:\GameProjectPractice-修改工作区'
$managed = Join-Path $root '雨停前-剧情换装试玩版\雨停前_Data\Managed'
$core = Join-Path $root '雨停前-剧情换装试玩版\BepInEx\core'
$out = Join-Path $root 'mod\RainPostTweaks.dll'
$src = Join-Path $root 'mod\RainPostTweaks.cs'
$csc = Join-Path $root 'tools\roslyn-4.8.0\tasks\netcore\bincore\csc.dll'
$rsp = Join-Path $root 'mod\compile.rsp'

$lines = [System.Collections.Generic.List[string]]::new()
$lines.Add('/nologo')
$lines.Add('/target:library')
$lines.Add('/langversion:latest')
$lines.Add('/optimize+')
$lines.Add('/out:"' + $out + '"')

Get-ChildItem (Join-Path $managed '*.dll') |
    Where-Object { $_.Name -ne '0Harmony20.dll' } |
    ForEach-Object { $lines.Add('/reference:"' + $_.FullName + '"') }

Get-ChildItem (Join-Path $core '*.dll') |
    Where-Object { $_.Name -in @('0Harmony.dll', 'BepInEx.dll') } |
    ForEach-Object { $lines.Add('/reference:"' + $_.FullName + '"') }

$lines.Add('"' + $src + '"')

[System.IO.File]::WriteAllLines($rsp, $lines, [System.Text.UTF8Encoding]::new($false))
$env:DOTNET_ROLL_FORWARD = 'Major'

& dotnet $csc "@$rsp"
if ($LASTEXITCODE -ne 0) {
    throw "compile failed: $LASTEXITCODE"
}

Get-Item $out | Select-Object FullName, Length, LastWriteTime
