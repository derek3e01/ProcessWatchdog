# 08 - Config file overrides

Shows `DirectoryRunOptions.ConfigPath`: a JSON `AppCatalog` whose entries override the elevation (and other settings) detected from the files.

## Precedence
1. Default: run as the current user, not elevated.
2. Detected from the file: shortcut "Run as administrator", or a compatibility "Run as administrator" entry for the target (current user or all users).
3. **Config entry (highest):** if an entry matches the item, its `runAs` / `runAsAdmin` replaces the detected value.

## Matching rules
An item matches the first config entry where any of `exeCandidates` or `targetPath` equals the item's target (or source file):
- a bare name such as `"a.bat"` or `"notepad.exe"` matches by file name;
- a path (environment variables allowed) matches by full path, case-insensitive.

For a `.lnk` the target is the shortcut's destination program, so one entry covers every shortcut pointing to it.

## Settings copied from a matching entry
`runAs`/`runAsAdmin`, `arguments`, `workingDirectory`, `displayName`, `processNameMatches`, `waitForProcesses` (+ timeout), `waitPollIntervalMs`, `postStartDelayMs`, `readyTimeoutMs`, `attachIfRunning` and the retry settings.

## Run
```powershell
dotnet run --project examples\08-ConfigOverride
```
Prints a before/after table and writes `overrides.json` to `%TEMP%\processwatchdog-example-08` so you can inspect the format.

## Tips
- An entry that omits `runAs` and `runAsAdmin` means "run as user": it also **removes** detected elevation. Use `"runAs": "Default"` to document the intent.
- JSON enum values are strings: `"runAs": "Admin"`.
- Because retry/ready settings are copied as a group, set them explicitly in each entry you rely on.
