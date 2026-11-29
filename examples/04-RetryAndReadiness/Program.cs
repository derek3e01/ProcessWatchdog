using System;
using System.Diagnostics;
using System.Threading.Tasks;
using ProcessWatchdog;

// Demonstrates the retry/backoff policy, input-idle readiness wait and post-start delay.
internal static class Program
{
    private static async Task<int> Main()
    {
        // 1) A launch that cannot succeed: the file does not exist, so it is retried with exponential backoff + jitter.
        var missing = new AppLaunchInfo
        {
            DisplayName = "Missing app",
            ExeCandidates = { @"C:\does\not\exist.exe" },
            UseShellExecute = false, // with shell execute the first candidate is passed to the shell as-is
            RetryCount = 2,          // 1 initial try + 2 retries
            RetryBaseBackoffMs = 200, // delays: ~200 ms, ~400 ms (+ random jitter)
            RetryJitterMs = 50,
        };

        var sw = Stopwatch.StartNew();
        try
        {
            await ProcessRunner.LaunchAsync(missing);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed after retries in {sw.ElapsedMilliseconds} ms: {ex.GetType().Name}: {ex.Message}");
        }

        // 2) A GUI app with readiness wait and post-start delay.
        var notepad = new AppLaunchInfo
        {
            DisplayName = "Notepad",
            ExeCandidates = { @"%SystemRoot%\system32\notepad.exe" },
            UseShellExecute = true,
            ReadyTimeoutMs = 5000,   // wait up to 5 s for input idle (0 disables); on timeout the process is killed and retried
            PostStartDelayMs = 500,  // extra pause after it is ready
            RetryCount = 0,          // 0 disables the retry policy
        };
        var p = await ProcessRunner.LaunchAsync(notepad);
        Console.WriteLine($"Notepad started: PID {p?.Id}");
        return 0;
    }
}
