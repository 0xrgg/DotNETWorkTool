using DotNETworkTool.Common.NetworkModels;

namespace DotNETworkTool.Common.Util
{
    /// <summary>
    /// Renders scan results as console tables.
    /// </summary>
    public class ConsoleTables
    {
        public static readonly string[] PortTableHeaderMessages = { "     Port   ", "                   Service                 " };

        // Used to display results - not pretty but looks okay in the console without resizing.
        public static readonly string[] DeviceTableHeaderMessages = {
            "  # ",
            "       IP        ",
            "         MAC       ",
            "                 Vendor                  ",
            "             Hostname             "
        };

        private static readonly string DeviceTableHeader = string.Join(CommonConsole.separator, DeviceTableHeaderMessages) + CommonConsole.separator;

        private readonly IConsoleOutput _output;

        public ConsoleTables(IConsoleOutput output)
        {
            _output = output;
        }

        public void DisplayHostList(IReadOnlyList<Host> hosts)
        {
            _output.WriteLine(CommonConsole.spacer, ConsoleColor.Yellow);
            _output.WriteLine(DeviceTableHeader, ConsoleColor.Red);

            for (int i = 0; i < hosts.Count; i++)
            {
                var paddedHost = StringTableFormatter.PadPropertiesForDisplay(hosts[i], DeviceTableHeaderMessages[4]);

                var formattedText = string.Format(
                        "{0,3} |{1}| {2,5} |{3}| {4} |",
                        i + 1,
                        paddedHost.IP,
                        paddedHost.MAC,
                        paddedHost.Vendor,
                        paddedHost.HostName);

                _output.WriteLine(formattedText, ConsoleColor.Red);
            }

            _output.WriteLine(CommonConsole.spacer, ConsoleColor.Yellow);
        }

        public void DisplayPortList(IEnumerable<PortInfo> openPorts)
        {
            _output.WriteLine(CommonConsole.spacer, ConsoleColor.Yellow);

            var formattedText = string.Format("|{0} | {1} |", PortTableHeaderMessages[0], PortTableHeaderMessages[1]);
            _output.WriteLine(formattedText, ConsoleColor.Yellow);

            foreach (var port in openPorts)
            {
                var textString = string.Format("| {0,-11} | {1,-43} |", port.PortNum, port.PortName);
                _output.WriteLine(textString, ConsoleColor.Yellow);
            }
        }
    }
}
