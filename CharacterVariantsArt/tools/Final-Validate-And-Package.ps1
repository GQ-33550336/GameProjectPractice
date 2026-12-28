$ErrorActionPreference = 'Stop'
$PackRoot = Split-Path -Parent $PSScriptRoot
$BaseDir = Split-Path -Parent $PackRoot
$ProjectRoot = $BaseDir
$Reserve = Join-Path $PackRoot 'Reserve'
$RepoRes = Join-Path $ProjectRoot 'Assets\Resources\CharacterVariants'
$UnityRoot = Join-Path $PackRoot 'UnityAssets\Resources\CharacterVariants'
$ManifestPath = Join-Path $PackRoot 'variants-manifest.json'
$records = @(Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json)

Add-Type -AssemblyName System.Drawing

$charOrder = @('baikan','xiami','yayoi')
$charNames = @{ baikan='白栞'; xiami='夏弥'; yayoi='弥生' }
$outfitOrder = @{
  baikan=@('original','xmas','rain','sort','gala')
  xiami=@('original','xmas','clerk','rider')
  yayoi=@('original','xmas','rehearsal','cafe')
}
$stateOrder = @{
  standard=0; action_rush=1; action_gift=2; action_greeting=3
  expr_surprised=4; expr_focused=5; expr_gentle=6; expr_relieved=6
}

