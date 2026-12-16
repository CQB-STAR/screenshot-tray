$ErrorActionPreference = "Stop"
$dotnet = Join-Path $PSScriptRoot ".dotnet\dotnet.exe"
if (-not (Test-Path -LiteralPath $dotnet)) { $dotnet = "dotnet" }
$release = Join-Path $PSScriptRoot "release"
$project = Join-Path $PSScriptRoot "截图暂存盒.csproj"
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
New-Item -ItemType Directory -Path $release -Force | Out-Null
& $dotnet publish $project -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=None -o $release
if ($LASTEXITCODE -ne 0) { throw "Publish failed with exit code $LASTEXITCODE" }
$archive = Join-Path $release "ScreenshotTray-v$version-win-x64.zip"
$files = (Join-Path $release "ScreenshotTray.exe"), (Join-Path $PSScriptRoot "README.md"), (Join-Path $PSScriptRoot "LICENSE")
Compress-Archive -LiteralPath $files -DestinationPath $archive -CompressionLevel Optimal -Force
Write-Host "Release package created at $archive"
