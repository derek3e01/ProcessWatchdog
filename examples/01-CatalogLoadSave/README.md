# 01 - Catalog load/save

Shows how to describe applications with `AppLaunchInfo`, store them in an `AppCatalog`, and round-trip the catalog through JSON with `ProcessRunner.SaveCatalogAsync` and `ProcessRunner.LoadCatalogAsync`.

## What it demonstrates
- Every commonly used `AppLaunchInfo` property (`ExeCandidates`, `ProcessNameMatches`, `Arguments`, `RunAsAdmin`, `AttachIfRunning`, `ReadyTimeoutMs`, `PostStartDelayMs`, `RetryCount`).
- The JSON produced for a catalog (property names are camelCase, e.g. `exeCandidates`).

## Run
```powershell
dotnet run --project examples\01-CatalogLoadSave            # writes to %TEMP%
dotnet run --project examples\01-CatalogLoadSave -- C:\temp\apps.json
```
Optional argument: output JSON path. Nothing is launched.

## Tips
- `ExeCandidates` and `WorkingDirectory` support environment variables such as `%SystemRoot%`.
- List several `ExeCandidates` (for example 64-bit and 32-bit install paths); the first existing one is used.
- `ProcessNameMatches` entries may include or omit `.exe`; the extension is stripped before matching.
- Defaults come from the model: `UseShellExecute=true`, `AttachIfRunning=true`, `ReadyTimeoutMs=15000`, `RetryCount=3`.
- A ready-made catalog lives in `config\apps.json`.
