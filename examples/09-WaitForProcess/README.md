# 09 - Wait for another process

An item can wait for other processes to be running before it launches.

Example from the request: `notepad.exe` is configured with `WaitForProcesses = { "calc" }`. While calc is not running, Notepad is held. When calc appears, Notepad launches with its normal config.

| Property | Default | Meaning |
|---|---|---|
| `WaitForProcesses` | empty | Process names that must **all** be running. `.exe` is optional. |
| `WaitForProcessTimeoutMs` | 0 | Give up after this long with `TimeoutException`; 0 waits forever. |
| `WaitPollIntervalMs` | 1000 | How often to check (minimum 50). |

The wait applies to `LaunchAsync`, `EnsureRunningAsync`, `LaunchAllAsync`, `EnsureAllAsync` and directory runs. It happens before the "already running?" check. Items wait independently, so the others are not blocked.

## Run
```powershell
dotnet run --project examples\09-WaitForProcess
```
The example waits for `ping` (which it starts itself after 5 seconds) so it works without manual steps. Replace `"ping"` with `"calc"` and start Calculator manually to try the original scenario. Modern Calculator's process is named `CalculatorApp`, not `calc`.

## Directory runs and JSON
```csharp
new DirectoryRunOptions { DirectoryPath = dir, WaitForProcesses = { "explorer" }, WaitForProcessTimeoutMs = 60000 }
```
Applies to every loaded item unless its config entry defines its own `waitForProcesses`. In JSON use `"waitForProcesses": ["calc"]`.

## Tips
- Use a timeout (and catch `TimeoutException`) in unattended scenarios; the wait is cancelable via `CancellationToken`.
- Match uses the process name only (`Process.GetProcessesByName`).
