param(
    [string]$PackRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$UnityProjectRoot = (Split-Path -Parent $PackRoot)
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$cutDir = Join-Path $PackRoot "02_透明立绘"
$unityRoot = Join-Path $PackRoot "UnityAssets\Resources\CharacterVariants"
$repoResRoot = Join-Path $UnityProjectRoot "Assets\Resources\CharacterVariants"
$templateMeta = Join-Path $repoResRoot '..\PortraitFallback\白栞.png.meta'
New-Item -ItemType Directory -Force -Path $unityRoot | Out-Null

if (-not ("AllCharacterImageProcessor" -as [type])) {
    $refs = [AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { -not $_.IsDynamic -and $_.Location -and (Test-Path $_.Location) } | Select-Object -ExpandProperty Location
    Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class AllCharacterImageProcessor {
    public static int[] Analyze(string path) {
        using (var bmp = new Bitmap(path)) {
            int w=bmp.Width,h=bmp.Height;
            var data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            int count=Math.Abs(data.Stride)*h; var bytes=new byte[count];
            Marshal.Copy(data.Scan0,bytes,0,count); bmp.UnlockBits(data);
            long transparent=0,partial=0;
            for(int i=3;i<count;i+=4){ if(bytes[i]==0) transparent++; else if(bytes[i]<255) partial++; }
            Func<int,int,int> a=(x,y)=>bytes[y*Math.Abs(data.Stride)+x*4+3];
            return new int[]{w,h,a(0,0),a(w-1,0),a(0,h-1),a(w-1,h-1),(int)(transparent*10000.0/(w*h)),(int)(partial*10000.0/(w*h))};
        }
    }
    public static void Resize(string src,string dst,int w,int h) {
        using(var im=Image.FromFile(src))
        using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(bmp)) {
            bmp.SetResolution(96,96); g.Clear(Color.Transparent);
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.HighQuality;
            g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            g.DrawImage(im,new Rectangle(0,0,w,h),0,0,im.Width,im.Height,GraphicsUnit.Pixel);
            bmp.Save(dst,ImageFormat.Png);
        }
    }
}
"@
}

$charNames = @{ baikan="白栞"; xiami="夏弥"; yayoi="弥生" }
$outfitNames = @{ original="原皮"; rain="暴雨外勤雨衣装"; sort="午夜分拣工装"; gala="雨幕剧场礼服"; xmas="圣诞庆典装"; clerk="便利店当班服"; rider="邮车骑行配送装"; rehearsal="剧场排练服"; cafe="雨夜咖啡馆礼装" }
$stateNames = @{
    standard="标准立绘"; action_rush="动作·急送"; action_gift="动作·呈递礼物"; action_greeting="动作·致意";
    expr_surprised="表情·惊喜"; expr_focused="表情·坚定"; expr_gentle="表情·温柔"; expr_relieved="表情·安心";
    action_run="动作·奔跑"; action_sort="动作·分拣"; action_present="动作·呈信"; expr_happy="表情·开心"; expr_serious="表情·认真"; expr_shy="表情·害羞"
}

function New-FolderMeta([string]$path) {
    if (Test-Path -LiteralPath "$path.meta") { return }
    $g=[guid]::NewGuid().ToString("N")
    $text="fileFormatVersion: 2`nguid: $g`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
    [IO.File]::WriteAllText("$path.meta",$text,[Text.UTF8Encoding]::new($false))
}

$template=[IO.File]::ReadAllText($templateMeta)
$records=@()
Get-ChildItem -LiteralPath $cutDir -File -Filter *.png | Sort-Object Name | ForEach-Object {
    $base=[IO.Path]::GetFileNameWithoutExtension($_.Name)
    $parts=$base -split '_'
    $char=$parts[0]; $outfit=$parts[1]; $state=($parts[2..($parts.Count-1)] -join '_')
    $charDir=Join-Path $unityRoot $char
    New-Item -ItemType Directory -Force -Path $charDir | Out-Null
    $dst=Join-Path $charDir $_.Name
    [AllCharacterImageProcessor]::Resize($_.FullName,$dst,1024,1536)
    $a=[AllCharacterImageProcessor]::Analyze($dst)
    $guid=[guid]::NewGuid().ToString("N")
    $meta=[regex]::Replace($template,'(?m)^guid: [0-9a-f]{32}\s*$',"guid: $guid").Replace('alphaIsTransparency: 0','alphaIsTransparency: 1')
    [IO.File]::WriteAllText("$dst.meta",$meta,[Text.UTF8Encoding]::new($false))
    $category = if($state -eq 'standard'){'标准立绘'} elseif($state.StartsWith('action')){'动作差分'} elseif($state.StartsWith('expr')){'表情差分'} else {'其他'}
    $records += [ordered]@{
        id=$base; fileName=$_.Name; character=$charNames[$char]; characterId=$char;
        outfit=$outfitNames[$outfit]; outfitId=$outfit; category=$category; state=$stateNames[$state]; stateId=$state;
        resourcesLoadPath="CharacterVariants/$char/$base"; unityPath="Assets/Resources/CharacterVariants/$char/$($_.Name)";
        width=$a[0]; height=$a[1]; cornerAlpha=@($a[2],$a[3],$a[4],$a[5]); transparentPercent=[math]::Round($a[6]/100,2); edgePercent=[math]::Round($a[7]/100,2); bytes=(Get-Item $dst).Length; guid=$guid;
        passed=($a[0]-eq1024 -and $a[1]-eq1536 -and @($a[2],$a[3],$a[4],$a[5] | Where-Object {$_ -ne0}).Count -eq0 -and $a[6]-ge500)
    }
}

$recordObjects = @($records | ForEach-Object { [pscustomobject]$_ })
$recordObjects | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $PackRoot 'variants-manifest.json') -Encoding utf8NoBOM
$recordObjects | Select-Object id,character,outfit,category,state,width,height,transparentPercent,passed | Export-Csv (Join-Path $PackRoot 'variants-manifest.csv') -NoTypeInformation -Encoding UTF8
foreach($char in $charNames.Keys){
    $group=@($recordObjects | Where-Object characterId -eq $char)
    if($group.Count){ [ordered]@{character=$charNames[$char]; assets=$group} | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $unityRoot $char 'variants.json') -Encoding utf8NoBOM }
}

