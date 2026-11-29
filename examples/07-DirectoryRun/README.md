# 07 - Load and run a directory

Demonstrates `ProcessRunner.LoadAndRunDirectoryAsync`, in both of its forms, and running a loaded catalog yourself.

| Parameter | Default | Meaning |
|---|---|---|
| `directoryPath` | required | Folder to scan (environment variables expanded). |
| `extensions` | `.lnk .url .bat .cmd .ps1 .exe` | Extensions to include. |
| `recursive` | `false` | Include sub-folders. |
| `runAll` | `true` | Run the loaded items; `false` only loads. |
| `options` | `null` | Optional `DirectoryRunOptions` for `ConfigPath`, `WaitForProcesses`, `WaitForProcessTimeoutMs`. |

The returned `DirectoryRunResult` has `Catalog` (what was loaded, including run-as, arguments and working directory) and `Processes` (empty when `runAll` is false).

## Run
```powershell
dotnet run --project examples\07-DirectoryRun
dotnet run --project examples\07-DirectoryRun -- "D:\Tools\StartMe"
```
**Warning:** with a real directory this starts every matching file, and any item marked as administrator shows a UAC prompt. The default sample runs harmless batch files; the example runs them more than once on purpose.

## Tips
- Items run concurrently. Use example 09 for ordering by process dependency.
- The explicit arguments override the same properties of an `options` object you pass in.
- `DirectoryNotFoundException` is thrown for a missing folder.
- Not-elevated items run as the current user with default permissions; elevation only happens when detected or configured (examples 05, 06, 08).
