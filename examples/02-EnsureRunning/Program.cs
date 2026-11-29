using System;
using System.Linq;
using System.Threading.Tasks;
using ProcessWatchdog;

// Checks whether apps are running, then starts only the ones that are not.
internal static class Program
{
    private static async Task<int> Main()
    {
        var notepad = new AppLaunchInfo
        {
            DisplayName = "Notepad",
            ExeCandidates = { @"%SystemRoot%\system32\notepad.exe" },
            ProcessNameMatches = { "notepad" },
            ReadyTimeoutMs = 5000,
        };

        Console.WriteLine($"Notepad running before: {await ProcessRunner.IsRunningAsync(notepad)}");

        // Single app: returns null when it was already running (AttachIfRunning = true).
        var started = await ProcessRunner.EnsureRunningAsync(notepad);
        Console.WriteLine(started is null ? "Already running; nothing started." : $"Started PID {started.Id}.");

        // Second call is a no-op because the first one started it.
        var again = await ProcessRunner.EnsureRunningAsync(notepad);
        Console.WriteLine(again is null ? "Second call: nothing started." : "Second call: started another instance.");

        // Whole catalog at once (apps are processed concurrently).
        var catalog = new AppCatalog();
        catalog.Apps.Add(notepad);
        var results = await ProcessRunner.EnsureAllAsync(catalog);
        Console.WriteLine($"EnsureAllAsync started {results.Count(p => p != null)} app(s).");
        return 0;
    }
}
