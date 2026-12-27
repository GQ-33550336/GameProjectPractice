$ErrorActionPreference = 'Continue'
$PackRoot = Split-Path -Parent $PSScriptRoot
$RawDir = Join-Path $PackRoot '01_生成原图_白底'
$CutDir = Join-Path $PackRoot '02_透明立绘'
New-Item -ItemType Directory -Force -Path $RawDir, $CutDir | Out-Null

$items = @(
  @{ name='baikan_xmas_standard.png'; url='https://aka.doubaocdn.com/s/YYiQLA0TUd' },
  @{ name='baikan_xmas_action_rush.png'; url='https://aka.doubaocdn.com/s/0qEMcY4LAr' },
  @{ name='baikan_xmas_action_gift.png'; url='https://aka.doubaocdn.com/s/Hr0ZgNQfph' },
  @{ name='baikan_xmas_action_greeting.png'; url='https://aka.doubaocdn.com/s/PhXhkf9PUw' },
  @{ name='baikan_xmas_expr_surprised.png'; url='https://aka.doubaocdn.com/s/5NVKitIEVy' },
  @{ name='baikan_xmas_expr_focused.png'; url='https://aka.doubaocdn.com/s/CbqPIC86ky' },
  @{ name='baikan_xmas_expr_gentle.png'; url='https://aka.doubaocdn.com/s/rxPcAkEREJ' },

  @{ name='xiami_xmas_standard.png'; url='https://aka.doubaocdn.com/s/xxNnEQCgg6' },
  @{ name='xiami_xmas_action_rush.png'; url='https://aka.doubaocdn.com/s/WUf6ApOYER' },
  @{ name='xiami_xmas_action_gift.png'; url='https://aka.doubaocdn.com/s/tazRWdcjPh' },
  @{ name='xiami_xmas_action_greeting.png'; url='https://aka.doubaocdn.com/s/kHXINjQq4F' },
  @{ name='xiami_xmas_expr_surprised.png'; url='https://aka.doubaocdn.com/s/UWtG3YWkeZ' },
  @{ name='xiami_xmas_expr_focused.png'; url='https://aka.doubaocdn.com/s/MVksZZKah1' },
  @{ name='xiami_xmas_expr_gentle.png'; url='https://aka.doubaocdn.com/s/Hk8tLE8Dt9' },

  @{ name='yayoi_xmas_standard.png'; url='https://aka.doubaocdn.com/s/BleRuOus3Q' },
  @{ name='yayoi_xmas_action_rush.png'; url='https://aka.doubaocdn.com/s/UNSexMzUvH' },
  @{ name='yayoi_xmas_action_gift.png'; url='https://aka.doubaocdn.com/s/LG5zoozdMe' },
  @{ name='yayoi_xmas_action_greeting.png'; url='https://aka.doubaocdn.com/s/zO9sPnPkwR' },
  @{ name='yayoi_xmas_expr_surprised.png'; url='https://aka.doubaocdn.com/s/luJkBYlv49' },
  @{ name='yayoi_xmas_expr_focused.png'; url='https://aka.doubaocdn.com/s/CDIFn6NFVd' },
  @{ name='yayoi_xmas_expr_gentle.png'; url='https://aka.doubaocdn.com/s/lKI4lNZkFM' }
)

$results = @()
foreach ($item in $items) {
  $rawPath = Join-Path $RawDir $item.name
  $cutPath = Join-Path $CutDir $item.name
  Write-Host "Processing $($item.name)"
  Invoke-WebRequest -Uri $item.url -OutFile $rawPath -TimeoutSec 120

  $cliText = (& mediakit-cli image remove-image-background --image-url $item.url --scene general 2>&1 | Out-String)
  try {
    $json = $cliText | ConvertFrom-Json
  } catch {
    $results += [pscustomobject]@{ file=$item.name; success=$false; stage='parse'; detail=$cliText }
    Write-Warning "Parse failed: $($item.name)"
    continue
  }

  if (-not $json.success -or -not $json.image_url) {
    $results += [pscustomobject]@{ file=$item.name; success=$false; stage='matte'; detail=$json }
    Write-Warning "Matte failed: $($item.name)"
    continue
  }

  Invoke-WebRequest -Uri $json.image_url -OutFile $cutPath -TimeoutSec 180
  $fi = Get-Item $cutPath
  $results += [pscustomobject]@{
    file=$item.name
    success=$true
    width=$json.image_width
    height=$json.image_height
    bytes=$fi.Length
    sourceUrl=$item.url
    cutoutUrl=$json.image_url
  }
}

$results | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $PackRoot 'xmas-revision-cutout-results.json') -Encoding utf8NoBOM
$ok = @($results | Where-Object success).Count
$fail = @($results | Where-Object { -not $_.success }).Count
Write-Host "Success=$ok Failed=$fail"
if ($fail -gt 0) { exit 1 }
