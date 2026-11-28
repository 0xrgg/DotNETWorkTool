using DotNETworkTool.Common.Config;
using DotNETworkTool.Common.NetworkModels;
using DotNETworkTool.Common.Util;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace DotNETworkTool.Common.HostTools
{
    public class PortScanner
    {
        private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(1);
        private const int MaxConcurrentConnections = 100;

        private readonly IConsoleOutput _output;

        public PortScanner(IConsoleOutput output)
        {
            _output = output;
        }

        /// <summary>
        /// Tries a TCP connect to every target port on the host and returns the open ones, sorted by port number.
        /// Every call works on its own lists, so results never carry over between hosts.
        /// </summary>
        public IReadOnlyList<PortInfo> CheckHost(string ipAddress)
        {
            var address = IPAddress.Parse(ipAddress);
            var targetPorts = ToolConfig.CUSTOM_PORT_SCAN ? CreatePortList() : LoadPortList();

            _output.Info($"Scanning {targetPorts.Count} ports on {ipAddress}");

            var openPorts = new ConcurrentBag<PortInfo>();
            var options = new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentConnections };

            Parallel.ForEachAsync(targetPorts, options, async (port, ct) =>
            {
                if (await IsPortOpenAsync(address, port, ct))
                    openPorts.Add(port);
            }).GetAwaiter().GetResult();

            return openPorts.OrderBy(p => p.PortNum).ToList();
        }

        private async Task<bool> IsPortOpenAsync(IPAddress address, PortInfo port, CancellationToken ct)
        {
            _output.Debug($"Trying {address}:{port.PortNum}");

            using var client = new TcpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(ConnectTimeout);

            try
            {
                await client.ConnectAsync(address, port.PortNum, timeout.Token);
                _output.Success(string.IsNullOrEmpty(port.PortName)
                    ? $"{address}:{port.PortNum} open"
                    : $"{address}:{port.PortNum} open ({port.PortName})");
                return true;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                _output.Debug($"{address}:{port.PortNum} closed (timeout)");
            }
            catch (SocketException ex)
            {
                // Refused / unreachable - the normal "closed" case.
                _output.Debug($"{address}:{port.PortNum} closed ({ex.SocketErrorCode})");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _output.Warning($"{address}:{port.PortNum} could not be checked: {ex.Message}");
            }

            return false;
        }

        private List<PortInfo> LoadPortList()
        {
            // Read the path at call time - config is loaded after this class is constructed.
            var ports = new List<PortInfo>();

            foreach (var line in CommonOperations.LoadListFromFile(ToolConfig.PORT_LIST_PATH, _output))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split(CommonConsole.separator[0], 2);

                if (!int.TryParse(parts[0], out var portNum) || portNum is < 1 or > 65535)
                {
                    _output.Warning($"Skipping invalid line in {ToolConfig.PORT_LIST_PATH}: '{line}'");
                    continue;
                }

                ports.Add(new PortInfo { PortNum = portNum, PortName = parts.Length > 1 ? parts[1].Trim() : string.Empty });
            }

            // Guard against the same port being listed twice in a user-edited file.
            return ports.DistinctBy(p => p.PortNum).ToList();
        }

        private static List<PortInfo> CreatePortList()
        {
            return ToolConfig.CUSTOM_PORTS
                .Distinct()
                .Select(port => new PortInfo { PortNum = port })
                .ToList();
        }
    }
}