# 生成每个角色的总览图
foreach($char in $charOrder){
  $rows = @($outfitOrder[$char])
  $cols = 7
  $cellW = 250; $cellH = 390
  $bmp = New-Object System.Drawing.Bitmap ($cols*$cellW), ($rows.Count*$cellH)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.Clear([System.Drawing.ColorTranslator]::FromHtml('#111827'))
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
  $titleFont = New-Object System.Drawing.Font('Microsoft YaHei',11,[System.Drawing.FontStyle]::Bold)
  $idFont = New-Object System.Drawing.Font('Consolas',7)
  $white = [System.Drawing.Brushes]::White
  $muted = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#aeb9c8'))

  for($r=0;$r -lt $rows.Count;$r++){
    $outfit=$rows[$r]
    $items=@($records | Where-Object { $_.characterId -eq $char -and $_.outfitId -eq $outfit } | Sort-Object @{Expression={$stateOrder[$_.stateId]}}, id)
    for($c=0;$c -lt $cols;$c++){
      $x=$c*$cellW; $y=$r*$cellH
      if($c -lt $items.Count){
        $item=$items[$c]
        $imgPath=Join-Path $UnityRoot $char $item.fileName
        $img=[System.Drawing.Image]::FromFile($imgPath)
        $g.DrawImage($img,$x+25,$y+8,200,300)
        $img.Dispose()
        $sf=New-Object System.Drawing.StringFormat
        $sf.Alignment=[System.Drawing.StringAlignment]::Center
        $label="$($item.outfit)·$($item.state)"
        $g.DrawString($label,$titleFont,$white,[System.Drawing.RectangleF]::new($x,$y+314,$cellW,24),$sf)
        $g.DrawString($item.id,$idFont,$muted,[System.Drawing.RectangleF]::new($x,$y+342,$cellW,30),$sf)
        $sf.Dispose()
      }
    }
  }
  $previewPath=Join-Path $PackRoot "总览_$char.png"
  $bmp.Save($previewPath,[System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose(); $bmp.Dispose()
}

# 静态资源检查
$errors = New-Object System.Collections.Generic.List[string]
$guidMap=@{}
$allMetas = Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'Assets') -Recurse -File -Filter *.meta
foreach($m in $allMetas){
  $text=[IO.File]::ReadAllText($m.FullName)
  if($text -match '(?m)^guid:\s*([0-9a-f]{32})'){
    $guid=$Matches[1]
    if($guidMap.ContainsKey($guid)){ $errors.Add("GUID重复: $guid $($m.FullName) <-> $($guidMap[$guid])") }
    else { $guidMap[$guid]=$m.FullName }
  }
}

$expected = @{
  baikan=35; xiami=28; yayoi=28
}
foreach($char in $charOrder){
  $group=@($records | Where-Object characterId -eq $char)
  if($group.Count -ne $expected[$char]){ $errors.Add("$char 数量 $($group.Count) != $($expected[$char])") }
  foreach($item in $group){
    $unityPng=Join-Path $UnityRoot $char $item.fileName
    $unityMeta="$unityPng.meta"
    $repoPng=Join-Path $RepoRes $char $item.fileName
    if(!(Test-Path -LiteralPath $repoPng)){ $repoPng=Join-Path $Reserve $char $item.fileName }
    $repoMeta="$repoPng.meta"
    foreach($p in @($unityPng,$unityMeta,$repoPng,$repoMeta)){
      if(-not (Test-Path -LiteralPath $p)){ $errors.Add("缺少文件: $p") }
    }
    if(Test-Path -LiteralPath $unityMeta){
      $meta=[IO.File]::ReadAllText($unityMeta)
      if($meta -notmatch 'alphaIsTransparency: 1'){ $errors.Add("alphaIsTransparency未开启: $unityMeta") }
      if($meta -notmatch 'textureType: 0'){ $errors.Add("textureType不是Default: $unityMeta") }
    }
    if($item.width -ne 1024 -or $item.height -ne 1536){ $errors.Add("尺寸错误: $($item.id)") }
    if(-not $item.passed){ $errors.Add("像素/透明检查未通过: $($item.id)") }
  }
}

$stale = Get-ChildItem -LiteralPath $UnityRoot -Recurse -File -Filter '*_action.png'
if($stale){ foreach($s in $stale){ $errors.Add("仍存在旧通用动作命名: $($s.FullName)") } }

$guidDupCount = @($errors | Where-Object { $_ -like 'GUID重复*' }).Count
$report = @()
$report += '# 最终文件检查报告'
$report += ''
$report += "- 生成时间：$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
$report += "- 清单记录：$($records.Count) 张"
$report += "- Unity 工程目录：``$RepoRes``"
$report += "- GUID 查重：$($allMetas.Count) 个 meta，重复 $guidDupCount 组"
$report += "- 尺寸/Alpha/导入配置：$(if($errors.Count -eq 0){'全部通过'}else{'存在问题，见下'})"
$report += '- 说明：当前环境未检测到 Unity Editor，因此未执行 batchmode 导入；已完成文件、meta、GUID、尺寸和透明通道静态检查。'
$report += ''
$report += '## 角色数量'
foreach($char in $charOrder){
  $group=@($records | Where-Object characterId -eq $char)
  $report += "- $($charNames[$char])：$($group.Count) 张"
  foreach($outfit in $outfitOrder[$char]){
    $n=@($group | Where-Object outfitId -eq $outfit).Count
    $report += "  - $outfit：$n 张"
  }
}
if($errors.Count){
  $report += ''; $report += '## 错误'
  foreach($e in $errors){ $report += "- $e" }
}
$reportPath=Join-Path $PackRoot '最终检查报告.md'
[IO.File]::WriteAllLines($reportPath,$report,[Text.UTF8Encoding]::new($false))

if($errors.Count){ $errors | ForEach-Object { Write-Warning $_ }; exit 1 }

# 打包 Unity 可合并资源
$stage=Join-Path $BaseDir '全角色Unity资源包'
$zip=Join-Path $BaseDir '全角色Unity资源包_91张.zip'
if(Test-Path $stage){ Remove-Item $stage -Recurse -Force }
if(Test-Path $zip){ Remove-Item $zip -Force }
New-Item -ItemType Directory -Force -Path (Join-Path $stage 'Assets\Resources') | Out-Null
Copy-Item $RepoRes (Join-Path $stage 'Assets\Resources\CharacterVariants') -Recurse
Copy-Item -Path (Join-Path $Reserve '*') -Destination (Join-Path $stage 'Assets\Resources\CharacterVariants') -Recurse -Force
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)

[pscustomobject]@{
  Total=$records.Count
  Baikan=@($records|Where-Object characterId -eq 'baikan').Count
  Xiami=@($records|Where-Object characterId -eq 'xiami').Count
  Yayoi=@($records|Where-Object characterId -eq 'yayoi').Count
  Errors=$errors.Count
  Zip=$zip
  ZipBytes=(Get-Item $zip).Length
} | Format-List
