using System;
using System.IO;
using System.Threading.Tasks;
using ProcessWatchdog;

// Loads launchable files from a directory WITHOUT running them and prints what was detected.
// Usage: 06-DirectoryLoad.exe [directory]   (default: a generated temp folder)
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var dir = args.Length > 0 ? args[0] : CreateSampleFolder();

        // Top-level only, default extensions (.lnk .url .bat .cmd .ps1 .exe).
        var flat = await ProcessRunner.LoadDirectoryAsync(new DirectoryRunOptions { DirectoryPath = dir });
        Print("Non-recursive", flat);

        // Recursive, restricted to .bat and .ps1 (leading dot optional).
        var deep = await ProcessRunner.LoadDirectoryAsync(new DirectoryRunOptions
        {
            DirectoryPath = dir,
            Recursive = true,
            Extensions = new[] { "bat", ".ps1" },
        });
        Print("Recursive, .bat/.ps1 only", deep);
        return 0;
    }

    private static void Print(string title, AppCatalog catalog)
    {
        Console.WriteLine($"== {title}: {catalog.Apps.Count} item(s)");
        foreach (var a in catalog.Apps)
            Console.WriteLine($"  {a.DisplayName,-12} runAs={a.RunAs,-8} exe={string.Join(";", a.ExeCandidates)} args={a.Arguments}\n  {"",12} source={a.SourcePath}");
    }

    private static string CreateSampleFolder()
    {
        var root = Path.Combine(Path.GetTempPath(), "processwatchdog-example-06");
        Directory.CreateDirectory(Path.Combine(root, "sub"));
        File.WriteAllText(Path.Combine(root, "hello.bat"), "@echo hello\r\n");
        File.WriteAllText(Path.Combine(root, "task.cmd"), "@echo task\r\n");
        File.WriteAllText(Path.Combine(root, "script.ps1"), "Write-Host 'script'\r\n");
        File.WriteAllText(Path.Combine(root, "site.url"), "[InternetShortcut]\r\nURL=https://example.com/\r\n");
        File.WriteAllText(Path.Combine(root, "sub", "nested.bat"), "@echo nested\r\n");
        Console.WriteLine($"Created sample folder {root}\n");
        return root;
    }
}
