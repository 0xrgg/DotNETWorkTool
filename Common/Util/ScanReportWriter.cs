using DotNETworkTool.Common.Config;
using DotNETworkTool.Common.NetworkModels;
using System.Text.Json;

namespace DotNETworkTool.Common.Util
{
    /// <summary>
    /// Writes scan results (hosts + open ports) to a JSON file.
    /// The same file is overwritten on each save, so it always holds the latest results for this run.
    /// </summary>
    public class ScanReportWriter
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly IConsoleOutput _output;
        private readonly DateTime _startedUtc = DateTime.UtcNow;
        private string? _reportPath;

        public ScanReportWriter(IConsoleOutput output)
        {
            _output = output;
        }

        public bool Enabled { get; set; }

        /// <summary>
        /// Resolved from LOG_FILE_PATH on first use: a path with an extension is used as the file,
        /// anything else is treated as a directory. Defaults to {app dir}/Logs.
        /// </summary>
        public string ReportPath => _reportPath ??= ResolveReportPath();

        public void Save(ScanResult result)
        {
            if (!Enabled)
                return;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)!);
                File.WriteAllText(ReportPath, JsonSerializer.Serialize(result, JsonOptions));
                _output.Info($"Results written to {ReportPath}");
            }
            catch (Exception ex)
            {
                _output.Error($"Could not write results to {ReportPath}", ex);
            }
        }

        private string ResolveReportPath()
        {
            var fileName = $"NetworkScan_{_startedUtc:yyyyMMdd_HHmmss}.json";
            var configured = ToolConfig.LOG_FILE_PATH?.Trim();

            if (string.IsNullOrEmpty(configured))
                return Path.Combine(AppContext.BaseDirectory, "Logs", fileName);

            return Path.HasExtension(configured)
                ? Path.GetFullPath(configured)
                : Path.Combine(Path.GetFullPath(configured), fileName);
        }
    }

    public class HostScanResult
    {
        public required Host Host { get; init; }
        public List<PortInfo> OpenPorts { get; set; } = new();
    }

    public class ScanResult
    {
        public DateTime StartedUtc { get; init; } = DateTime.UtcNow;
        public List<HostScanResult> Hosts { get; init; } = new();

        public static ScanResult FromHosts(IEnumerable<Host> hosts) =>
            new() { Hosts = hosts.Select(h => new HostScanResult { Host = h }).ToList() };

        public void SetOpenPorts(Host host, IEnumerable<PortInfo> openPorts)
        {
            var entry = Hosts.FirstOrDefault(h => h.Host.IP == host.IP);
            if (entry is null)
            {
                entry = new HostScanResult { Host = host };
                Hosts.Add(entry);
            }

            entry.OpenPorts = openPorts.ToList();
        }
    }
}
