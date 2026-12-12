# 三国志11 六边形版 · 全国剧本生成器
# 用法（在仓库根目录执行）：
#   powershell -ExecutionPolicy Bypass -File tools/gen_scenario.ps1
# 输出：Assets/Resources/Data/scenario_full.json（确定性，可重复生成）

param(
    [int]$Width = 200,
    [int]$Height = 200,
    [int]$Seed = 20251212,
    [string]$Out = "Assets/Resources/Data/scenario_full.json"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$outPath = Join-Path $repoRoot $Out

# 所有地理要素（海岸线、山川、城市、建筑）统一用经纬度 (lon,lat) 书写，
# 由下面的等距圆柱近似投影换算成 Width x Height 网格；经度跨度按中纬度余弦做过压缩，
# 使中国版图在这张六边形地图上的长宽比接近真实。之后再对城市做「间距松弛」。
$LonMin = 73.0; $LonMax = 136.0
$LatMin = 17.0; $LatMax = 54.0
# 适当放大取景范围（并允许版图轻微溢出贴边），使陆地占据更大画面、更饱满；
# 纵向较真实比例仍略有拉伸。
$Col0 = -3.0;  $Col1 = 203.0
$Row0 = -5.0;  $Row1 = 205.0

function PX([double]$lon) { return [int][math]::Round($Col0 + ($lon - $LonMin) / ($LonMax - $LonMin) * ($Col1 - $Col0)) }
function PY([double]$lat) { return [int][math]::Round($Row0 + ($LatMax - $lat) / ($LatMax - $LatMin) * ($Row1 - $Row0)) }

# 把一串 (lon,lat) 控制点投影为网格 (col,row)。
function ScalePoints($pts) {
    $out = New-Object System.Collections.Generic.List[object]
    foreach ($pt in $pts) { [void]$out.Add(@((PX $pt[0]), (PY $pt[1]))) }
    return , $out
}

# 城市间距松弛：把靠得过近的城市相互推开，分别设定同势力 / 中立 / 敌对的最近距离（单位：六边形格）。
function OffsetToAxial([int]$col, [int]$row) {
    return @(($col - [int](($row - ($row -band 1)) / 2)), $row)
}

function AxialToWorld($q, $r) {
    $x = [math]::Sqrt(3.0) * ($q + $r / 2.0)
    $z = 1.5 * $r
    return @($x, $z)
}

function WorldToAxial($x, $z) {
    $fq = ($x * [math]::Sqrt(3.0) / 3.0) - ($z / 3.0)
    $fr = 2.0 * $z / 3.0
    $fs = -$fq - $fr
    $rq = [int][math]::Round($fq); $rr = [int][math]::Round($fr); $rs = [int][math]::Round($fs)
    $dq = [math]::Abs($rq - $fq); $dr = [math]::Abs($rr - $fr); $ds = [math]::Abs($rs - $fs)
    if ($dq -gt $dr -and $dq -gt $ds) { $rq = -$rr - $rs }
    elseif ($dr -gt $ds) { $rr = -$rq - $rs }
    return @($rq, $rr)
}

function HexDistAxial($a, $b) {
    $dq = $a[0] - $b[0]; $dr = $a[1] - $b[1]
    return ([math]::Abs($dq) + [math]::Abs($dq + $dr) + [math]::Abs($dr)) / 2
}

# ---------------------------------------------------------------- 工具函数

function New-Grid {
    $g = New-Object System.Collections.Generic.List[object]
    for ($r = 0; $r -lt $Height; $r++) {
        $row = New-Object char[] $Width
        for ($c = 0; $c -lt $Width; $c++) { $row[$c] = [char]'~' }
        [void]$g.Add($row)
    }
    return , $g
}

function Set-Cell($grid, $col, $row, $ch) {
    if ($col -lt 0 -or $col -ge $Width) { return }
    if ($row -lt 0 -or $row -ge $Height) { return }
    $grid[$row][$col] = [char]$ch
}

function Fill-Ellipse($grid, $cc, $cr, $rx, $ry, $ch) {
    for ($r = [int]($cr - $ry); $r -le [int]($cr + $ry); $r++) {
        if ($r -lt 0 -or $r -ge $Height) { continue }
        for ($c = [int]($cc - $rx); $c -le [int]($cc + $rx); $c++) {
            if ($c -lt 0 -or $c -ge $Width) { continue }
            $dx = ($c - $cc) / [double]$rx
            $dy = ($r - $cr) / [double]$ry
            if (($dx * $dx + $dy * $dy) -le 1.0) { $grid[$r][$c] = [char]$ch }
        }
    }
}

# 用任意多边形填充陆地（射线法判断点在多边形内），用于刻画接近中国版图的海岸线。
function Fill-Polygon($grid, $poly, $ch) {
    $n = $poly.Count
    for ($r = 0; $r -lt $Height; $r++) {
        for ($c = 0; $c -lt $Width; $c++) {
            $inside = $false
            $j = $n - 1
            for ($i = 0; $i -lt $n; $i++) {
                $xi = [double]$poly[$i][0]; $yi = [double]$poly[$i][1]
                $xj = [double]$poly[$j][0]; $yj = [double]$poly[$j][1]
                if ((($yi -gt $r) -ne ($yj -gt $r)) -and
                    ($c -lt ($xj - $xi) * ($r - $yi) / ($yj - $yi) + $xi)) {
                    $inside = -not $inside
                }
                $j = $i
            }
            if ($inside) { $grid[$r][$c] = [char]$ch }
        }
    }
}

function Draw-Line($grid, $c0, $r0, $c1, $r1, $ch, $thick) {
    $dc = [math]::Abs($c1 - $c0); $dr = [math]::Abs($r1 - $r0)
    if ($c0 -lt $c1) { $sc = 1 } else { $sc = -1 }
    if ($r0 -lt $r1) { $sr = 1 } else { $sr = -1 }
    $err = $dc - $dr
    $c = $c0; $r = $r0
    while ($true) {
        for ($ox = -$thick; $ox -le $thick; $ox++) {
            for ($oy = -$thick; $oy -le $thick; $oy++) {
                Set-Cell $grid ($c + $ox) ($r + $oy) $ch
            }
        }
        if ($c -eq $c1 -and $r -eq $r1) { break }
        $e2 = 2 * $err
        if ($e2 -gt -$dr) { $err -= $dr; $c += $sc }
        if ($e2 -lt $dc) { $err += $dc; $r += $sr }
    }
}

function Draw-River($grid, $points, $ch) {
    for ($i = 0; $i -lt $points.Count - 1; $i++) {
        $a = $points[$i]; $b = $points[$i + 1]
        # thick=1：河道约 3 格宽，避免单格河在俯视时被河岸侧壁遮挡成"沟壑"。
        Draw-Line $grid $a[0] $a[1] $b[0] $b[1] $ch 1
    }
}

# 仅落在陆地上写字：避免把山脉画进海里，使山脉自然地在海岸线处收束。
function Set-CellOnLand($grid, $col, $row, $ch) {
    if ($col -lt 0 -or $col -ge $Width) { return }
    if ($row -lt 0 -or $row -ge $Height) { return }
    if ($grid[$row][$col] -eq [char]'~') { return }
    $grid[$row][$col] = [char]$ch
}

# 沿折线绘制有宽度的山脊（thick 为半径），只在陆地上落笔。
function Draw-Ridge($grid, $c0, $r0, $c1, $r1, $ch, $thick) {
    $dc = [math]::Abs($c1 - $c0); $dr = [math]::Abs($r1 - $r0)
    if ($c0 -lt $c1) { $sc = 1 } else { $sc = -1 }
    if ($r0 -lt $r1) { $sr = 1 } else { $sr = -1 }
    $err = $dc - $dr
    $c = $c0; $r = $r0
    while ($true) {
        for ($ox = -$thick; $ox -le $thick; $ox++) {
            for ($oy = -$thick; $oy -le $thick; $oy++) {
                Set-CellOnLand $grid ($c + $ox) ($r + $oy) $ch
            }
        }
        if ($c -eq $c1 -and $r -eq $r1) { break }
        $e2 = 2 * $err
        if ($e2 -gt -$dr) { $err -= $dr; $c += $sc }
        if ($e2 -lt $dc) { $err += $dc; $r += $sr }
    }
}

# 确定性哈希：返回 [0,1)
function Rand01([int]$c, [int]$r, [int]$salt) {
    [long]$hv = 2166136261
    foreach ($v in @($c, $r, $salt, $Seed)) {
        $hv = $hv -bxor ([long]$v -band 0xFFFF)
        $hv = ($hv * 16777619) % 4294967296
    }
    return [double]($hv % 100000) / 100000.0
}

# ---------------------------------------------------------------- 1. 陆地

$grid = New-Grid

# 中国版图轮廓（经度 lon，纬度 lat，单位：度）。顺时针自西北角起，东、南为海岸线：
# 辽东半岛 → 渤海湾内凹 → 山东半岛 → 长江口 → 东南沿海向西南斜收 → 北部湾/交趾 → 云贵西南 → 藏南 → 西北陆地边界。
$chinaOutline = @(
    @(73.5, 39.5), @(80.0, 45.5), @(87.0, 49.5), @(91.0, 48.0), @(96.0, 43.0),
    @(105.0, 42.0), @(112.0, 44.5), @(119.0, 50.5), @(121.5, 53.5), @(126.5, 53.2),
    @(130.5, 48.8), @(134.8, 48.4), @(135.0, 45.0), @(131.0, 43.5), @(130.5, 42.5),
    @(127.0, 39.8), @(124.3, 40.0), @(121.8, 39.6), @(120.9, 40.9), @(119.5, 40.0),
    @(117.9, 39.2), @(117.6, 38.2), @(119.0, 37.8), @(122.3, 37.5), @(122.4, 36.9),
    @(119.8, 35.2), @(120.3, 33.2), @(121.9, 31.5), @(121.6, 30.2), @(122.0, 29.0),
    @(120.5, 27.3), @(119.5, 25.2), @(117.2, 23.6), @(114.5, 22.5), @(113.6, 22.0),
    @(110.6, 21.6), @(109.2, 21.5), @(107.0, 19.6), @(105.6, 18.6), @(104.6, 20.2),
    @(104.0, 22.6), @(101.5, 22.6), @(99.0, 22.0), @(98.0, 24.0), @(97.6, 26.0),
    @(98.5, 28.0), @(96.0, 29.2), @(92.0, 28.2), @(88.0, 27.6), @(85.0, 28.6),
    @(81.0, 30.5), @(79.0, 33.0), @(76.6, 35.6), @(74.6, 37.2)
)
Fill-Polygon $grid (ScalePoints $chinaOutline) '.'

# 近海岛：台湾(lon121 lat23.7)、海南(lon109.8 lat19.3)
Fill-Ellipse $grid (PX 121.0) (PY 23.7) 2 7 '.'
Fill-Ellipse $grid (PX 109.8) (PY 19.3) 3 3 '.'

# ---------------------------------------------------------------- 2. 山脉

# 每条山脉由若干 (lon,lat) 控制点连成折线；先铺山麓（丘陵，半径 2），再叠山脊（山地，半径 1）。
$ranges = @(
    @(@(95.5, 39.0), @(98.0, 38.3), @(100.5, 37.5)),               # 祁连
    @(@(107.0, 41.2), @(110.5, 41.3), @(113.5, 41.0)),             # 阴山
    @(@(114.5, 40.6), @(117.0, 40.8), @(119.8, 40.9)),             # 燕山
    @(@(113.5, 40.0), @(113.6, 37.5), @(112.9, 35.4)),             # 太行
    @(@(106.4, 35.6), @(106.8, 34.6), @(107.2, 34.0)),             # 陇山
    @(@(106.5, 33.8), @(108.5, 33.7), @(110.6, 33.8)),             # 秦岭
    @(@(107.0, 32.4), @(108.4, 32.2), @(109.6, 32.2)),             # 大巴山
    @(@(114.0, 31.4), @(115.3, 31.2), @(116.6, 31.4)),             # 大别山
    @(@(110.2, 31.2), @(109.8, 30.3), @(110.3, 29.7)),             # 巫山
    @(@(110.5, 25.4), @(112.5, 25.0), @(114.5, 24.8)),             # 南岭
    @(@(117.0, 28.0), @(117.6, 26.8), @(117.2, 25.4)),             # 武夷
    @(@(103.5, 25.6), @(105.5, 25.0), @(107.2, 24.4)),             # 云贵
    @(@(99.5, 31.5), @(100.5, 28.5), @(101.5, 26.0))               # 横断
)
foreach ($path in $ranges) {
    for ($i = 0; $i -lt $path.Count - 1; $i++) {
        $a = $path[$i]; $b = $path[$i + 1]
        Draw-Ridge $grid (PX $a[0]) (PY $a[1]) (PX $b[0]) (PY $b[1]) 'h' 2
    }
    for ($i = 0; $i -lt $path.Count - 1; $i++) {
        $a = $path[$i]; $b = $path[$i + 1]
        Draw-Ridge $grid (PX $a[0]) (PY $a[1]) (PX $b[0]) (PY $b[1]) '^' 1
    }
}

# ---------------------------------------------------------------- 3. 河流与湖泊

# 大江大河主干 + 支流，从西部山麓东流入海（控制点为 (lon,lat)）。
$rivers = @(
    @(@(100.0, 35.0), @(103.0, 36.0), @(106.0, 37.5), @(107.5, 39.5), @(110.0, 40.5), @(110.5, 37.5), @(110.5, 35.0), @(112.0, 34.5), @(114.5, 34.8), @(116.5, 35.5), @(118.2, 37.0), @(119.0, 37.8)),  # 黄河（含河套大弯）
    @(@(105.5, 34.5), @(107.5, 34.4), @(109.5, 34.5), @(110.3, 34.6)),  # 渭水（入黄河）
    @(@(112.5, 38.5), @(111.8, 37.0), @(111.0, 35.6)),                 # 汾水（入黄河）
    @(@(96.5, 33.5), @(100.0, 31.0), @(102.0, 29.0), @(104.5, 28.5), @(106.5, 29.6), @(108.5, 30.8), @(110.5, 30.9), @(112.5, 30.4), @(114.3, 30.6), @(116.0, 29.7), @(117.5, 30.6), @(118.8, 32.1), @(120.4, 32.0), @(121.9, 31.6)),  # 长江
    @(@(107.0, 33.0), @(109.5, 32.5), @(111.5, 32.2), @(113.0, 31.2), @(114.3, 30.6)),  # 汉水（入长江）
    @(@(106.0, 33.5), @(105.5, 31.5), @(106.5, 29.6)),                 # 嘉陵江（入长江）
    @(@(112.9, 28.2), @(112.4, 29.0), @(113.1, 29.4)),                 # 湘江（入洞庭）
    @(@(115.0, 27.1), @(115.6, 28.2), @(116.2, 29.2), @(116.0, 29.7)),  # 赣江（入鄱阳）
    @(@(114.0, 32.5), @(116.0, 32.6), @(117.4, 32.7), @(118.6, 33.1), @(119.6, 33.6)),  # 淮河
    @(@(110.0, 23.5), @(111.3, 23.4), @(112.5, 23.3), @(113.5, 23.1), @(113.6, 22.3)),  # 西江（珠江）
    @(@(122.0, 42.6), @(122.5, 41.5), @(122.2, 40.8))                  # 辽河
)
foreach ($path in $rivers) { Draw-River $grid (ScalePoints $path) 'r' }

# 湖泊：洞庭、鄱阳、太湖（中心 (lon,lat) + 网格半径）
$lakes = @(
    @(112.8, 29.3, 2, 2),
    @(116.3, 29.1, 2, 2),
    @(120.2, 31.2, 1, 1)
)
foreach ($l in $lakes) { Fill-Ellipse $grid (PX $l[0]) (PY $l[1]) $l[2] $l[3] '~' }

# ---------------------------------------------------------------- 4. 地表散点

for ($r = 0; $r -lt $Height; $r++) {
    for ($c = 0; $c -lt $Width; $c++) {
        if ($grid[$r][$c] -ne [char]'.') { continue }
        $h = Rand01 $c $r 7
        $desertBias = $false
        # 西北（凉州、雍州北部）偏荒漠，阈值按地图尺寸等比缩放。
        if ($c -lt [int]($Width * 0.28) -and $r -lt [int]($Height * 0.30)) { $desertBias = $true }
        if ($desertBias -and $h -lt 0.22) { $grid[$r][$c] = [char]'d' }
        elseif ($h -lt 0.10) { $grid[$r][$c] = [char]'h' }
        elseif ($h -lt 0.13) { $grid[$r][$c] = [char]'w' }
        elseif ($h -lt 0.27) { $grid[$r][$c] = [char]',' }
        else { $grid[$r][$c] = [char]'.' }
    }
}

# 4b. 成片森林：在陆地上按稀疏点阵播种若干林区，使森林聚成块状而非单格散布。
for ($rr = 5; $rr -lt $Height; $rr += 9) {
    for ($cc = 5; $cc -lt $Width; $cc += 9) {
        $spawn = Rand01 $cc $rr 31
        if ($spawn -lt 0.62) { continue }             # 约 38% 的点位长出林区
        $rad = 2 + [int]((Rand01 $cc $rr 43) * 3)     # 半径 2~4
        for ($y = $rr - $rad; $y -le $rr + $rad; $y++) {
            if ($y -lt 0 -or $y -ge $Height) { continue }
            for ($x = $cc - $rad; $x -le $cc + $rad; $x++) {
                if ($x -lt 0 -or $x -ge $Width) { continue }
                if ($grid[$y][$x] -ne [char]'.') { continue }   # 仅把平地变成森林
                $dx = ($x - $cc) / [double]($rad + 1)
                $dy = ($y - $rr) / [double]($rad + 1)
                $edge = Rand01 $x $y 57
                if (($dx * $dx + $dy * $dy) -le (0.80 + 0.45 * $edge)) { $grid[$y][$x] = [char]'f' }
            }
        }
    }
}

# ---------------------------------------------------------------- 5. 城市

$cities = @(
    @{id="ye";name="邺";fac="yuanshao";lon=114.6;lat=36.3;gold=3400;food=14000;troops=20000;max=42000;mor=84;dur=5400;agri=72;comm=68;tech=52;order=74},
    @{id="nanpi";name="南皮";fac="yuanshao";lon=116.7;lat=38.0;gold=1800;food=8000;troops=9000;max=30000;mor=70;dur=4000;agri=60;comm=56;tech=40;order=64},
    @{id="pingyuan";name="平原";fac="yuanshao";lon=116.4;lat=37.2;gold=1500;food=6800;troops=8000;max=28000;mor=68;dur=3700;agri=58;comm=52;tech=38;order=60},
    @{id="jinyang";name="晋阳";fac="yuanshao";lon=112.6;lat=37.9;gold=1500;food=6600;troops=8500;max=29000;mor=66;dur=4000;agri=52;comm=50;tech=40;order=58},
    @{id="shangdang";name="上党";fac="yuanshao";lon=113.1;lat=36.2;gold=1100;food=5200;troops=6500;max=24000;mor=62;dur=3400;agri=48;comm=46;tech=36;order=56},
    @{id="beihai";name="北海";fac="yuanshao";lon=119.1;lat=36.7;gold=1200;food=5600;troops=6000;max=24000;mor=60;dur=3300;agri=52;comm=48;tech=36;order=58},
    @{id="xuchang";name="许昌";fac="caocao";lon=113.8;lat=34.0;gold=3200;food=12000;troops=18000;max=40000;mor=82;dur=5200;agri=70;comm=66;tech=54;order=72},
    @{id="chenliu";name="陈留";fac="caocao";lon=114.5;lat=34.7;gold=1800;food=8000;troops=9000;max=30000;mor=74;dur=4000;agri=62;comm=58;tech=44;order=66},
    @{id="puyang";name="濮阳";fac="caocao";lon=115.0;lat=35.7;gold=1600;food=7200;troops=8500;max=29000;mor=71;dur=3900;agri=60;comm=56;tech=42;order=64},
    @{id="guangling";name="广陵";fac="caocao";lon=119.4;lat=32.4;gold=1300;food=5800;troops=6500;max=25000;mor=64;dur=3400;agri=56;comm=54;tech=38;order=60},
    @{id="hefei";name="合肥";fac="caocao";lon=117.3;lat=31.9;gold=1400;food=6200;troops=7000;max=26000;mor=62;dur=3500;agri=54;comm=52;tech=38;order=58},
    @{id="xiapi";name="下邳";fac="lvbu";lon=117.9;lat=33.9;gold=2200;food=9000;troops=13000;max=34000;mor=66;dur=4400;agri=64;comm=60;tech=42;order=62},
    @{id="xiaopei";name="小沛";fac="lvbu";lon=116.9;lat=34.7;gold=900;food=4200;troops=5000;max=22000;mor=58;dur=3000;agri=50;comm=46;tech=34;order=52},
    @{id="pengcheng";name="彭城";fac="lvbu";lon=117.2;lat=34.3;gold=1200;food=5400;troops=6500;max=25000;mor=60;dur=3400;agri=54;comm=50;tech=36;order=56},
    @{id="runan";name="汝南";fac="liubei";lon=114.4;lat=33.0;gold=1100;food=5200;troops=6000;max=24000;mor=76;dur=3400;agri=56;comm=50;tech=38;order=64},
    @{id="changan";name="长安";fac="dongzhuo";lon=108.9;lat=34.3;gold=2600;food=10000;troops=15000;max=38000;mor=62;dur=5000;agri=64;comm=60;tech=46;order=54},
    @{id="luoyang";name="洛阳";fac="dongzhuo";lon=112.5;lat=34.6;gold=1200;food=5000;troops=7000;max=30000;mor=48;dur=3200;agri=54;comm=52;tech=44;order=44},
    @{id="hongnong";name="弘农";fac="dongzhuo";lon=110.9;lat=34.5;gold=1000;food=4600;troops=6000;max=24000;mor=52;dur=3200;agri=50;comm=46;tech=38;order=48},
    @{id="chencang";name="陈仓";fac="dongzhuo";lon=107.2;lat=34.4;gold=1100;food=5000;troops=6500;max=25000;mor=54;dur=3400;agri=50;comm=48;tech=38;order=50},
    @{id="anding";name="安定";fac="dongzhuo";lon=107.4;lat=35.3;gold=1000;food=4400;troops=7000;max=26000;mor=56;dur=3400;agri=46;comm=44;tech=36;order=50},
    @{id="wan";name="宛";fac="zhangxiu";lon=112.5;lat=33.0;gold=1600;food=7000;troops=9000;max=28000;mor=72;dur=3800;agri=58;comm=54;tech=42;order=62},
    @{id="shouchun";name="寿春";fac="yuanshu";lon=116.8;lat=32.6;gold=2000;food=8800;troops=11000;max=32000;mor=60;dur=4200;agri=62;comm=58;tech=42;order=56},
    @{id="lujiang";name="庐江";fac="yuanshu";lon=117.3;lat=31.3;gold=1300;food=5600;troops=6000;max=24000;mor=56;dur=3200;agri=52;comm=48;tech=36;order=52},
    @{id="jianye";name="建业";fac="sunce";lon=118.8;lat=32.1;gold=2800;food=10500;troops=14000;max=36000;mor=78;dur=4600;agri=66;comm=64;tech=48;order=70},
    @{id="wu";name="吴";fac="sunce";lon=120.6;lat=31.3;gold=2200;food=9000;troops=11000;max=32000;mor=76;dur=4200;agri=62;comm=62;tech=46;order=68},
    @{id="kuaiji";name="会稽";fac="sunce";lon=120.6;lat=30.0;gold=1800;food=7800;troops=9000;max=29000;mor=72;dur=3900;agri=58;comm=56;tech=42;order=64},
    @{id="chaisang";name="柴桑";fac="sunce";lon=116.0;lat=29.7;gold=1600;food=7000;troops=9000;max=29000;mor=70;dur=3800;agri=58;comm=54;tech=42;order=62},
    @{id="xiangyang";name="襄阳";fac="liubiao";lon=112.1;lat=32.0;gold=3000;food=11500;troops=16000;max=38000;mor=80;dur=5000;agri=68;comm=64;tech=48;order=72},
    @{id="jiangling";name="江陵";fac="liubiao";lon=112.2;lat=30.4;gold=2200;food=8800;troops=11000;max=32000;mor=74;dur=4200;agri=62;comm=58;tech=44;order=68},
    @{id="xinye";name="新野";fac="liubiao";lon=112.4;lat=32.5;gold=1300;food=5600;troops=7000;max=25000;mor=68;dur=3300;agri=54;comm=50;tech=40;order=62},
    @{id="changsha";name="长沙";fac="liubiao";lon=112.9;lat=28.2;gold=1600;food=7000;troops=9000;max=28000;mor=70;dur=3800;agri=58;comm=54;tech=40;order=64},
    @{id="wuling";name="武陵";fac="liubiao";lon=111.7;lat=29.0;gold=1200;food=5400;troops=7000;max=25000;mor=66;dur=3400;agri=54;comm=48;tech=36;order=60},
    @{id="jiangxia";name="江夏";fac="liubiao";lon=114.3;lat=30.6;gold=1700;food=7200;troops=9500;max=30000;mor=72;dur=3900;agri=58;comm=56;tech=42;order=64},
    @{id="lingling";name="零陵";fac="liubiao";lon=111.6;lat=26.4;gold=1100;food=5000;troops=6500;max=24000;mor=64;dur=3300;agri=52;comm=46;tech=36;order=58},
    @{id="guiyang";name="桂阳";fac="liubiao";lon=113.0;lat=25.8;gold=1100;food=5000;troops=6500;max=24000;mor=64;dur=3300;agri=52;comm=48;tech=36;order=58},
    @{id="chengdu";name="成都";fac="liuzhang";lon=104.1;lat=30.7;gold=3000;food=12000;troops=16000;max=38000;mor=78;dur=5000;agri=70;comm=62;tech=46;order=70},
    @{id="hanzhong";name="汉中";fac="liuzhang";lon=107.0;lat=33.1;gold=1600;food=6800;troops=9000;max=29000;mor=70;dur=4200;agri=56;comm=52;tech=40;order=64},
    @{id="jiangzhou";name="江州";fac="liuzhang";lon=106.6;lat=29.6;gold=1400;food=6200;troops=8000;max=27000;mor=66;dur=3600;agri=56;comm=50;tech=38;order=60},
    @{id="zitong";name="梓潼";fac="liuzhang";lon=105.2;lat=31.6;gold=1200;food=5400;troops=7000;max=25000;mor=64;dur=3400;agri=52;comm=48;tech=38;order=58},
    @{id="wuwei";name="武威";fac="mateng";lon=102.6;lat=37.9;gold=1600;food=7000;troops=9000;max=28000;mor=64;dur=4000;agri=48;comm=40;tech=28;order=58},
    @{id="tianshui";name="天水";fac="mateng";lon=105.7;lat=34.6;gold=1300;food=5600;troops=8000;max=26000;mor=62;dur=3600;agri=50;comm=44;tech=32;order=56},
    @{id="ji";name="蓟";fac="gongsunzan";lon=116.4;lat=39.9;gold=1800;food=7600;troops=10000;max=30000;mor=70;dur=4000;agri=56;comm=50;tech=36;order=62},
    @{id="beiping";name="北平";fac="gongsunzan";lon=118.2;lat=39.6;gold=1500;food=6200;troops=8500;max=27000;mor=68;dur=3800;agri=52;comm=48;tech=34;order=60},
    @{id="nanhai";name="南海";fac="";lon=113.3;lat=23.1;gold=900;food=4000;troops=4000;max=20000;mor=54;dur=2800;agri=48;comm=46;tech=30;order=50},
    @{id="jiaozhi";name="交趾";fac="";lon=105.8;lat=21.0;gold=900;food=4000;troops=4000;max=20000;mor=54;dur=2800;agri=48;comm=44;tech=30;order=50},
    # ---- 第二阶段扩充：次级城池 ----
    @{id="zhuo";name="涿郡";fac="gongsunzan";lon=115.9;lat=39.5;gold=1300;food=5600;troops=7000;max=26000;mor=66;dur=3600;agri=52;comm=46;tech=34;order=60},
    @{id="xiangping";name="襄平";fac="gongsunzan";lon=123.2;lat=41.3;gold=1100;food=4800;troops=6000;max=24000;mor=60;dur=3400;agri=46;comm=42;tech=30;order=56},
    @{id="julu";name="巨鹿";fac="yuanshao";lon=115.0;lat=37.2;gold=1200;food=5200;troops=6500;max=25000;mor=62;dur=3400;agri=54;comm=48;tech=36;order=60},
    @{id="changshan";name="常山";fac="yuanshao";lon=114.6;lat=38.1;gold=1150;food=5000;troops=6200;max=25000;mor=62;dur=3400;agri=50;comm=46;tech=36;order=60},
    @{id="anyi";name="安邑";fac="dongzhuo";lon=111.2;lat=35.0;gold=1100;food=5000;troops=6500;max=25000;mor=54;dur=3400;agri=50;comm=48;tech=38;order=50},
    @{id="qiao";name="谯";fac="caocao";lon=115.8;lat=33.9;gold=1500;food=6600;troops=7500;max=27000;mor=72;dur=3600;agri=58;comm=54;tech=42;order=66},
    @{id="linzi";name="临淄";fac="caocao";lon=118.3;lat=36.8;gold=1400;food=6000;troops=7000;max=26000;mor=66;dur=3500;agri=56;comm=54;tech=40;order=62},
    @{id="luling";name="庐陵";fac="sunce";lon=115.0;lat=27.1;gold=1200;food=5200;troops=6500;max=25000;mor=68;dur=3500;agri=54;comm=50;tech=40;order=64},
    @{id="cangwu";name="苍梧";fac="";lon=111.3;lat=23.5;gold=900;food=4000;troops=4000;max=20000;mor=54;dur=2800;agri=48;comm=44;tech=30;order=50},
    @{id="jianning";name="建宁";fac="liuzhang";lon=103.8;lat=25.5;gold=900;food=4200;troops=5000;max=22000;mor=56;dur=3000;agri=46;comm=40;tech=28;order=52},
    @{id="langzhong";name="阆中";fac="liuzhang";lon=106.0;lat=31.6;gold=1200;food=5400;troops=7000;max=26000;mor=64;dur=3600;agri=56;comm=50;tech=38;order=60},
    @{id="jiangyang";name="江阳";fac="liuzhang";lon=105.4;lat=28.9;gold=1000;food=4600;troops=6000;max=24000;mor=60;dur=3300;agri=52;comm=46;tech=36;order=58},
    @{id="jincheng";name="金城";fac="mateng";lon=103.8;lat=36.1;gold=1000;food=4400;troops=6500;max=24000;mor=58;dur=3400;agri=46;comm=40;tech=28;order=54},
    @{id="shangyong";name="上庸";fac="";lon=110.2;lat=32.2;gold=900;food=4000;troops=4500;max=20000;mor=58;dur=3000;agri=50;comm=44;tech=32;order=54},
    @{id="ruyin";name="汝阴";fac="liubei";lon=115.8;lat=32.9;gold=1000;food=4600;troops=5500;max=23000;mor=70;dur=3200;agri=52;comm=48;tech=36;order=62}
)

# ---------------------------------------------------------------- 6. 建筑

$buildings = @(
    @{id="sishui";name="汜水关";type="Pass";lon=113.15;lat=34.80},
    @{id="hulao";name="虎牢关";type="Pass";lon=113.28;lat=34.72},
    @{id="tongguan";name="潼关";type="Pass";lon=110.3;lat=34.6},
    @{id="jiange";name="剑阁";type="Pass";lon=105.5;lat=32.3},
    @{id="yangping";name="阳平关";type="Pass";lon=106.5;lat=33.0},
    @{id="huguan";name="壶关";type="Pass";lon=113.2;lat=36.1},
    @{id="baima";name="白马津";type="Port";lon=114.5;lat=35.5},
    @{id="chibi";name="赤壁港";type="Port";lon=113.9;lat=29.7},
    @{id="ruxukou";name="濡须口";type="Port";lon=117.9;lat=31.3},
    @{id="guandu";name="官渡";type="Base";lon=114.0;lat=34.7},
    # ---- 第二阶段扩充：关隘 / 港口 / 据点 ----
    @{id="wuguan";name="武关";type="Pass";lon=110.3;lat=33.8},
    @{id="sanqi";name="散关";type="Pass";lon=107.0;lat=34.3},
    @{id="xiaoguan";name="萧关";type="Pass";lon=106.3;lat=36.0},
    @{id="baidi";name="白帝城";type="Pass";lon=109.5;lat=31.0},
    @{id="wuchao";name="乌巢";type="Base";lon=114.2;lat=35.2},
    @{id="changban";name="长坂坡";type="Base";lon=111.8;lat=30.8},
    @{id="xiakou";name="夏口";type="Port";lon=114.3;lat=30.6},
    @{id="xiaoyaojin";name="逍遥津";type="Port";lon=117.3;lat=31.9}
)

# ---------------------------------------------------------------- 6.5 坐标放大与城市间距松弛

# 把经纬度投影到目标网格
foreach ($c in $cities)    { $c.col = PX $c.lon; $c.row = PY $c.lat }
foreach ($b in $buildings) { $b.col = PX $b.lon; $b.row = PY $b.lat }

# 在城市「世界坐标」上做松弛：把靠得过近的城市相互推开，使各势力之间留出间隔。
$MinSame    = 3.0    # 同势力城市最近间距（格）
$MinNeutral = 4.0    # 与中立城市最近间距（格）
$MinEnemy   = 5.0    # 不同势力城市最近间距（格）
$HexUnit    = [math]::Sqrt(3.0)
$MaxDrift   = 12.0   # 允许偏离原始位置的最大格数

$pos = New-Object System.Collections.Generic.List[object]
foreach ($c in $cities) {
    $ax = OffsetToAxial $c.col $c.row
    $w = AxialToWorld $ax[0] $ax[1]
    $pos.Add([PSCustomObject]@{ c = $c; x = $w[0]; z = $w[1]; ox = $w[0]; oz = $w[1]; fac = $c.fac })
}

$capW = $MaxDrift * $HexUnit
for ($pass = 0; $pass -lt 160; $pass++) {
    for ($i = 0; $i -lt $pos.Count; $i++) {
        for ($j = $i + 1; $j -lt $pos.Count; $j++) {
            $a = $pos[$i]; $b = $pos[$j]
            $dx = $a.x - $b.x; $dz = $a.z - $b.z
            $d = [math]::Sqrt($dx * $dx + $dz * $dz)
            if ($d -lt 0.0001) {
                $dx = 0.05 * ($i - $j + 1); $dz = 0.03 * ($i + 1)
                $d = [math]::Sqrt($dx * $dx + $dz * $dz)
            }
            if ($a.fac -eq $b.fac) { $need = $MinSame }
            elseif ($a.fac -eq "" -or $b.fac -eq "") { $need = $MinNeutral }
            else { $need = $MinEnemy }
            $needW = $need * $HexUnit
            if ($d -lt $needW) {
                $push = ($needW - $d) / 2.0
                $ux = $dx / $d; $uz = $dz / $d
                $a.x += $ux * $push; $a.z += $uz * $push
                $b.x -= $ux * $push; $b.z -= $uz * $push
            }
        }
    }
    foreach ($p in $pos) {
        $dx = $p.x - $p.ox; $dz = $p.z - $p.oz
        $dd = [math]::Sqrt($dx * $dx + $dz * $dz)
        if ($dd -gt $capW) {
            $k = $capW / $dd
            $p.x = $p.ox + $dx * $k
            $p.z = $p.oz + $dz * $k
        }
    }
}

# 写回为行列坐标（取整到六边形格，夹取到边界内，避免重叠）
$used = @{}
foreach ($p in $pos) {
    $ax = WorldToAxial $p.x $p.z
    $r = $ax[1]
    $col = $ax[0] + [int](($r - ($r -band 1)) / 2)
    $row = $r
    if ($col -lt 2) { $col = 2 } elseif ($col -gt ($Width - 3)) { $col = $Width - 3 }
    if ($row -lt 2) { $row = 2 } elseif ($row -gt ($Height - 3)) { $row = $Height - 3 }
    $key = "$col,$row"
    $guard = 0
    while ($used.ContainsKey($key) -and $guard -lt 16) {
        $col++
        if ($col -gt ($Width - 3)) { $col = 2; $row++ }
        if ($row -gt ($Height - 3)) { $row = 2 }
        $key = "$col,$row"
        $guard++
    }
    $used[$key] = $true
    $p.c.col = $col
    $p.c.row = $row
}

# 建筑避开城市与彼此
foreach ($b in $buildings) {
    $guard = 0
    while ($used.ContainsKey("$($b.col),$($b.row)") -and $guard -lt 16) {
        $b.col++
        if ($b.col -gt ($Width - 3)) { $b.col = 2; $b.row++ }
        $guard++
    }
    $used["$($b.col),$($b.row)"] = $true
}

# 城市/建筑所在格强制为可通行陆地
foreach ($c in $cities)      { Set-Cell $grid $c.col $c.row '.' }
foreach ($b in $buildings)   { Set-Cell $grid $b.col $b.row '.' }

# ---------------------------------------------------------------- 7. 输出

$terrainRows = @()
for ($r = 0; $r -lt $Height; $r++) { $terrainRows += (-join $grid[$r]) }

$cityObjs = @()
foreach ($c in $cities) {
    $cityObjs += [PSCustomObject]@{
        id = $c.id; name = $c.name; type = "City"; factionId = $c.fac
        col = $c.col; row = $c.row
        gold = $c.gold; food = $c.food; troops = $c.troops; maxTroops = $c.max
        morale = $c.mor; durability = $c.dur; maxDurability = $c.dur
        agriculture = $c.agri; commerce = $c.comm; technology = $c.tech; order = $c.order
        generals = @()
    }
}

$bldObjs = @()
foreach ($b in $buildings) {
    $bldObjs += [PSCustomObject]@{ id = $b.id; name = $b.name; type = $b.type; col = $b.col; row = $b.row }
}

$scenario = [PSCustomObject]@{
    id = "scenario_full"
    name = "群雄割据 · 全国（六边形大地图）"
    description = "建安初年，群雄并起。自幽燕至交广，自凉州至江东，六十座城池、十八处关津，十二路诸侯逐鹿天下。本剧本以二百乘二百的六边形大地图重构三国全境，山川河流、关隘城池俱全。"
    playerFactionId = "caocao"
    width = $Width
    height = $Height
    terrainRows = $terrainRows
    cities = $cityObjs
    buildings = $bldObjs
}

$json = $scenario | ConvertTo-Json -Depth 10
[System.IO.File]::WriteAllText($outPath, $json, (New-Object System.Text.UTF8Encoding($false)))

# ---------------------------------------------------------------- 8. 自检

$errors = @()
if ($terrainRows.Count -lt $Height) { $errors += "地形行数不足：$($terrainRows.Count) < $Height" }
for ($r = 0; $r -lt $terrainRows.Count; $r++) {
    if ($terrainRows[$r].Length -ne $Width) { $errors += "第 $r 行长度 $($terrainRows[$r].Length) != $Width" }
}
foreach ($c in $cities) {
    if ($c.col -lt 0 -or $c.col -ge $Width -or $c.row -lt 0 -or $c.row -ge $Height) {
        $errors += "城市 $($c.id) 坐标越界"
    }
    elseif ($grid[$c.row][$c.col] -eq [char]'~' -or $grid[$c.row][$c.col] -eq [char]'r' -or $grid[$c.row][$c.col] -eq [char]'-') { $errors += "城市 $($c.id) 位于水上" }
}

$facNames = $cities | Where-Object { $_.fac -ne "" } | ForEach-Object { $_.fac } | Select-Object -Unique
$required = @("caocao","yuanshao","lvbu","liubei","dongzhuo","zhangxiu","yuanshu","sunce","liubiao","liuzhang","mateng","gongsunzan")
foreach ($f in $required) {
    if (-not ($facNames -contains $f)) { $errors += "势力 $f 没有城市" }
}
if (-not ($cities | Where-Object { $_.id -eq "xuchang" })) { $errors += "首都 xuchang 缺失" }

$counts = @{}
foreach ($row in $terrainRows) {
    foreach ($ch in $row.ToCharArray()) {
        $k = [string]$ch
        if ($counts.ContainsKey($k)) { $counts[$k]++ } else { $counts[$k] = 1 }
    }
}

# 城市间距统计（跨势力最小间距 / 全局最小间距）
$minEnemy = 9999; $minEnemyPair = ""
$minAny = 9999; $minAnyPair = ""
for ($i = 0; $i -lt $cities.Count; $i++) {
    for ($j = $i + 1; $j -lt $cities.Count; $j++) {
        $a = $cities[$i]; $b = $cities[$j]
        $d = HexDistAxial (OffsetToAxial $a.col $a.row) (OffsetToAxial $b.col $b.row)
        if ($d -lt $minAny) { $minAny = $d; $minAnyPair = "$($a.name)-$($b.name)" }
        if ($a.fac -ne $b.fac -and $a.fac -ne "" -and $b.fac -ne "" -and $d -lt $minEnemy) {
            $minEnemy = $d; $minEnemyPair = "$($a.name)-$($b.name)"
        }
    }
}
if ($minEnemy -lt 4) { $errors += "跨势力最近城市间距过小：$minEnemy ($minEnemyPair)" }

Write-Host "== 生成完成 -> $outPath =="
Write-Host ("地图: {0} x {1} = {2} 格" -f $Width, $Height, ($Width * $Height))
Write-Host ("城市: {0}    建筑: {1}    势力: {2}" -f $cities.Count, $buildings.Count, $facNames.Count)
Write-Host ("玩家势力: caocao")
Write-Host ("城市间距: 全局最小={0} ({1})   跨势力最小={2} ({3})" -f $minAny, $minAnyPair, $minEnemy, $minEnemyPair)
$distLog = ($counts.GetEnumerator() | Sort-Object Name | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join "  "
Write-Host ("地形分布: " + $distLog)
if ($errors.Count -gt 0) {
    Write-Host "自检失败:" -ForegroundColor Red
    foreach ($e in $errors) { Write-Host ("  - " + $e) -ForegroundColor Red }
    exit 1
}
Write-Host "自检通过。" -ForegroundColor Green
