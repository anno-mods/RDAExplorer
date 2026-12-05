param(
    [ValidateSet("win-x64", "win-x86", "win-arm64")]
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$destination = Join-Path $root "build/release-$Runtime"
if (Test-Path $destination) { Remove-Item $destination -Recurse -Force }
New-Item $destination -ItemType Directory -Force | Out-Null

# Publishing includes runtime configuration, dependencies, and WPF resources.
# Separate folders avoid overwriting applications' dependency files.
foreach ($project in @("RDAExplorerGUI", "FileDBGenerator", "FileDBTool", "Unrda")) {
    dotnet publish "$root/src/$project/$project.csproj" `
        --configuration Release --runtime $Runtime --self-contained true `
        --output "$destination/$project"
    if ($LASTEXITCODE -ne 0) { throw "Failed to publish $project" }
}

$version = (Get-Item "$destination/RDAExplorerGUI/RDAExplorerGUI.exe").VersionInfo.ProductVersion
$archiveName = Join-Path $root "build/RDAExplorer-$version-$Runtime.zip"
Compress-Archive -Path "$destination/*" -DestinationPath $archiveName -Force
Write-Host "Created $archiveName"
