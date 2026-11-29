using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ProcessWatchdog;

// Launches every app from a JSON catalog unconditionally (even if already running).
// Usage: 03-LaunchAll.exe [path\to\apps.json]   (defaults to config\apps.json)
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var path = args.FirstOrDefault() ?? Path.Combine(FindRepoRoot(), "config", "apps.json");
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"Config not found: {path}");
            return 2;
        }

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60)); // cancel the whole run after 60 s
        try
        {
            var catalog = await ProcessRunner.LoadCatalogAsync(path, cts.Token);

            // Launch a single entry.
            var first = catalog.Apps.FirstOrDefault();
            if (first != null)
            {
                var p = await ProcessRunner.LaunchAsync(first, cts.Token);
                Console.WriteLine($"LaunchAsync: {first.DisplayName} -> PID {p?.Id.ToString() ?? "n/a"}");
            }

            // Launch everything (concurrently).
            var all = await ProcessRunner.LaunchAllAsync(catalog, cts.Token);
            Console.WriteLine($"LaunchAllAsync started {all.Count(x => x != null)} process(es).");
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Canceled (timeout, or the UAC prompt was declined).");
            return 1;
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ProcessWatchdog.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? Environment.CurrentDirectory;
    }
}
