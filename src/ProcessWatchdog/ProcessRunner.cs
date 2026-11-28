using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Polly;
using Polly.Retry;

namespace ProcessWatchdog
{
    /// <summary>Loads, launches and monitors applications described by <see cref="AppLaunchInfo"/>.</summary>
    public sealed partial class ProcessRunner
    {
        private static readonly Random _rng = new Random();

        /// <summary>Loads an <see cref="AppCatalog"/> from a JSON file.</summary>
        /// <param name="jsonPath">Path to the JSON file.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The loaded catalog.</returns>
        public static async Task<AppCatalog> LoadCatalogAsync(string jsonPath, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(jsonPath)) throw new ArgumentNullException(nameof(jsonPath));
            using var fs = File.Open(jsonPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var sr = new StreamReader(fs);
            var json = await sr.ReadToEndAsync().ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            var catalog = JsonConvert.DeserializeObject<AppCatalog>(json) ?? new AppCatalog();
            return catalog;
        }

        /// <summary>Saves an <see cref="AppCatalog"/> to a JSON file.</summary>
        /// <param name="catalog">The catalog to save.</param>
        /// <param name="jsonPath">Destination file path.</param>
        /// <param name="ct">Cancellation token.</param>
        public static async Task SaveCatalogAsync(AppCatalog catalog, string jsonPath, CancellationToken ct = default)
        {
            if (catalog is null) throw new ArgumentNullException(nameof(catalog));
            if (string.IsNullOrWhiteSpace(jsonPath)) throw new ArgumentNullException(nameof(jsonPath));
            var json = JsonConvert.SerializeObject(catalog, Formatting.Indented);
            using var fs = File.Open(jsonPath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var sw = new StreamWriter(fs);
            ct.ThrowIfCancellationRequested();
            await sw.WriteAsync(json).ConfigureAwait(false);
        }

        /// <summary>Determines whether any process matching the app's <see cref="AppLaunchInfo.ProcessNameMatches"/> is running.</summary>
        /// <param name="app">The application to check.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>True if a matching process is running.</returns>
        public static Task<bool> IsRunningAsync(AppLaunchInfo app, CancellationToken ct = default)
        {
            if (app is null) throw new ArgumentNullException(nameof(app));
            return Task.Run(() =>
            {
                var normalized = (app.ProcessNameMatches ?? new List<string>()).Select(n =>
                    Path.GetFileNameWithoutExtension(Environment.ExpandEnvironmentVariables(n)).Trim())
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                if (normalized.Length == 0)
                    return false;

                foreach (var name in normalized)
                {
                    if (ct.IsCancellationRequested) return false;
                    var procs = SafeGetProcessesByName(name);
                    if (procs.Length > 0) return true;
                }
                return false;
            }, ct);
        }

        /// <summary>Launches the app unless it is already running (when attach is enabled), after any configured process waits.</summary>
        /// <param name="app">The application to ensure is running.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The started process, or null if it was already running.</returns>
        public static async Task<Process?> EnsureRunningAsync(AppLaunchInfo app, CancellationToken ct = default)
        {
            if (app is null) throw new ArgumentNullException(nameof(app));

            await WaitForDependenciesAsync(app, ct).ConfigureAwait(false);

            if (app.AttachIfRunning && await IsRunningAsync(app, ct).ConfigureAwait(false))
            {
                return null; // already running
            }

            return await LaunchWithPolicyAsync(app, ct).ConfigureAwait(false);
        }

        /// <summary>Launches the app (after any configured process waits) without checking whether it is already running.</summary>
        /// <param name="app">The application to launch.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The started process, if any.</returns>
        public static async Task<Process?> LaunchAsync(AppLaunchInfo app, CancellationToken ct = default)
        {
            if (app is null) throw new ArgumentNullException(nameof(app));
            await WaitForDependenciesAsync(app, ct).ConfigureAwait(false);
            return await LaunchWithPolicyAsync(app, ct).ConfigureAwait(false);
        }

        /// <summary>Runs <see cref="EnsureRunningAsync"/> for every app in the catalog.</summary>
        /// <param name="catalog">The catalog of apps.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The started processes (null where already running).</returns>
        public static async Task<List<Process?>> EnsureAllAsync(AppCatalog catalog, CancellationToken ct = default)
        {
            if (catalog is null) throw new ArgumentNullException(nameof(catalog));
            var tasks = catalog.Apps.Select(a => EnsureRunningAsync(a, ct));
            var results = await Task.WhenAll(tasks).ConfigureAwait(false);
            return results.ToList();
        }

        /// <summary>Runs <see cref="LaunchAsync"/> for every app in the catalog.</summary>
        /// <param name="catalog">The catalog of apps.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The started processes.</returns>
        public static async Task<List<Process?>> LaunchAllAsync(AppCatalog catalog, CancellationToken ct = default)
        {
            if (catalog is null) throw new ArgumentNullException(nameof(catalog));
            var tasks = catalog.Apps.Select(a => LaunchAsync(a, ct));
            var results = await Task.WhenAll(tasks).ConfigureAwait(false);
            return results.ToList();
        }

        private static async Task<Process?> LaunchWithPolicyAsync(AppLaunchInfo app, CancellationToken ct)
        {
            var policy = BuildRetryPolicy(app);

            return await policy.ExecuteAsync(async (ct2) =>
            {
                ct2.ThrowIfCancellationRequested();

                var exe = ResolveFirstExistingPath(app.ExeCandidates);
                if (exe is null && app.UseShellExecute)
                {
                    exe = app.ExeCandidates.FirstOrDefault();
                }
                if (string.IsNullOrWhiteSpace(exe))
                    throw new FileNotFoundException("No valid executable candidate was found.", string.Join(";", app.ExeCandidates ?? new List<string>()));

                var psi = new ProcessStartInfo
                {
                    FileName = Environment.ExpandEnvironmentVariables(exe),
                    Arguments = app.Arguments ?? string.Empty,
                    WorkingDirectory = string.IsNullOrWhiteSpace(app.WorkingDirectory) ? Path.GetDirectoryName(Environment.ExpandEnvironmentVariables(exe)) ?? Environment.CurrentDirectory
                                       : Environment.ExpandEnvironmentVariables(app.WorkingDirectory),
                    UseShellExecute = app.UseShellExecute,
                };
                if (app.UseShellExecute && app.EffectiveRunAsAdmin)
                {
                    psi.Verb = "runas";
                }

                var process = await Task.Run(() =>
                {
                    try
                    {
                        return Process.Start(psi);
                    }
                    catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
                    {
                        throw new OperationCanceledException("Launch canceled by user (UAC).", ex);
                    }
                }, ct2).ConfigureAwait(false);

                if (process == null)
                    throw new InvalidOperationException("Process failed to start (unknown reason).");

                var readyTimeout = Math.Max(app.ReadyTimeoutMs, 0);
                if (readyTimeout > 0)
                {
                    var ready = await process.WaitForInputIdleAsync(readyTimeout, ct2).ConfigureAwait(false);
                    if (!ready)
                    {
                        TryTerminateProcess(process);
                        throw new TimeoutException($"Process '{app.DisplayName}' did not reach input-idle within {readyTimeout} ms.");
                    }
                }

                if (app.PostStartDelayMs > 0)
                {
                    await Task.Delay(app.PostStartDelayMs, ct2).ConfigureAwait(false);
                }

                return process;
            }, ct).ConfigureAwait(false);
        }

        private static ResiliencePipeline<Process?> BuildRetryPolicy(AppLaunchInfo app)
        {
            var retryCount = Math.Max(0, app.RetryCount);
            if (retryCount == 0)
            {
                return new ResiliencePipelineBuilder<Process?>().Build();
            }

            var baseBackoff = Math.Max(0, app.RetryBaseBackoffMs);
            var jitterMax = Math.Max(0, app.RetryJitterMs);

            var builder = new ResiliencePipelineBuilder<Process?>();
            var shouldHandle = new PredicateBuilder<Process?>()
                .Handle<TimeoutException>()
                .Handle<FileNotFoundException>()
                .Handle<InvalidOperationException>()
                .Handle<Win32Exception>()
                .Handle<Exception>(ex => ex is not OperationCanceledException)
                .Build();

            builder.AddRetry(new RetryStrategyOptions<Process?>
            {
                MaxRetryAttempts = retryCount,
                DelayGenerator = args =>
                {
                    var attempt = Math.Max(1, args.AttemptNumber);
                    var expo = TimeSpan.FromMilliseconds(baseBackoff * Math.Pow(2, attempt - 1));
                    var jitter = TimeSpan.FromMilliseconds(jitterMax == 0 ? 0 : _rng.Next(0, jitterMax + 1));
                    return new ValueTask<TimeSpan?>(expo + jitter);
                },
                ShouldHandle = args => new ValueTask<bool>(shouldHandle(args.Outcome)),
                OnRetry = args =>
                {
                    Debug.WriteLine($"[Retry] Attempt {args.AttemptNumber} after error: {args.Outcome.Exception?.GetType().Name}: {args.Outcome.Exception?.Message}");
                    return default;
                }
            });

            return builder.Build();
        }

        private static string? ResolveFirstExistingPath(IEnumerable<string>? candidates)
        {
            if (candidates == null) return null;
            foreach (var c in candidates)
            {
                if (string.IsNullOrWhiteSpace(c)) continue;
                var p = Environment.ExpandEnvironmentVariables(c.Trim());
                if (File.Exists(p)) return p;
            }
            return null;
        }

        private static Process[] SafeGetProcessesByName(string name)
        {
            try { return Process.GetProcessesByName(name); }
            catch { return Array.Empty<Process>(); }
        }

        private static void TryTerminateProcess(Process p)
        {
            try { if (!p.HasExited) p.Kill(); }
            catch { /* best effort */ }
        }
    }
}