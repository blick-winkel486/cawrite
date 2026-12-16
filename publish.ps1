# CaWrite 一键发布脚本：Release / self-contained / win-x64 / 单文件
# 用法：在项目根目录（本脚本所在目录）执行  .\publish.ps1

$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'src\CaWrite\CaWrite.csproj'
$output  = Join-Path $PSScriptRoot 'publish'
$configSource = Join-Path $PSScriptRoot 'src\CaWrite\bin\Debug\net8.0-windows\config.json'

Write-Host '==> 发布中（Release / self-contained / win-x64 / single-file / R2R）...'
dotnet publish $project `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:PublishReadyToRun=true `
    -o $output

if ($LASTEXITCODE -ne 0) {
    throw "发布失败，dotnet publish 退出码 $LASTEXITCODE"
}

# 带上当前调好的配置；若不想覆盖 publish 里手改过的 config，可注释掉下面这段。
if (Test-Path $configSource) {
    Copy-Item $configSource (Join-Path $output 'config.json') -Force
}

$exe = Get-Item (Join-Path $output 'CaWrite.exe')
Write-Host ("==> 完成：{0}  ({1:N2} MB)" -f $exe.FullName, ($exe.Length / 1MB))
Write-Host '提示：托盘图标右键可退出旧实例后再运行新版；单实例互斥只允许一个进程。'
