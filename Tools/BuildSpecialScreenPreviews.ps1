Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'Previews'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$art = Join-Path $root 'Assets/Art'
$imageCache = @{}

function Get-Art([string]$path) {
    if (-not $imageCache.ContainsKey($path)) {
        $imageCache[$path] = [System.Drawing.Image]::FromFile((Join-Path $art $path))
    }
    return $imageCache[$path]
}
function Draw-Art($g, [string]$path, [int]$x, [int]$y, [int]$w, [int]$h) {
    $g.DrawImage((Get-Art $path), [System.Drawing.Rectangle]::new($x,$y,$w,$h))
}
function Color([int]$r,[int]$g,[int]$b,[int]$a=255) {
    return [System.Drawing.Color]::FromArgb($a,$r,$g,$b)
}
function Round-Rect($g,[int]$x,[int]$y,[int]$w,[int]$h,[int]$radius,$color) {
    $p = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $d = $radius * 2
    $p.AddArc($x,$y,$d,$d,180,90)
    $p.AddArc($x+$w-$d,$y,$d,$d,270,90)
    $p.AddArc($x+$w-$d,$y+$h-$d,$d,$d,0,90)
    $p.AddArc($x,$y+$h-$d,$d,$d,90,90)
    $p.CloseFigure()
    $b = [System.Drawing.SolidBrush]::new($color)
    $g.FillPath($b,$p)
    $b.Dispose(); $p.Dispose()
}
function Draw-Text($g,[string]$s,[int]$x,[int]$y,[int]$w,[int]$h,[int]$size,$color,[bool]$bold=$true) {
    $style = if($bold){[System.Drawing.FontStyle]::Bold}else{[System.Drawing.FontStyle]::Regular}
    $f = [System.Drawing.Font]::new('Arial',$size,$style,[System.Drawing.GraphicsUnit]::Pixel)
    $b = [System.Drawing.SolidBrush]::new($color)
    $format = [System.Drawing.StringFormat]::new()
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $g.DrawString($s,$f,$b,[System.Drawing.RectangleF]::new($x,$y,$w,$h),$format)
    $format.Dispose(); $b.Dispose(); $f.Dispose()
}
function New-Screen([string]$title) {
    $bmp = [System.Drawing.Bitmap]::new(941,1672)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    Draw-Art $g 'Background/BG_Home_Master.png' 0 0 941 1672
    $dim = [System.Drawing.SolidBrush]::new((Color 5 28 28 175))
    $g.FillRectangle($dim,0,0,941,1672)
    $dim.Dispose()
    Draw-Art $g 'Panel/PNL_ConfirmLeave.png' 35 105 871 1450
    Draw-Text $g $title 185 222 570 80 51 (Color 255 247 220)
    Draw-Art $g 'Panel/PNL_Booster_Unlock_Backplate.png' 798 225 91 88
    Draw-Text $g 'X' 809 233 69 62 37 (Color 255 245 213)
    return @{ bitmap=$bmp; graphics=$g }
}

$cream = Color 255 243 213
$brown = Color 93 53 24
$teal = Color 10 103 98
$green = Color 75 188 49

