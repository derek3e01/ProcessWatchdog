using System;
using System.Collections.Generic;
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
    }

    /// <summary>Contains the applications to be monitored or launched.</summary>
    public sealed class AppCatalog
    {
        /// <summary>Gets or sets the application launch configurations in this catalog.</summary>
        [JsonProperty("apps")]
        public List<AppLaunchInfo> Apps { get; set; } = new List<AppLaunchInfo>();
    }
}