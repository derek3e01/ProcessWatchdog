using System;
using System.Collections.Generic;
using System.Diagnostics;
using Newtonsoft.Json;

namespace ProcessWatchdog
{
    /// <summary>
    /// Describes how to launch and identify a single application/process.
    /// </summary>
    public sealed class AppLaunchInfo
    {
        /// <summary>Gets or sets the identifier for this application.</summary>
        [JsonProperty("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>Gets or sets the application's display name.</summary>
        [JsonProperty("displayName")]
        public string DisplayName { get; set; } = "Unnamed App";

        /// <summary>Gets or sets the executable paths to try, in order.</summary>
        [JsonProperty("exeCandidates")]
        public List<string> ExeCandidates { get; set; } = new List<string>();

        /// <summary>Gets or sets the command-line arguments passed to the application.</summary>
        [JsonProperty("arguments")]
        public string? Arguments { get; set; }

        /// <summary>Gets or sets the working directory for the launched process.</summary>
        [JsonProperty("workingDirectory")]
        public string? WorkingDirectory { get; set; }

        /// <summary>Gets or sets whether to launch the process using the operating system shell.</summary>
        [JsonProperty("useShellExecute")]
        public bool UseShellExecute { get; set; } = true;

        /// <summary>Gets or sets whether to request elevation when launching through the shell.</summary>
        [JsonProperty("runAsAdmin")]
        public bool RunAsAdmin { get; set; } = false;

        /// <summary>Gets or sets the process names used to detect an already running application.</summary>
        [JsonProperty("processNameMatches")]
        public List<string> ProcessNameMatches { get; set; } = new List<string>();

        /// <summary>Gets or sets the delay in milliseconds after starting the process.</summary>
        [JsonProperty("postStartDelayMs")]
        public int PostStartDelayMs { get; set; } = 0;

        /// <summary>Gets or sets the input-idle wait timeout in milliseconds; zero disables the wait.</summary>
        [JsonProperty("readyTimeoutMs")]
        public int ReadyTimeoutMs { get; set; } = 15000;

        /// <summary>Gets or sets whether to skip launching when a matching process is already running.</summary>
        [JsonProperty("attachIfRunning")]
        public bool AttachIfRunning { get; set; } = true;

        /// <summary>Gets or sets the maximum number of retries after a launch failure.</summary>
        [JsonProperty("retryCount")]
        public int RetryCount { get; set; } = 3;

        /// <summary>Gets or sets the base retry backoff in milliseconds.</summary>
        [JsonProperty("retryBaseBackoffMs")]
        public int RetryBaseBackoffMs { get; set; } = 400;

        /// <summary>Gets or sets the maximum random jitter added to retry delays in milliseconds.</summary>
        [JsonProperty("retryJitterMs")]
        public int RetryJitterMs { get; set; } = 150;

        /// <summary>Gets or sets the explicit elevation mode. When null, <see cref="RunAsAdmin"/> is used.</summary>
        [JsonProperty("runAs", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(Newtonsoft.Json.Converters.StringEnumConverter))]
        public RunAsMode? RunAs { get; set; }

        /// <summary>Gets or sets the resolved target (program, script or URL) this item represents; used to match config entries.</summary>
        [JsonProperty("targetPath", NullValueHandling = NullValueHandling.Ignore)]
        public string? TargetPath { get; set; }

        /// <summary>Gets or sets the file (.lnk, .url, .bat, ...) this item was loaded from.</summary>
        [JsonProperty("sourcePath", NullValueHandling = NullValueHandling.Ignore)]
        public string? SourcePath { get; set; }

        /// <summary>Gets or sets process names that must all be running before this item is launched.</summary>
        [JsonProperty("waitForProcesses")]
        public List<string> WaitForProcesses { get; set; } = new List<string>();

        /// <summary>Gets or sets the maximum time in milliseconds to wait for <see cref="WaitForProcesses"/>; zero waits indefinitely.</summary>
        [JsonProperty("waitForProcessTimeoutMs")]
        public int WaitForProcessTimeoutMs { get; set; } = 0;

        /// <summary>Gets or sets the polling interval in milliseconds while waiting for other processes.</summary>
        [JsonProperty("waitPollIntervalMs")]
        public int WaitPollIntervalMs { get; set; } = 1000;

        /// <summary>Gets whether this item should launch elevated.</summary>
        [JsonIgnore]
        public bool EffectiveRunAsAdmin => RunAs.HasValue ? RunAs.Value == RunAsMode.Admin : RunAsAdmin;
    }

    /// <summary>Elevation mode for a launch item.</summary>
    public enum RunAsMode
    {
        /// <summary>Default permissions (not elevated).</summary>
        Default,
        /// <summary>Run as the current user (not elevated).</summary>
        User,
        /// <summary>Run elevated as administrator.</summary>
        Admin
    }

    /// <summary>Options for loading and running items from a directory.</summary>
    public sealed class DirectoryRunOptions
    {
        /// <summary>Gets or sets the directory to scan.</summary>
        public string DirectoryPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the file extensions to search for. Defaults to .lnk, .url, .bat, .cmd, .ps1, .exe.</summary>
        public string[]? Extensions { get; set; }

        /// <summary>Gets or sets whether to search subdirectories.</summary>
        public bool Recursive { get; set; } = false;

        /// <summary>Gets or sets whether to run the loaded items.</summary>
        public bool RunAll { get; set; } = true;

        /// <summary>Gets or sets an optional JSON config (<see cref="AppCatalog"/>) whose entries override detected run-as settings.</summary>
        public string? ConfigPath { get; set; }

        /// <summary>Gets or sets process names that every loaded item waits for before running (unless its config entry sets its own).</summary>
        public List<string> WaitForProcesses { get; set; } = new List<string>();

        /// <summary>Gets or sets the wait timeout in milliseconds applied with <see cref="WaitForProcesses"/>; zero waits indefinitely.</summary>
        public int WaitForProcessTimeoutMs { get; set; } = 0;
    }

    /// <summary>Result of <see cref="ProcessRunner.LoadAndRunDirectoryAsync(DirectoryRunOptions, System.Threading.CancellationToken)"/>.</summary>
    public sealed class DirectoryRunResult
    {
        /// <summary>Gets or sets the loaded items.</summary>
        public AppCatalog Catalog { get; set; } = new AppCatalog();

        /// <summary>Gets or sets the started processes (null entries for items that were not started or have no process handle). Empty when RunAll is false.</summary>
        public List<Process?> Processes { get; set; } = new List<Process?>();
    }

    /// <summary>Contains the applications to be monitored or launched.</summary>
    public sealed class AppCatalog
    {
        /// <summary>Gets or sets the application launch configurations in this catalog.</summary>
        [JsonProperty("apps")]
        public List<AppLaunchInfo> Apps { get; set; } = new List<AppLaunchInfo>();
    }
}