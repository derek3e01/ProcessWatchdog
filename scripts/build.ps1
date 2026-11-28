param(
  [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"

Write-Host "==> Restoring NuGet packages..."
dotnet restore "$PSScriptRoot\..\ProcessWatchdog.sln"

Write-Host "==> Building solution ($Configuration)..."
dotnet build "$PSScriptRoot\..\ProcessWatchdog.sln" -c $Configuration

$sample = Join-Path $PSScriptRoot "..\samples\ProcessWatchdog.Sample\bin\$Configuration\net481\ProcessWatchdog.Sample.exe"
$config = Resolve-Path "$PSScriptRoot\..\config\apps.json"

if (Test-Path $sample) {
  Write-Host "==> Running sample in ENSURE mode..."
  & $sample "ensure" "$config"
  Write-Host "==> Running sample in LAUNCH mode..."
  & $sample "launch" "$config"
} else {
  Write-Warning "Sample executable not found at $sample"
}