using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ProcessWatchdog;

internal static class Program
{
    // Usage:
    //   ProcessWatchdog.Sample.exe [ensure|launch] [path\to\apps.json]
    // Default mode: ensure
    private static async Task<int> Main(string[] args)
    {
        Console.WriteLine("ProcessWatchdog.Sample (net481)");
        var cts = new CancellationTokenSource();

        var mode = (args.FirstOrDefault() ?? "ensure").Trim().ToLowerInvariant();
        var pathArgIndex = (mode == "ensure" || mode == "launch") ? 1 : 0;

        if (mode != "ensure" && mode != "launch")
        {
            mode = "ensure";
        }

        var jsonPath = args.Skip(pathArgIndex).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(jsonPath))
        {
            var repoRoot = FindRepoRoot();
            jsonPath = Path.Combine(repoRoot, "config", "apps.json");
        }

        if (!File.Exists(jsonPath))
        {
            Console.Error.WriteLine($"Config file not found: {jsonPath}");
            return 2;
        }

        try
        {
            var catalog = await ProcessRunner.LoadCatalogAsync(jsonPath, cts.Token);
            int launched = 0;

            if (mode == "launch")
            {
                var results = await ProcessRunner.LaunchAllAsync(catalog, cts.Token);
                launched = results.Count(p => p != null);
                Console.WriteLine($"Launch mode: started {launched} app(s).");
            }
            else
            {
                var results = await ProcessRunner.EnsureAllAsync(catalog, cts.Token);
                launched = results.Count(p => p != null);
                Console.WriteLine($"Ensure mode: launched {launched} app(s); others already running or skipped.");
            }

            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Operation canceled.");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 3;
        }
    }

    private static string FindRepoRoot()
    {
        // naive probe: walk up from current directory until you see ProcessWatchdog.sln
        var dir = new DirectoryInfo(Environment.CurrentDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ProcessWatchdog.sln")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? Environment.CurrentDirectory;
    }
}