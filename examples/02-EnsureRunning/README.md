# 02 - Ensure running

Uses `IsRunningAsync`, `EnsureRunningAsync` and `EnsureAllAsync` to start an app only when it is not already running.

## Run
```powershell
dotnet run --project examples\02-EnsureRunning
```
This opens Notepad once (re-running the example does not open another while one is open). Close Notepad to repeat.

## Behavior
- `IsRunningAsync` returns true when any process name in `ProcessNameMatches` is running. With no names configured it returns false.
- `EnsureRunningAsync` skips the launch and returns `null` if the app is running and `AttachIfRunning` is true. Set `AttachIfRunning = false` to always launch.
- `EnsureAllAsync` runs `EnsureRunningAsync` for each catalog entry concurrently and returns one result per app (null = already running).

## Tips
- Always set `ProcessNameMatches`; without it, "ensure" cannot detect a running instance and behaves like a launch.
- The match is by process name only, not by path or user.
- Launched processes honor the retry, readiness and post-start-delay settings (see example 04).
