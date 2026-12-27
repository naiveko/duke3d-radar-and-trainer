param(
    [string]$CscPath = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    [string]$Source = (Join-Path $PSScriptRoot 'src\Duke3DRadar.cs'),
    [string]$OutDir = (Join-Path $PSScriptRoot 'bin')
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $CscPath)) { throw "找不到 csc.exe：$CscPath" }
if (-not (Test-Path -LiteralPath $Source)) { throw "找不到源文件：$Source" }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# 旧版 csc 对含空格和中文的路径有时解析异常，先复制到无空格临时目录编译。
$work = Join-Path $env:TEMP 'Duke3DRadarBuild'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$srcCopy = Join-Path $work 'Duke3DRadar.cs'
$outExe = Join-Path $work 'Duke3DRadar.exe'
Copy-Item -LiteralPath $Source -Destination $srcCopy -Force

$argsList = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    "/out:$outExe",
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
)
$argsList += $srcCopy

& $CscPath @argsList
if ($LASTEXITCODE -ne 0) { throw "编译失败（csc exit $LASTEXITCODE）" }
Copy-Item -LiteralPath $outExe -Destination (Join-Path $OutDir 'Duke3DRadar.exe') -Force

$ini = Join-Path $OutDir 'Duke3DRadar.ini'
if (-not (Test-Path -LiteralPath $ini)) {
    @'
; Duke3D 雷达 Mod 配置文件（UTF-8）
[General]
Enabled=true
ShowEnemies=true
ShowSecrets=true
ShowKeys=true
ShowDistance=true
ShowSummary=true
MarkerScale=1.00
ToggleKey=GRAVE
Fov=90
ScanIntervalMs=200

[Diagnostics]
VerboseLog=false
'@ | Set-Content -LiteralPath $ini -Encoding UTF8
}
Write-Host "已编译： $(Join-Path $OutDir 'Duke3DRadar.exe')"