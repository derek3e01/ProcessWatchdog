# 04 - Retry and readiness

Shows the per-app resilience settings applied by every launch.

| Property | Default | Meaning |
|---|---|---|
| `RetryCount` | 3 | Retries after a failed launch (0 = no retry policy). |
| `RetryBaseBackoffMs` | 400 | Base delay; doubles each attempt (exponential). |
| `RetryJitterMs` | 150 | Random 0..N ms added to each delay. |
| `ReadyTimeoutMs` | 15000 | Max wait for the process to become input-idle; 0 disables. |
| `PostStartDelayMs` | 0 | Extra delay after the process is ready. |

## Run
```powershell
dotnet run --project examples\04-RetryAndReadiness
```
Part 1 fails on purpose and prints the elapsed time (about 600+ ms from backoff). Part 2 opens Notepad.

## Tips
- `OperationCanceledException` (cancellation or a declined UAC prompt) is never retried.
- A GUI-less (console) process is treated as ready. If a process is slow to become idle, raise `ReadyTimeoutMs`; if the readiness check is unwanted, set it to 0 (directory-loaded items already use 0).
- If readiness times out, the process is terminated and the launch is retried; the final failure is a `TimeoutException`.
- Keep `RetryCount` low for interactive tools to avoid long waits on a real failure.