$screen = New-Screen 'LOGIN REWARD'
$g = $screen.graphics
Draw-Text $g 'LOG IN DAILY FOR BIGGER REWARDS' 105 350 731 54 24 $cream
$rewards = @(
    @{label='DAY 1'; amount='100 COINS'; icon='Icons/ICO_Coin.png'},
    @{label='DAY 2'; amount='1 SHUFFLE'; icon='FigmaGameplay/Booster_Shuffle.png'},
    @{label='DAY 3'; amount='200 COINS'; icon='Icons/ICO_Coin.png'},
    @{label='DAY 4'; amount='1 UNDO'; icon='FigmaGameplay/Booster_Undo.png'},
    @{label='DAY 5'; amount='350 COINS'; icon='Icons/ICO_Coin.png'},
    @{label='DAY 6'; amount='1 RESERVE'; icon='FigmaGameplay/Booster_Reserve.png'}
)
for ($i=0; $i -lt $rewards.Count; $i++) {
    $x = 119 + ($i % 3) * 242
    $y = 435 + [math]::Floor($i / 3) * 275
    Draw-Art $g 'Panel/PNL_Booster_Unlock_Backplate.png' $x $y 220 240
    if ($i -eq 3) { Round-Rect $g ($x+27) ($y+27) 166 40 18 (Color 246 182 58) }
    Draw-Text $g $rewards[$i].label ($x+20) ($y+31) 180 43 24 $cream
    Draw-Art $g $rewards[$i].icon ($x+63) ($y+79) 94 94
    Draw-Text $g $rewards[$i].amount ($x+17) ($y+166) 186 30 16 $cream
}
Draw-Art $g 'Panel/PNL_Shop_Section_Base.png' 112 999 718 257
Draw-Text $g 'DAY 7  -  GRAND REWARD' 162 1020 618 50 29 $brown
Draw-Art $g 'Icons/ICO_Coins_Pack_Large_v02.png' 236 1075 140 118
Draw-Art $g 'FigmaGameplay/Booster_Hint.png' 534 1078 116 110
Draw-Text $g '1,000 COINS + 1 HINT' 357 1189 422 36 22 $brown
Draw-Art $g 'Button/BTN_Home_Play_Backplate.png' 224 1299 493 160
Draw-Text $g 'CLAIM TODAY' 281 1351 385 73 36 $cream
$screen.bitmap.Save((Join-Path $out 'LoginReward_GameArt_Preview.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $screen.bitmap.Dispose()

$screen = New-Screen 'DAILY TASKS'
$g = $screen.graphics
Draw-Text $g 'COMPLETE QUESTS TO EARN REWARDS' 103 350 735 54 23 $cream
Draw-Text $g 'TODAY: 2 / 4 TASKS' 167 457 607 49 26 $teal
Round-Rect $g 162 510 617 25 12 (Color 126 84 45)
Round-Rect $g 168 515 306 15 7 $green
$tasks = @(
    @{name='MATCH 30 TILES'; value='18 / 30'; reward='100 COINS'; icon='Icons/ICO_Coin.png'; ratio=.60},
    @{name='COMPLETE 2 LEVELS'; value='1 / 2'; reward='1 SHUFFLE'; icon='FigmaGameplay/Booster_Shuffle.png'; ratio=.50},
    @{name='USE A BOOSTER'; value='1 / 1'; reward='150 COINS'; icon='Icons/ICO_Coin.png'; ratio=1},
    @{name='PLAY ONE LEVEL'; value='1 / 1'; reward='1 UNDO'; icon='FigmaGameplay/Booster_Undo.png'; ratio=1}
)
for ($i=0; $i -lt $tasks.Count; $i++) {
    $y = 574 + $i * 171
    Draw-Art $g 'Panel/PNL_Shop_Section_Base.png' 96 $y 749 160
    Draw-Text $g $tasks[$i].name 132 ($y+19) 430 47 24 $brown
    Draw-Art $g $tasks[$i].icon 631 ($y+15) 91 91
    Draw-Text $g $tasks[$i].reward 576 ($y+104) 226 33 19 $brown
    Round-Rect $g 152 ($y+91) 393 23 11 (Color 125 83 47)
    Round-Rect $g 158 ($y+96) ([int](381 * $tasks[$i].ratio)) 13 6 $green
    Draw-Text $g $tasks[$i].value 224 ($y+117) 249 26 20 $brown
}
Draw-Art $g 'Button/BTN_Home_Play_Backplate.png' 225 1299 490 160
Draw-Text $g 'CLAIM REWARDS' 273 1351 400 73 34 $cream
$screen.bitmap.Save((Join-Path $out 'DailyTasks_GameArt_Preview.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $screen.bitmap.Dispose()

foreach ($im in $imageCache.Values) { $im.Dispose() }
Write-Output $out
