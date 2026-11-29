using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ProcessWatchdog;

// Combines everything: load a directory, wait for a process, then run the items; plus the standalone wait helper.
internal static class Program
{
    private static async Task<int> Main()
    {
        // Standalone helper: wait for a process that will not appear, with a short timeout.
        try
        {
            await ProcessRunner.WaitForProcessesAsync(new[] { "definitely-not-running" }, timeoutMs: 1500, pollIntervalMs: 250);
        }
        catch (TimeoutException ex)
        {
            Console.WriteLine($"Expected timeout: {ex.Message}");
        }

        // Cancelable wait.
        using var cts = new CancellationTokenSource(1000);
        try
        {
            await ProcessRunner.WaitForProcessesAsync(new[] { "definitely-not-running" }, 0, 250, cts.Token);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Wait canceled.");
        }

        // Directory + wait: items run only once 'explorer' is running (it normally already is).
        var dir = Path.Combine(Path.GetTempPath(), "processwatchdog-example-10");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "after-explorer.bat"), "@echo explorer is up & timeout /t 2 >nul\r\n");

        var result = await ProcessRunner.LoadAndRunDirectoryAsync(new DirectoryRunOptions
        {
            DirectoryPath = dir,
            Extensions = new[] { ".bat" },
            WaitForProcesses = { "explorer" },
            WaitForProcessTimeoutMs = 10000,
        });
        Console.WriteLine($"Ran {result.Catalog.Apps.Count} item(s) after the dependency was running.");
        return 0;
    }
}
