using System;
using System.IO;
using System.Threading.Tasks;
using ProcessWatchdog;

// Builds a catalog in code, saves it to JSON, and loads it back.
// Nothing is launched by this example.
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var path = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "processwatchdog-example-apps.json");

        var catalog = new AppCatalog();
        catalog.Apps.Add(new AppLaunchInfo
        {
            Id = "notepad",
            DisplayName = "Notepad",
            ExeCandidates = { @"%SystemRoot%\system32\notepad.exe" }, // tried in order; first existing file wins
            ProcessNameMatches = { "notepad" },                      // used to detect "already running"
            Arguments = string.Empty,
            RunAsAdmin = false,
            AttachIfRunning = true,
            ReadyTimeoutMs = 5000,
            PostStartDelayMs = 250,
            RetryCount = 3,
        });

        await ProcessRunner.SaveCatalogAsync(catalog, path);
        Console.WriteLine($"Saved catalog to {path}");

        var loaded = await ProcessRunner.LoadCatalogAsync(path);
        foreach (var app in loaded.Apps)
            Console.WriteLine($"Loaded '{app.DisplayName}' ({app.Id}) -> {string.Join(";", app.ExeCandidates)}");

        Console.WriteLine();
        Console.WriteLine(File.ReadAllText(path));
        return 0;
    }
}
