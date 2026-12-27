param(
  [Parameter(Mandatory=$true)][string]$Manifest,
  [string]$ResultName = 'batch-cutout-results.json'
)
$ErrorActionPreference = 'Continue'
$PackRoot = Split-Path -Parent $PSScriptRoot
$RawDir = Join-Path $PackRoot '01_生成原图_白底'
$CutDir = Join-Path $PackRoot '02_透明立绘'
New-Item -ItemType Directory -Force -Path $RawDir, $CutDir | Out-Null

$items = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
$results = @()
foreach ($item in $items) {
  $rawPath = Join-Path $RawDir $item.file
  $cutPath = Join-Path $CutDir $item.file
  Write-Host "Processing $($item.file)"
  Invoke-WebRequest -Uri $item.url -OutFile $rawPath -TimeoutSec 120

  $cliText = (& mediakit-cli image remove-image-background --image-url $item.url --scene general 2>&1 | Out-String)
  try { $json = $cliText | ConvertFrom-Json }
  catch {
    $results += [pscustomobject]@{ file=$item.file; success=$false; stage='parse'; detail=$cliText }
    Write-Warning "Parse failed: $($item.file)"
    continue
  }

  if (-not $json.success -or -not $json.image_url) {
    $results += [pscustomobject]@{ file=$item.file; success=$false; stage='matte'; detail=$json }
    Write-Warning "Matte failed: $($item.file)"
    continue
  }

  Invoke-WebRequest -Uri $json.image_url -OutFile $cutPath -TimeoutSec 180
  $fi = Get-Item $cutPath
  $results += [pscustomobject]@{
    file=$item.file; success=$true; width=$json.image_width; height=$json.image_height;
    bytes=$fi.Length; sourceUrl=$item.url; cutoutUrl=$json.image_url
  }
}

$resultPath = Join-Path $PackRoot $ResultName
$results | ConvertTo-Json -Depth 6 | Set-Content $resultPath -Encoding utf8NoBOM
$ok = @($results | Where-Object success).Count
$fail = @($results | Where-Object { -not $_.success }).Count
Write-Host "Success=$ok Failed=$fail Result=$resultPath"
if ($fail -gt 0) { exit 1 }
