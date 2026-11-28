namespace DotNETworkTool.Common.NetworkModels
{
    public class Host
    {
        public string IP { get; set; } = string.Empty;
        public string? MAC { get; set; }
        public string Vendor { get; set; } = "Unknown";
        public string HostName { get; set; } = "Unknown";
    }
}
