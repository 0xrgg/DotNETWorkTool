using DotNETworkTool.Common.Config;
using DotNETworkTool.Common.Netscan;
using DotNETworkTool.Common.NetworkModels;
using DotNETworkTool.Common.Util;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace DotNETworkTool.Netscan
{
    public class NetworkScanner
    {
        // On Windows each ARP lookup blocks a thread until SendARP answers or times out (a few seconds
        // for an empty address), so this cap is what bounds the scan time.
        private const int MaxConcurrentLookups = 128;

        private readonly IConsoleOutput _output;
        private readonly ArpScan _arpScan;

        private int interfaceCount;

        private NetworkInterface[] ifaces;
        private UnicastIPAddressInformationCollection? ipAddresses;
        private IPAddress? ipAddress;
        private string subnetMask = string.Empty;

        public NetworkScanner(IConsoleOutput output, ArpScan arpScan)
        {
            _output = output;
            _arpScan = arpScan;

            ifaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(x => x.GetIPProperties().UnicastAddresses.Any(y => y.Address.GetAddressBytes() is not null))
                .ToArray();
        }

        public NetworkInterface[] FindInterfaces()
        {
            interfaceCount = ifaces.Count();

            _output.Info($"Found {interfaceCount} network interfaces");
            _output.WriteLine(CommonConsole.spacer, ConsoleColor.Yellow);

            int i = 1;

            foreach (var iface in ifaces)
            {
                ipAddresses = iface.GetIPProperties().UnicastAddresses;

                ipAddress = ipAddresses
                            .Select(x => x)
                            .Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork && u.Address.GetAddressBytes() is not null)
                            .Select(i => i.Address)
                            .FirstOrDefault();

                if (ipAddress == null) break;

                subnetMask = IPManipulator.ReturnSubnetmask(ipAddress);
                _output.WriteLine($"({i}) {iface.Name}: {ipAddress} / {subnetMask} ", ConsoleColor.Green);

                i++;
            }

            return ifaces;
        }

        public IReadOnlyList<Host> StartScan(string userInput)
        {
            subnetMask = ScanInterfaces(userInput);

            var targets = ToolConfig.CUSTOM_IP_SCAN ? GetCustomTargets() : GetSubnetTargets();

            _output.Info("Searching for hosts...");

            var stopWatch = Stopwatch.StartNew();
            var hosts = ScanHostsAsync(targets).GetAwaiter().GetResult();
            stopWatch.Stop();

            _output.Info($"Found {hosts.Count} hosts, scan completed in {FormatElapsed(stopWatch.Elapsed)}");

            return hosts;
        }

        public string ScanInterfaces(string userInput)
        {
            var iface = ifaces[int.Parse(userInput) - 1];

            try
            {
                ipAddresses = iface.GetIPProperties().UnicastAddresses;
                var ipv4Mask = ipAddresses
                    .Where(x => x.IPv4Mask.ToString() != "0.0.0.0")
                    .Select(x => x.IPv4Mask)
                    .First();

                ipAddress = ipAddresses
                            .Select(x => x)
                            .Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork)
                            .Select(i => i.Address)
                            .First();

                _output.Info($"Selected {iface.Name} on {ipAddress}/{ipv4Mask}");

                return ipv4Mask.ToString();
            }
            catch (InvalidOperationException ex)
            {
                // .First() found no IPv4 address/mask on this interface.
                throw new InvalidOperationException($"Interface '{iface.Name}' has no usable IPv4 address or subnet mask.", ex);
            }
        }

        /// <summary>
        /// Looks up every target concurrently (bounded by MaxConcurrentLookups) and returns the hosts that
        /// answered ARP, sorted by address. All state is local to the call, so repeat scans start clean.
        /// </summary>
        private async Task<IReadOnlyList<Host>> ScanHostsAsync(IReadOnlyList<IPAddress> targets)
        {
            EnsureThreadPoolCapacity(MaxConcurrentLookups);

            var found = new ConcurrentBag<Host>();
            var options = new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentLookups };

            await Parallel.ForEachAsync(targets, options, async (target, ct) =>
            {
                _output.Debug($"Trying host {target}");

                var host = await _arpScan.ScanAsync(target);
                if (host.MAC is null)
                    return;

                host.HostName = await QueryDnsAsync(target, ct);
                _output.Success($"Found host {host.IP} ({host.MAC}, {host.Vendor}, {host.HostName})");
                found.Add(host);
            });

            return found
                .OrderBy(h => h.IP.ParseIp())
                .ToList();
        }

        private List<IPAddress> GetSubnetTargets()
        {
            var subnet = SubnetsList.ReturnSubnetInfo(subnetMask);
            var segment = new IPSegment(ipAddress!.ToString(), subnet.SubnetMask);

            _output.Info($"Scanning {subnet.NumberOfHosts} addresses in {segment.NetworkAddress.ToIpString()}/{subnet.NetworkBits}");

            return segment.Hosts()
                .Select(h => IPAddress.Parse(h.ToIpString()))
                .ToList();
        }

        private List<IPAddress> GetCustomTargets()
        {
            var targets = new List<IPAddress>();

            foreach (var entry in ToolConfig.CUSTOM_IP_ADDRESSES.Where(e => !string.IsNullOrWhiteSpace(e)))
            {
                if (IPAddress.TryParse(entry.Trim(), out var address) && address.AddressFamily == AddressFamily.InterNetwork)
                    targets.Add(address);
                else
                    _output.Warning($"Skipping invalid entry in CUSTOM_IP_ADDRESSES: '{entry}'");
            }

            _output.Info($"Scanning {targets.Count} addresses from CUSTOM_IP_ADDRESSES");

            return targets.Distinct().ToList();
        }

        private async Task<string> QueryDnsAsync(IPAddress address, CancellationToken ct)
        {
            try
            {
                var entry = await Dns.GetHostEntryAsync(address.ToString(), ct);
                return string.IsNullOrEmpty(entry.HostName) ? "Unknown" : entry.HostName;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Most hosts on a LAN have no reverse DNS entry - expected, so Debug only.
                _output.Debug($"No DNS name for {address}: {ex.Message}");
                return "Unknown";
            }
        }

        /// <summary>
        /// The thread pool only adds threads slowly past its minimum. Because the Windows ARP lookup blocks,
        /// raise the minimum so all MaxConcurrentLookups workers can run straight away.
        /// </summary>
        private static void EnsureThreadPoolCapacity(int workers)
        {
            ThreadPool.GetMinThreads(out var minWorkers, out var minIo);
            if (minWorkers < workers)
                ThreadPool.SetMinThreads(workers, minIo);
        }

        private static string FormatElapsed(TimeSpan ts)
        {
            return string.Format("{0:00}:{1:00}:{2:00}.{3:00}",
                ts.Hours, ts.Minutes, ts.Seconds,
                ts.Milliseconds / 10);
        }
    }
}
