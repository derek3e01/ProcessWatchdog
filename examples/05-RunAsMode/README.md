# 05 - Run as user / admin

Explains how elevation is chosen for an `AppLaunchInfo`.

- `RunAsAdmin` (bool): the original flag.
- `RunAs` (`RunAsMode?`: `Default`, `User`, `Admin`): when set it wins over `RunAsAdmin`.
- `EffectiveRunAsAdmin`: the computed result used at launch time.
- Elevation uses the shell `runas` verb, so it needs `UseShellExecute = true`.

## Run
```powershell
dotnet run --project examples\05-RunAsMode           # prints the table, launches Notepad as the current user
dotnet run --project examples\05-RunAsMode -- admin  # launches elevated (UAC prompt)
```

## Tips
- Elevated children cannot be inspected by a non-elevated parent: set `ReadyTimeoutMs = 0` for admin items to avoid access errors from the input-idle wait.
- Declining UAC raises `OperationCanceledException`, which is not retried.
- ProcessWatchdog does **not** de-elevate: if the host is already elevated, "user" items inherit that elevation.
- In JSON use `"runAs": "Admin"` (string enum) or `"runAsAdmin": true`.
- When loading from a directory, `RunAs` is detected automatically (see example 06) and can be overridden with a config file (example 08).
