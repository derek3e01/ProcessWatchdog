using System;
using System.IO;
using System.Threading.Tasks;
using ProcessWatchdog;

// A config file overrides what was detected from the files themselves. Nothing is launched.
internal static class Program
{
    private static async Task<int> Main()
    {
        var root = Path.Combine(Path.GetTempPath(), "processwatchdog-example-08");
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "a.bat"), "@echo a\r\n");
        File.WriteAllText(Path.Combine(root, "b.bat"), "@echo b\r\n");
        File.WriteAllText(Path.Combine(root, "c.bat"), "@echo c\r\n");

        // Entries match on file name (no directory) or full path. runAs: Default | User | Admin.
        var config = new AppCatalog();
        config.Apps.Add(new AppLaunchInfo { ExeCandidates = { "a.bat" }, RunAs = RunAsMode.Admin });
        config.Apps.Add(new AppLaunchInfo { ExeCandidates = { Path.Combine(root, "b.bat") }, RunAs = RunAsMode.User, Arguments = "/custom" });
        var configPath = Path.Combine(root, "overrides.json");
        await ProcessRunner.SaveCatalogAsync(config, configPath);

        var without = await ProcessRunner.LoadDirectoryAsync(new DirectoryRunOptions { DirectoryPath = root, Extensions = new[] { ".bat" } });
        var with = await ProcessRunner.LoadDirectoryAsync(new DirectoryRunOptions { DirectoryPath = root, Extensions = new[] { ".bat" }, ConfigPath = configPath });

        Console.WriteLine("file   without config   with config");
        for (var i = 0; i < with.Apps.Count; i++)
            Console.WriteLine($"{with.Apps[i].DisplayName,-6} {without.Apps[i].RunAs,-16} {with.Apps[i].RunAs} {with.Apps[i].Arguments}");

        // To run with the config: set ConfigPath and RunAll = true.
        // await ProcessRunner.LoadAndRunDirectoryAsync(new DirectoryRunOptions { DirectoryPath = root, ConfigPath = configPath });
        Console.WriteLine($"\nConfig file written to {configPath}");
        return 0;
    }
}
