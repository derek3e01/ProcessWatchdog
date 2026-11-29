using System;
using System.Diagnostics;
using System.Threading.Tasks;
using ProcessWatchdog;

// Notepad is configured to wait until another process is running ("ping" stands in for calc.exe,
// which is a Store app on modern Windows). The helper process starts after 5 seconds.
internal static class Program
{
    private static async Task<int> Main()
    {
        var notepad = new AppLaunchInfo
        {
            DisplayName = "Notepad",
            ExeCandidates = { @"%SystemRoot%\system32\notepad.exe" },
            ProcessNameMatches = { "notepad" },
            WaitForProcesses = { "ping" },   // all listed processes must be running
            WaitForProcessTimeoutMs = 30000, // 0 = wait forever
            WaitPollIntervalMs = 500,
            ReadyTimeoutMs = 5000,
        };

        // Start the awaited process later, in the background.
        _ = Task.Run(async () =>
        {
            await Task.Delay(5000);
            Console.WriteLine("Starting the 'ping' helper...");
            Process.Start(new ProcessStartInfo("ping.exe", "-n 20 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true });
        });

        Console.WriteLine("Notepad is waiting for 'ping' to run...");
        var sw = Stopwatch.StartNew();
        try
        {
            var p = await ProcessRunner.EnsureRunningAsync(notepad); // LaunchAsync / *AllAsync wait too
            Console.WriteLine($"Waited {sw.Elapsed.TotalSeconds:F1}s; Notepad {(p is null ? "was already running" : "started, PID " + p.Id)}.");
        }
        catch (TimeoutException ex)
        {
            Console.WriteLine(ex.Message);
        }
        return 0;
    }
}
