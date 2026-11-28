using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace ProcessWatchdog
{
    public sealed partial class ProcessRunner
    {
        /// <summary>Extensions loaded when none are specified.</summary>
        public static readonly string[] DefaultExtensions = { ".lnk", ".url", ".bat", ".cmd", ".ps1", ".exe" };

        /// <summary>
        /// Loads launchable files from a directory and optionally runs them.
        /// </summary>
        /// <param name="directoryPath">Directory to scan.</param>
        /// <param name="extensions">Extensions to search for; null or empty uses <see cref="DefaultExtensions"/>.</param>
        /// <param name="recursive">Whether to search subdirectories (default false).</param>
        /// <param name="runAll">Whether to run the loaded items (default true).</param>
        /// <param name="options">Optional object carrying additional settings (config path, wait processes); its path, extensions, recursive and runAll values are replaced by the explicit arguments.</param>
        /// <param name="ct">Cancellation token.</param>

        public static Task<DirectoryRunResult> LoadAndRunDirectoryAsync(
            string directoryPath,
            string[]? extensions = null,
            bool recursive = false,
            bool runAll = true,
            DirectoryRunOptions? options = null,
            CancellationToken ct = default)
        {
            var o = options ?? new DirectoryRunOptions();
            o.DirectoryPath = directoryPath;
            o.Extensions = extensions ?? o.Extensions;
            o.Recursive = recursive;
            o.RunAll = runAll;
            return LoadAndRunDirectoryAsync(o, ct);
        }

        /// <summary>Loads launchable files from a directory per <paramref name="options"/> and optionally runs them.</summary>
        public static async Task<DirectoryRunResult> LoadAndRunDirectoryAsync(DirectoryRunOptions options, CancellationToken ct = default)
        {
            if (options is null) throw new ArgumentNullException(nameof(options));

            var catalog = await LoadDirectoryAsync(options, ct).ConfigureAwait(false);
            var result = new DirectoryRunResult { Catalog = catalog };
            if (options.RunAll)
                result.Processes = await LaunchAllAsync(catalog, ct).ConfigureAwait(false);
            return result;
        }

        /// <summary>Loads launchable files from a directory into a catalog without running them.</summary>
        public static async Task<AppCatalog> LoadDirectoryAsync(DirectoryRunOptions options, CancellationToken ct = default)
        {
            if (options is null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(options.DirectoryPath)) throw new ArgumentException("A directory path is required.", nameof(options));
            var dir = Path.GetFullPath(Environment.ExpandEnvironmentVariables(options.DirectoryPath));
            if (!Directory.Exists(dir)) throw new DirectoryNotFoundException($"Directory not found: {dir}");

            AppCatalog? config = null;
            if (!string.IsNullOrWhiteSpace(options.ConfigPath))
                config = await LoadCatalogAsync(options.ConfigPath!, ct).ConfigureAwait(false);

            var exts = new HashSet<string>(
                (options.Extensions is { Length: > 0 } ? options.Extensions : DefaultExtensions)
                    .Where(e => !string.IsNullOrWhiteSpace(e))
                    .Select(e => "." + e.Trim().TrimStart('.')),
                StringComparer.OrdinalIgnoreCase);

            var catalog = new AppCatalog();
            var files = await Task.Run(() => EnumerateFilesSafe(dir, options.Recursive, exts, ct).ToList(), ct).ConfigureAwait(false);
            foreach (var file in files)
            {
                ct.ThrowIfCancellationRequested();
                var item = BuildItem(file, options);
                if (item is null) continue;
                if (config != null) ApplyConfig(item, config);
                catalog.Apps.Add(item);
            }
            return catalog;
        }

        private static IEnumerable<string> EnumerateFilesSafe(string root, bool recursive, HashSet<string> exts, CancellationToken ct)
        {
            var pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                var current = pending.Pop();
                string[] files;
                try { files = Directory.GetFiles(current); }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException) { continue; }

                foreach (var f in files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                    if (exts.Contains(Path.GetExtension(f)))
                        yield return f;

                if (!recursive) continue;
                try
                {
                    foreach (var d in Directory.GetDirectories(current).OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
                        pending.Push(d);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException) { }
            }
        }

        private static AppLaunchInfo? BuildItem(string file, DirectoryRunOptions options)
        {
            var ext = Path.GetExtension(file).ToLowerInvariant();
            var item = new AppLaunchInfo
            {
                DisplayName = Path.GetFileNameWithoutExtension(file),
                SourcePath = file,
                TargetPath = file,
                ReadyTimeoutMs = 0,
                UseShellExecute = true,
                WaitForProcesses = new List<string>(options.WaitForProcesses ?? new List<string>()),
                WaitForProcessTimeoutMs = options.WaitForProcessTimeoutMs,
            };

            var admin = false;
            switch (ext)
            {
                case ".lnk":
                    var sc = ShellItemInspector.ReadShortcut(file);
                    var target = sc?.TargetPath is { Length: > 0 } t ? Environment.ExpandEnvironmentVariables(t) : null;
                    if (target != null && File.Exists(target))
                    {
                        item.TargetPath = target;
                        ApplyTarget(item, target, sc!.Arguments);
                        if (!string.IsNullOrWhiteSpace(sc.WorkingDirectory))
                            item.WorkingDirectory = Environment.ExpandEnvironmentVariables(sc.WorkingDirectory);
                        admin = sc.RunAsAdministrator || ShellItemInspector.HasCompatRunAsAdmin(target);
                    }
                    else
                    {
                        // Unresolvable target (folder, UWP, etc.): let the shell open the shortcut itself.
                        item.ExeCandidates.Add(file);
                        admin = sc?.RunAsAdministrator ?? false;
                    }
                    break;
                case ".url":
                    item.ExeCandidates.Add(file);
                    item.TargetPath = ReadUrlTarget(file) ?? file;
                    break;
                case ".ps1":
                case ".bat":
                case ".cmd":
                case ".exe":
                    ApplyTarget(item, file, null);
                    admin = ShellItemInspector.HasCompatRunAsAdmin(file);
                    break;
                default:
                    ApplyTarget(item, file, null);
                    break;
            }

            item.RunAs = admin ? RunAsMode.Admin : RunAsMode.Default;
            item.RunAsAdmin = admin;
            return item;
        }

        private static void ApplyTarget(AppLaunchInfo item, string target, string? args)
        {
            if (string.Equals(Path.GetExtension(target), ".ps1", StringComparison.OrdinalIgnoreCase))
            {
                item.ExeCandidates.Add("powershell.exe");
                item.Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{target}\"" + (string.IsNullOrWhiteSpace(args) ? string.Empty : " " + args);
            }
            else
            {
                item.ExeCandidates.Add(target);
                item.Arguments = string.IsNullOrWhiteSpace(args) ? null : args;
            }
            item.WorkingDirectory = Path.GetDirectoryName(target);
        }

        private static string? ReadUrlTarget(string urlFile)
        {
            try
            {
                foreach (var line in File.ReadLines(urlFile))
                    if (line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
                        return line.Substring(4).Trim();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            return null;
        }

        /// <summary>Applies the first config entry whose target matches the item; the config overrides detected elevation.</summary>
        private static void ApplyConfig(AppLaunchInfo item, AppCatalog config)
        {
            var entry = config.Apps.FirstOrDefault(c => Matches(c, item));
            if (entry is null) return;

            item.RunAs = entry.RunAs ?? (entry.RunAsAdmin ? RunAsMode.Admin : RunAsMode.User);
            item.RunAsAdmin = item.EffectiveRunAsAdmin;

            if (entry.Arguments != null) item.Arguments = entry.Arguments;
            if (!string.IsNullOrWhiteSpace(entry.WorkingDirectory)) item.WorkingDirectory = entry.WorkingDirectory;
            if (!string.IsNullOrWhiteSpace(entry.DisplayName) && entry.DisplayName != "Unnamed App") item.DisplayName = entry.DisplayName;
            if (entry.ProcessNameMatches.Count > 0) item.ProcessNameMatches = entry.ProcessNameMatches;
            if (entry.WaitForProcesses.Count > 0)
            {
                item.WaitForProcesses = entry.WaitForProcesses;
                item.WaitForProcessTimeoutMs = entry.WaitForProcessTimeoutMs;
            }
            item.WaitPollIntervalMs = entry.WaitPollIntervalMs;
            item.PostStartDelayMs = entry.PostStartDelayMs;
            item.ReadyTimeoutMs = entry.ReadyTimeoutMs;
            item.AttachIfRunning = entry.AttachIfRunning;
            item.RetryCount = entry.RetryCount;
            item.RetryBaseBackoffMs = entry.RetryBaseBackoffMs;
            item.RetryJitterMs = entry.RetryJitterMs;
        }

        private static bool Matches(AppLaunchInfo configEntry, AppLaunchInfo item)
        {
            var candidates = new List<string>(configEntry.ExeCandidates ?? new List<string>());
            if (!string.IsNullOrWhiteSpace(configEntry.TargetPath)) candidates.Add(configEntry.TargetPath!);

            foreach (var c in candidates.Where(c => !string.IsNullOrWhiteSpace(c)))
            {
                var expanded = Environment.ExpandEnvironmentVariables(c.Trim());
                var hasDir = expanded.IndexOfAny(new[] { '\\', '/' }) >= 0;
                foreach (var mine in new[] { item.TargetPath, item.SourcePath })
                {
                    if (string.IsNullOrWhiteSpace(mine)) continue;
                    if (hasDir
                        ? string.Equals(SafeFullPath(expanded), SafeFullPath(mine!), StringComparison.OrdinalIgnoreCase)
                        : string.Equals(expanded, Path.GetFileName(mine!), StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            return false;
        }

        private static string SafeFullPath(string p)
        {
            try { return Path.GetFullPath(p); } catch (Exception) { return p; }
        }

        /// <summary>Waits until every named process is running. A timeout of zero waits indefinitely.</summary>
        public static async Task WaitForProcessesAsync(IEnumerable<string>? processNames, int timeoutMs, int pollIntervalMs, CancellationToken ct = default)
        {
            var names = (processNames ?? Enumerable.Empty<string>())
                .Select(n => Path.GetFileNameWithoutExtension(Environment.ExpandEnvironmentVariables(n ?? string.Empty)).Trim())
                .Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (names.Length == 0) return;

            var poll = Math.Max(50, pollIntervalMs);
            var sw = Stopwatch.StartNew();
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                if (names.All(n => SafeGetProcessesByName(n).Length > 0)) return;
                if (timeoutMs > 0 && sw.ElapsedMilliseconds >= timeoutMs)
                    throw new TimeoutException($"Timed out after {timeoutMs} ms waiting for process(es): {string.Join(", ", names)}.");
                await Task.Delay(poll, ct).ConfigureAwait(false);
            }
        }

        private static Task WaitForDependenciesAsync(AppLaunchInfo app, CancellationToken ct)
            => app.WaitForProcesses is { Count: > 0 }
                ? WaitForProcessesAsync(app.WaitForProcesses, app.WaitForProcessTimeoutMs, app.WaitPollIntervalMs, ct)
                : Task.CompletedTask;
    }
}
