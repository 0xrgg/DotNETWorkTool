using DotNETworkTool.Common.Config;
using DotNETworkTool.Common.HostTools;
using DotNETworkTool.Common.NetworkModels;
using DotNETworkTool.Common.Util;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace DotNETworkTool.Netscan
{
    public class DotNETworkScanner
    {
        private readonly NetworkScanner NetworkScanner;
        private readonly PortScanner PortScanner;
        private readonly ScanReportWriter ReportWriter;
        private readonly ConsoleTables Tables;
        private readonly IConsoleOutput _output;

        private IReadOnlyList<Host> Hosts = Array.Empty<Host>();
        private ScanResult Result = new();

        public const string FeatureSelection = "Select one of the following options...";

        public DotNETworkScanner(NetworkScanner networkScanner, PortScanner portScanner, ScanReportWriter reportWriter, ConsoleTables tables, IConsoleOutput output)
        {
            NetworkScanner = networkScanner;
            PortScanner = portScanner;
            ReportWriter = reportWriter;
            Tables = tables;
            _output = output;
        }

        public void StartApp()
        {
            ToolConfig.BuildConfig(_output);
            RunHostScan();
            Result = ScanResult.FromHosts(Hosts);

            if (Hosts.Count == 0)
            {
                _output.Warning("No hosts found - nothing to port scan");
                return;
            }

            DisplayHostsAndLogPrompt();
            RunPortScanMenu();

            _output.Info("Exiting program...");
        }

        public IEnumerable<Host> RunHostScan()
        {
            Hosts = Array.Empty<Host>();

        Input:
            var ifaces = NetworkScanner.FindInterfaces();

            _output.WriteLine(CommonConsole.spacer, ConsoleColor.Yellow);
            _output.Prompt("Select an interface to scan on...");

            var input = _output.ReadLine();

            // not ideal but prevents any other selections
            if (!ValidateInput(input, ifaces.Length) && !IsAPIPA(int.Parse(input), ifaces))
            {
                InvalidSelection();
                goto Input;
            }
            else
            {
                Hosts = NetworkScanner.StartScan(input).ToList();
                return Hosts;
            }
        }

        private bool IsAPIPA(int input, NetworkInterface[] interfaces)
        {
            if (interfaces[input - 1].GetIPProperties().UnicastAddresses.Select(x => x)
                            .Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork)
                            .Select(i => i.Address)
                            .First().MapToIPv4().ToString().StartsWith("169.254."))
            {
                return true;
            }

            return false;
        }

        private void DisplayHostsAndLogPrompt()
        {
            Tables.DisplayHostList(Hosts);

        LoggingPrompt:
            _output.Prompt("Write to logfile? [Y/N]");
            var logging = _output.ReadKey();

            if (logging == ConsoleKey.Y)
            {
                ReportWriter.Enabled = true;
                ReportWriter.Save(Result);
                Thread.Sleep(2000);
            }
            else if (logging == ConsoleKey.N)
            {
                _output.Info("Skipping log file");
                Thread.Sleep(2000);
            }
            else
            {
                _output.Warning(CommonConsole.InvalidSelection);
                goto LoggingPrompt;
            }

            _output.Clear();
            Tables.DisplayHostList(Hosts);
        }

        public void InvalidSelection()
        {
            _output.Warning(CommonConsole.InvalidSelection);
        }

        public bool ValidateInput(string? input, int interfaceCount)
        {
            if (int.TryParse(input, out var parsedInput))
            {
                if (parsedInput - 1 < interfaceCount && parsedInput - 1 > -1)
                    return true;

                return false;
            }
            else
            {
                return false;
            }
        }

        private void RunPortScanMenu()
        {
            while (true)
            {
                _output.Prompt("Port scan: [F]ull (all hosts), [S]ingle host, [Q]uit");
                var key = _output.ReadKey();

                try
                {
                    switch (key)
                    {
                        case ConsoleKey.F:
                            ScanAllHosts();
                            break;
                        case ConsoleKey.S:
                            ScanSingleHost(HostSelect(Hosts));
                            break;
                        case ConsoleKey.Q:
                        case ConsoleKey.Escape:
                            return;
                        default:
                            InvalidSelection();
                            continue;
                    }
                }
                catch (Exception ex)
                {
                    // A failed scan shouldn't end the session - report it and go back to the menu.
                    _output.Error("Port scan failed", ex);
                }

                _output.Prompt("Press any key to return to the menu...");
                _output.ReadKey();

                _output.Clear();
                Tables.DisplayHostList(Hosts);
            }
        }

        private void ScanAllHosts()
        {
            foreach (var host in Hosts)
            {
                var openPorts = PortScanner.CheckHost(host.IP);
                _output.Info($"Found {openPorts.Count} open ports for host {host.IP}");
                Result.SetOpenPorts(host, openPorts);
            }

            _output.Info("Port scan complete");
            ReportWriter.Save(Result);

            foreach (var host in Hosts)
                ShowOpenPorts(host);
        }

        private void ScanSingleHost(Host host)
        {
            var openPorts = PortScanner.CheckHost(host.IP);
            Result.SetOpenPorts(host, openPorts);
            ReportWriter.Save(Result);

            ShowOpenPorts(host);
        }

        private void ShowOpenPorts(Host host)
        {
            var openPorts = Result.Hosts.First(h => h.Host.IP == host.IP).OpenPorts;

            if (openPorts.Count == 0)
            {
                _output.Info($"No open ports found @ {host.IP}");
                return;
            }

            _output.Success($"Ports open @ {host.IP}");
            Tables.DisplayPortList(openPorts);
            _output.WriteLine();
        }

        private Host HostSelect(IReadOnlyList<Host> hosts)
        {
            while (true)
            {
                _output.Prompt($"Select a host [1 - {hosts.Count}] ");

                if (int.TryParse(_output.ReadLine(), out var choice) && choice >= 1 && choice <= hosts.Count)
                {
                    var host = hosts[choice - 1];
                    _output.Info($"Selected: {host.IP}");
                    return host;
                }

                _output.Warning("Invalid selection, try again..");
            }
        }
    }
}