# 预览总览：按角色分组，每行 7 张
$preview=Join-Path $PackRoot '圣诞批次预览总览.png'
$xmas=@($recordObjects | Where-Object outfitId -eq 'xmas')
if($xmas.Count){
    $cols=7; $cellW=260; $cellH=410; $rows=[math]::Ceiling($xmas.Count/$cols)
    $bmp=New-Object Drawing.Bitmap ($cols*$cellW),($rows*$cellH)
    $g=[Drawing.Graphics]::FromImage($bmp); $g.Clear([Drawing.ColorTranslator]::FromHtml('#111827'))
    $g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic; $g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::ClearTypeGridFit
    $font=New-Object Drawing.Font('Microsoft YaHei',11,[Drawing.FontStyle]::Bold); $small=New-Object Drawing.Font('Consolas',7)
    $white=New-Object Drawing.SolidBrush ([Drawing.Color]::White); $muted=New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#aeb9c8'))
    for($i=0;$i -lt $xmas.Count;$i++){
        $r=$xmas[$i]; $col=$i%$cols; $row=[math]::Floor($i/$cols); $x=$col*$cellW;$y=$row*$cellH
        $img=[Drawing.Image]::FromFile((Join-Path $unityRoot $r.characterId $r.fileName))
        $g.DrawImage($img,$x+20,$y+10,220,330); $img.Dispose()
        $sf=New-Object Drawing.StringFormat; $sf.Alignment=[Drawing.StringAlignment]::Center
        $g.DrawString("$($r.character)·$($r.state)",$font,$white,[Drawing.RectangleF]::new($x,$y+344,$cellW,24),$sf)
        $g.DrawString($r.id,$small,$muted,[Drawing.RectangleF]::new($x,$y+370,$cellW,20),$sf); $sf.Dispose()
    }
    $bmp.Save($preview,[Drawing.Imaging.ImageFormat]::Png); $g.Dispose();$bmp.Dispose()
}

# 合并复制到 Unity 工程并生成目录 meta
New-Item -ItemType Directory -Force -Path $repoResRoot | Out-Null
Get-ChildItem -LiteralPath $unityRoot -Recurse -File | ForEach-Object {
    $relative = $_.FullName.Substring($unityRoot.Length + 1)
    $target = Join-Path $repoResRoot $relative
    $reserve = Join-Path $PackRoot "Reserve" $relative
    if(Test-Path -LiteralPath $reserve){ $target = $reserve }
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
    Copy-Item -LiteralPath $_.FullName -Destination $target -Force
}
New-FolderMeta $repoResRoot
Get-ChildItem -LiteralPath $repoResRoot -Directory | ForEach-Object { New-FolderMeta $_.FullName }

$failed=@($records | Where-Object {-not $_.passed})
[pscustomobject]@{Total=$recordObjects.Count; Passed=@($recordObjects|Where-Object passed).Count; Failed=$failed.Count; Characters=($recordObjects|Group-Object characterId|ForEach-Object {"$($_.Name):$($_.Count)"}) -join ', '} | Format-List
if($failed.Count){ $failed | Select-Object id; exit 1 }
