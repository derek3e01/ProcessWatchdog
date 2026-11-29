# 03 - Launch all

Uses `LaunchAsync` and `LaunchAllAsync` to start apps from a JSON catalog regardless of whether they are already running.

## Run
```powershell
dotnet run --project examples\03-LaunchAll
dotnet run --project examples\03-LaunchAll -- C:\path\to\apps.json
```
With the default `config\apps.json` this opens Notepad and Paint (the first entry is launched twice: once individually, once with the whole catalog).

## Behavior
- `LaunchAsync` waits for any `WaitForProcesses` (example 09), then starts the app. It never checks `AttachIfRunning`.
- `LaunchAllAsync` launches all entries concurrently and returns a list of `Process?`.
- With `UseShellExecute = true` (default) a process handle can be `null` or short-lived for documents/shortcuts handled by an existing process.

## Tips
- Pass a `CancellationToken`; canceling (or declining a UAC prompt) surfaces as `OperationCanceledException`.
- Prefer `EnsureAllAsync` (example 02) for "keep these running" scenarios.
