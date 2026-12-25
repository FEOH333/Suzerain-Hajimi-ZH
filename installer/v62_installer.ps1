<#
.SYNOPSIS
    宗主国 (Suzerain) 4.00 哈基米汉化整合包 V6.2 - 高冗余零误识安装、平滑升级与分项卸载引擎
.DESCRIPTION
    V6 高冗余游戏目录探测（全部经过两阶段严检，零误识）：
      1. 解压在游戏目录内时的父目录自动回溯（支持向上 4 层）
      2. Unity 运行日志 Player.log / Player-prev.log 直接反查实际启动路径
      3. Windows 卸载注册表（Steam App 1207650 / GOG 1963625960 / DisplayName=Suzerain）
      4. Steam 注册表 + 离线盘容错 BFS 递归 libraryfolders.vdf + appmanifest_1207650.acf 动态 installdir 解析
      5. GOG 注册表 + Epic Games Store Manifest (*.item) 解析
      6. Windows 历史运行记录（MuiCache / AppCompatFlags / 防火墙规则）
      7. 桌面与开始菜单 .lnk 快捷方式反查（拖入/粘贴 .lnk 或 Suzerain.exe 同样自动解析）
      8. 全就绪本地盘与移动硬盘常见游戏父目录 2 层浅扫（严格限定 *Suzerain* / *宗主国*，绝不误认普通目录）
    全谱系无缝升级：
      - 识别原版 4.00、哈基米 V1/V2/V3/V3.1/V4/V5(初版&最终版)、伊扎 v1.0-1.2、大肥鱼 v0.1
      - 自动迁移 _SuzerainZH_V5_Backup / _SuzerainZH_V3_Backup 原版备份至 _SuzerainZH_V62_Backup（保护全部 34 个受管数据包）
      - 自动清理旧版 MelonLoader 天眼通残留，并平滑升级 V5 的 ChoiceEffects.cfg 配置保留自定义热键
#>
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('install', 'uninstall')]
    [string]$Action,

    [Parameter(Mandatory = $true)]
    [string]$SourceRoot,

    [string]$TargetDir = '',

    [ValidateSet('', 'full', 'zh_only', 'ce_only', 'custom')]
    [string]$InstallMode = '',

    [ValidateSet('', 'ce_only', 'maps_only', 'zh_keep_ce', 'all')]
    [string]$UninstallMode = '',

    [Nullable[bool]]$WithMaps = $null,
    [Nullable[bool]]$WithChoiceEffects = $null,
    [Nullable[bool]]$WithCoreText = $null,

    [switch]$NonInteractive,
    [switch]$Yes
)

$ErrorActionPreference = 'Stop'
try {
    [Console]::InputEncoding = [System.Text.Encoding]::UTF8
    [Console]::OutputEncoding = [System.Text.Encoding]::UTF8
} catch {}

$REL_AA_DIR  = 'Suzerain_Data\StreamingAssets\aa\StandaloneWindows64'
$CORE_NAME   = '6a3ab0140c3b400647df52886c717f4a.bundle'
$REL_BUNDLE  = "$REL_AA_DIR\$CORE_NAME"
$REL_CATALOG = 'Suzerain_Data\StreamingAssets\aa\catalog.hash'
$EXPECTED_CATALOG_HASH = '2c28b01cb7492891918513027a942138'

# 已知全部历史版本核心数据库指纹（24 个版本，用于平滑升级识别）
$KNOWN_CORE_VERSIONS = @{
    '1b18351c7e6793a03e112323e94091b4cf8115157ffaefe277ba17fd5c9ae51e' = 'Steam 4.0.0.1.220 (Build 220 / db 91) 纯净英文原版'
    '6f14e1586ef78ef8b89437db4fdb081903e0c677164b3c854ccb915647cbfc5f' = 'Steam 4.0.0.1.218 (db 88) 旧版英文原版'
    '3331f3682abbbfb26d0ea55a6d046ae1481157ef360871a98f21e58b3a23a631' = 'Steam 4.0.0.1.215 (db 83) 旧版英文原版'
    '5d1054cb61db6f8c0d9b2ef00111ef1233de91ea78ac006e25c8e56e636ec0bb' = '哈基米汉化整合包 V6.1 (db 88)'
    'd2db9f5f2f76b2ff6a0533a69d46b8ef29a81b7a51233e860984366b618b09ba' = '哈基米汉化整合包 V6 (db 83)'
    '49b6b0d54f34785cc038c66fb7dca854bc15a9681318aa4f7e774dbe42d3bbbc' = '伊扎原生本地化 b220 (v20261218)'
    '8fa6555d4a94d862bac5fa6b8da028d4100818f84b9563396ca31b0253ca5563' = '伊扎原生本地化 b218 (r6/r7)'
    '7eb5c16f6305d86438c3d2629d52c7223025e63851e7555ad1110416c9e43175' = '伊扎原生本地化 b218 (r5)'
    'b28dde09bcfceb69b0d3b3c31998956150b80c726c08bc2fe6682f0176f59d24' = '伊扎原生本地化 b218 (r4)'
    '0a12ff6781794669702fa5b35f0a8b1dbb0d341945b4fc2ba757af9bbb1253ab' = '伊扎原生本地化 b218 (r3)'
    'c1ebc327c307a6c55c627cea0fabf118ffd641d875411c85ded9ea4c5a33bc6e' = '伊扎原生本地化 b218 (r2)'
    'eb5b6fbe3a886012455a427d172b16cd148b648429b424e05d3fe7a82176f8f5' = '伊扎原生本地化 b215'
    '32af1a9de0aa1054fffa2166d11677d380dfcdae09c2c2e6a02ab6ca4f970286' = 'RoR（复兴之路）第三方整合包'
    '12fbd118a528a3e0174e778f095e3dbefe7d00af878e6809dc4b3b2ca5ba0183' = '哈基米汉化补丁 V1'
    'e45f9662b98ad3ca77b3054571cbce5ad2b54a98d8ac872126e6bf0a23d442c9' = '哈基米汉化补丁 V2'
    'd12c352f52b4927eb4395c6348e969de2baec4ccdef65880843fd4c7519df350' = '哈基米汉化整合包 V3'
    '15fca6543e6d3f8d46ea37c13c16acf01521e5cf63a72fd660e0356f5704c14c' = '哈基米汉化整合包 V3.1'
    'f638cc4ef43a8d8de50bb8144f08785f40fc8ef38a59684bf5d91331153822fc' = '哈基米汉化整合包 V4'
    'cfa46b73a628af8953b7237a26c38f36b1cd4289039a247cce25e55295cb191b' = '哈基米汉化整合包 V5（初版）'
    '15982cf16b693091f8e4369426493302b9c4dc0159e1b7110e11181df3c1ab77' = '哈基米汉化整合包 V5'
    'dc905163a4edfbd7aa067574f1b5bfb8abd064012aaf3c85ed09490d3263b5be' = '伊扎汉化 v1.0'
    '4e05274b9a1f3cf59670ecec9b3705c34b399ed1ed9091d9909824446480775db' = '伊扎汉化 v1.1'
    '703dcc8e0deaefe7127126243c1e4a6bd6c3ec415c37f56a2faf5d1912fb04d3' = '伊扎三合一汉化 v1.2'
    '6dfcb5c0b83bd385df474cac216b7b3d2f7157da890108a551268d00de73ef4b' = '大肥鱼 4.0 汉化 v0.1'
}

function Write-Info([string]$msg)  { Write-Host $msg -ForegroundColor Cyan }
function Write-Ok([string]$msg)    { Write-Host $msg -ForegroundColor Green }
function Write-Warn([string]$msg)  { Write-Host $msg -ForegroundColor Yellow }
function Write-Err([string]$msg)   { Write-Host $msg -ForegroundColor Red }

function Read-LineSafe([string]$Prompt) {
    $val = Read-Host $Prompt
    if ($null -eq $val) { throw '输入流已结束，操作已取消。' }
    return $val
}

function Get-Sha256Lower([string]$Path) {
    $stream = [System.IO.File]::OpenRead($Path)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $sha.ComputeHash($stream)
        return ([System.BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant())
    } finally {
        $sha.Dispose()
        $stream.Dispose()
    }
}

# 获取当前真正就绪的盘符集合（独立 try/catch 避免未挂载的历史盘或读卡器空卡槽导致中断）
function Get-ReadyDrives {
    $ready = New-Object System.Collections.Generic.List[string]
    for ($code = 67; $code -le 90; $code++) {
        $root = ([string][char]$code) + ':\'
        try {
            $di = [System.IO.DriveInfo]::new($root)
            if ($di.IsReady -and ($di.DriveType -eq [System.IO.DriveType]::Fixed -or $di.DriveType -eq [System.IO.DriveType]::Removable)) {
                $ready.Add($root)
            }
        } catch {}
    }
    return $ready
}

function Test-DriveReadyForPath([string]$Path, [hashtable]$ReadyDriveSet) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return $false }
    if ($Path.Length -ge 2 -and $Path[1] -eq ':') {
        $drv = ($Path.Substring(0, 2) + '\').ToUpperInvariant()
        return $ReadyDriveSet.ContainsKey($drv)
    }
    return $true
}

function Test-PathSafe([string]$Path, [string]$PathType = 'Any', [hashtable]$ReadyDriveSet = $null) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return $false }
    if ($ReadyDriveSet -and -not (Test-DriveReadyForPath $Path $ReadyDriveSet)) { return $false }
    try {
        if ($PathType -eq 'Any') {
            return (Test-Path -LiteralPath $Path -ErrorAction SilentlyContinue)
        }
        return (Test-Path -LiteralPath $Path -PathType $PathType -ErrorAction SilentlyContinue)
    } catch {
        return $false
    }
}

