using DotNETworkTool.Common.HostTools;
using DotNETworkTool.Common.Netscan;
using DotNETworkTool.Common.Util;
using DotNETworkTool.Netscan;
using Microsoft.Extensions.DependencyInjection;

internal class Program
{
    private static void Main(string[] args)
    {
        // -v / --verbose shows per-host and per-port probe messages (Debug level).
        var verbose = args.Any(a => a is "-v" or "--verbose");

        using var serviceProvider = new ServiceCollection()
            .AddSingleton<IConsoleOutput>(new ConsoleOutput(verbose))
            .AddSingleton<ConsoleTables>()
            .AddSingleton<ArpScan>()
            .AddSingleton<NetworkScanner>()
            .AddSingleton<PortScanner>()
            .AddSingleton<ScanReportWriter>()
            .AddSingleton<DotNETworkScanner>()
            .BuildServiceProvider();

        serviceProvider.GetRequiredService<DotNETworkScanner>().StartApp();
    }
}
