using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace ProcessWatchdog
{
    internal static class ProcessExtensions
    {
        public static async Task<bool> WaitForInputIdleAsync(this Process process, int timeoutMs, CancellationToken ct)
        {
            if (process is null) throw new ArgumentNullException(nameof(process));
            if (process.HasExited) return false;

            return await Task.Run(() =>
            {
                try
                {
                    var sw = Stopwatch.StartNew();
                    const int slice = 200;
                    while (sw.ElapsedMilliseconds < timeoutMs && !ct.IsCancellationRequested)
                    {
                        if (process.WaitForInputIdle(slice))
                            return true;
                        if (process.HasExited)
                            return false;
                    }
                    return false;
                }
                catch (InvalidOperationException)
                {
                    // Non-GUI process; treat as ready.
                    return true;
                }
            }, ct).ConfigureAwait(false);
        }
    }
}