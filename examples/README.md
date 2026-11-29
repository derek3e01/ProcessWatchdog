# ProcessWatchdog examples

Each folder is a standalone console project (.NET Framework 4.8.1) that references `src\ProcessWatchdog`. See the README in each folder for details.

| # | Example | Shows |
|---|---|---|
| 01 | [CatalogLoadSave](01-CatalogLoadSave\README.md) | `AppLaunchInfo`, `AppCatalog`, JSON save/load |
| 02 | [EnsureRunning](02-EnsureRunning\README.md) | `IsRunningAsync`, `EnsureRunningAsync`, `EnsureAllAsync` |
| 03 | [LaunchAll](03-LaunchAll\README.md) | `LaunchAsync`, `LaunchAllAsync`, cancellation |
| 04 | [RetryAndReadiness](04-RetryAndReadiness\README.md) | Retry/backoff, readiness wait, post-start delay |
| 05 | [RunAsMode](05-RunAsMode\README.md) | `RunAsAdmin`, `RunAs`, `EffectiveRunAsAdmin`, UAC |
| 06 | [DirectoryLoad](06-DirectoryLoad\README.md) | `LoadDirectoryAsync`, `.lnk/.url/.bat/.cmd/.ps1/.exe` detection |
| 07 | [DirectoryRun](07-DirectoryRun\README.md) | `LoadAndRunDirectoryAsync` (both forms) |
| 08 | [ConfigOverride](08-ConfigOverride\README.md) | Config file overriding run-as and settings |
| 09 | [WaitForProcess](09-WaitForProcess\README.md) | Wait for another process before launching |
| 10 | [DirectoryWaitForProcess](10-DirectoryWaitForProcess\README.md) | `WaitForProcessesAsync`, directory runs with waits |

## Run
```powershell
dotnet run --project examples\02-EnsureRunning
```
Examples 02, 03, 04, 05, 07, 09 and 10 start real programs. Examples 01, 06 and 08 only load and print.
