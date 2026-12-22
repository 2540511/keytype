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

$dist = Join-Path $PSScriptRoot "dist"
$legacyDir = Join-Path $dist "KeyType"
if (Test-Path $legacyDir) {
    Remove-Item -LiteralPath $legacyDir -Recurse -Force -ErrorAction SilentlyContinue
}
Get-ChildItem $dist -Filter "KeyType-*.zip" -ErrorAction SilentlyContinue |
    Remove-Item -Force -ErrorAction SilentlyContinue

$icon = Join-Path $PSScriptRoot "assets\keytype.ico"
$license = Join-Path $PSScriptRoot "LICENSE"
$versionFile = Join-Path $PSScriptRoot "version_info.txt"
$appFile = Join-Path $PSScriptRoot "app.py"
$output = Join-Path $dist "KeyType.exe"

Write-Host "打包中（单文件 exe，无控制台）..." -ForegroundColor Yellow
python -m PyInstaller `
    --noconfirm `
    --clean `
    --onefile `
    --windowed `
    --name KeyType `
    --icon $icon `
    --add-data "$icon;assets" `
    --add-data "$license;." `
    --version-file $versionFile `
    --distpath $dist `
    --workpath "build" `
    --specpath "build" `
    $appFile

if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $output)) {
    throw "PyInstaller 打包失败。"
}

$size = [math]::Round((Get-Item -LiteralPath $output).Length / 1MB, 1)
Write-Host ""
Write-Host "完成：$output（$size MB）" -ForegroundColor Green
Write-Host "这是单个便携 exe，直接双击即可运行。" -ForegroundColor Green
