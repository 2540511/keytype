# KeyType build script
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

Write-Host "== KeyType build (single exe) ==" -ForegroundColor Cyan

if (-not (Get-Command python -ErrorAction SilentlyContinue)) {
    throw "没有找到 python，请先安装 Python 3.10+。"
}

python -c "import tkinter" 2>$null
if ($LASTEXITCODE -ne 0) {
    throw "当前 Python 缺少 tkinter，请安装带 Tcl/Tk 的 Python。"
}

python -c "import PyInstaller" 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "安装 PyInstaller..." -ForegroundColor Yellow
    python -m pip install --disable-pip-version-check -r requirements-dev.txt
}

if (-not (Test-Path "assets\keytype.ico")) {
    Write-Host "生成图标..." -ForegroundColor Yellow
    python tools\make_icon.py
}

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "找不到 .NET Framework 4 的 csc.exe，无法编译单文件启动器。"
}

$dist = Join-Path $PSScriptRoot "dist"
$buildDir = Join-Path $PSScriptRoot "build"
$appDist = Join-Path $buildDir "appdist"
$workDir = Join-Path $buildDir "pyi"
if (Test-Path $buildDir) {
    Remove-Item -LiteralPath $buildDir -Recurse -Force -ErrorAction SilentlyContinue
}
if (Test-Path $dist) {
    Get-ChildItem -LiteralPath $dist -Force -ErrorAction SilentlyContinue |
        Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
}
New-Item -ItemType Directory -Force $buildDir | Out-Null

$icon = Join-Path $PSScriptRoot "assets\keytype.ico"
$license = Join-Path $PSScriptRoot "LICENSE"
$versionFile = Join-Path $PSScriptRoot "version_info.txt"
$appFile = Join-Path $PSScriptRoot "app.py"

Write-Host "1/3 打包运行组件（onedir，无控制台）..." -ForegroundColor Yellow
python -m PyInstaller `
    --noconfirm `
    --clean `
    --onedir `
    --windowed `
    --name KeyType `
    --icon $icon `
    --add-data "$icon;assets" `
    --add-data "$license;." `
    --version-file $versionFile `
    --distpath $appDist `
    --workpath $workDir `
    --specpath $workDir `
    $appFile

$appDir = Join-Path $appDist "KeyType"
if ($LASTEXITCODE -ne 0 -or -not (Test-Path (Join-Path $appDir "KeyType.exe"))) {
    throw "PyInstaller 打包失败。"
}

Write-Host "2/3 压缩运行组件..." -ForegroundColor Yellow
$payload = Join-Path $buildDir "KeyTypePayload.zip"
Compress-Archive -Path (Join-Path $appDir "*") -DestinationPath $payload -CompressionLevel Optimal -Force
if (-not (Test-Path -LiteralPath $payload)) {
    throw "压缩运行组件失败。"
}

Write-Host "3/3 编译单文件启动器..." -ForegroundColor Yellow
New-Item -ItemType Directory -Force $dist | Out-Null
$output = Join-Path $dist "KeyType.exe"
$launcher = Join-Path $PSScriptRoot "launcher\KeyTypeLauncher.cs"
& $csc /nologo /target:winexe /optimize+ "/out:$output" "/win32icon:$icon" "/resource:$payload,KeyTypePayload.zip" /r:System.dll /r:System.Core.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll $launcher
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $output)) {
    throw "启动器编译失败。"
}

$size = [math]::Round((Get-Item -LiteralPath $output).Length / 1MB, 1)
Write-Host ""
Write-Host "完成：$output（$size MB）" -ForegroundColor Green
Write-Host "这是单个便携 exe；首次启动会自动准备运行环境，之后直接复用。" -ForegroundColor Green
