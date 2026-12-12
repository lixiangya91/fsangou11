# 三国志11 六边形版 · 全国剧本生成器
# 用法（在仓库根目录执行）：
#   powershell -ExecutionPolicy Bypass -File tools/gen_scenario.ps1
# 输出：Assets/Resources/Data/scenario_full.json（确定性，可重复生成）

param(
    [int]$Width = 135,
    [int]$Height = 90,
    [int]$Seed = 20251212,
    [string]$Out = "Assets/Resources/Data/scenario_full.json"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$outPath = Join-Path $repoRoot $Out

# 下列所有坐标均按 90x60 的基准设计书写，生成时按比例放大到 Width x Height，
# 并在此基础上对城市做「间距松弛」，拉开各势力之间的间隔。
$BaseWidth = 90
$BaseHeight = 60
$ScaleX = $Width / [double]$BaseWidth
$ScaleY = $Height / [double]$BaseHeight

function SX([double]$v) { return [int][math]::Round($v * $ScaleX) }
function SY([double]$v) { return [int][math]::Round($v * $ScaleY) }

function ScalePoints($pts) {
    $out = New-Object System.Collections.Generic.List[object]
    foreach ($pt in $pts) { [void]$out.Add(@((SX $pt[0]), (SY $pt[1]))) }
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
        Draw-Line $grid $a[0] $a[1] $b[0] $b[1] $ch 0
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

# 省域椭圆（列=东西 0..89，行=南北 0..59，行 0 为北）
$provinces = @(
    @(14, 12, 12, 8),    # 凉州
    @(30, 20, 10, 8),    # 雍州
    @(46, 13, 9, 8),     # 并州
    @(63, 7, 12, 7),     # 幽州
    @(60, 15, 12, 8),    # 冀州
    @(74, 18, 10, 9),    # 青州
    @(50, 23, 12, 9),    # 司隶 / 豫州
    @(63, 24, 12, 8),    # 兖州 / 徐州
    @(19, 34, 14, 12),   # 益州
    @(24, 27, 8, 6),     # 汉中
    @(45, 36, 14, 12),   # 荆州
    @(66, 34, 14, 11),   # 扬州
    @(54, 52, 14, 9),    # 交州
    @(60, 29, 8, 6)      # 淮南
)
foreach ($p in $provinces) { Fill-Ellipse $grid (SX $p[0]) (SY $p[1]) (SX $p[2]) (SY $p[3]) '.' }

# ---------------------------------------------------------------- 2. 山脉

$ranges = @(
    @(@(54, 3), @(72, 4)),                 # 燕山
    @(@(40, 10), @(52, 22)),               # 太行
    @(@(24, 24), @(40, 24)),               # 秦岭
    @(@(30, 32), @(34, 42)),               # 巫山
    @(@(30, 44), @(56, 44)),               # 南岭
    @(@(26, 20), @(34, 26))                # 陇山
)
foreach ($line in $ranges) {
    Draw-Line $grid (SX $line[0][0]) (SY $line[0][1]) (SX $line[1][0]) (SY $line[1][1]) '^' 1
}

# ---------------------------------------------------------------- 3. 河流

Draw-River $grid (ScalePoints @(@(18, 10), @(30, 16), @(42, 20), @(52, 22), @(60, 22), @(66, 24), @(80, 25))) '~'   # 黄河
Draw-River $grid (ScalePoints @(@(10, 34), @(20, 36), @(32, 38), @(44, 36), @(52, 36), @(60, 34), @(70, 33), @(82, 34))) '~'   # 长江
Draw-River $grid (ScalePoints @(@(52, 26), @(60, 28), @(68, 29), @(78, 30))) '~'   # 淮河

# ---------------------------------------------------------------- 4. 地表散点

for ($r = 0; $r -lt $Height; $r++) {
    for ($c = 0; $c -lt $Width; $c++) {
        if ($grid[$r][$c] -ne [char]'.') { continue }
        $h = Rand01 $c $r 7
        $desertBias = $false
        if ($c -lt 34 -and $r -lt 26) { $desertBias = $true }
        if ($desertBias -and $h -lt 0.16) { $grid[$r][$c] = [char]'d' }
        elseif ($h -lt 0.10) { $grid[$r][$c] = [char]'h' }
        elseif ($h -lt 0.17) { $grid[$r][$c] = [char]'f' }
        elseif ($h -lt 0.20) { $grid[$r][$c] = [char]'w' }
        elseif ($h -lt 0.34) { $grid[$r][$c] = [char]',' }
        else { $grid[$r][$c] = [char]'.' }
    }
}

# ---------------------------------------------------------------- 5. 城市

$cities = @(
    @{id="ye";name="邺";fac="yuanshao";col=58;row=15;gold=3400;food=14000;troops=20000;max=42000;mor=84;dur=5400;agri=72;comm=68;tech=52;order=74},
    @{id="nanpi";name="南皮";fac="yuanshao";col=64;row=13;gold=1800;food=8000;troops=9000;max=30000;mor=70;dur=4000;agri=60;comm=56;tech=40;order=64},
    @{id="pingyuan";name="平原";fac="yuanshao";col=66;row=17;gold=1500;food=6800;troops=8000;max=28000;mor=68;dur=3700;agri=58;comm=52;tech=38;order=60},
    @{id="jinyang";name="晋阳";fac="yuanshao";col=44;row=12;gold=1500;food=6600;troops=8500;max=29000;mor=66;dur=4000;agri=52;comm=50;tech=40;order=58},
    @{id="shangdang";name="上党";fac="yuanshao";col=48;row=16;gold=1100;food=5200;troops=6500;max=24000;mor=62;dur=3400;agri=48;comm=46;tech=36;order=56},
    @{id="beihai";name="北海";fac="yuanshao";col=74;row=18;gold=1200;food=5600;troops=6000;max=24000;mor=60;dur=3300;agri=52;comm=48;tech=36;order=58},
    @{id="xuchang";name="许昌";fac="caocao";col=52;row=24;gold=3200;food=12000;troops=18000;max=40000;mor=82;dur=5200;agri=70;comm=66;tech=54;order=72},
    @{id="chenliu";name="陈留";fac="caocao";col=56;row=21;gold=1800;food=8000;troops=9000;max=30000;mor=74;dur=4000;agri=62;comm=58;tech=44;order=66},
    @{id="puyang";name="濮阳";fac="caocao";col=62;row=20;gold=1600;food=7200;troops=8500;max=29000;mor=71;dur=3900;agri=60;comm=56;tech=42;order=64},
    @{id="guangling";name="广陵";fac="caocao";col=68;row=28;gold=1300;food=5800;troops=6500;max=25000;mor=64;dur=3400;agri=56;comm=54;tech=38;order=60},
    @{id="hefei";name="合肥";fac="caocao";col=64;row=30;gold=1400;food=6200;troops=7000;max=26000;mor=62;dur=3500;agri=54;comm=52;tech=38;order=58},
    @{id="xiapi";name="下邳";fac="lvbu";col=66;row=24;gold=2200;food=9000;troops=13000;max=34000;mor=66;dur=4400;agri=64;comm=60;tech=42;order=62},
    @{id="xiaopei";name="小沛";fac="lvbu";col=62;row=23;gold=900;food=4200;troops=5000;max=22000;mor=58;dur=3000;agri=50;comm=46;tech=34;order=52},
    @{id="pengcheng";name="彭城";fac="lvbu";col=60;row=23;gold=1200;food=5400;troops=6500;max=25000;mor=60;dur=3400;agri=54;comm=50;tech=36;order=56},
    @{id="runan";name="汝南";fac="liubei";col=50;row=28;gold=1100;food=5200;troops=6000;max=24000;mor=76;dur=3400;agri=56;comm=50;tech=38;order=64},
    @{id="changan";name="长安";fac="dongzhuo";col=36;row=22;gold=2600;food=10000;troops=15000;max=38000;mor=62;dur=5000;agri=64;comm=60;tech=46;order=54},
    @{id="luoyang";name="洛阳";fac="dongzhuo";col=46;row=20;gold=1200;food=5000;troops=7000;max=30000;mor=48;dur=3200;agri=54;comm=52;tech=44;order=44},
    @{id="hongnong";name="弘农";fac="dongzhuo";col=40;row=20;gold=1000;food=4600;troops=6000;max=24000;mor=52;dur=3200;agri=50;comm=46;tech=38;order=48},
    @{id="chencang";name="陈仓";fac="dongzhuo";col=30;row=21;gold=1100;food=5000;troops=6500;max=25000;mor=54;dur=3400;agri=50;comm=48;tech=38;order=50},
    @{id="anding";name="安定";fac="dongzhuo";col=28;row=17;gold=1000;food=4400;troops=7000;max=26000;mor=56;dur=3400;agri=46;comm=44;tech=36;order=50},
    @{id="wan";name="宛";fac="zhangxiu";col=40;row=26;gold=1600;food=7000;troops=9000;max=28000;mor=72;dur=3800;agri=58;comm=54;tech=42;order=62},
    @{id="shouchun";name="寿春";fac="yuanshu";col=58;row=28;gold=2000;food=8800;troops=11000;max=32000;mor=60;dur=4200;agri=62;comm=58;tech=42;order=56},
    @{id="lujiang";name="庐江";fac="yuanshu";col=60;row=31;gold=1300;food=5600;troops=6000;max=24000;mor=56;dur=3200;agri=52;comm=48;tech=36;order=52},
    @{id="jianye";name="建业";fac="sunce";col=70;row=32;gold=2800;food=10500;troops=14000;max=36000;mor=78;dur=4600;agri=66;comm=64;tech=48;order=70},
    @{id="wu";name="吴";fac="sunce";col=74;row=34;gold=2200;food=9000;troops=11000;max=32000;mor=76;dur=4200;agri=62;comm=62;tech=46;order=68},
    @{id="kuaiji";name="会稽";fac="sunce";col=76;row=38;gold=1800;food=7800;troops=9000;max=29000;mor=72;dur=3900;agri=58;comm=56;tech=42;order=64},
    @{id="chaisang";name="柴桑";fac="sunce";col=56;row=36;gold=1600;food=7000;troops=9000;max=29000;mor=70;dur=3800;agri=58;comm=54;tech=42;order=62},
    @{id="xiangyang";name="襄阳";fac="liubiao";col=46;row=30;gold=3000;food=11500;troops=16000;max=38000;mor=80;dur=5000;agri=68;comm=64;tech=48;order=72},
    @{id="jiangling";name="江陵";fac="liubiao";col=44;row=34;gold=2200;food=8800;troops=11000;max=32000;mor=74;dur=4200;agri=62;comm=58;tech=44;order=68},
    @{id="xinye";name="新野";fac="liubiao";col=44;row=28;gold=1300;food=5600;troops=7000;max=25000;mor=68;dur=3300;agri=54;comm=50;tech=40;order=62},
    @{id="changsha";name="长沙";fac="liubiao";col=46;row=40;gold=1600;food=7000;troops=9000;max=28000;mor=70;dur=3800;agri=58;comm=54;tech=40;order=64},
    @{id="wuling";name="武陵";fac="liubiao";col=40;row=40;gold=1200;food=5400;troops=7000;max=25000;mor=66;dur=3400;agri=54;comm=48;tech=36;order=60},
    @{id="jiangxia";name="江夏";fac="liubiao";col=50;row=34;gold=1700;food=7200;troops=9500;max=30000;mor=72;dur=3900;agri=58;comm=56;tech=42;order=64},
    @{id="lingling";name="零陵";fac="liubiao";col=42;row=46;gold=1100;food=5000;troops=6500;max=24000;mor=64;dur=3300;agri=52;comm=46;tech=36;order=58},
    @{id="guiyang";name="桂阳";fac="liubiao";col=48;row=46;gold=1100;food=5000;troops=6500;max=24000;mor=64;dur=3300;agri=52;comm=48;tech=36;order=58},
    @{id="chengdu";name="成都";fac="liuzhang";col=16;row=36;gold=3000;food=12000;troops=16000;max=38000;mor=78;dur=5000;agri=70;comm=62;tech=46;order=70},
    @{id="hanzhong";name="汉中";fac="liuzhang";col=26;row=26;gold=1600;food=6800;troops=9000;max=29000;mor=70;dur=4200;agri=56;comm=52;tech=40;order=64},
    @{id="jiangzhou";name="江州";fac="liuzhang";col=24;row=38;gold=1400;food=6200;troops=8000;max=27000;mor=66;dur=3600;agri=56;comm=50;tech=38;order=60},
    @{id="zitong";name="梓潼";fac="liuzhang";col=22;row=30;gold=1200;food=5400;troops=7000;max=25000;mor=64;dur=3400;agri=52;comm=48;tech=38;order=58},
    @{id="wuwei";name="武威";fac="mateng";col=14;row=12;gold=1600;food=7000;troops=9000;max=28000;mor=64;dur=4000;agri=48;comm=40;tech=28;order=58},
    @{id="tianshui";name="天水";fac="mateng";col=22;row=18;gold=1300;food=5600;troops=8000;max=26000;mor=62;dur=3600;agri=50;comm=44;tech=32;order=56},
    @{id="ji";name="蓟";fac="gongsunzan";col=60;row=6;gold=1800;food=7600;troops=10000;max=30000;mor=70;dur=4000;agri=56;comm=50;tech=36;order=62},
    @{id="beiping";name="北平";fac="gongsunzan";col=68;row=5;gold=1500;food=6200;troops=8500;max=27000;mor=68;dur=3800;agri=52;comm=48;tech=34;order=60},
    @{id="nanhai";name="南海";fac="";col=58;row=50;gold=900;food=4000;troops=4000;max=20000;mor=54;dur=2800;agri=48;comm=46;tech=30;order=50},
    @{id="jiaozhi";name="交趾";fac="";col=48;row=54;gold=900;food=4000;troops=4000;max=20000;mor=54;dur=2800;agri=48;comm=44;tech=30;order=50},
    # ---- 第二阶段扩充：次级城池 ----
    @{id="zhuo";name="涿郡";fac="gongsunzan";col=58;row=9;gold=1300;food=5600;troops=7000;max=26000;mor=66;dur=3600;agri=52;comm=46;tech=34;order=60},
    @{id="xiangping";name="襄平";fac="gongsunzan";col=72;row=5;gold=1100;food=4800;troops=6000;max=24000;mor=60;dur=3400;agri=46;comm=42;tech=30;order=56},
    @{id="julu";name="巨鹿";fac="yuanshao";col=56;row=19;gold=1200;food=5200;troops=6500;max=25000;mor=62;dur=3400;agri=54;comm=48;tech=36;order=60},
    @{id="changshan";name="常山";fac="yuanshao";col=53;row=13;gold=1150;food=5000;troops=6200;max=25000;mor=62;dur=3400;agri=50;comm=46;tech=36;order=60},
    @{id="anyi";name="安邑";fac="dongzhuo";col=44;row=17;gold=1100;food=5000;troops=6500;max=25000;mor=54;dur=3400;agri=50;comm=48;tech=38;order=50},
    @{id="qiao";name="谯";fac="caocao";col=56;row=26;gold=1500;food=6600;troops=7500;max=27000;mor=72;dur=3600;agri=58;comm=54;tech=42;order=66},
    @{id="linzi";name="临淄";fac="caocao";col=80;row=16;gold=1400;food=6000;troops=7000;max=26000;mor=66;dur=3500;agri=56;comm=54;tech=40;order=62},
    @{id="luling";name="庐陵";fac="sunce";col=62;row=38;gold=1200;food=5200;troops=6500;max=25000;mor=68;dur=3500;agri=54;comm=50;tech=40;order=64},
    @{id="cangwu";name="苍梧";fac="";col=52;row=51;gold=900;food=4000;troops=4000;max=20000;mor=54;dur=2800;agri=48;comm=44;tech=30;order=50},
    @{id="jianning";name="建宁";fac="liuzhang";col=22;row=44;gold=900;food=4200;troops=5000;max=22000;mor=56;dur=3000;agri=46;comm=40;tech=28;order=52},
    @{id="langzhong";name="阆中";fac="liuzhang";col=28;row=33;gold=1200;food=5400;troops=7000;max=26000;mor=64;dur=3600;agri=56;comm=50;tech=38;order=60},
    @{id="jiangyang";name="江阳";fac="liuzhang";col=20;row=40;gold=1000;food=4600;troops=6000;max=24000;mor=60;dur=3300;agri=52;comm=46;tech=36;order=58},
    @{id="jincheng";name="金城";fac="mateng";col=12;row=20;gold=1000;food=4400;troops=6500;max=24000;mor=58;dur=3400;agri=46;comm=40;tech=28;order=54},
    @{id="shangyong";name="上庸";fac="";col=33;row=31;gold=900;food=4000;troops=4500;max=20000;mor=58;dur=3000;agri=50;comm=44;tech=32;order=54},
    @{id="ruyin";name="汝阴";fac="liubei";col=54;row=30;gold=1000;food=4600;troops=5500;max=23000;mor=70;dur=3200;agri=52;comm=48;tech=36;order=62}
)

# ---------------------------------------------------------------- 6. 建筑

$buildings = @(
    @{id="sishui";name="汜水关";type="Pass";col=43;row=19},
    @{id="hulao";name="虎牢关";type="Pass";col=45;row=19},
    @{id="tongguan";name="潼关";type="Pass";col=34;row=21},
    @{id="jiange";name="剑阁";type="Pass";col=22;row=28},
    @{id="yangping";name="阳平关";type="Pass";col=27;row=24},
    @{id="huguan";name="壶关";type="Pass";col=47;row=14},
    @{id="baima";name="白马津";type="Port";col=60;row=22},
    @{id="chibi";name="赤壁港";type="Port";col=52;row=36},
    @{id="ruxukou";name="濡须口";type="Port";col=63;row=32},
    @{id="guandu";name="官渡";type="Base";col=58;row=22},
    # ---- 第二阶段扩充：关隘 / 港口 / 据点 ----
    @{id="wuguan";name="武关";type="Pass";col=36;row=25},
    @{id="sanqi";name="散关";type="Pass";col=25;row=22},
    @{id="xiaoguan";name="萧关";type="Pass";col=16;row=16},
    @{id="baidi";name="白帝城";type="Pass";col=28;row=42},
    @{id="wuchao";name="乌巢";type="Base";col=60;row=19},
    @{id="changban";name="长坂坡";type="Base";col=47;row=32},
    @{id="xiakou";name="夏口";type="Port";col=53;row=35},
    @{id="xiaoyaojin";name="逍遥津";type="Port";col=66;row=30}
)

# ---------------------------------------------------------------- 6.5 坐标放大与城市间距松弛

# 把基准坐标按比例放大到目标尺寸
foreach ($c in $cities)    { $c.col = SX $c.col; $c.row = SY $c.row }
foreach ($b in $buildings) { $b.col = SX $b.col; $b.row = SY $b.row }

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
    description = "建安初年，群雄并起。自幽燕至交广，自凉州至江东，六十座城池、十八处关津，十二路诸侯逐鹿天下。本剧本以一百三十五乘九十的六边形大地图重构三国全境。"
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
    elseif ($grid[$c.row][$c.col] -eq [char]'~') { $errors += "城市 $($c.id) 位于水上" }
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
