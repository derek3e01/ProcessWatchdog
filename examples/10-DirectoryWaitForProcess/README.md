# 10 - Directory run with process wait, and the standalone wait helper

Combines directory loading (`DirectoryRunOptions.WaitForProcesses`) with `ProcessRunner.WaitForProcessesAsync`.

## What it demonstrates
1. `WaitForProcessesAsync(names, timeoutMs, pollIntervalMs, ct)` on its own: throws `TimeoutException` when the timeout elapses; a timeout of 0 waits forever.
2. Cancellation through a `CancellationToken` (`OperationCanceledException`).
3. A directory run where every loaded item waits for `explorer` before starting.

## Run
```powershell
dotnet run --project examples\10-DirectoryWaitForProcess
```
Expected output: a timeout message, "Wait canceled.", then the batch file runs.

## Tips
- Names may include `.exe`; it is stripped. Environment variables are expanded.
- Use this helper to gate your own code, for example "do not start my service client until the database process is up".
- Per-item waits from a config entry replace the options-level wait for that item (example 08).
