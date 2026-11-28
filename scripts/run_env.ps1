# Example temporary environment variables for the current session only
$env:PROCESS_WATCHDOG_VERBOSE = "1"
$env:PROCESS_WATCHDOG_CONFIG = (Resolve-Path "$PSScriptRoot\..\config\apps.json").Path
Write-Host "Temp env set:`n  PROCESS_WATCHDOG_VERBOSE=$env:PROCESS_WATCHDOG_VERBOSE`n  PROCESS_WATCHDOG_CONFIG=$env:PROCESS_WATCHDOG_CONFIG"