function Resolve-LnkTarget([string]$LnkPath) {
    if (-not $LnkPath -or -not $LnkPath.ToLowerInvariant().EndsWith('.lnk')) { return $null }
    if (-not (Test-PathSafe $LnkPath 'Leaf')) { return $null }
    try {
        $shell = New-Object -ComObject WScript.Shell
        try {
            $sc = $shell.CreateShortcut($LnkPath)
            $tp = $sc.TargetPath
            if (-not [string]::IsNullOrWhiteSpace($tp)) { return $tp.Trim() }
        } finally {
            [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($shell)
        }
    } catch {}
    return $null
}

function Test-IsSubPathOf([string]$Candidate, [string]$Parent) {
    if ([string]::IsNullOrWhiteSpace($Candidate) -or [string]::IsNullOrWhiteSpace($Parent)) { return $false }
    $c = $Candidate.TrimEnd('\').ToLowerInvariant()
    $p = $Parent.TrimEnd('\').ToLowerInvariant()
    return ($c -eq $p) -or $c.StartsWith($p + '\')
}

# 两阶段严格校验：杜绝任何因高冗余扫描引起的误识别！
# 必须同时存在 Suzerain.exe + Suzerain_Data\StreamingAssets\aa\StandaloneWindows64\6a3ab0140c3b400647df52886c717f4a.bundle
function Inspect-SuzerainDir([string]$Dir, [string]$ExcludeRoot = '') {
    $res = [ordered]@{
        Valid400      = $false
        HasExe        = $false
        HasDataDir    = $false
        HasCoreBundle = $false
        IsGog         = $false
        UnityVersion  = ''
        CatalogHash   = ''
        Reason        = ''
    }
    if (-not $Dir -or -not (Test-PathSafe $Dir 'Container')) {
        $res.Reason = '目录不存在。'
        return $res
    }
    if ($ExcludeRoot -and (Test-IsSubPathOf $Dir $ExcludeRoot)) {
        $res.Reason = '该目录位于汉化整合包自身目录内，并非游戏安装目录。'
        return $res
    }
    $exe = Join-Path $Dir 'Suzerain.exe'
    $res.HasExe = Test-PathSafe $exe 'Leaf'
    if (-not $res.HasExe) {
        $res.Reason = '该目录内未找到 Suzerain.exe，请确认选择的是游戏根目录（而非子目录或压缩包目录）。'
        return $res
    }
    $res.HasDataDir = Test-PathSafe (Join-Path $Dir 'Suzerain_Data') 'Container'
    try {
        $gogFiles = @(Get-ChildItem -LiteralPath $Dir -Filter 'goggame-*.info' -ErrorAction SilentlyContinue)
        if ($gogFiles.Count -gt 0 -or (Test-PathSafe (Join-Path $Dir 'gog.ico') 'Leaf')) {
            $res.IsGog = $true
        }
    } catch {}

    $unityDll = Join-Path $Dir 'UnityPlayer.dll'
    if (Test-PathSafe $unityDll 'Leaf') {
        try {
            $vi = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($unityDll)
            $res.UnityVersion = ($vi.FileVersion -replace '\s+', '').Trim()
        } catch {}
    }

    $catPath = Join-Path $Dir $REL_CATALOG
    if (Test-PathSafe $catPath 'Leaf') {
        try { $res.CatalogHash = (Get-Content -LiteralPath $catPath -Raw -ErrorAction SilentlyContinue).Trim() } catch {}
    }

    $bnd = Join-Path $Dir $REL_BUNDLE
    $res.HasCoreBundle = Test-PathSafe $bnd 'Leaf'
    if ($res.HasCoreBundle) {
        $res.Valid400 = $true
        return $res
    }

    $storeTag = if ($res.IsGog) { 'GOG 版' } else { '该目录' }
    if ($res.UnityVersion -and -not $res.UnityVersion.StartsWith('6000.3')) {
        $res.Reason = "已检测到 Suzerain.exe（$storeTag），但游戏引擎版本为 Unity $($res.UnityVersion)（属于 3.10 或更早旧版），不是 Suzerain 4.00（Unity 6000.3.27）！本汉化包仅适用于 4.00，请先升级游戏本体。"
    } elseif (-not (Test-PathSafe (Join-Path $Dir $REL_AA_DIR) 'Container')) {
        $res.Reason = "已检测到 Suzerain.exe（$storeTag），但缺少 4.00 必需的 Addressables 目录（$REL_AA_DIR），请确认游戏为完整的 4.00 正式版。"
    } else {
        $extra = if ($res.CatalogHash) { "当前 catalog.hash=$($res.CatalogHash)（Steam 4.00 应为 $EXPECTED_CATALOG_HASH）" } else { '未找到 catalog.hash' }
        $res.Reason = "已检测到 Suzerain.exe（$storeTag，Unity $($res.UnityVersion)），但未找到 4.00 核心数据包 $CORE_NAME。$extra。可能属于非 4.00 版本、GOG 独立构建版本或游戏已更新。"
    }
    return $res
}

function Normalize-GamePath([string]$RawPath, [string]$ExcludeRoot = '') {
    if ([string]::IsNullOrWhiteSpace($RawPath)) { return $null }
    $p = $RawPath.Trim()
    if ($p.StartsWith('& ')) { $p = $p.Substring(2).Trim() }
    $p = $p.Trim().Trim('"').Trim("'").Replace('/', '\').TrimEnd('\')
    if (-not $p) { return $null }
    if ($p.Length -eq 2 -and $p[1] -eq ':') { $p = $p + '\' }

    # V6 增强：支持直接拖入桌面 .lnk 快捷方式！
    if ($p.ToLowerInvariant().EndsWith('.lnk') -and (Test-PathSafe $p 'Leaf')) {
        $lnkTarget = Resolve-LnkTarget $p
        if ($lnkTarget) { $p = $lnkTarget.Replace('/', '\').TrimEnd('\') }
    }

    if (Test-PathSafe $p 'Leaf') {
        $p = Split-Path -Parent $p
    }
    if (-not (Test-PathSafe $p 'Container')) { return $null }
    $resolved = (Resolve-Path -LiteralPath $p).Path

    # 若用户误选子目录（Suzerain_Data / StreamingAssets / 解压在游戏内的汉化包），向上回溯查找有效 4.00 根目录
    $probe = $resolved
    for ($depth = 0; $depth -lt 6 -and $probe; $depth++) {
        $info = Inspect-SuzerainDir $probe $ExcludeRoot
        if ($info.Valid400) { return $probe }
        $parent = Split-Path -Parent $probe
        if (-not $parent -or $parent -eq $probe) { break }
        $probe = $parent
    }
    # 二次向上查找：若非 4.00 但上层有 Suzerain.exe，也返回该层以便输出精准诊断
    $probe = $resolved
    for ($depth = 0; $depth -lt 6 -and $probe; $depth++) {
        if (-not ($ExcludeRoot -and (Test-IsSubPathOf $probe $ExcludeRoot)) -and (Test-PathSafe (Join-Path $probe 'Suzerain.exe') 'Leaf')) {
            return $probe
        }
        $parent = Split-Path -Parent $probe
        if (-not $parent -or $parent -eq $probe) { break }
        $probe = $parent
    }
    return $resolved
}

function Find-SuzerainInstallations([string]$SourceRootPath) {
    $readyDrives = Get-ReadyDrives
    $readySet = @{}
    foreach ($rd in $readyDrives) { $readySet[$rd.ToUpperInvariant()] = $true }

    $libs = New-Object System.Collections.Generic.List[string]
    $seenLibs = @{}
    function Add-LibRoot([string]$p) {
        if ([string]::IsNullOrWhiteSpace($p)) { return }
        $clean = $p.Trim().Trim('"').Replace('/', '\').TrimEnd('\')
        if (-not $clean) { return }
        if (-not (Test-DriveReadyForPath $clean $readySet)) { return }
        $key = $clean.ToLowerInvariant()
        if (-not $seenLibs.ContainsKey($key)) {
            $seenLibs[$key] = $true
            $libs.Add($clean)
        }
    }

    # 候选游戏目录列表（记录来源通道，便于用户排障确认）
    $candidates = New-Object System.Collections.Generic.List[PSObject]
    function Add-Candidate([string]$Path, [string]$Via) {
        if ([string]::IsNullOrWhiteSpace($Path)) { return }
        $clean = $Path.Trim().Trim('"').Replace('/', '\').TrimEnd('\')
        if (-not $clean) { return }
        if (-not (Test-DriveReadyForPath $clean $readySet)) { return }
        $candidates.Add([PSCustomObject]@{ Path = $clean; Via = $Via })
    }

    # [通道 0] 正在运行的 Suzerain 进程路径反查
    try {
        foreach ($proc in @(Get-Process -Name 'Suzerain' -ErrorAction SilentlyContinue)) {
            if ($proc.Path) { Add-Candidate (Split-Path -Parent $proc.Path) '运行进程路径' }
        }
    } catch {}

    # [通道 1] 若把汉化包解压在游戏目录内部，优先向上回溯 4 层
    $pCur = $SourceRootPath
    for ($up = 0; $up -lt 4 -and $pCur; $up++) {
        $pCur = Split-Path -Parent $pCur
        if ($pCur) { Add-Candidate $pCur '汉化包上级目录回溯' }
    }

    # [通道 2] Unity Player.log / Player-prev.log（只要运行过一次游戏即精确记录真实安装路径！）
    $localLow = Join-Path $env:USERPROFILE 'AppData\LocalLow\Torpor Games\Suzerain'
    foreach ($logName in @('Player.log', 'Player-prev.log')) {
        $lp = Join-Path $localLow $logName
        if (Test-PathSafe $lp 'Leaf' $readySet) {
            try {
                $lines = Get-Content -LiteralPath $lp -TotalCount 120 -ErrorAction SilentlyContinue
                foreach ($line in $lines) {
                    if ($line -match '([A-Za-z]:[/\\][^"''\r\n]+?)[/\\]Suzerain_Data(?:[/\\]|$)') {
                        Add-Candidate $Matches[1] "Unity 运行日志 ($logName)"
                    }
                }
            } catch {}
        }
    }

    # [通道 3] Windows 卸载注册表（Steam App 1207650 / GOG 1963625960 / 任意 DisplayName=Suzerain）
    $uninstallRoots = @(
        'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall',
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall',
        'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall'
    )
    foreach ($ur in $uninstallRoots) {
        foreach ($knownSub in @('Steam App 1207650', '1963625960_is1')) {
            try {
                $it = Get-ItemProperty -LiteralPath (Join-Path $ur $knownSub) -ErrorAction SilentlyContinue
                if ($it) {
                    if ($it.InstallLocation) { Add-Candidate $it.InstallLocation "Windows 卸载注册表 ($knownSub)" }
                    if ($it.DisplayIcon -and $it.DisplayIcon -match '([A-Za-z]:\\[^",]+\\Suzerain\.exe)') {
                        Add-Candidate (Split-Path -Parent $Matches[1]) "Windows 卸载注册表图标 ($knownSub)"
                    }
                }
            } catch {}
        }
        try {
            if (Test-Path -LiteralPath $ur -ErrorAction SilentlyContinue) {
                Get-ChildItem -LiteralPath $ur -ErrorAction SilentlyContinue | ForEach-Object {
                    try {
                        $props = Get-ItemProperty -LiteralPath $_.PSPath -ErrorAction SilentlyContinue
                        if ($props -and $props.DisplayName -and ($props.DisplayName -match '(?i)\bSuzerain\b')) {
                            if ($props.InstallLocation) { Add-Candidate $props.InstallLocation 'Windows 卸载注册表' }
                            if ($props.DisplayIcon -and $props.DisplayIcon -match '([A-Za-z]:\\[^",]+\\Suzerain\.exe)') {
                                Add-Candidate (Split-Path -Parent $Matches[1]) 'Windows 卸载注册表'
                            }
                        }
                    } catch {}
                }
            }
        } catch {}
    }

    # [通道 4] Steam 注册表 + 常见库根 + BFS 递归 libraryfolders.vdf + appmanifest_1207650.acf 动态 installdir
    foreach ($rp in @('HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam')) {
        try {
            $item = Get-ItemProperty -LiteralPath $rp -ErrorAction SilentlyContinue
            if ($item) {
                foreach ($prop in @('SteamPath', 'InstallPath')) {
                    $val = $item.$prop
                    if ($val -and (Test-PathSafe $val 'Container' $readySet)) { Add-LibRoot $val }
                }
                if ($item.SteamExe) {
                    $sp = Split-Path -Parent ($item.SteamExe.Replace('/', '\'))
                    if ($sp -and (Test-PathSafe $sp 'Container' $readySet)) { Add-LibRoot $sp }
                }
            }
        } catch {}
    }
    foreach ($d in $readyDrives) {
        $base = $d.TrimEnd('\')
        if (Test-PathSafe "$base\steamapps\libraryfolders.vdf" 'Leaf' $readySet) { Add-LibRoot $base }
        foreach ($sub in @('Steam', 'SteamLibrary', 'Program Files (x86)\Steam', 'Program Files\Steam', 'Games', 'Games\Steam', 'Games\SteamLibrary', 'Game\Steam', 'Game\SteamLibrary', 'Library', 'PC Games', '游戏', '游戏\Steam', '游戏\SteamLibrary', '单机游戏\Steam', '单机游戏\SteamLibrary')) {
            $cand = "$base\$sub"
            if (Test-PathSafe $cand 'Container' $readySet) { Add-LibRoot $cand }
        }
    }
    for ($li = 0; $li -lt $libs.Count; $li++) {
        $r = $libs[$li]
        foreach ($vdfRel in @('steamapps\libraryfolders.vdf', 'config\libraryfolders.vdf')) {
            $vdf = Join-Path $r $vdfRel
            if (Test-PathSafe $vdf 'Leaf' $readySet) {
                try {
                    $raw = Get-Content -LiteralPath $vdf -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
                    if ($raw) {
                        foreach ($m in [regex]::Matches($raw, '"path"\s+"([^"]+)"')) {
                            Add-LibRoot ($m.Groups[1].Value.Replace('\\', '\'))
                        }
                        foreach ($m in [regex]::Matches($raw, '"\d+"\s+"([A-Za-z]:[^"]+)"')) {
                            Add-LibRoot ($m.Groups[1].Value.Replace('\\', '\'))
                        }
                    }
                } catch {}
            }
        }
    }
    foreach ($lr in $libs) {
        # 优先解析 appmanifest_1207650.acf 的精确 installdir（即使自定义改名也能识别！）
        $acf = Join-Path $lr 'steamapps\appmanifest_1207650.acf'
        if (Test-PathSafe $acf 'Leaf' $readySet) {
            try {
                $acfRaw = Get-Content -LiteralPath $acf -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
                if ($acfRaw -and $acfRaw -match '"installdir"\s+"([^"]+)"') {
                    Add-Candidate (Join-Path (Join-Path $lr 'steamapps\common') $Matches[1]) 'Steam appmanifest_1207650.acf'
                }
            } catch {}
        }
        Add-Candidate (Join-Path $lr 'steamapps\common\Suzerain') 'Steam 库目录'
    }

    # [通道 5] GOG 注册表 & Epic Games Store Manifest (*.item)
    foreach ($gp in @('HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games\1963625960', 'HKLM:\SOFTWARE\GOG.com\Games\1963625960', 'HKCU:\Software\GOG.com\Games\1963625960')) {
        try {
            $gi = Get-ItemProperty -LiteralPath $gp -ErrorAction SilentlyContinue
            if ($gi) {
                if ($gi.path) { Add-Candidate $gi.path 'GOG 注册表' }
                if ($gi.workingDir) { Add-Candidate $gi.workingDir 'GOG 注册表' }
            }
        } catch {}
    }
    $epicManDir = Join-Path $env:ProgramData 'Epic\EpicGamesLauncher\Data\Manifests'
    if (Test-PathSafe $epicManDir 'Container' $readySet) {
        try {
            Get-ChildItem -LiteralPath $epicManDir -Filter '*.item' -ErrorAction SilentlyContinue | ForEach-Object {
                try {
                    $ej = Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8 -ErrorAction SilentlyContinue | ConvertFrom-Json
                    if ($ej -and $ej.DisplayName -and ($ej.DisplayName -match '(?i)Suzerain') -and $ej.InstallLocation) {
                        Add-Candidate $ej.InstallLocation 'Epic Games 清单'
                    }
                } catch {}
            }
        } catch {}
    }

    # [通道 6] Windows 历史执行记录（MuiCache / AppCompatFlags / 防火墙规则）
    foreach ($histKey in @(
        'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\MuiCache',
        'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Compatibility Assistant\Store'
    )) {
        try {
            if (Test-Path -LiteralPath $histKey -ErrorAction SilentlyContinue) {
                $props = Get-ItemProperty -LiteralPath $histKey -ErrorAction SilentlyContinue
                foreach ($p in $props.PSObject.Properties) {
                    if ($p.Name -match '(?i)^([A-Za-z]:\\.+\\Suzerain\.exe)') {
                        Add-Candidate (Split-Path -Parent $Matches[1]) 'Windows 运行历史记录'
                    }
                }
            }
        } catch {}
    }
    try {
        $fwKey = 'HKLM:\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules'
        if (Test-Path -LiteralPath $fwKey -ErrorAction SilentlyContinue) {
            $fwProps = Get-ItemProperty -LiteralPath $fwKey -ErrorAction SilentlyContinue
            foreach ($p in $fwProps.PSObject.Properties) {
                $v = [string]$p.Value
                if ($v -and $v -match '(?i)App=([A-Za-z]:\\[^|]+\\Suzerain\.exe)') {
                    Add-Candidate (Split-Path -Parent $Matches[1]) 'Windows 防火墙规则'
                }
            }
        }
    } catch {}

    # [通道 7] 桌面与开始菜单快捷方式 (.lnk) 反查
    $lnkDirs = @(
        [Environment]::GetFolderPath('Desktop'),
        [Environment]::GetFolderPath('CommonDesktopDirectory'),
        [Environment]::GetFolderPath('Programs'),
        [Environment]::GetFolderPath('CommonPrograms')
    )
    foreach ($ld in $lnkDirs) {
        if (-not $ld -or -not (Test-PathSafe $ld 'Container' $readySet)) { continue }
        try {
            Get-ChildItem -LiteralPath $ld -Filter '*.lnk' -Recurse -ErrorAction SilentlyContinue | Where-Object {
                $_.Name -match '(?i)(Suzerain|宗主国)'
            } | ForEach-Object {
                $tp = Resolve-LnkTarget $_.FullName
                if ($tp -and $tp -match '(?i)Suzerain\.exe$') {
                    Add-Candidate (Split-Path -Parent $tp) '系统快捷方式 (.lnk)'
                }
            }
        } catch {}
    }

    # [通道 8] 全就绪盘（Fixed + Removable）常见游戏目录 2 层浅扫（严格匹配 Suzerain / 宗主国）
    $commonGameRels = @(
        'steamapps\common\Suzerain',
        'SteamLibrary\steamapps\common\Suzerain',
        'Steam\steamapps\common\Suzerain',
        'Program Files (x86)\Steam\steamapps\common\Suzerain',
        'Program Files\Steam\steamapps\common\Suzerain',
        'Games\Steam\steamapps\common\Suzerain',
        'Games\Suzerain',
        'Game\Suzerain',
        'GOG Games\Suzerain',
        'Epic Games\Suzerain',
        'PC Games\Suzerain',
        '游戏\Suzerain',
        '单机游戏\Suzerain',
        'Suzerain'
    )
    $shallowParents = @('', 'Games', 'Game', 'GOG Games', 'Epic Games', 'PC Games', '游戏', '单机游戏', '我的游戏', 'Downloads', 'Download', '下载')
    foreach ($d in $readyDrives) {
        $base = $d.TrimEnd('\')
        foreach ($rel in $commonGameRels) {
            Add-Candidate "$base\$rel" '全盘常规目录'
        }
        foreach ($sp in $shallowParents) {
            $parentDir = if ($sp) { "$base\$sp" } else { $base }
            if (-not (Test-PathSafe $parentDir 'Container' $readySet)) { continue }
            try {
                $lvl1 = @(Get-ChildItem -LiteralPath $parentDir -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '(?i)(Suzerain|宗主国)' })
                foreach ($d1 in $lvl1) {
                    Add-Candidate $d1.FullName '常见游戏目录浅扫'
                    $lvl2 = @(Get-ChildItem -LiteralPath $d1.FullName -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '(?i)(Suzerain|宗主国)' })
                    foreach ($d2 in $lvl2) {
                        Add-Candidate $d2.FullName '常见游戏目录浅扫'
                    }
                }
            } catch {}
        }
    }

    # 统一去重并执行两阶段严格校验（排除整合包自身目录，绝不误认！）
    $foundValid = New-Object System.Collections.Generic.List[PSObject]
    $foundOther = New-Object System.Collections.Generic.List[PSObject]
    $seen = @{}

    foreach ($cand in $candidates) {
        if (-not (Test-PathSafe $cand.Path 'Container' $readySet)) { continue }
        try {
            $full = (Resolve-Path -LiteralPath $cand.Path).Path
            $k = $full.ToLowerInvariant()
            if ($seen.ContainsKey($k)) { continue }
            $seen[$k] = $true
            if (Test-IsSubPathOf $full $SourceRootPath) { continue }
            $insp = Inspect-SuzerainDir $full $SourceRootPath
            if ($insp.Valid400) {
                $foundValid.Add([PSCustomObject]@{ Path = $full; Via = $cand.Via })
            } elseif ($insp.HasExe) {
                $foundOther.Add([PSCustomObject]@{ Path = $full; Via = $cand.Via; Info = $insp })
            }
        } catch {}
    }

    return [PSCustomObject]@{
        Valid400 = @($foundValid)
        Non400   = @($foundOther)
    }
}

function Select-GameFolderInteractive {
    Write-Host ''
    Write-Host '  手动指定游戏目录（以下任选一种方式）：' -ForegroundColor White
    Write-Host '    1) 直接【粘贴 / 输入】Suzerain 游戏根目录路径（或把文件夹 / Suzerain.exe / 桌面快捷方式拖进本窗口）后回车' -ForegroundColor Cyan
    Write-Host '       查看路径方法：Steam 右键 Suzerain -> 管理 -> 浏览本地文件 -> 复制顶部地址栏' -ForegroundColor Gray
    Write-Host '    2) 直接按【回车（留空）】：弹出系统图形化文件夹选择窗口' -ForegroundColor Cyan
    Write-Host '    3) 输入 Q 并回车：取消退出' -ForegroundColor Gray
    Write-Host ''
    $manual = Read-LineSafe '  请粘贴/输入游戏目录路径（或直接回车弹窗选择）'
    $trimmed = $manual.Trim()
    if ($trimmed.ToUpperInvariant() -eq 'Q') { throw '用户已取消操作。' }
    if (-not [string]::IsNullOrWhiteSpace($trimmed)) { return $trimmed }

    if (-not $NonInteractive -and [Environment]::UserInteractive) {
        Write-Info '  正在打开文件夹选择窗口，请选择 Suzerain 游戏根目录（内含 Suzerain.exe）……'
        try {
            Add-Type -AssemblyName System.Windows.Forms -ErrorAction Stop
            $owner = New-Object System.Windows.Forms.Form
            $owner.TopMost = $true
            $dialog = New-Object System.Windows.Forms.FolderBrowserDialog
            $dialog.Description = '请选择 Suzerain 4.00 游戏根目录（内含 Suzerain.exe 与 Suzerain_Data）'
            $dialog.ShowNewFolderButton = $false
            $res = $dialog.ShowDialog($owner)
            $picked = $dialog.SelectedPath
            $dialog.Dispose()
            $owner.Dispose()
            if ($res -eq [System.Windows.Forms.DialogResult]::OK -and $picked) { return $picked }
        } catch {
            Write-Warn '  [提示] 当前系统不支持图形选择框，请直接在上方粘贴或输入路径。'
        }
    }
    return ''
}

function Resolve-TargetGameDir([string]$ExplicitDir, [string]$SourceRootPath) {
    if ($ExplicitDir) {
        $norm = Normalize-GamePath $ExplicitDir $SourceRootPath
        if ($norm) {
            $insp = Inspect-SuzerainDir $norm $SourceRootPath
            if ($insp.Valid400) {
                Write-Ok "[OK] 使用指定游戏目录：$norm"
                return $norm
            }
            throw "指定目录校验未通过：$norm`n原因：$($insp.Reason)"
        }
        throw "指定路径不存在：$ExplicitDir"
    }

    Write-Info '[步骤 1] 正在多通道高冗余扫描 Suzerain 4.00 游戏目录（日志/注册表/Steam/GOG/Epic/快捷方式/移动盘，已启用离线盘容错与严格防误识）……'
    $scan = Find-SuzerainInstallations $SourceRootPath
    $found = @($scan.Valid400)

    if ($found.Count -eq 1) {
        Write-Ok "  检测到 Suzerain 4.00 目录：$($found[0].Path)"
        Write-Host "  （识别通道：$($found[0].Via)）" -ForegroundColor Gray
        if ($NonInteractive -or $Yes) { return $found[0].Path }
        $ans = Read-LineSafe '  确认操作此目录？(直接回车=确认，输入 N 手动选择，输入 Q 取消)'
        $at = $ans.Trim().ToUpperInvariant()
        if ($at -eq 'Q') { throw '用户已取消操作。' }
        if ([string]::IsNullOrWhiteSpace($at) -or $at -eq 'Y') {
            return $found[0].Path
        }
    } elseif ($found.Count -gt 1) {
        Write-Warn "  检测到 $($found.Count) 个 Suzerain 4.00 安装目录："
        for ($i = 0; $i -lt $found.Count; $i++) {
            Write-Host "    [$($i + 1)] $($found[$i].Path)  （$($found[$i].Via)）"
        }
        if ($NonInteractive -or $Yes) { return $found[0].Path }
        Write-Host '    [0] 手动选择其他目录'
        $pick = Read-LineSafe "  请输入编号 (1-$($found.Count)，默认 1，输入 Q 取消)"
        if ($pick.Trim().ToUpperInvariant() -eq 'Q') { throw '用户已取消操作。' }
        if ([string]::IsNullOrWhiteSpace($pick)) { return $found[0].Path }
        $idx = 0
        if ([int]::TryParse($pick.Trim(), [ref]$idx) -and $idx -ge 1 -and $idx -le $found.Count) {
            return $found[$idx - 1].Path
        }
    } else {
        Write-Warn '  未能自动检测到有效的 Suzerain 4.00 游戏目录。'
        if ($scan.Non400.Count -gt 0) {
            foreach ($nf in $scan.Non400) {
                Write-Warn "  [附注] 扫描到非 4.00/不匹配目录：$($nf.Path)（$($nf.Via)）"
                Write-Warn "         诊断：$($nf.Info.Reason)"
            }
        }
        if ($NonInteractive) {
            throw '非交互模式下未检测到有效的 Suzerain 4.00 游戏目录，请通过 -TargetDir 指定路径。'
        }
    }

    while ($true) {
        $picked = Select-GameFolderInteractive
        if ([string]::IsNullOrWhiteSpace($picked)) {
            Write-Warn '  [提示] 未选择目录，请重新粘贴/输入游戏路径，或输入 Q 退出。'
            continue
        }
        $norm = Normalize-GamePath $picked $SourceRootPath
        if (-not $norm) {
            Write-Err "  [错误] 路径不存在：$picked"
            continue
        }
        $insp = Inspect-SuzerainDir $norm $SourceRootPath
        if ($insp.Valid400) {
            Write-Ok "  已确认游戏目录：$norm"
            return $norm
        }
        Write-Err "  [校验未通过] $norm"
        Write-Err "  原因：$($insp.Reason)"
    }
}

function Assert-GameNotRunning {
    while ($true) {
        $procs = @(Get-Process -Name 'Suzerain' -ErrorAction SilentlyContinue)
        if ($procs.Count -eq 0) { return }
        Write-Err '[警告] 检测到 Suzerain 正在运行！安装/卸载前必须先完全关闭游戏。'
        if ($NonInteractive) { throw 'Suzerain 正在运行，无法继续。' }
        $ans = Read-LineSafe '请关闭游戏后按回车重试（或输入 Q 取消）'
        if ($ans.Trim().ToUpperInvariant() -eq 'Q') { throw '用户已取消操作。' }
    }
}

function Assert-WriteAccess([string]$Dir) {
    $probe = Join-Path $Dir ('.zh_v62_write_test_' + [guid]::NewGuid().ToString('N') + '.tmp')
    try {
        [System.IO.File]::WriteAllText($probe, 'ok')
        [System.IO.File]::Delete($probe)
    } catch {
        throw "当前没有写入游戏目录的权限：$Dir`n（如果游戏装在 C:\Program Files (x86)\Steam 下，请右键「一键安装.bat」/「一键卸载.bat」选择「以管理员身份运行」。）"
    }
}

function Clear-ReadOnlyRecursive([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    try {
        Get-ChildItem -LiteralPath $Path -Recurse -Force -ErrorAction SilentlyContinue | ForEach-Object {
            try {
                if ($_.Attributes -band [System.IO.FileAttributes]::ReadOnly) {
                    $_.Attributes = $_.Attributes -bxor [System.IO.FileAttributes]::ReadOnly
                }
            } catch {}
        }
    } catch {}
}

function Remove-PathSafe([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    if (Test-Path -LiteralPath $Path -PathType Container) {
        Clear-ReadOnlyRecursive $Path
        Remove-Item -LiteralPath $Path -Recurse -Force
    } else {
        try {
            $fi = Get-Item -LiteralPath $Path -Force
            if ($fi.Attributes -band [System.IO.FileAttributes]::ReadOnly) {
                $fi.Attributes = $fi.Attributes -bxor [System.IO.FileAttributes]::ReadOnly
            }
        } catch {}
        Remove-Item -LiteralPath $Path -Force
    }
}

function Copy-FileAtomic([string]$Src, [string]$Dst, [string]$ExpectedSha = '') {
    $dstDir = Split-Path -Parent $Dst
    if (-not (Test-Path -LiteralPath $dstDir -PathType Container)) {
        [void][System.IO.Directory]::CreateDirectory($dstDir)
    }
    $tmp = Join-Path $dstDir ([guid]::NewGuid().ToString('N') + '.v62tmp')
    try {
        [System.IO.File]::Copy($Src, $tmp, $true)
        if ($ExpectedSha) {
            $actual = Get-Sha256Lower $tmp
            if ($actual -ne $ExpectedSha) {
                throw "文件校验失败（期望 $ExpectedSha，实际 $actual）：$(Split-Path -Leaf $Dst)"
            }
        }
        if (Test-Path -LiteralPath $Dst -PathType Leaf) {
            try {
                $fInfo = Get-Item -LiteralPath $Dst -Force
                if ($fInfo.Attributes -band [System.IO.FileAttributes]::ReadOnly) {
                    $fInfo.Attributes = $fInfo.Attributes -bxor [System.IO.FileAttributes]::ReadOnly
                }
            } catch {}
            $prev = $tmp + '.old'
            try {
                [System.IO.File]::Replace($tmp, $Dst, $prev)
                if (Test-Path -LiteralPath $prev) { [System.IO.File]::Delete($prev) }
            } catch {
                [System.IO.File]::Copy($tmp, $Dst, $true)
                [System.IO.File]::Delete($tmp)
            }
        } else {
            [System.IO.File]::Move($tmp, $Dst)
        }
    } finally {
        if (Test-Path -LiteralPath $tmp) {
            try { [System.IO.File]::Delete($tmp) } catch {}
        }
    }
}

function Copy-DirectoryClean([string]$SrcDir, [string]$DstDir) {
    if (-not (Test-Path -LiteralPath $DstDir -PathType Container)) {
        [void][System.IO.Directory]::CreateDirectory($DstDir)
    }
    Get-ChildItem -LiteralPath $SrcDir -Force | ForEach-Object {
        $destPath = Join-Path $DstDir $_.Name
        if ($_.PSIsContainer) {
            Copy-DirectoryClean $_.FullName $destPath
        } else {
            if (Test-Path -LiteralPath $destPath -PathType Leaf) {
                try {
                    $fi = Get-Item -LiteralPath $destPath -Force
                    if ($fi.Attributes -band [System.IO.FileAttributes]::ReadOnly) {
                        $fi.Attributes = $fi.Attributes -bxor [System.IO.FileAttributes]::ReadOnly
                    }
                } catch {}
            }
            [System.IO.File]::Copy($_.FullName, $destPath, $true)
        }
    }
}

function Find-VerifiedOriginalBundle([string]$GameDir, [string]$BundleName, [string]$OrigSha, [string]$BackupDir) {
    $targetPath = Join-Path (Join-Path $GameDir $REL_AA_DIR) $BundleName
    $cands = @(
        (Join-Path $BackupDir ($BundleName + '.orig')),
        (Join-Path $GameDir ("_SuzerainZH_V61_Backup\$BundleName.orig")),
        (Join-Path $GameDir ("_SuzerainZH_V6_Backup\$BundleName.orig")),
        ($targetPath + '.bak_hanyu'),
        (Join-Path $GameDir ("_SuzerainZH_V5_Backup\$BundleName.orig")),
        (Join-Path $GameDir ("_SuzerainZH_V3_Backup\$BundleName.orig")),
        ($targetPath + '.原版备份'),
        ($targetPath + '.bak'),
        (Join-Path $GameDir ("_NeutralLensZHBackup\$BundleName"))
    )
    foreach ($c in $cands) {
        if (Test-Path -LiteralPath $c -PathType Leaf) {
            try {
                if ((Get-Sha256Lower $c) -eq $OrigSha) { return $c }
            } catch {}
        }
    }
    return $null
}

function Ensure-OriginalBundleBackedUp([string]$GameDir, [string]$BundleName, [string]$OrigSha, [string]$BackupDir) {
    $targetPath = Join-Path (Join-Path $GameDir $REL_AA_DIR) $BundleName
    $dstBak = Join-Path $BackupDir ($BundleName + '.orig')
    if (-not (Test-Path -LiteralPath $BackupDir -PathType Container)) {
        [void][System.IO.Directory]::CreateDirectory($BackupDir)
    }
    if ((Test-Path -LiteralPath $dstBak -PathType Leaf) -and ((Get-Sha256Lower $dstBak) -eq $OrigSha)) {
        return 'kept_v62'
    }
    if ((Test-Path -LiteralPath $targetPath -PathType Leaf) -and ((Get-Sha256Lower $targetPath) -eq $OrigSha)) {
        Copy-FileAtomic $targetPath $dstBak $OrigSha
        return 'backed_up_now'
    }
    $legacy = Find-VerifiedOriginalBundle $GameDir $BundleName $OrigSha $BackupDir
    if ($legacy) {
        if ($legacy -ne $dstBak) { Copy-FileAtomic $legacy $dstBak $OrigSha }
        return 'migrated_legacy'
    }
    return 'missing_orig'
}

function Remove-LegacyMelonChoiceEffects([string]$GameDir, [string]$MelonVersionSha) {
    $foundAny = $false
    $verDll = Join-Path $GameDir 'version.dll'
    $melonDir = Join-Path $GameDir 'MelonLoader'
    $oldMod = Join-Path $GameDir 'Mods\ChoiceEffects.dll'
    $oldData = Join-Path $GameDir 'UserData\ChoiceEffects'
    $oldBak = Join-Path $GameDir '_ChoiceEffects_backup'

    if ((Test-Path -LiteralPath $melonDir) -or (Test-Path -LiteralPath $oldMod) -or (Test-Path -LiteralPath $oldData)) {
        $foundAny = $true
    }
    if (Test-Path -LiteralPath $verDll -PathType Leaf) {
        try {
            if ((Get-Sha256Lower $verDll) -eq $MelonVersionSha) { $foundAny = $true }
        } catch {}
    }
    if (-not $foundAny) { return $false }

    Write-Warn '  [迁移] 检测到旧版 MelonLoader 天眼通 Mod 残留，正在自动安全清理以防与 BepInEx 6 冲突……'
    if (Test-Path -LiteralPath $verDll -PathType Leaf) {
        $isMelonVer = $false
        try {
            if ((Get-Sha256Lower $verDll) -eq $MelonVersionSha) { $isMelonVer = $true }
            elseif (Test-Path -LiteralPath $melonDir -PathType Container) { $isMelonVer = $true }
        } catch {}
        if ($isMelonVer) {
            Remove-PathSafe $verDll
            $prevVer = Join-Path $oldBak 'version.dll'
            if (Test-Path -LiteralPath $prevVer -PathType Leaf) {
                Copy-FileAtomic $prevVer $verDll
                Write-Host '         已恢复旧天眼通安装前的原始 version.dll。' -ForegroundColor Gray
            }
        }
    }
    foreach ($p in @($melonDir, $oldMod, (Join-Path $GameDir 'Mods\TestMode.dll'), $oldData, (Join-Path $GameDir 'UserData\TestMode'), $oldBak)) {
        if (Test-Path -LiteralPath $p) { Remove-PathSafe $p }
    }
    foreach ($emptyDir in @((Join-Path $GameDir 'Mods'), (Join-Path $GameDir 'UserData'))) {
        if (Test-Path -LiteralPath $emptyDir -PathType Container) {
            if (@(Get-ChildItem -LiteralPath $emptyDir -Force -ErrorAction SilentlyContinue).Count -eq 0) {
                Remove-PathSafe $emptyDir
            }
        }
    }
    Write-Ok '  [OK] 旧版 MelonLoader 天眼通残留已彻底清理完毕。'
    return $true
}

function Ensure-BepInExCoreDeployed([string]$SrcSuzerain, [string]$GameDir) {
    $bepDir = Join-Path $GameDir 'BepInEx'
    foreach ($staleSub in @('cache', 'interop', 'unity-libs', 'core')) {
        $p = Join-Path $bepDir $staleSub
        if (Test-Path -LiteralPath $p) { Remove-PathSafe $p }
    }
    foreach ($sub in @('core', 'unity-libs')) {
        $s = Join-Path $SrcSuzerain "BepInEx\$sub"
        if (Test-Path -LiteralPath $s -PathType Container) {
            Copy-DirectoryClean $s (Join-Path $bepDir $sub)
        }
    }
    $cfgDst = Join-Path $bepDir 'config\BepInEx.cfg'
    $cfgSrc = Join-Path $SrcSuzerain 'BepInEx\config\BepInEx.cfg'
    if (Test-Path -LiteralPath $cfgSrc -PathType Leaf) { Copy-FileAtomic $cfgSrc $cfgDst }

    $dotnetSrc = Join-Path $SrcSuzerain 'dotnet'
    $dotnetDst = Join-Path $GameDir 'dotnet'
    if (Test-Path -LiteralPath $dotnetSrc -PathType Container) {
        if (Test-Path -LiteralPath $dotnetDst) { Remove-PathSafe $dotnetDst }
        Copy-DirectoryClean $dotnetSrc $dotnetDst
    }
    foreach ($topFile in @('winhttp.dll', 'doorstop_config.ini')) {
        $sf = Join-Path $SrcSuzerain $topFile
        if (Test-Path -LiteralPath $sf -PathType Leaf) {
            Copy-FileAtomic $sf (Join-Path $GameDir $topFile)
        }
    }
}

function Deploy-AutoTranslator([string]$SrcSuzerain, [string]$GameDir) {
    $bepDir = Join-Path $GameDir 'BepInEx'
    foreach ($sub in @('Translation', 'plugins\XUnity.AutoTranslator', 'plugins\XUnity.ResourceRedirector')) {
        $p = Join-Path $bepDir $sub
        if (Test-Path -LiteralPath $p) { Remove-PathSafe $p }
    }
    Copy-DirectoryClean (Join-Path $SrcSuzerain 'BepInEx\Translation') (Join-Path $bepDir 'Translation')
    Copy-DirectoryClean (Join-Path $SrcSuzerain 'BepInEx\plugins\XUnity.AutoTranslator') (Join-Path $bepDir 'plugins\XUnity.AutoTranslator')
    Copy-DirectoryClean (Join-Path $SrcSuzerain 'BepInEx\plugins\XUnity.ResourceRedirector') (Join-Path $bepDir 'plugins\XUnity.ResourceRedirector')
    foreach ($cf in @('AutoTranslatorConfig.ini', 'gravydevsupreme.xunity.resourceredirector.cfg')) {
        $s = Join-Path $SrcSuzerain "BepInEx\config\$cf"
        if (Test-Path -LiteralPath $s -PathType Leaf) {
            Copy-FileAtomic $s (Join-Path $bepDir "config\$cf")
        }
    }
}

function Upgrade-ChoiceEffectsConfig([string]$CfgSrc, [string]$CfgDst) {
    if (-not (Test-Path -LiteralPath $CfgSrc -PathType Leaf)) { return }
    if (-not (Test-Path -LiteralPath $CfgDst -PathType Leaf)) {
        Copy-FileAtomic $CfgSrc $CfgDst
        return
    }
    try {
        $oldRaw = Get-Content -LiteralPath $CfgDst -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
        # 若已有合法的 V6/V6.1 配置（含 [ChoiceEffects] 与 DetailToggleKey），则完全保留玩家当前配置不动
        if ($oldRaw -and ($oldRaw -match '(?m)^\s*\[ChoiceEffects\]') -and ($oldRaw -match '(?m)^\s*DetailToggleKey\s*=')) { return }
        try {
            $fiCfg = Get-Item -LiteralPath $CfgDst -Force -ErrorAction SilentlyContinue
            if ($fiCfg -and ($fiCfg.Attributes -band [System.IO.FileAttributes]::ReadOnly)) {
                $fiCfg.Attributes = $fiCfg.Attributes -bxor [System.IO.FileAttributes]::ReadOnly
            }
        } catch {}
        # 平滑升级 V5 配置：保留玩家自定义的 Enabled / ToggleKey，升级至 V6 完整模板！
        $newRaw = Get-Content -LiteralPath $CfgSrc -Raw -Encoding UTF8
        if ($oldRaw -match '(?m)^\s*Enabled\s*=\s*(\S+)') {
            $newRaw = [regex]::Replace($newRaw, '(?m)^Enabled\s*=\s*\S+', "Enabled = $($Matches[1])")
        }
        if ($oldRaw -match '(?m)^\s*ToggleKey\s*=\s*(.*)$') {
            $tk = $Matches[1].Trim()
            $newRaw = [regex]::Replace($newRaw, '(?m)^ToggleKey\s*=\s*.*$', "ToggleKey = $tk")
        }
        $norm = $newRaw.Replace("`r`n", "`n").Replace("`n", "`r`n")
        [System.IO.File]::WriteAllText($CfgDst, $norm, (New-Object System.Text.UTF8Encoding($false)))
        Write-Host '  已平滑升级旧版 ChoiceEffects.cfg 至 V6（保留原有热键，开启详略切换 F7 与结局提示）。' -ForegroundColor Gray
    } catch {}
}

function Deploy-ChoiceEffects([string]$SrcChoiceEffects, [string]$GameDir, $Manifest) {
    $bepDir = Join-Path $GameDir 'BepInEx'
    # 防重复标注：若曾装过伊扎 r7 / Oikonomia 独立版 ChoiceEffects.dll，自动移除避免双重挂钩（绝不误删 Oikonomia.dll 或其依赖的 Suzerain.PatchBus.dll）
    $izaCeDll = Join-Path $bepDir 'plugins\ChoiceEffects.dll'
    if (Test-Path -LiteralPath $izaCeDll -PathType Leaf) {
        Remove-PathSafe $izaCeDll
        Write-Warn '  [去重] 检测到第三方独立版 BepInEx\plugins\ChoiceEffects.dll，已自动移除以防选项双重标注。'
        $pbDll = Join-Path $bepDir 'plugins\Suzerain.PatchBus.dll'
        $oikDll = Join-Path $bepDir 'plugins\Oikonomia.dll'
        if ((Test-Path -LiteralPath $pbDll -PathType Leaf) -and (Test-Path -LiteralPath $oikDll -PathType Leaf)) {
            Write-Host '         已保留 Oikonomia.dll 及其共享依赖 Suzerain.PatchBus.dll。' -ForegroundColor Gray
        }
    }
    $dstPlugin = Join-Path $bepDir 'plugins\ChoiceEffects'
    if (Test-Path -LiteralPath $dstPlugin) { Remove-PathSafe $dstPlugin }
    Copy-DirectoryClean (Join-Path $SrcChoiceEffects 'BepInEx\plugins\ChoiceEffects') $dstPlugin

    $dllDst = Join-Path $dstPlugin 'ChoiceEffects.BepInEx.dll'
    $jsonDst = Join-Path $dstPlugin 'choice_effects.json'
    $nwtDst = Join-Path $dstPlugin 'Newtonsoft.Json.dll'
    if ((Get-Sha256Lower $dllDst) -ne $Manifest.choice_effects.dll_sha256) {
        throw '天眼通插件 ChoiceEffects.BepInEx.dll 校验失败！'
    }
    if ((Get-Sha256Lower $jsonDst) -ne $Manifest.choice_effects.json_sha256) {
        throw '天眼通数据集 choice_effects.json 校验失败！'
    }
    if ($Manifest.choice_effects.newtonsoft_sha256 -and ((Get-Sha256Lower $nwtDst) -ne $Manifest.choice_effects.newtonsoft_sha256)) {
        throw '天眼通依赖库 Newtonsoft.Json.dll 校验失败！'
    }

    $cfgDst = Join-Path $bepDir 'config\ChoiceEffects.cfg'
    $cfgSrc = Join-Path $SrcChoiceEffects 'BepInEx\config\ChoiceEffects.cfg'
    Upgrade-ChoiceEffectsConfig $cfgSrc $cfgDst
}

# ==============================================================================
# MAIN FLOW
# ==============================================================================
try {
    $SourceRoot = $SourceRoot.Trim().Trim('"').TrimEnd('\', '/')
    if ($SourceRoot.Length -eq 2 -and $SourceRoot[1] -eq ':') { $SourceRoot += '\' }
    if (-not (Test-Path -LiteralPath $SourceRoot -PathType Container)) {
        throw "找不到汉化包源目录：$SourceRoot"
    }
    $SourceRoot = (Resolve-Path -LiteralPath $SourceRoot).Path

    $manifestPath = Join-Path $SourceRoot '安装器核心组件_请勿手动复制\v62_manifest.json'
    if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
        throw "找不到校验清单：$manifestPath`n请将压缩包完整解压后再运行！"
    }
    $manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json

    Write-Host '========================================================================' -ForegroundColor White
    if ($Action -eq 'install') {
        Write-Host '   宗主国 (Suzerain) 4.00 哈基米汉化整合包 V6.2  [全自动安装与平滑升级]' -ForegroundColor Yellow
        Write-Host '   全三篇文学精校 + 全四套 8K 汉化地图(33包) + 天眼通 v0.7.0(极性纠错+F7详略)' -ForegroundColor Gray
    } else {
        Write-Host '   宗主国 (Suzerain) 4.00 哈基米汉化整合包 V6.2  [分项卸载与纯净还原]' -ForegroundColor Yellow
    }
    Write-Host '========================================================================' -ForegroundColor White
    Write-Host ''

    Assert-GameNotRunning
    $gameDir = Resolve-TargetGameDir $TargetDir $SourceRoot
    Assert-WriteAccess $gameDir

    $aaDir         = Join-Path $gameDir $REL_AA_DIR
    $targetBundle  = Join-Path $gameDir $REL_BUNDLE
    $targetCatalog = Join-Path $gameDir $REL_CATALOG
    $backupDir     = Join-Path $gameDir '_SuzerainZH_V62_Backup'

    if ($Action -eq 'install') {
        $doCore = $true
        $doMaps = $true
        $doCE   = $true

        if ($InstallMode) {
            switch ($InstallMode) {
                'full'    { $doCore = $true;  $doMaps = $true;  $doCE = $true  }
                'zh_only' { $doCore = $true;  $doMaps = $true;  $doCE = $false }
                'ce_only' { $doCore = $false; $doMaps = $false; $doCE = $true  }
                'custom'  {
                    $doCore = if ($null -ne $WithCoreText) { [bool]$WithCoreText } else { $true }
                    $doMaps = if ($null -ne $WithMaps) { [bool]$WithMaps } else { $true }
                    $doCE   = if ($null -ne $WithChoiceEffects) { [bool]$WithChoiceEffects } else { $true }
                }
            }
        } elseif ($NonInteractive -or $Yes) {
            $doCore = if ($null -ne $WithCoreText) { [bool]$WithCoreText } else { $true }
            $doMaps = if ($null -ne $WithMaps) { [bool]$WithMaps } else { $true }
            $doCE   = if ($null -ne $WithChoiceEffects) { [bool]$WithChoiceEffects } else { $true }
        } else {
            Write-Host ''
            Write-Host '  请选择安装内容：' -ForegroundColor White
            Write-Host '    [1] 完整安装（推荐）：V6.2 全三篇精校汉化 + 全四套 8K 汉化地图(本体/里齐亚/中立视角/世界) + 天眼通 v0.7.0（F8 显隐 / F7 详略）' -ForegroundColor Green
            Write-Host '    [2] 纯净汉化安装    ：V6.2 全三篇精校汉化 + 全四套 8K 汉化地图（不安装天眼通）' -ForegroundColor Cyan
            Write-Host '    [3] 仅装/更新天眼通 ：仅部署原生 BepInEx 6 天眼通 v0.7.0（保留现有汉化与地图）' -ForegroundColor Cyan
            Write-Host '    [4] 自定义勾选组件  ：自由选择是否安装文本 / 全地图 / 天眼通' -ForegroundColor Gray
            Write-Host ''
            $sel = (Read-LineSafe '  请输入编号 (1-4，直接回车默认 1，输入 Q 取消)').Trim().ToUpperInvariant()
            if ([string]::IsNullOrWhiteSpace($sel)) { $sel = '1' }
            switch ($sel) {
                '1' { $doCore = $true;  $doMaps = $true;  $doCE = $true  }
                '2' { $doCore = $true;  $doMaps = $true;  $doCE = $false }
                '3' { $doCore = $false; $doMaps = $false; $doCE = $true  }
                '4' {
                    $a1 = (Read-LineSafe '    安装 V6.2 全三篇文学精校文本与 UI？(Y/N，默认 Y)').Trim().ToUpperInvariant()
                    $doCore = ($a1 -ne 'N')
                    $a2 = (Read-LineSafe '    安装全四套 8K 汉化地图（本体+里齐亚+中立视角+世界，共 33 个包）？(Y/N，默认 Y)').Trim().ToUpperInvariant()
                    $doMaps = ($a2 -ne 'N')
                    $a3 = (Read-LineSafe '    安装原生优化版天眼通 v0.7.0（智能极性标色+结局提示，F8 显隐 / F7 详略）？(Y/N，默认 Y)').Trim().ToUpperInvariant()
                    $doCE = ($a3 -ne 'N')
                    if (-not ($doCore -or $doMaps -or $doCE)) { throw '未勾选任何安装组件，操作已取消。' }
                }
                'Q' { throw '用户已取消操作。' }
                default { throw "无效选项：$sel" }
            }
        }

        Write-Host ''
        Write-Info "[步骤 2] 正在校验补丁完整性与游戏版本（文本=$doCore / 地图=$doMaps / 天眼通=$doCE）……"

        $srcSuzerain = Join-Path $SourceRoot '手动安装补丁文件\Suzerain'
        $srcMapsDir  = Join-Path $SourceRoot '可选组件_请由一键安装调用\汉化地图包'
        $srcCeDir    = Join-Path $SourceRoot '可选组件_请由一键安装调用\天眼通Mod_原生BepInEx6优化版'

        if ($doCore) {
            $srcCoreBundle = Join-Path $srcSuzerain $REL_BUNDLE
            if (-not (Test-Path -LiteralPath $srcCoreBundle -PathType Leaf)) {
                throw "补丁包不完整：未找到 $srcCoreBundle"
            }
            if ((Get-Sha256Lower $srcCoreBundle) -ne $manifest.core.v62_sha256) {
                throw 'V6.2 核心汉化数据包 SHA256 校验失败，请确认压缩包已完整解压！'
            }
            Write-Ok '  [OK] V6.2 核心汉化数据包 SHA256 校验通过。'
        }
        if ($doMaps) {
            foreach ($m in $manifest.maps) {
                $mp = Join-Path $srcMapsDir $m.bundle
                if (-not (Test-Path -LiteralPath $mp -PathType Leaf)) { throw "汉化地图包不完整：缺少 $($m.bundle) ($($m.name))" }
                if ((Get-Sha256Lower $mp) -ne $m.v6_sha256) { throw "汉化地图文件校验失败：$($m.name) ($($m.bundle))" }
            }
            Write-Ok "  [OK] 全部 $($manifest.maps.Count) 个 8K 汉化地图与动态覆盖层数据包 SHA256 校验通过。"
        }
        if ($doCE) {
            $ceDll = Join-Path $srcCeDir 'BepInEx\plugins\ChoiceEffects\ChoiceEffects.BepInEx.dll'
            $ceJson = Join-Path $srcCeDir 'BepInEx\plugins\ChoiceEffects\choice_effects.json'
            $ceNwt = Join-Path $srcCeDir 'BepInEx\plugins\ChoiceEffects\Newtonsoft.Json.dll'
            if (-not (Test-Path -LiteralPath $ceDll -PathType Leaf) -or -not (Test-Path -LiteralPath $ceJson -PathType Leaf) -or -not (Test-Path -LiteralPath $ceNwt -PathType Leaf)) {
                throw '天眼通组件不完整（缺少 DLL / JSON / Newtonsoft.Json.dll），请重新完整解压本整合包！'
            }
            if ((Get-Sha256Lower $ceDll) -ne $manifest.choice_effects.dll_sha256) { throw '天眼通插件 DLL 校验失败！' }
            if ((Get-Sha256Lower $ceJson) -ne $manifest.choice_effects.json_sha256) { throw '天眼通数据集 JSON 校验失败！' }
            if ($manifest.choice_effects.newtonsoft_sha256 -and ((Get-Sha256Lower $ceNwt) -ne $manifest.choice_effects.newtonsoft_sha256)) { throw '天眼通依赖库 Newtonsoft.Json.dll 校验失败！' }
            Write-Ok '  [OK] 原生 BepInEx 6 天眼通 v0.7.0（含 .NET 6 依赖）SHA256 校验通过。'
        }

        if (Test-Path -LiteralPath $targetCatalog -PathType Leaf) {
            $rawCat = Get-Content -LiteralPath $targetCatalog -Raw -ErrorAction SilentlyContinue
            $catHash = if ($rawCat) { $rawCat.Trim() } else { '' }
            if ($catHash -eq $EXPECTED_CATALOG_HASH) {
                Write-Ok '  [OK] 游戏版本确认为 Suzerain 4.0.0.1.220 (Build 220 / db 91) 最新正式版。'
            } else {
                if ($catHash -eq '3e8044f350c5339c3fe44c5d3e979bf6') {
                    Write-Warn '  [注意] 检测到您的游戏仍是旧版 4.0.0.1.218 (db 88)，尚未更新至 Steam 最新版 4.0.0.1.220 (Build 220 / db 91)！'
                    Write-Warn '         强烈建议先在 Steam 更新游戏本体再安装 V6.2（若暂不更新请使用 V6.1 版）。'
                } elseif ($catHash -eq '6bf99a48f18ebefcfe2ea13a75f4abf1') {
                    Write-Warn '  [注意] 检测到您的游戏仍是旧版 4.0.0.1.215 (db 83)，尚未更新至 Steam 最新版 4.0.0.1.220 (Build 220 / db 91)！'
                    Write-Warn '         强烈建议先在 Steam 更新游戏本体再安装 V6.2（若暂不更新请使用 V6 版）。'
                } else {
                    Write-Warn "  [注意] 游戏 catalog.hash ($catHash) 与 Suzerain 4.0.0.1.220 ($EXPECTED_CATALOG_HASH) 不一致！"
                }
                if (-not ($NonInteractive -and $Yes)) {
                    $cont = Read-LineSafe '  是否仍要继续安装？(输入 Y 强制继续，直接回车取消)'
                    if ($cont.Trim().ToUpperInvariant() -ne 'Y') { throw '已取消安装（版本不匹配）。' }
                }
            }
        }

        # 清理此前异常中断/强装失败可能残留的临时文件（*.v5tmp* / *.v6tmp* / *.v62tmp*）
        foreach ($sweepDir in @($gameDir, $aaDir, $backupDir)) {
            if (Test-Path -LiteralPath $sweepDir -PathType Container) {
                Get-ChildItem -LiteralPath $sweepDir -Force -File -ErrorAction SilentlyContinue | Where-Object {
                    $_.Name -match '\.(v5tmp|v6tmp|v61tmp|v62tmp)(\.old)?$' -or $_.Name -match '^\.zh_v\d+_write_test_.*\.tmp$'
                } | ForEach-Object { try { Remove-PathSafe $_.FullName } catch {} }
            }
        }
        Write-Info '[步骤 3] 正在识别旧版环境并安全备份纯净原版 4.0.0.1.220 数据包（含 V3/V5/V6/V6.1 及伊扎备份自动接管与异常残留自愈）……'
        $curCoreSha = Get-Sha256Lower $targetBundle
        if ($curCoreSha -eq $manifest.core.v62_sha256) {
            Write-Ok '  [状态] 检测到目标目录已安装 哈基米汉化整合包 V6.2（刷新/增补组件模式）。'
        } elseif ($KNOWN_CORE_VERSIONS.ContainsKey($curCoreSha)) {
            Write-Ok "  [状态] 检测到当前环境为：$($KNOWN_CORE_VERSIONS[$curCoreSha])（平滑升级模式，完美兼容现有存档）。"
            if ($curCoreSha -eq '32af1a9de0aa1054fffa2166d11677d380dfcdae09c2c2e6a02ab6ca4f970286') {
                Write-Warn "  [提示] 检测到 RoR（复兴之路）第三方整合包：继续安装将以哈基米 V6.2 覆盖其 20 条自定义数据条目。"
            }
            if (-not $doCore -and $curCoreSha -ne $manifest.core.orig_sha256) {
                Write-Warn "  [注意] 您当前仅选择了安装/更新非核心文本组件，但核心文本仍为旧版（$($KNOWN_CORE_VERSIONS[$curCoreSha])）；若游戏已更新至 4.0.0.1.220，建议重跑并选 [1] 完整安装 同步升级核心库！"
            }
        } else {
            Write-Warn '  [状态] 检测到未知/第三方汉化核心数据包（平滑覆盖升级模式）。'
        }

        if ($doCore) {
            $st = Ensure-OriginalBundleBackedUp $gameDir $CORE_NAME $manifest.core.orig_sha256 $backupDir
            switch ($st) {
                'backed_up_now'   { Write-Ok '  [OK] 已备份纯净原版核心数据包至 _SuzerainZH_V62_Backup。' }
                'migrated_legacy' { Write-Ok '  [OK] 已从旧版备份无损接管纯净原版核心数据包至 _SuzerainZH_V62_Backup。' }
                'kept_v62'         { Write-Ok '  [OK] 已保留现有纯净原版核心数据包备份。' }
                'missing_orig'    { Write-Warn '  [提示] 原目录此前已被旧版汉化覆盖（如强装过 V6/旧版），无法生成 4.0.0.1.220 英文原版核心备份（完全不影响本次 V6.2 完美升级；日后如需还原英文原版，在 Steam 验证完整性即可）。' }
            }
        }

        if ($doMaps) {
            $mapBacked = 0; $mapMigrated = 0; $mapKept = 0; $mapMiss = 0
            foreach ($m in $manifest.maps) {
                $mst = Ensure-OriginalBundleBackedUp $gameDir $m.bundle $m.orig_sha256 $backupDir
                if ($mst -eq 'backed_up_now') { $mapBacked++ }
                elseif ($mst -eq 'migrated_legacy') { $mapMigrated++ }
                elseif ($mst -eq 'kept_v62') { $mapKept++ }
                else { $mapMiss++ }
            }
            Write-Ok "  [OK] 原版地图备份完成（新备份 $mapBacked 块，接管 V6.1/V6/V5/旧备份 $mapMigrated 块，保留已有 $mapKept 块，无原版 $mapMiss 块）。"
        }

        if (Test-Path -LiteralPath (Join-Path $gameDir '_NeutralLensZHBackup') -PathType Container) {
            Write-Warn '  [提示] 检测到旧版《中立之镜》AI精翻备份目录（_NeutralLensZHBackup），已自动安全保留。'
        }

        if ($doCore -or $doCE) {
            [void](Remove-LegacyMelonChoiceEffects $gameDir $manifest.legacy_melon_version_dll_sha256)
        }

        Write-Info '[步骤 4] 正在写入 V6.2 汉化、全四套 8K 地图与插件文件……'
        Assert-GameNotRunning

        if ($doCore -or $doCE) {
            Ensure-BepInExCoreDeployed $srcSuzerain $gameDir
        }
        if ($doCore) {
            Deploy-AutoTranslator $srcSuzerain $gameDir
            Copy-FileAtomic (Join-Path $srcSuzerain $REL_BUNDLE) $targetBundle $manifest.core.v62_sha256
            Write-Ok '  [OK] V6.2 核心汉化数据库与界面插件部署完成。'
        }
        if ($doMaps) {
            foreach ($m in $manifest.maps) {
                $srcM = Join-Path $srcMapsDir $m.bundle
                $dstM = Join-Path $aaDir $m.bundle
                Copy-FileAtomic $srcM $dstM $m.v6_sha256
            }
            Write-Ok "  [OK] 全部 $($manifest.maps.Count) 个 8K 汉化地图与动态覆盖层部署完成。"
        }
        if ($doCE) {
            Deploy-ChoiceEffects $srcCeDir $gameDir $manifest
            Write-Ok '  [OK] 原生 BepInEx 6 天眼通 v0.7.0 部署完成（F8 显隐 / F7 详略切换）。'
        } elseif ($doCore) {
            $existingCe = Join-Path $gameDir 'BepInEx\plugins\ChoiceEffects'
            if (Test-Path -LiteralPath $existingCe) {
                Remove-PathSafe $existingCe
                Write-Host '  已按选择移除天眼通插件（纯净汉化模式）。' -ForegroundColor Gray
            }
        }

        Write-Info '[步骤 5] 正在执行安装后完整性校验……'
        if ($doCore -or $doCE) {
            foreach ($mf in @(
                (Join-Path $gameDir 'winhttp.dll'),
                (Join-Path $gameDir 'doorstop_config.ini'),
                (Join-Path $gameDir 'BepInEx\config\BepInEx.cfg'),
                (Join-Path $gameDir 'BepInEx\unity-libs\6000.3.27.zip'),
                (Join-Path $gameDir 'dotnet\coreclr.dll')
            )) {
                if (-not (Test-Path -LiteralPath $mf -PathType Leaf)) { throw "缺少关键运行文件：$mf（请检查杀毒软件是否误删）" }
            }
        }
        if ($doCore) {
            if ((Get-Sha256Lower $targetBundle) -ne $manifest.core.v62_sha256) {
                throw '安装后核心数据包校验异常！请检查杀毒软件是否拦截。'
            }
            $atCfg = Join-Path $gameDir 'BepInEx\config\AutoTranslatorConfig.ini'
            if (-not (Test-Path -LiteralPath $atCfg -PathType Leaf)) { throw "缺少界面翻译配置文件：$atCfg" }
        }
        if ($doMaps) {
            foreach ($m in $manifest.maps) {
                $dstM = Join-Path $aaDir $m.bundle
                if ((Get-Sha256Lower $dstM) -ne $m.v6_sha256) { throw "地图文件校验异常：$($m.name)" }
            }
        }
        if ($doCE) {
            if ((Get-Sha256Lower (Join-Path $gameDir 'BepInEx\plugins\ChoiceEffects\ChoiceEffects.BepInEx.dll')) -ne $manifest.choice_effects.dll_sha256) {
                throw '天眼通插件校验异常！'
            }
            if ((Get-Sha256Lower (Join-Path $gameDir 'BepInEx\plugins\ChoiceEffects\choice_effects.json')) -ne $manifest.choice_effects.json_sha256) {
                throw '天眼通数据集校验异常！'
            }
            if ($manifest.choice_effects.newtonsoft_sha256 -and ((Get-Sha256Lower (Join-Path $gameDir 'BepInEx\plugins\ChoiceEffects\Newtonsoft.Json.dll')) -ne $manifest.choice_effects.newtonsoft_sha256)) {
                throw '天眼通依赖库 Newtonsoft.Json.dll 校验异常！'
            }
        }

        Write-Host ''
        Write-Ok '========================================================================'
        Write-Ok '   [安装成功！] 宗主国 4.00 哈基米汉化整合包 V6.2 已部署完成！'
        Write-Ok '========================================================================'
        Write-Host '  使用提示：' -ForegroundColor White
        Write-Host '   1. 首次启动游戏时 BepInEx 6 会在后台离线生成 Unity 6 适配缓存，' -ForegroundColor Gray
        Write-Host '      黑屏/加载等待约 15~30 秒属正常现象，之后每次启动都会秒开！' -ForegroundColor Gray
        if ($doMaps) {
            Write-Host '   2. 已实装全四套 8K 汉化地图（索德兰本体+里齐亚+中立视角+世界地图，含全部 15 个动态领土层）。' -ForegroundColor Gray
        }
        if ($doCE) {
            Write-Host '   3. 天眼通 v0.7.0 已生效（465 变量极性纠错、结局紫色提示、对话预览、无需额外运行库）：' -ForegroundColor Gray
            Write-Host '      ▶ 游戏中按 【F8】 一键隐藏 / 显示所有选项标注；按 【F7】 实时切换 详细 / 精简 模式！' -ForegroundColor Yellow
            Write-Host '      ▶ 更多细粒度开关可在 BepInEx\config\ChoiceEffects.cfg 中自由配置。' -ForegroundColor Gray
        }
        Write-Host '   4. 支持直接读取 V1~V6.1 / 伊扎版 / 英文原版旧存档无缝续玩！' -ForegroundColor Gray
        Write-Host '   5. 如需分项卸载或彻底还原英文原版，随时双击「一键卸载.bat」即可。' -ForegroundColor Gray
        Write-Host ''
    } else {
        # --- UNINSTALL FLOW ---
        $mode = $UninstallMode
        if (-not $mode) {
            if ($NonInteractive -or $Yes) {
                $mode = 'all'
            } else {
                Write-Host ''
                Write-Host '  请选择卸载 / 还原方式：' -ForegroundColor White
                Write-Host '    [1] 仅卸载天眼通 Mod（保留 V6.2 汉化文本与全套 8K 汉化地图）' -ForegroundColor Cyan
                Write-Host '    [2] 仅还原全部地图为英文原版（还原 33 块地图数据包，保留中文文本与天眼通）' -ForegroundColor Cyan
                Write-Host '    [3] 卸载汉化包但保留天眼通（还原全部文本与地图，仅留天眼通运行）' -ForegroundColor Yellow
                Write-Host '    [4] 彻底一键卸载还原（还原全部 34 个原版数据包 + 清除全部插件与备份）' -ForegroundColor Red
                Write-Host '    [Q] 取消退出' -ForegroundColor Gray
                Write-Host ''
                $sel = (Read-LineSafe '  请输入编号 (1-4，输入 Q 取消)').Trim().ToUpperInvariant()
                switch ($sel) {
                    '1' { $mode = 'ce_only' }
                    '2' { $mode = 'maps_only' }
                    '3' { $mode = 'zh_keep_ce' }
                    '4' { $mode = 'all' }
                    'Q' { throw '用户已取消操作。' }
                    default { throw "无效选项：$sel" }
                }
            }
        }

        Assert-GameNotRunning

        if ($mode -eq 'ce_only') {
            Write-Info '[步骤 2] 正在卸载天眼通 Mod（保留 V6.2 汉化文本与地图）……'
            Remove-PathSafe (Join-Path $gameDir 'BepInEx\plugins\ChoiceEffects')
            Remove-PathSafe (Join-Path $gameDir 'BepInEx\config\ChoiceEffects.cfg')
            [void](Remove-LegacyMelonChoiceEffects $gameDir $manifest.legacy_melon_version_dll_sha256)
            Write-Ok '========================================================================'
            Write-Ok '   [卸载完成！] 已彻底移除天眼通 Mod，V6.2 汉化与全套汉化地图完好保留！'
            Write-Ok '========================================================================'
        } elseif ($mode -eq 'maps_only') {
            Write-Info "[步骤 2] 正在还原全部 $($manifest.maps.Count) 块地图与动态覆盖层数据包为纯净原版……"
            $restored = 0; $alreadyOrig = 0; $missingBak = 0
            foreach ($m in $manifest.maps) {
                $dstM = Join-Path $aaDir $m.bundle
                if ((Test-Path -LiteralPath $dstM -PathType Leaf) -and ((Get-Sha256Lower $dstM) -eq $m.orig_sha256)) {
                    $alreadyOrig++
                } else {
                    $bak = Find-VerifiedOriginalBundle $gameDir $m.bundle $m.orig_sha256 $backupDir
                    if ($bak) {
                        Copy-FileAtomic $bak $dstM $m.orig_sha256
                        $restored++
                    } else {
                        $missingBak++
                    }
                }
            }
            Write-Ok "  还原统计：已恢复 $restored 块，原本即原版 $alreadyOrig 块，缺少备份 $missingBak 块。"
            if ($missingBak -gt 0) {
                Write-Warn '  [提示] 部分地图缺少原版备份，如需完全恢复请在 Steam 验证游戏文件完整性后重装纯文本汉化。'
            } else {
                Write-Ok '========================================================================'
                Write-Ok '   [还原完成！] 全部 33 块地图已恢复为纯净原版，V6.2 文本汉化与天眼通完好保留！'
                Write-Ok '========================================================================'
            }
        } elseif ($mode -eq 'zh_keep_ce') {
            Write-Info '[步骤 2] 正在还原文本与全部地图为英文原版，同时保留天眼通 Mod……'
            $missingList = New-Object System.Collections.Generic.List[string]
            if ((Get-Sha256Lower $targetBundle) -ne $manifest.core.orig_sha256) {
                $bakCore = Find-VerifiedOriginalBundle $gameDir $CORE_NAME $manifest.core.orig_sha256 $backupDir
                if ($bakCore) { Copy-FileAtomic $bakCore $targetBundle $manifest.core.orig_sha256 }
                else { $missingList.Add($CORE_NAME) }
            }
            foreach ($m in $manifest.maps) {
                $dstM = Join-Path $aaDir $m.bundle
                $isOrig = (Test-Path -LiteralPath $dstM -PathType Leaf) -and ((Get-Sha256Lower $dstM) -eq $m.orig_sha256)
                if (-not $isOrig) {
                    $bak = Find-VerifiedOriginalBundle $gameDir $m.bundle $m.orig_sha256 $backupDir
                    if ($bak) { Copy-FileAtomic $bak $dstM $m.orig_sha256 }
                    else { $missingList.Add($m.bundle) }
                }
            }
            foreach ($p in @(
                'BepInEx\Translation',
                'BepInEx\plugins\XUnity.AutoTranslator',
                'BepInEx\plugins\XUnity.ResourceRedirector',
                'BepInEx\config\AutoTranslatorConfig.ini',
                'BepInEx\config\gravydevsupreme.xunity.resourceredirector.cfg'
            )) {
                Remove-PathSafe (Join-Path $gameDir $p)
            }
            Write-Ok '========================================================================'
            Write-Ok '   [完成！] 已卸除汉化文本与地图，原生天眼通 v0.7.0 仍可正常运行！'
            if ($missingList.Count -gt 0) {
                Write-Warn "   [附注] 有 $($missingList.Count) 个数据包无原版备份，建议在 Steam 验证完整性后再仅装天眼通。"
            }
            Write-Ok '========================================================================'
        } else {
            Write-Info '[步骤 2] 正在从原版备份恢复全部 34 个核心与地图数据包……'
            $missingList = New-Object System.Collections.Generic.List[string]

            if ((Get-Sha256Lower $targetBundle) -ne $manifest.core.orig_sha256) {
                $bakCore = Find-VerifiedOriginalBundle $gameDir $CORE_NAME $manifest.core.orig_sha256 $backupDir
                if ($bakCore) {
                    Copy-FileAtomic $bakCore $targetBundle $manifest.core.orig_sha256
                    Write-Ok '  [OK] 核心数据包已还原为纯净 4.00 英文原版。'
                } else {
                    $missingList.Add($CORE_NAME)
                }
            } else {
                Write-Ok '  [OK] 核心数据包已是纯净原版。'
            }

            $mapRest = 0
            foreach ($m in $manifest.maps) {
                $dstM = Join-Path $aaDir $m.bundle
                $isOrig = (Test-Path -LiteralPath $dstM -PathType Leaf) -and ((Get-Sha256Lower $dstM) -eq $m.orig_sha256)
                if (-not $isOrig) {
                    $bak = Find-VerifiedOriginalBundle $gameDir $m.bundle $m.orig_sha256 $backupDir
                    if ($bak) {
                        Copy-FileAtomic $bak $dstM $m.orig_sha256
                        $mapRest++
                    } elseif (Test-Path -LiteralPath $dstM -PathType Leaf) {
                        $missingList.Add($m.bundle)
                    }
                }
            }
            if ($mapRest -gt 0) { Write-Ok "  [OK] 已还原 $mapRest 个汉化地图数据包为纯净原版。" }

            Write-Info '[步骤 3] 正在彻底清理 BepInEx、天眼通及全部旧版备份残留……'
            [void](Remove-LegacyMelonChoiceEffects $gameDir $manifest.legacy_melon_version_dll_sha256)
            foreach ($rmDir in @('BepInEx', 'dotnet', '_SuzerainZH_V62_Backup', '_SuzerainZH_V61_Backup', '_SuzerainZH_V6_Backup', '_SuzerainZH_V5_Backup', '_SuzerainZH_V3_Backup')) {
                $p = Join-Path $gameDir $rmDir
                if (Test-Path -LiteralPath $p) {
                    Remove-PathSafe $p
                    Write-Host "  已移除目录：$rmDir" -ForegroundColor Gray
                }
            }
            foreach ($rmFile in @('winhttp.dll', 'doorstop_config.ini', ($REL_BUNDLE + '.原版备份'))) {
                $p = Join-Path $gameDir $rmFile
                if (Test-Path -LiteralPath $p -PathType Leaf) {
                    Remove-PathSafe $p
                    Write-Host "  已移除文件：$rmFile" -ForegroundColor Gray
                }
            }

            Write-Host ''
            if ($missingList.Count -eq 0) {
                Write-Ok '========================================================================'
                Write-Ok '   [彻底卸载完成！] 游戏已 100% 恢复为纯净 Steam 4.00 英文原版！'
                Write-Ok '========================================================================'
            } else {
                Write-Warn '========================================================================'
                Write-Warn "   [插件已彻底清除] 有 $($missingList.Count) 个数据包安装前已被无备份旧汉化覆盖："
                Write-Warn '   请在 Steam 右键 Suzerain -> 属性 -> 已安装文件 -> 验证游戏文件的完整性'
                Write-Warn '========================================================================'
            }
        }
        Write-Host ''
    }
    exit 0
} catch {
    Write-Host ''
    Write-Err '========================================================================'
    Write-Err "  [操作未完成] $($_.Exception.Message)"
    Write-Err '========================================================================'
    Write-Host ''
    exit 1
}
