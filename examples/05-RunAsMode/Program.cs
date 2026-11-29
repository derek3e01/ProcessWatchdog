using System;
using System.Threading.Tasks;
using ProcessWatchdog;

// Shows how RunAsAdmin / RunAs decide elevation. Pass "admin" to actually launch elevated (triggers a UAC prompt).
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var legacy = new AppLaunchInfo { RunAsAdmin = true };
        var overridden = new AppLaunchInfo { RunAsAdmin = true, RunAs = RunAsMode.User };
        var explicitAdmin = new AppLaunchInfo { RunAs = RunAsMode.Admin };
        var normal = new AppLaunchInfo();

        Console.WriteLine($"RunAsAdmin=true                  -> elevated: {legacy.EffectiveRunAsAdmin}");
        Console.WriteLine($"RunAsAdmin=true, RunAs=User      -> elevated: {overridden.EffectiveRunAsAdmin} (RunAs wins)");
        Console.WriteLine($"RunAs=Admin                      -> elevated: {explicitAdmin.EffectiveRunAsAdmin}");
        Console.WriteLine($"defaults                         -> elevated: {normal.EffectiveRunAsAdmin}");

        var app = new AppLaunchInfo
        {
            DisplayName = "Notepad",
            ExeCandidates = { @"%SystemRoot%\system32\notepad.exe" },
            RunAs = args.Length > 0 && args[0].Equals("admin", StringComparison.OrdinalIgnoreCase) ? RunAsMode.Admin : RunAsMode.User,
            UseShellExecute = true, // required for elevation ("runas" verb)
            ReadyTimeoutMs = 0,     // an elevated process cannot be waited on from a non-elevated one
        };

        try
        {
            await ProcessRunner.LaunchAsync(app);
            Console.WriteLine($"Launched with RunAs={app.RunAs}.");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("UAC prompt was declined.");
        }
        return 0;
    }
}
