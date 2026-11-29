using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ProcessWatchdog;

// The "final" function: load a directory and run everything in it.
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var dir = args.Length > 0 ? args[0] : CreateSampleFolder();

        // 1) Explicit arguments: path, extensions, recursive (default false), runAll (default true).
        var dryRun = await ProcessRunner.LoadAndRunDirectoryAsync(dir, new[] { ".bat", ".cmd" }, recursive: true, runAll: false);
        Console.WriteLine($"Dry run: loaded {dryRun.Catalog.Apps.Count} item(s), started {dryRun.Processes.Count}.");

        // 2) Options object: everything is a property.
        var result = await ProcessRunner.LoadAndRunDirectoryAsync(new DirectoryRunOptions
        {
            DirectoryPath = dir,
            Extensions = new[] { ".bat", ".cmd" },
            Recursive = true,
            RunAll = true,
        });
        Console.WriteLine($"Ran {result.Catalog.Apps.Count} item(s); {result.Processes.Count(p => p != null)} process handle(s) returned.");

        // 3) Load first, tweak, then run the loaded object yourself.
        var catalog = await ProcessRunner.LoadDirectoryAsync(new DirectoryRunOptions { DirectoryPath = dir, Extensions = new[] { ".bat" } });
        foreach (var app in catalog.Apps) app.PostStartDelayMs = 200;
        await ProcessRunner.LaunchAllAsync(catalog);
        return 0;
    }

    private static string CreateSampleFolder()
    {
        var root = Path.Combine(Path.GetTempPath(), "processwatchdog-example-07");
        Directory.CreateDirectory(Path.Combine(root, "sub"));
        File.WriteAllText(Path.Combine(root, "one.bat"), "@echo one & timeout /t 2 >nul\r\n");
        File.WriteAllText(Path.Combine(root, "two.cmd"), "@echo two & timeout /t 2 >nul\r\n");
        File.WriteAllText(Path.Combine(root, "sub", "three.bat"), "@echo three & timeout /t 2 >nul\r\n");
        Console.WriteLine($"Created sample folder {root}");
        return root;
    }
}
