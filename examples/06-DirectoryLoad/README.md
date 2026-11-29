# 06 - Load a directory

Uses `ProcessRunner.LoadDirectoryAsync(DirectoryRunOptions)` to turn a folder of launchable files into an `AppCatalog` **without running anything**.

## Run
```powershell
dotnet run --project examples\06-DirectoryLoad
dotnet run --project examples\06-DirectoryLoad -- "C:\Users\me\Desktop\Startup"
```
With no argument a sample folder is created in `%TEMP%\processwatchdog-example-06`.

## How each file type is loaded
| Type | Launched as | Elevation detection |
|---|---|---|
| `.lnk` | The shortcut's target, with its arguments and working directory | Shortcut "Run as administrator" flag, or a compatibility "Run as administrator" entry on the target (current user or all users) |
| `.exe` | The file | Compatibility "Run as administrator" entry |
| `.bat`, `.cmd` | The file via the shell | Compatibility entry for the file |
| `.ps1` | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File "<file>"` | Compatibility entry for the file |
| `.url` | Opened by the shell | Never elevated |

Anything not elevated is `RunAsMode.Default` (normal user permissions).

## Tips
- `Extensions` accepts values with or without a leading dot, case-insensitive. `null`/empty uses `ProcessRunner.DefaultExtensions`.
- Folders you cannot read are skipped silently; results are ordered by path.
- `.lnk` files whose target cannot be resolved to a file (folders, Store apps) are opened by the shell as-is.
- Creating `.lnk` test files requires the shell (right-click > New > Shortcut); the example does not generate them.
- Loaded items skip the readiness wait (`ReadyTimeoutMs = 0`) so console programs are not killed.
